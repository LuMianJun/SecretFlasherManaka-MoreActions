using ExposureUnnoticed2.Object3D.ScenePlops.ChairSitController;
using UnityEngine;

namespace SFM.Actions;

// State owned by one driver's playback lifecycle. Kept across action switches
// so request/event reentrancy guards and per-frame charging stay monotonic.
internal sealed class PlaybackSession
{
    internal LoadedAction Action;
    internal IActionPose Pose;
    internal ActionPropPlayback Props;
    internal NativeIkuPlayback Iku;
    // The MMD provider registers its own selector. Snapshot it once at start
    // so changing the option never replays a previously blocked displacement.
    internal static System.Func<IActionPose, bool> ContinueWhenBlockedFor { get; set; }
    internal bool ContinueWhenBlocked;
    internal ActionRootMotion RootMotion;
    internal ActionEventRunner Events;
    internal ActionStatValues Stats;
    internal readonly MotionAudioClock Clock = new();
    internal readonly MotionFaceCamera FaceCamera = new();
    internal readonly ActionStatFrames StatFrames = new();
    internal AudioSource Audio;
    internal Vector3 ExpectedPosition;
    internal ChairSitController SeatedChair;
    internal int Revision, ApplyFrame = -1, InteractionFrame = -1;
    internal bool Stopping, AudioPendingWhenPaused;
}
