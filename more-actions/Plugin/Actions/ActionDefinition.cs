using System;
using System.Collections.Generic;

namespace SFM.Actions;

public enum ActionBodyMask { FullBody, UpperBody, LowerBody, HeadAndArms }

public sealed class ActionPropTrackDefinition
{
    public string PrefabAsset { get; set; }
    public string ClipAsset { get; set; }
    public string BonePath { get; set; }
    public bool ShowInBodyCamera { get; set; }
    public bool ShowInFaceCamera { get; set; }
}

public sealed class BreastSizeClips
{
    public string SmallClip { get; set; }
    public string BigClip { get; set; }
    public float[] Thresholds { get; set; }
}

public sealed class ActionVariantsDefinition
{
    public string IkuClipAsset { get; set; }
    public Dictionary<string, BreastSizeClips> BreastSize { get; set; } = new();
    public string[] AlternateClips { get; set; } = Array.Empty<string>();
}

// A pack contains a Generic clip already retargeted to the game's canonical rig.
// Registry entries never become original SkillType, ActionType or save records.
public sealed class ActionDefinition
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Description { get; set; } = "";
    public string Bundle { get; set; } = "";
    public string ClipAsset { get; set; } = "";
    public string IkuClipAsset { get; set; } = "";
    internal string EffectiveIkuClipAsset => string.IsNullOrWhiteSpace(Variants?.IkuClipAsset) ? IkuClipAsset : Variants.IkuClipAsset;
    public string AudioAsset { get; set; } = "";
    public string AudioFile { get; set; } = "";
    public double AudioDelaySeconds { get; set; }
    public float Volume { get; set; } = 1;
    public float StateSpeed { get; set; } = 1f;
    public bool UseMotionSpeedScale { get; set; }
    public bool RequiresHands { get; set; } = true;
    public bool AllowMovement { get; set; }
    internal bool UsesPlayerMovement => AllowMovement && !RequiresSitting;
    public bool RequiresStanding { get; set; } = true;
    public bool RequiresSitting { get; set; }
    public bool RequiresFrontExposure { get; set; }
    public bool FollowFaceCamera { get; set; } = true;
    public bool WriteHipTranslation { get; set; } = true;
    public bool Loop { get; set; }
    public ActionBodyMask BodyMask { get; set; } = ActionBodyMask.FullBody;
    public string[] BonePaths { get; set; } = Array.Empty<string>();
    public ActionVariantsDefinition Variants { get; set; }
    public ActionPropTrackDefinition[] PropTracks { get; set; } = Array.Empty<ActionPropTrackDefinition>();
    public string ExpressionFile { get; set; }
    public bool WriteFaceMorphs { get; set; } = true;
    public bool KeepGameExpressions { get; set; } = true;
    public bool ShowInRing { get; set; } = true;
    public bool UseClipEvents { get; set; } = true;
    public ActionEventDefinition[] Events { get; set; } = Array.Empty<ActionEventDefinition>();
    public ActionEventDefinition[] OnStart { get; set; } = Array.Empty<ActionEventDefinition>();
    public ActionEventDefinition[] OnFinish { get; set; } = Array.Empty<ActionEventDefinition>();
    public ActionEventDefinition[] OnCancel { get; set; } = Array.Empty<ActionEventDefinition>();
    public string NativeKind { get; set; } = "None";
    public ActionStatsDefinition Stats { get; set; } = new();
    public bool PoseMission { get; set; }
    public string ProviderId { get; internal set; } = "";
    public string BundlePath { get; internal set; } = "";
    public string AudioPath { get; internal set; } = "";
    [System.Text.Json.Serialization.JsonIgnore]
    internal string ResolvedIkuClipAsset { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    internal IReadOnlyDictionary<int, float> ExpressionWeights { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public IActionSource RuntimeSource { get; internal set; }
}
