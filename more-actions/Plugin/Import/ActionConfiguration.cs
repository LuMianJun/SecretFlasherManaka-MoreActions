using System;
using System.Collections.Generic;
using System.Text.Json;

namespace SFM.Actions;

// Public because both Unity and MMD providers share this configuration reader.
public static class ActionConfiguration
{
    static readonly JsonSerializerOptions options = CreateOptions();
    static readonly HashSet<string> unityFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "id", "displayName", "description", "bundle", "clipAsset", "ikuClipAsset", "variants", "propTracks",
        "audioFile", "audioAsset", "audioDelaySeconds", "volume", "loop", "stateSpeed", "useMotionSpeedScale", "requirements",
        "requiresStanding", "requiresSitting", "requiresHands", "requiresFrontExposure",
        "bodyMask", "bonePaths", "allowMovement", "writeHipTranslation", "writeFaceMorphs", "keepGameExpressions",
        "expressionFile", "followFaceCamera", "showInRing", "useClipEvents",
        "events", "onStart", "onFinish", "onCancel", "nativeKind", "stats", "poseMission"
    };
    static JsonSerializerOptions CreateOptions()
    {
        var value=new JsonSerializerOptions { PropertyNameCaseInsensitive=true };
        value.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        return value;
    }

    public static ActionDefinition Parse(string json)
    {
        using var document=JsonDocument.Parse(json);
        return ParseCore(document.RootElement, document.RootElement);
    }

    internal static Dictionary<string, JsonElement> ReadUnityFields(JsonElement root, string file)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Unity action configuration must be an object");
        var fields = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in root.EnumerateObject())
        {
            if (!unityFields.Contains(field.Name) && !ActionStatsSchema.IsFlatField(field.Name))
            {
                Plugin.LogSource?.LogWarning($"ACTION_PACK_UNKNOWN_FIELD file={file} field={field.Name}");
                continue;
            }
            if (!fields.TryAdd(field.Name, field.Value))
                throw new ArgumentException("Duplicate Unity action field: " + field.Name);
        }
        return fields;
    }

    internal static ActionDefinition ParseUnity(JsonElement root, string file)
    {
        var fields = JsonSerializer.SerializeToElement(ReadUnityFields(root, file));
        return ParseCore(fields, fields);
    }

    // Legacy requirement conflicts only involve fields supplied by the author.
    internal static ActionDefinition Parse(JsonElement root, JsonElement authored) => ParseCore(root, authored);

    static ActionDefinition ParseCore(JsonElement root, JsonElement authored)
    {
        ValidateJson(root);
        ValidateVariants(authored);
        string json=root.GetRawText();
        var action=JsonSerializer.Deserialize<ActionDefinition>(json,options);
        ApplyRequirements(action, authored);
        var flat=JsonSerializer.Deserialize<ActionStatsDefinition>(json,options);
        var stats=action.Stats??throw new ArgumentException("stats must be an object");
        ActionStatsSchema.ApplyOverrides(stats, flat, message =>
            Plugin.LogSource?.LogWarning($"ACTION_STAT_OVERRIDE id={action.Id} {message}"));
        ActionStatsSchema.Validate(action);
        return action;
    }

    static void ValidateVariants(JsonElement root)
    {
        bool found = false;
        foreach (var field in root.EnumerateObject())
        {
            if (field.Name.Equals("interaction", StringComparison.OrdinalIgnoreCase) &&
                field.Value.ValueKind == JsonValueKind.Object &&
                System.Linq.Enumerable.Any(field.Value.EnumerateObject(), p => p.Name.Equals("alternateClips", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Use variants.alternateClips");
            if (!field.Name.Equals("variants", StringComparison.OrdinalIgnoreCase)) continue;
            if (found || field.Value.ValueKind != JsonValueKind.Object)
                throw new ArgumentException("variants must be one JSON object");
            found = true;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var variant in field.Value.EnumerateObject())
            {
                if (!names.Add(variant.Name)) throw new ArgumentException("Duplicate variant: " + variant.Name);
                if (variant.Name.Equals("stateSpeed", StringComparison.OrdinalIgnoreCase) ||
                    variant.Name.Equals("useMotionSpeedScale", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException($"Move variants.{variant.Name} to the top level of the action configuration");
                if (!variant.Name.Equals("ikuClipAsset", StringComparison.OrdinalIgnoreCase) &&
                    !variant.Name.Equals("alternateClips", StringComparison.OrdinalIgnoreCase) &&
                    !variant.Name.Equals("breastSize", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Unknown variant: " + variant.Name);
                if (variant.Name.Equals("breastSize", StringComparison.OrdinalIgnoreCase))
                    ValidateBreastSize(variant.Value);
            }
        }
    }

    static void ValidateBreastSize(JsonElement groups)
    {
        if (groups.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("variants.breastSize must be an object keyed by middle clip");
        var clips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var clip in groups.EnumerateObject())
        {
            if (!clips.Add(clip.Name) || clip.Value.ValueKind != JsonValueKind.Object)
                throw new ArgumentException("Invalid or duplicate breastSize group: " + clip.Name);
            var fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in clip.Value.EnumerateObject())
            {
                bool valid = field.Name.ToLowerInvariant() switch
                {
                    "smallclip" or "bigclip" => field.Value.ValueKind == JsonValueKind.String,
                    "thresholds" => field.Value.ValueKind == JsonValueKind.Array,
                    _ => false
                };
                if (!valid || !fields.Add(field.Name))
                    throw new ArgumentException("Invalid breastSize field: " + clip.Name + "." + field.Name);
            }
        }
    }

    static void ApplyRequirements(ActionDefinition action, JsonElement authored)
    {
        JsonElement? requirements = null;
        var supplied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in authored.EnumerateObject())
        {
            supplied.Add(field.Name);
            if (!field.Name.Equals("requirements", StringComparison.OrdinalIgnoreCase)) continue;
            if (requirements.HasValue || field.Value.ValueKind != JsonValueKind.Object)
                throw new ArgumentException("requirements must be one JSON object");
            requirements = field.Value;
        }
        if (!requirements.HasValue) return;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in requirements.Value.EnumerateObject())
        {
            if (!seen.Add(field.Name)) throw new ArgumentException("Duplicate requirement: " + field.Name);
            switch (field.Name.ToLowerInvariant())
            {
                case "posture":
                    string posture = field.Value.ValueKind == JsonValueKind.String ? field.Value.GetString() : null;
                    bool standing;
                    bool sitting;
                    switch (posture?.ToUpperInvariant())
                    {
                        case "STANDING": standing = true; sitting = false; break;
                        case "ANY": standing = false; sitting = false; break;
                        case "NATIVECHAIR": standing = false; sitting = true; break;
                        default: throw new ArgumentException("requirements.posture must be Standing, Any or NativeChair");
                    }
                    if (supplied.Contains("requiresSitting") && action.RequiresSitting != sitting ||
                        supplied.Contains("requiresStanding") && action.RequiresStanding != standing)
                        throw new ArgumentException("requirements.posture conflicts with the legacy posture fields");
                    action.RequiresStanding = standing;
                    action.RequiresSitting = sitting;
                    break;
                case "requireshands":
                    action.RequiresHands = ReadRequirement(field, supplied.Contains("requiresHands"), action.RequiresHands);
                    break;
                case "frontexposure":
                    action.RequiresFrontExposure = ReadRequirement(field, supplied.Contains("requiresFrontExposure"), action.RequiresFrontExposure);
                    break;
                default: throw new ArgumentException("Unknown requirement: " + field.Name);
            }
        }
    }

    static bool ReadRequirement(JsonProperty field, bool hasLegacyValue, bool legacyValue)
    {
        if (field.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new ArgumentException("requirements." + field.Name + " must be a boolean");
        bool value = field.Value.GetBoolean();
        if (hasLegacyValue && value != legacyValue)
            throw new ArgumentException("requirements." + field.Name + " conflicts with its legacy field");
        return value;
    }
    internal static void ValidateJson(string json)
    {
        using var document=JsonDocument.Parse(json);
        ValidateJson(document.RootElement);
    }

    internal static void ValidateJson(JsonElement root)
    {
        if(root.ValueKind!=JsonValueKind.Object)throw new ArgumentException("Action configuration must be an object");
        ActionStatsSchema.ValidateJson(root);
        ActionEventSchema.ValidateEvents(root);
    }

}
