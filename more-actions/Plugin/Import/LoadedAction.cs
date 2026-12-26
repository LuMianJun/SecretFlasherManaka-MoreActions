using UnityEngine;
namespace SFM.Actions;

internal sealed record LoadedBreastSize(AnimationClip Small, AnimationClip Big, float SmallThreshold, float MiddleThreshold, float BigThreshold);
internal sealed record LoadedPropTrack(GameObject Prefab, AnimationClip Clip, string BonePath,
    bool Legacy, float Duration, bool ShowInBodyCamera, bool ShowInFaceCamera);

internal sealed class LoadedAction
{
    internal ActionDefinition Definition;
    internal AnimationClip Clip;
    internal AnimationClip[] AlternateClips { get; set; }
    internal LoadedBreastSize[] SizeBlends { get; set; }
    internal AnimationClip[] SizeClips { get; set; }
    internal LoadedPropTrack[] PropTracks { get; set; }
    internal UnityEngine.Object[] PropAssets { get; set; }
    internal AnimationClip IkuClip;
    internal AudioClip Audio;
    internal float MusicTrim = 1f;
    internal bool IsValid => Definition.RuntimeSource != null || Clip != null;
    internal float Duration => Definition.RuntimeSource?.Duration ?? Clip.length;
    internal IActionPose CreatePose(GameObject target) => Definition.RuntimeSource?.CreatePose(target, Definition)
        ?? new ActionPose(target, this, Clip != null && Clip.isHumanMotion);
}
