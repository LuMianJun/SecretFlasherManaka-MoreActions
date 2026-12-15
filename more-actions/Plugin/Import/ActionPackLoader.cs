using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;

namespace SFM.Actions;

internal static class ActionPackLoader
{
    internal sealed record Pack(string File, ActionDefinition Definition, string Bundle);

    internal static bool IsExplicit(JsonElement root) => root.EnumerateObject().Any(p =>
        p.Name.Equals("bundle", StringComparison.OrdinalIgnoreCase) ||
        p.Name.Equals("clipAsset", StringComparison.OrdinalIgnoreCase));

    internal static Pack Read(string directory, string file)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Action configuration must be an object");
        if (!IsExplicit(doc.RootElement))
        {
            ActionConfiguration.ValidateJson(doc.RootElement);
            return null;
        }
        var definition = ActionConfiguration.ParseUnity(doc.RootElement, file);
        bool Has(string name) => doc.RootElement.EnumerateObject().Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        string clip = UnityActionIdentity.ClipKey(definition.ClipAsset);
        if (!Has("id")) definition.Id = UnityActionIdentity.ForClip(directory, Path.GetDirectoryName(file), clip);
        if (!Has("displayName")) definition.DisplayName = clip;
        var files = ActionDefinitionValidation.Validate(definition, Path.GetDirectoryName(file), null);
        return new Pack(file, definition, files.Bundle);
    }

    internal static int Load(string directory, string providerId) => Load(directory, providerId, null);

    internal static int Load(string directory, string providerId, Action<string, Pack[]> track)
    {
        if (!Directory.Exists(directory)) return 0;
        var packs = new List<Pack>();
        foreach (var file in UnityActionIdentity.FindManifests(directory).OrderBy(p => p, StringComparer.Ordinal))
        {
            try
            {
                var pack = Read(directory, file);
                if (pack != null) packs.Add(pack);
            }
            catch (Exception e) { Plugin.LogSource?.LogWarning("ACTION_PACK_REJECTED file=" + file + " reason=" + e.Message); }
        }

        var ikuOnly = FindIkuOnlyAssets(packs);
        var registeredPacks = new List<Pack>();
        int count = 0;
        foreach (var pack in packs)
        {
            var file = pack.File;
            var definition = pack.Definition;
            if (ikuOnly.TryGetValue(pack.Bundle, out var reserved))
            {
                var alternates = definition.Variants?.AlternateClips ?? Array.Empty<string>();
                var sizeClips = definition.Variants?.BreastSize.Values.SelectMany(size => new[] { size.SmallClip, size.BigClip })
                    ?? Enumerable.Empty<string>();
                string conflict = reserved.FirstOrDefault(asset => ActionIkuAssets.Matches(asset, definition.ClipAsset) ||
                    alternates.Concat(sizeClips).Any(reference => ActionIkuAssets.Matches(asset, reference)));
                if (conflict != null)
                {
                    Plugin.LogSource?.LogWarning($"ACTION_IKU_ROLE_CONFLICT id={definition.Id} asset={conflict}; reserved for IKU");
                    continue;
                }
            }
            try
            {
                ActionRegistry.Register(definition, Path.GetDirectoryName(file), providerId);
                if(definition.ClipAsset.Contains("/")||definition.ClipAsset.Contains("\\"))
                {
                    var registered=ActionRegistry.Get(definition.Id);
                    ActionRegistry.RegisterAlias(UnityActionIdentity.LegacyBundleId(Path.GetRelativePath(directory,registered.BundlePath),definition.ClipAsset),registered.Id);
                }
                count++;
                registeredPacks.Add(pack);
            }
            catch (Exception e) { Plugin.LogSource?.LogWarning("ACTION_PACK_REJECTED file=" + file + " reason=" + e.Message); }
        }
        if (track != null)
            foreach (var group in registeredPacks.GroupBy(pack => pack.Bundle, StringComparer.OrdinalIgnoreCase))
                track(group.Key, group.ToArray());
        return count;
    }

    static Dictionary<string, HashSet<string>> FindIkuOnlyAssets(List<Pack> packs)
    {
        var result = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in packs.Where(p => !string.IsNullOrWhiteSpace(p.Definition.EffectiveIkuClipAsset))
                     .GroupBy(p => p.Bundle, StringComparer.OrdinalIgnoreCase))
        {
            AssetBundle bundle = null;
            try
            {
                bundle = AssetBundle.LoadFromFile(group.Key);
                if (bundle == null) throw new InvalidDataException("cannot open bundle");
                var assets = bundle.GetAllAssetNames().ToArray();
                var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var pack in group)
                {
                    var definition = pack.Definition;
                    var clip = ActionIkuAssets.Load(bundle, assets, definition.EffectiveIkuClipAsset, definition.Id, out var path);
                    if (clip == null) continue;
                    definition.ResolvedIkuClipAsset = path;
                    reserved.Add(path);
                }
                result.Add(group.Key, reserved);
            }
            catch (Exception error)
            {
                foreach (var pack in group) ActionIkuAssets.Warn(pack.Definition.Id, pack.Definition.EffectiveIkuClipAsset, error.Message);
            }
            finally { if (bundle != null) bundle.Unload(true); }
        }
        return result;
    }
}
