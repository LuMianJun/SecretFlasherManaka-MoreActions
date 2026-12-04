using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SFM.Actions;

internal static class UnityActionOverrides
{
    internal static string Read(string bundle, bool singleBundleInFolder = true)
    {
        string directory = Path.GetDirectoryName(bundle);
        string exact = bundle + ".action.json";
        string shortName = Path.Combine(directory, Path.GetFileNameWithoutExtension(bundle) + ".action.json");
        string namedPath = File.Exists(exact) ? exact : shortName;
        string named = ReadOptions(namedPath);
        string folderPath = Path.Combine(directory, "action.json");
        if (!File.Exists(folderPath)) return named;

        string folder;
        try { folder = ReadOptions(folderPath); }
        catch (Exception error) when (named != null && (error is JsonException or IOException or ArgumentException))
        {
            Plugin.LogSource?.LogWarning($"ACTION_BUNDLE_OPTIONS_IGNORED file={folderPath} using={namedPath} reason={error.Message}");
            return named;
        }
        if (folder == null) return named;
        if (named != null)
        {
            Plugin.LogSource?.LogWarning($"ACTION_BUNDLE_OPTIONS_IGNORED file={folderPath} using={namedPath} bundle={bundle}");
            return named;
        }
        if (!singleBundleInFolder)
            throw new ArgumentException($"Ambiguous {folderPath}: multiple automatic bundles; use {exact} or an explicit bundle and clipAsset");
        return folder;
    }

    static string ReadOptions(string path)
    {
        if (!File.Exists(path)) return null;
        string json = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Action options must be an object: " + path);
        foreach (var field in doc.RootElement.EnumerateObject())
            if (field.Name.Equals("bundle", StringComparison.OrdinalIgnoreCase) || field.Name.Equals("clipAsset", StringComparison.OrdinalIgnoreCase))
                return null;
        return JsonSerializer.Serialize(ActionConfiguration.ReadUnityFields(doc.RootElement, path));
    }

    internal static ActionDefinition Apply(ActionDefinition defaults,string json)
    {
        using var overlay=JsonDocument.Parse(json);
        var options=new JsonSerializerOptions{DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull};
        var original=JsonSerializer.SerializeToElement(defaults,options);
        var merged=new Dictionary<string,JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach(var field in original.EnumerateObject())merged[field.Name]=field.Value;
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var field in overlay.RootElement.EnumerateObject())
        {
            if(!seen.Add(field.Name))throw new ArgumentException("Duplicate action option: "+field.Name);
            merged[field.Name]=field.Value;
        }
        var definition=ActionConfiguration.Parse(JsonSerializer.SerializeToElement(merged),overlay.RootElement);
        if(definition.RequiresSitting&&!seen.Contains(nameof(ActionDefinition.ShowInRing)))definition.ShowInRing=true;
        return definition;
    }
}
