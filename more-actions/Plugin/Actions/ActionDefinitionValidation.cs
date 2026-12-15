using System;
using System.IO;
using System.Linq;

namespace SFM.Actions;

internal static class ActionDefinitionValidation
{
    internal static (string Bundle, string Audio) Validate(ActionDefinition definition, string packDirectory, IActionSource source)
    {
        ActionStatsSchema.Validate(definition);
        ActionEventSchema.Validate(definition, source?.Duration);
        if (string.IsNullOrWhiteSpace(definition.Id) || definition.Id.Any(c => char.IsControl(c) || c == ',')) throw new ArgumentException("Action ID cannot be empty or contain control characters or commas");
        if (string.IsNullOrWhiteSpace(definition.DisplayName) || (source == null && (string.IsNullOrWhiteSpace(definition.Bundle) || string.IsNullOrWhiteSpace(definition.ClipAsset)))) throw new ArgumentException("Action requires a label and a clip or runtime source");
        if (source != null && (!string.IsNullOrEmpty(definition.Bundle) || !string.IsNullOrEmpty(definition.ClipAsset) || !string.IsNullOrEmpty(definition.AudioAsset))) throw new ArgumentException("Runtime sources use AudioFile; bundle assets must be empty");
        if (definition.PropTracks == null)
            throw new ArgumentException("propTracks must be an array");
        if (definition.PropTracks.Length > 0 && source != null)
            throw new ArgumentException("propTracks requires an explicit Unity action bundle");
        foreach (var track in definition.PropTracks)
        {
            if (track == null || string.IsNullOrWhiteSpace(track.PrefabAsset))
                throw new ArgumentException("Each prop track requires prefabAsset");
            if (track.ClipAsset != null && string.IsNullOrWhiteSpace(track.ClipAsset))
                throw new ArgumentException("propTracks.clipAsset must be an asset name when supplied");
            if (track.BonePath != null && !MotionRig.IsSupportedPath(track.BonePath))
                throw new ArgumentException("Unknown propTracks.bonePath: " + track.BonePath);
        }
        if (!string.IsNullOrEmpty(definition.AudioAsset) && !string.IsNullOrEmpty(definition.AudioFile)) throw new ArgumentException("Choose AudioAsset or AudioFile");
        if (!Enum.IsDefined(typeof(ActionBodyMask), definition.BodyMask) || !double.IsFinite(definition.AudioDelaySeconds) || definition.AudioDelaySeconds < 0 || !float.IsFinite(definition.Volume) || definition.Volume < 0 || definition.Volume > 1) throw new ArgumentException("Invalid mask or audio settings");
        if (!float.IsFinite(definition.StateSpeed) || definition.StateSpeed <= 0f)
            throw new ArgumentException("stateSpeed must be a positive finite number");
        if (definition.Loop && (!string.IsNullOrEmpty(definition.AudioAsset) || !string.IsNullOrEmpty(definition.AudioFile))) throw new ArgumentException("Audio requires one-shot playback; silent motion loops are supported");
        if (!definition.RequiresHands && (definition.BodyMask != ActionBodyMask.LowerBody || definition.WriteFaceMorphs)) throw new ArgumentException("Hand-independent actions must use LowerBody and leave face morphs to the game");
        if (definition.BonePaths == null || definition.BonePaths.Distinct().Count() != definition.BonePaths.Length || definition.BonePaths.Any(p => !MotionRig.IsSupportedPath(p) || !ActionPolicy.InMask(p, definition.BodyMask))) throw new ArgumentException("Unknown, duplicate or out-of-mask bone path");
        if (definition.Variants is { } variants)
        {
            var alternatives = variants.AlternateClips;
            if (alternatives == null || alternatives.Any(string.IsNullOrWhiteSpace) ||
                alternatives.Distinct(StringComparer.OrdinalIgnoreCase).Count() != alternatives.Length)
                throw new ArgumentException("variants.alternateClips must contain distinct clip names");
            var sizes = variants.BreastSize ?? throw new ArgumentException("variants.breastSize must be an object");
            if (sizes.Count > 0 && source != null)
                throw new ArgumentException("Breast size blending requires an explicit Unity bundle");
            var selectors = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (reference, size) in sizes)
            {
                if (!selectors.Add(reference) ||
                    !(string.Equals(reference, definition.ClipAsset, StringComparison.OrdinalIgnoreCase) ||
                      alternatives.Contains(reference, StringComparer.OrdinalIgnoreCase)))
                    throw new ArgumentException("Invalid or duplicate breastSize middle clip: " + reference);
                if (size == null || string.IsNullOrWhiteSpace(size.SmallClip) || string.IsNullOrWhiteSpace(size.BigClip))
                    throw new ArgumentException("Each breastSize entry requires smallClip and bigClip: " + reference);
                var thresholds = size.Thresholds;
                if (thresholds == null || thresholds.Length != 3 || !thresholds.All(float.IsFinite) ||
                    thresholds[0] >= thresholds[1] || thresholds[1] >= thresholds[2])
                    throw new ArgumentException("breastSize.thresholds requires three finite, strictly increasing numbers: " + reference);
            }
            if (!string.IsNullOrWhiteSpace(variants.IkuClipAsset) && !string.IsNullOrWhiteSpace(definition.IkuClipAsset) &&
                !string.Equals(variants.IkuClipAsset, definition.IkuClipAsset, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Conflicting variants.ikuClipAsset and legacy ikuClipAsset");
            if (alternatives.Length != 0 && !string.IsNullOrWhiteSpace(definition.EffectiveIkuClipAsset))
                throw new ArgumentException("Choose variants.ikuClipAsset or variants.alternateClips");
            if (alternatives.Length != 0 && !definition.Loop)
                throw new ArgumentException("variants.alternateClips requires loop=true");
            if (alternatives.Length != 0 && source != null)
                throw new ArgumentException("Alternate clips require an explicit Unity bundle and clipAsset");
            if (alternatives.Length != 0 && definition.WriteHipTranslation && ActionPolicy.WritesBone(definition, "Armature/Hips"))
                throw new ArgumentException("Disable hip translation when switching clips in the same action");
        }
        var root = Path.GetFullPath(packDirectory);
        var path = source == null ? UnityActionIdentity.ResolvePackFile(root, definition.Bundle) : "";
        var audioPath = string.IsNullOrEmpty(definition.AudioFile) ? "" : UnityActionIdentity.ResolvePackFile(root, definition.AudioFile);
        return (path,audioPath);
    }
}
