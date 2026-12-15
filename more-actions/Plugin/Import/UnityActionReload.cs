using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SFM.Actions;

internal static class UnityActionReload
{
    const string Prefix = "unity:";
    sealed record HeaderProbe(long Size, long ModifiedTicks, bool IsBundle);
    static Dictionary<string, HeaderProbe> probes = new(StringComparer.OrdinalIgnoreCase);

    internal static void Configure(string directory) =>
        ActionReload.AddProvider(() => ActionBundleImport.IsReady && ActionAssets.IsReadyForReload,
            old => Find(directory, old));

    static string Key(string file) => Prefix + file;
    static IEnumerable<string> AutoManifests(string file)
    {
        var directory = Path.GetDirectoryName(file);
        yield return file + ".action.json";
        yield return Path.Combine(directory, Path.GetFileNameWithoutExtension(file) + ".action.json");
        yield return Path.Combine(directory, "action.json");
    }

    static ActionReloadFiles AutoFiles(string file, string json)
    {
        var directory = Path.GetDirectoryName(file);
        var definition = json == null ? new ActionDefinition() : ActionConfiguration.Parse(json);
        var dependencies = ActionReloadFiles.Expression(directory, definition);
        return ActionReloadFiles.Capture(AutoManifests(file).Concat(dependencies),
            new[] { file, Audio(directory, definition) });
    }

    static ActionReloadFiles ExplicitFiles(string bundle, ActionPackLoader.Pack[] packs) =>
        ActionReloadFiles.Capture(packs.Select(pack => pack.File).Concat(packs.SelectMany(pack =>
            ActionReloadFiles.Expression(Path.GetDirectoryName(pack.File), pack.Definition))),
            new[] { bundle }.Concat(packs.Select(pack => Audio(Path.GetDirectoryName(pack.File), pack.Definition))));

    static string Audio(string directory, ActionDefinition action) => string.IsNullOrEmpty(action.AudioFile)
        ? null : ActionReloadFiles.Relative(directory, action.AudioFile);

    internal static void TrackExplicit(string bundle, ActionPackLoader.Pack[] packs)
    {
        ActionReloadFiles files = null;
        try
        {
            files = ExplicitFiles(bundle, packs);
        }
        catch (Exception error) { Plugin.LogSource?.LogWarning("ACTION_RELOAD_BASELINE_REJECTED source=" + bundle + " " + error.Message); }
        ActionReload.Track(new LoadedActionPack(Key(bundle), files,
            packs.Select(pack => pack.File).ToArray(), packs.Select(pack => ActionRegistry.Get(pack.Definition.Id)).ToArray(),
            null, null, () => !File.Exists(bundle)));
    }

    internal static void TrackAuto(string file, string json, ActionDefinition[] definitions, AnimationClip[] assets)
    {
        ActionReloadFiles files = null;
        try
        {
            files = AutoFiles(file, json);
        }
        catch (Exception error) { Plugin.LogSource?.LogWarning("ACTION_RELOAD_BASELINE_REJECTED source=" + file + " " + error.Message); }
        ActionReload.Track(new LoadedActionPack(Key(file), files, AutoManifests(file).ToArray(),
            definitions, null, () => ActionBundleImport.ReleaseClips(assets), () => !File.Exists(file)));
    }

    static IReadOnlyList<ActionReloadCandidate> Find(string root, IReadOnlyList<LoadedActionPack> previous)
    {
        var paths = new List<string>();
        try { paths.AddRange(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Select(Path.GetFullPath)); }
        catch (DirectoryNotFoundException) when (FindMissingRoot(root)) { }
        var known = previous.Where(pack => pack.Key.StartsWith(Prefix, StringComparison.Ordinal))
            .ToDictionary(pack => pack.Key.Substring(Prefix.Length), StringComparer.OrdinalIgnoreCase);
        var explicitPacks = new Dictionary<string, List<ActionPackLoader.Pack>>(StringComparer.OrdinalIgnoreCase);
        var manifestValues = new Dictionary<string, ActionReloadFiles>(StringComparer.OrdinalIgnoreCase);
        var invalid = new Dictionary<string, Exception>(StringComparer.OrdinalIgnoreCase);
        var unbound = new List<(string File, Exception Error)>();
        foreach (string path in paths.Where(IsManifest).OrderBy(path => path, StringComparer.Ordinal))
        {
            try
            {
                var before = ActionReloadFiles.Capture(new[] { path }, Array.Empty<string>());
                var pack = ActionPackLoader.Read(root, path);
                if (pack == null) continue;
                manifestValues[path] = before;
                if (!explicitPacks.TryGetValue(pack.Bundle, out var group)) explicitPacks[pack.Bundle] = group = new();
                group.Add(pack);
            }
            catch (Exception error)
            {
                // Keep all actions in a shared bundle when any of its
                // registered manifests becomes invalid.
                var affected = known.Where(pair => pair.Value.Manifests.Contains(path, StringComparer.OrdinalIgnoreCase)).ToArray();
                if (affected.Length == 0)
                {
                    try
                    {
                        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
                        var bundle = document.RootElement.EnumerateObject().FirstOrDefault(
                            field => field.Name.Equals("bundle", StringComparison.OrdinalIgnoreCase));
                        if (bundle.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                            invalid[ActionReloadFiles.Relative(Path.GetDirectoryName(path), bundle.Value.GetString())] = error;
                        else unbound.Add((path, error));
                    }
                    catch { unbound.Add((path, error)); }
                }
                else foreach (var pair in affected) invalid[pair.Key] = error;
            }
        }

        var result = new List<ActionReloadCandidate>();
        var automatic = new List<string>();
        var nextProbes = new Dictionary<string, HeaderProbe>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in paths.Where(path => !IsManifest(path) && !explicitPacks.ContainsKey(path) && !invalid.ContainsKey(path)))
        {
            try
            {
                if (known.ContainsKey(path) || IsBundle(path, nextProbes)) automatic.Add(path);
            }
            catch (Exception error) { invalid[path] = error; }
        }
        probes = nextProbes;
        foreach (var group in explicitPacks)
        {
            if (invalid.ContainsKey(group.Key)) continue;
            var packs = group.Value.ToArray();
            try
            {
                var files = ExplicitFiles(group.Key, packs);
                foreach (var pack in packs) manifestValues[pack.File].VerifyUnchanged();
                result.Add(new ActionReloadCandidate(Key(group.Key), files,
                    packs.Select(pack => pack.File).ToArray(), stage => LoadExplicit(group.Key, packs, root, stage),
                    StillAbsent: () => !File.Exists(group.Key)));
            }
            catch (Exception error) { invalid[group.Key] = error; }
        }
        var folderCounts = automatic.GroupBy(Path.GetDirectoryName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
        foreach (string path in automatic)
        {
            try
            {
                var before = ActionReloadFiles.Capture(AutoManifests(path), Array.Empty<string>());
                string json = UnityActionOverrides.Read(path, folderCounts[Path.GetDirectoryName(path)] == 1);
                var files = AutoFiles(path, json);
                before.VerifyUnchanged();
                result.Add(new ActionReloadCandidate(Key(path), files, AutoManifests(path).ToArray(),
                    stage => LoadAuto(path, root, json, stage), StillAbsent: () => !File.Exists(path)));
            }
            catch (Exception error) { invalid[path] = error; }
        }
        result.AddRange(invalid.Select(pair => new ActionReloadCandidate(Key(pair.Key), null, null, null, pair.Value)));
        result.AddRange(unbound.Select(item => new ActionReloadCandidate("manifest:" + item.File, null, null, null, item.Error)));
        return result;
    }

    static bool FindMissingRoot(string root)
    {
        try { _ = File.GetAttributes(root); return false; }
        catch (FileNotFoundException) { return true; }
        catch (DirectoryNotFoundException) { return true; }
    }

    static bool IsManifest(string path) => Path.GetFileName(path).Equals("action.json", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".action.json", StringComparison.OrdinalIgnoreCase);

    static bool IsBundle(string file, Dictionary<string, HeaderProbe> next)
    {
        var info = new FileInfo(file);
        long size = info.Length;
        long modified = info.LastWriteTimeUtc.Ticks;
        if (probes.TryGetValue(file, out var old) && old.Size == size && old.ModifiedTicks == modified)
        {
            next[file] = old;
            return old.IsBundle;
        }
        using var stream = File.OpenRead(file);
        var header = new byte[7];
        bool unity = stream.Read(header, 0, header.Length) == header.Length &&
            System.Text.Encoding.ASCII.GetString(header) == "UnityFS";
        next[file] = new HeaderProbe(size, modified, unity);
        return unity;
    }

    static IEnumerator<bool> LoadExplicit(string file, ActionPackLoader.Pack[] packs, string root, StagedActionPack stage)
    {
        var request = AssetBundle.LoadFromFileAsync(file);
        if (request == null) throw new IOException("Could not start opening bundle");
        while (!request.isDone) yield return true;
        var bundle = request.assetBundle;
        if (bundle == null) throw new InvalidDataException("Could not open bundle");
        try
        {
            var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names = bundle.GetAllAssetNames().ToArray();
            foreach (var pack in packs)
            {
                var definition = pack.Definition;
                if (string.IsNullOrWhiteSpace(definition.EffectiveIkuClipAsset)) continue;
                var clip = ActionIkuAssets.Load(bundle, names, definition.EffectiveIkuClipAsset, definition.Id, out var path);
                if (clip == null) throw new InvalidDataException("IKU clip is missing or invalid: " + definition.EffectiveIkuClipAsset);
                stage.Retain(clip);
                definition.ResolvedIkuClipAsset = path;
                reserved.Add(path);
            }
            foreach (var pack in packs)
            {
                var definition = pack.Definition;
                var main = new[] { definition.ClipAsset }.Concat(definition.Variants?.AlternateClips ?? Array.Empty<string>())
                    .Concat(definition.Variants?.BreastSize.Values.SelectMany(size => new[] { size.SmallClip, size.BigClip })
                        ?? Enumerable.Empty<string>());
                if (reserved.Any(path => main.Any(reference => ActionIkuAssets.Matches(path, reference))))
                    throw new InvalidDataException("A main clip is reserved as an IKU clip");
                var owned = ActionRegistry.PrepareDefinition(definition, Path.GetDirectoryName(pack.File), Plugin.Guid, null, true);
                var entry = new ActionAssets.Entry { Definition = owned, OwnsBundleAssets = false };
                stage.Entries.Add(entry);
                while (!entry.Ready)
                {
                    ActionAssets.Step(entry, bundle, stage.Retain);
                    if (entry.Error != null) throw entry.Error;
                    yield return true;
                }
                if (owned.ClipAsset.Contains('/') || owned.ClipAsset.Contains('\\'))
                    stage.Aliases[UnityActionIdentity.LegacyBundleId(Path.GetRelativePath(root, file), owned.ClipAsset)] = owned.Id;
            }
        }
        finally { bundle.Unload(false); }
    }

    static IEnumerator<bool> LoadAuto(string file, string root, string json, StagedActionPack stage)
    {
        var request = AssetBundle.LoadFromFileAsync(file);
        if (request == null) throw new IOException("Could not start opening bundle");
        while (!request.isDone) yield return true;
        var bundle = request.assetBundle;
        if (bundle == null) throw new InvalidDataException("Could not open bundle");
        try
        {
            var names = bundle.GetAllAssetNames().ToArray();
            var reference = json == null ? null : ActionConfiguration.Parse(json).EffectiveIkuClipAsset;
            var iku = ActionIkuAssets.Load(bundle, names, reference, file, out var ikuPath);
            if (!string.IsNullOrWhiteSpace(reference) && iku == null)
                throw new InvalidDataException("IKU clip is missing or invalid: " + reference);
            if (iku != null) { iku.hideFlags = HideFlags.HideAndDontSave; stage.Retain(iku); }
            var relative = Path.GetRelativePath(root, file);
            var directory = Path.GetDirectoryName(file);
            foreach (string asset in names.Where(name => name != ikuPath && name.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                         .OrderBy(name => name, StringComparer.Ordinal))
            {
                var loading = bundle.LoadAssetAsync<AnimationClip>(asset);
                if (loading == null) throw new InvalidDataException("Could not begin loading clip: " + asset);
                while (!loading.isDone) yield return true;
                var clip = loading.asset?.TryCast<AnimationClip>();
                if (clip == null || !float.IsFinite(clip.length) || clip.length < 0)
                    throw new InvalidDataException("Invalid animation clip: " + asset);
                stage.Retain(clip);
                clip.hideFlags = HideFlags.HideAndDontSave;
                var definition = new ActionDefinition
                {
                    Id = UnityActionIdentity.ForClip(root, directory, clip.name),
                    DisplayName = GameAnimationNames.Label(clip.name),
                    Description = "Action bundle / " + relative + " / " + clip.name,
                    ShowInRing = !GameAnimationNames.IsOriginal(clip.name),
                    Loop = true
                };
                if (json != null) definition = UnityActionOverrides.Apply(definition, json);
                var owned = ActionRegistry.PrepareDefinition(definition, directory, Plugin.Guid + ".bundles",
                    new AnimatorActionSource(clip, relative, iku), true);
                var entry = new ActionAssets.Entry { Definition = owned };
                stage.Entries.Add(entry);
                while (!entry.Ready)
                {
                    ActionAssets.Step(entry);
                    if (entry.Error != null) throw entry.Error;
                    yield return true;
                }
                stage.Aliases[UnityActionIdentity.LegacyBundleId(relative, asset)] = owned.Id;
            }
            if (stage.Entries.Count == 0) throw new InvalidDataException("Bundle does not contain an action clip");
        }
        finally { bundle.Unload(false); }
    }
}
