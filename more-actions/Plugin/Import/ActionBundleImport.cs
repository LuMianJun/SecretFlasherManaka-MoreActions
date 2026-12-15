using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace SFM.Actions;

// Imports AnimReplacer-style bundles from the Actions collection. Every clip
// becomes an action; clips named after a native motion double as replacement
// resources (hidden from the ring, matched by name in the replacement page).
internal static class ActionBundleImport
{
    static string root, provider;
    static Action<string, string, ActionDefinition[], AnimationClip[]> track;
    static Task<string[]> discovery;
    static Queue<string> pending;
    static HashSet<string> singleBundleFolders;
    static string file;
    static AssetBundleCreateRequest opening;
    static AssetBundle bundle;
    static Queue<string> assets;
    static string asset;
    static string overrideJson;
    static AnimationClip ikuClip;
    static AssetBundleRequest loading;
    static readonly HashSet<AnimationClip> clips = new();
    static readonly HashSet<AnimationClip> rejectedClips = new();
    static readonly List<ActionDefinition> currentDefinitions = new();
    static readonly List<AnimationClip> currentClips = new();
    static int registered;
    static bool announced;
    internal static int Revision { get; private set; }
    internal static bool IsReady => announced;

    internal static void ReleaseClips(IEnumerable<AnimationClip> values)
    {
        foreach (var clip in values)
            if (clips.Remove(clip) && clip != null) NativeAnimationReplacements.Retire(clip);
    }

    internal static void Begin(string directory, string providerId)
        => Begin(directory, providerId, null);

    internal static void Begin(string directory, string providerId,
        Action<string, string, ActionDefinition[], AnimationClip[]> onLoaded)
    {
        root = Path.GetFullPath(directory); provider = providerId;
        track = onLoaded;
        discovery = Task.Run(() => Discover(root));
    }

    static string[] Discover(string root)
    {
        if (!Directory.Exists(root)) return Array.Empty<string>();
        var used = UsedBundles(root, out var directoryOptions);
        var found = new List<string>();
        foreach (var path in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var full = Path.GetFullPath(path);
            if (used.Contains(full)) continue;
            try
            {
                using var stream = File.OpenRead(full);
                var magic = new byte[8];
                if (stream.Read(magic, 0, 8) != 8) continue;
                if (magic[0] != (byte)'U' || magic[1] != (byte)'n' || magic[2] != (byte)'i' || magic[3] != (byte)'t' ||
                    magic[4] != (byte)'y' || magic[5] != (byte)'F' || magic[6] != (byte)'S') continue;
                found.Add(full);
                directoryOptions.Remove(Path.GetDirectoryName(full));
            }
            catch { }
        }
        foreach (string folder in directoryOptions)
            Plugin.LogSource?.LogWarning($"ACTION_BUNDLE_OPTIONS_UNBOUND file={Path.Combine(folder, "action.json")} reason=no automatic bundle in the same directory");
        return found.OrderBy(p => p, StringComparer.Ordinal).ToArray();
    }

    // A bundle referenced by a JSON action pack belongs to that pack; importing
    // it again would duplicate every clip.
    static HashSet<string> UsedBundles(string root, out HashSet<string> directoryOptions)
    {
        directoryOptions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var json in UnityActionIdentity.FindManifests(root))
        {
            try
            {
                using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(json));
                string relative = null;
                bool explicitManifest = false;
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.Name.Equals("bundle", StringComparison.OrdinalIgnoreCase))
                    {
                        explicitManifest = true;
                        relative = property.Value.GetString();
                    }
                    else if (property.Name.Equals("clipAsset", StringComparison.OrdinalIgnoreCase))
                        explicitManifest = true;
                }
                if (!explicitManifest && Path.GetFileName(json).Equals("action.json", StringComparison.OrdinalIgnoreCase))
                    directoryOptions.Add(Path.GetDirectoryName(json));
                if (string.IsNullOrWhiteSpace(relative)) continue;
                used.Add(UnityActionIdentity.ResolvePackFile(Path.GetDirectoryName(json), relative));
            }
            catch { }
        }
        return used;
    }

    static string Id(string relative, string asset)
        => UnityActionIdentity.LegacyBundleId(relative, asset);

    static void RegisterClip(AnimationClip clip)
    {
        if (clip == null) throw new InvalidDataException("Asset is not an animation clip");
        try
        {
            if (!float.IsFinite(clip.length) || clip.length < 0) throw new InvalidDataException("Invalid animation clip length");
            string relative = Path.GetRelativePath(root, file);
            string directory = Path.GetDirectoryName(file);
            var source = new AnimatorActionSource(clip, relative, ikuClip);
            var definition = new ActionDefinition
            {
                Id = UnityActionIdentity.ForClip(root, directory, clip.name),
                DisplayName = GameAnimationNames.Label(clip.name),
                Description = "Action bundle / " + relative + " / " + clip.name,
                ShowInRing = !GameAnimationNames.IsOriginal(clip.name),
                Loop = true
            };
            if (overrideJson != null) definition = UnityActionOverrides.Apply(definition, overrideJson);
            var alias = Id(relative, asset);
            clip.hideFlags = HideFlags.HideAndDontSave;
            ActionRegistry.RegisterRuntime(definition, source, directory, provider);
            clips.Add(clip);
            currentDefinitions.Add(ActionRegistry.Get(definition.Id));
            currentClips.Add(clip);
            registered++; Revision++;
            ActionRegistry.RegisterAlias(alias, definition.Id);
            Plugin.LogSource.LogInfo("ACTION_BUNDLE_CLIP_READY id=" + definition.Id + " clip=" + clip.name + " seconds=" + source.Duration + " humanoid=" + clip.isHumanMotion);
        }
        catch
        {
            // Another asset name in this bundle can still resolve to the same Unity object.
            rejectedClips.Add(clip);
            throw;
        }
    }

    static bool FinishClips()
    {
        try
        {
            if (loading != null)
            {
                if (!loading.isDone) return false;
                var value = loading.asset;
                loading = null;
                RegisterClip(value == null ? null : value.TryCast<AnimationClip>());
            }
            if (assets.Count == 0) return true;
            asset = assets.Dequeue();
            loading = bundle.LoadAssetAsync<AnimationClip>(asset);
            if (loading == null) throw new InvalidDataException("Animation clip request could not start");
        }
        catch (Exception e)
        {
            loading = null;
            Plugin.LogSource.LogWarning("ACTION_BUNDLE_CLIP_REJECTED file=" + file + " asset=" + asset + " " + e);
        }
        return false;
    }

    static void CloseBundle()
    {
        try { bundle?.Unload(false); }
        finally
        {
            bundle = null; assets = null; loading = null; ikuClip = null;
            if (rejectedClips.Count != 0)
            {
                rejectedClips.ExceptWith(clips);
                foreach (var action in ActionRegistry.GetAll())
                    if (action.RuntimeSource is IActionClipSource source) rejectedClips.Remove(source.Clip);
                foreach (var clip in rejectedClips)
                    if (clip != null) UnityEngine.Object.Destroy(clip);
                rejectedClips.Clear();
            }
        }
    }

    internal static void Tick()
    {
        try
        {
            if (discovery != null)
            {
                if (!discovery.IsCompleted) return;
                var files = discovery.GetAwaiter().GetResult();
                singleBundleFolders = files.GroupBy(Path.GetDirectoryName, StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.Count() == 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
                pending = new Queue<string>(files); discovery = null;
                Plugin.LogSource.LogInfo("ACTION_BUNDLES_DISCOVERED bundles=" + pending.Count);
            }
            if (pending == null) return;
            if (opening != null)
            {
                if (!opening.isDone) return;
                bundle = opening.assetBundle; opening = null;
                currentDefinitions.Clear(); currentClips.Clear();
                if (bundle == null) throw new InvalidDataException("Bundle could not load; check duplicate internal bundle names");
                overrideJson = UnityActionOverrides.Read(file, singleBundleFolders.Contains(Path.GetDirectoryName(file)));
                var names = bundle.GetAllAssetNames().ToArray();
                var reference = overrideJson == null ? null : ActionConfiguration.Parse(overrideJson).EffectiveIkuClipAsset;
                ikuClip = ActionIkuAssets.Load(bundle, names, reference, file, out var ikuPath);
                if (ikuClip != null) { ikuClip.hideFlags = HideFlags.HideAndDontSave; clips.Add(ikuClip); currentClips.Add(ikuClip); }
                assets = new Queue<string>(names.Where(n => n != ikuPath && n.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(n => n, StringComparer.Ordinal));
            }
            if (bundle != null)
            {
                if (!FinishClips()) return;
                if (currentDefinitions.Count != 0)
                    track?.Invoke(file, overrideJson, currentDefinitions.ToArray(), currentClips.ToArray());
                CloseBundle();
            }
            if (pending.Count > 0) { file = pending.Dequeue(); opening = AssetBundle.LoadFromFileAsync(file); return; }
            if (!announced)
            {
                announced = true;
                int extra = ActionRegistry.GetAll().Count(d => d.ProviderId == provider && d.ShowInRing);
                Plugin.LogSource.LogInfo("ACTION_BUNDLES_READY actions=" + registered + " ring=" + extra + " replacements=" + (registered - extra) + " playback=avatar-playable");
            }
        }
        catch (Exception e)
        {
            Plugin.LogSource.LogWarning("ACTION_BUNDLE_IMPORT_FAILED file=" + file + " " + e);
            try { CloseBundle(); } catch (Exception cleanup) { Plugin.LogSource.LogWarning("ACTION_BUNDLE_CLEANUP_FAILED " + cleanup); }
            opening = null;
            if (discovery != null) { discovery = null; pending = new Queue<string>(); }
        }
    }

    internal static void Clear()
    {
        discovery = null; pending = null; singleBundleFolders = null; track = null;
        if (provider != null) ActionRegistry.UnregisterProvider(provider);
        try { CloseBundle(); }
        finally
        {
            if (opening != null && opening.isDone && opening.assetBundle != null) opening.assetBundle.Unload(true);
            opening = null;
            foreach (var clip in clips) if (clip != null) NativeAnimationReplacements.Retire(clip);
            clips.Clear(); registered = 0; announced = false; Revision++;
            currentDefinitions.Clear(); currentClips.Clear();
        }
    }
}
