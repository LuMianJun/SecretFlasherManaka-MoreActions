using System;
using System.Linq;
using UnityEngine;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using ExposureUnnoticed2.Object3D.IngameManager;
using ExposureUnnoticed2.Object3D.ScenePlops.ChairSitController;
using ExposureUnnoticed2.Object3D.Camera;
using ExposureUnnoticed2.ObjectUI.InGame.RingMenu;
using ExposureUnnoticed2.ObjectUI.InGame.MessagePanel;
using ExposureUnnoticed2.Scripts.Base;
using ExposureUnnoticed2.Scripts.InGame;
using Il2CppInterop.Runtime.Attributes;
using ExposureUnnoticed2.Master.Action;

namespace SFM.Actions;

public sealed partial class ActionDriver : MonoBehaviour
{
    public ActionDriver(IntPtr pointer) : base(pointer) { }
    internal static ActionDriver Current;
    // PlayerAction uses these exposure flags when admitting and maintaining ChikubiRotate.
    const int FrontExposureMask = 0x2A;
    [HideFromIl2Cpp]
    internal PlayerController Owner { get; private set; }
    [HideFromIl2Cpp]
    internal ActionDefinition Definition => session.Action?.Definition;
    [HideFromIl2Cpp]
    internal bool Playing => session.Action != null;
    readonly ActionRequestQueue requests = new();
    readonly PlaybackSession session = new();
    readonly ActionFollowCamera followCamera = new();
    readonly NativePlayerParticles playerParticles = new();
    int tickFrame = -1;
    internal bool CheckingAvailability;
    int requestRevision;
    sealed class NativeExit
    {
        internal string Id;
        internal int FromType, Attempts, ReadyFrame = -1;
        internal bool Accepted;
        internal float WaitSeconds;
        internal PlayerController Player;
        internal Animator Animator;
        internal ActionDefinition Definition;
    }
    NativeExit nativeExit;

    public void Update()
    {
        ActionProjectileUpdatePatch.Prune();
        playerParticles.UpdateEmitters(ParticlePlayer);
        if (externalAction != null && !externalAction.IsCurrentPlayer)
            EndExternal(externalAction, "scene/player changed", true);
        ActionSamplingRigPool.Prune();
        ActionAssets.Tick();
        ActionBundleImport.Tick();
        ActionReload.Tick();
        var animator = PlayerController.Instance?.Pca?.Animator;
        NativeAnimationReplacements.Tick(animator);
        NativeAnimationReplacements.CollectRetired();
        ActionTargetApi.Target = animator == null ? null : animator.gameObject;
        ActionTargetApi.IsReady = animator != null && animator.enabled && animator.isInitialized;
        if (Owner != null && Owner != PlayerController.Instance) { StopWithDiagnostics("driver update", "scene/player changed"); Owner = null; }
        if (nativeExit != null && Owner == null) Stop("pending player destroyed");
        if (Playing && Owner == null) StopWithDiagnostics("driver update", "player destroyed");
        SyncPause();
    }

    [HideFromIl2Cpp]
    internal void Request(string id)
    {
        if (externalAction != null || endingExternalAction)
        {
            if (id != null) NotifyBlocked("external action active");
            return;
        }
        if(id!=null)id=ActionRegistry.Get(id)?.Id??id;
        if (!Playing && id != null && ActionRegistry.Get(id) != null && (requests.PendingId == id || nativeExit?.Id == id))
        {
            requests.Clear(); requestRevision++; AbandonNativeExit("selected again"); return;
        }
        requests.Request(id); requestRevision++; AbandonNativeExit("new request");
    }
    [HideFromIl2Cpp]
    internal bool Owns(PlayerStateModel state) => Playing && session.Iku == null && Owner != null && Owner.Pca?.PlayerState?.Pointer == state?.Pointer;
    [HideFromIl2Cpp]
    internal bool Owns(PlayerFacade facade) => Playing && session.Iku == null && Owner != null && facade?.pca?.PlayerState?.Pointer == Owner.Pca?.PlayerState?.Pointer;
    [HideFromIl2Cpp]
    internal bool Owns(PlayerAction action) => Playing && Owner != null && Owner.Pca?.PlayerAction?.Pointer == action?.Pointer;

    [HideFromIl2Cpp]
    internal bool TryGetStats(PlayerStateModel state, out ActionStatValues values)
    {
        if (externalAction is { } external) return TryGetExternalStats(external, state, out values);
        values = default;
        if (state == null || session.Stopping || !Owns(state) || Owner != PlayerController.Instance || !Owner.gameObject.activeInHierarchy
            || !session.Clock.HasStarted(AudioSettings.dspTime) || session.Clock.Paused || Time.timeScale <= 0 || Time.deltaTime <= 0
            || state.CurrentAction == null || (int)state.CurrentState != 0
            || state.IsEcstasyMotion || ActionRegistry.Get(Definition.Id) != Definition) return false;
        if (Definition.RequiresSitting)
        {
            if (session.Stats == ActionStatValues.Empty && !Definition.PoseMission) return false;
            if (NativeOperationInputBlocked || RingMenuParentView.Instance?.IsOpenRing == true
                || Reason(Definition, Owner, uiOpen: false) != null) return false;
        }
        else if (state.CurrentAction.Type != ActionType.None) return false;
        values = session.Stats; return true;
    }
    [HideFromIl2Cpp]
    internal bool TakeStatFrame(ActionStatChannel channel) => session.StatFrames.Take(channel, Time.frameCount);

    [HideFromIl2Cpp]
    internal PlayerController StatOwner => externalAction?.Player ?? Owner;
    [HideFromIl2Cpp]
    internal ActionDefinition StatDefinition => externalAction?.Rules ?? Definition;
    [HideFromIl2Cpp]
    internal bool StatPoseMissionActive => externalAction?.PoseMissionActive ?? (Definition?.PoseMission == true);

    [HideFromIl2Cpp]
    internal void StopForStamina()
    {
        if (externalAction is { } external)
        {
            if (external.StaminaDepletion == ExternalStaminaDepletion.EndSession)
                EndExternal(external, "stamina depleted", true);
        }
        else StopWithDiagnostics("action stats", "stamina depleted");
    }

    [HideFromIl2Cpp]
    internal PlayerController ParticlePlayer => externalAction != null
        ? (externalAction.IsCurrentPlayer ? externalAction.Player : null)
        : Playing && !session.Stopping && Owner != null && Owner == PlayerController.Instance &&
          session.Clock.HasStarted(AudioSettings.dspTime) ? Owner : null;

    [HideFromIl2Cpp]
    internal bool DeferParticle(Action emit, bool startsPee = false) => playerParticles.Defer(emit, startsPee);

    [HideFromIl2Cpp]
    internal bool ParticlePoseWritten => externalAction != null ? externalAction.HasPoseThisFrame :
        playerParticles.PoseReady;

    [HideFromIl2Cpp]
    internal void CaptureShiofuki(PlayerController player)
    {
        try { playerParticles.CaptureShiofuki(player); }
        catch (Exception error) { Plugin.LogSource.LogWarning("ACTION_SHIOFUKI_FOLLOW_FAILED " + error); }
    }

    [HideFromIl2Cpp]
    internal void CaptureSpermAfterEmission(PlayerController player)
    {
        if (ParticlePlayer != player) return;
        try { playerParticles.CaptureSpermAfterEmission(player); }
        catch (Exception error) { Plugin.LogSource.LogWarning("ACTION_SPERM_FOLLOW_FAILED " + error); }
    }

    [HideFromIl2Cpp]
    internal bool DeferBreathFollow(PlayerBreathController controller) => playerParticles.DeferBreath(controller);

    [HideFromIl2Cpp]
    internal void FlushBreathFollow() => playerParticles.FlushBreath();

    [HideFromIl2Cpp]
    bool PlayerInputBlocked => Time.timeScale <= 0 || InGameUiManager.Instance?.IsOpenSomeCancelInputUi == true
        || InGameUiManager.Instance?.IsOpenFade == true;
    [HideFromIl2Cpp]
    bool NativeOperationInputBlocked => PlayerInputBlocked || InGameUiManager.Instance?.IsOpenSomeUi == true;

    [HideFromIl2Cpp]
    double AdvanceMotionClock(double now)
    {
        double rate = Definition.StateSpeed;
        if (Definition.UseMotionSpeedScale) rate *= Owner.Pca.Animator.GetFloat("MotionSpeedScale");
        return session.Clock.AdvanceMotion(now, rate);
    }

    [HideFromIl2Cpp]
    void SyncPause(double? dspTime = null)
    {
        if (!Playing) return;
        bool paused = Time.timeScale <= 0 || session.Iku != null;
        if (paused == session.Clock.Paused) return;
        double now = dspTime ?? AudioSettings.dspTime;
        if (paused) session.AudioPendingWhenPaused = session.Action.Audio != null && now < session.Clock.AudioStartDsp;
        session.Clock.SetPaused(now, paused);
        if (session.Audio == null || session.Action.Audio == null) return;
        if (paused)
        {
            // Stop a future schedule so delayed BGM cannot start in a pause.
            if (session.AudioPendingWhenPaused) session.Audio.Stop(); else session.Audio.Pause();
        }
        else if (session.AudioPendingWhenPaused) session.Audio.PlayScheduled(session.Clock.AudioStartDsp);
        else session.Audio.UnPause();
    }

    [HideFromIl2Cpp]
    static bool SwitchablePose(PlayerStateModel state) => state?.CurrentAction != null
        && (int)state.CurrentAction.Type >= 50000 && (int)state.CurrentAction.Type < 60001 && !state.IsGamanBaibu;

    [HideFromIl2Cpp]
    internal static bool CanListSeatedActions(PlayerStateModel state)
        => state?.CurrentAction?.Type == ActionType.SitDown && state.LastChairSitController != null
            && (state.TransAction == ActionType.None || state.TransAction == ActionType.SitDown);

    [HideFromIl2Cpp]
    internal static ChairSitController NativeSeatedChair(PlayerStateModel state)
        => state != null && state.IsSit && !state.IsCrouch && state.CurrentAction?.Type == ActionType.SitDown
            && state.TransAction == ActionType.None ? state.LastChairSitController : null;

    [HideFromIl2Cpp]
    bool PlaybackWasDisplaced(PlayerController player) => !Definition.RequiresSitting && !Definition.UsesPlayerMovement && !session.ContinueWhenBlocked
        && (player.transform.position - session.ExpectedPosition).sqrMagnitude > 0.0004f;

    [HideFromIl2Cpp]
    internal string Reason(ActionDefinition definition, PlayerController player, bool uiOpen, bool allowNativeExit = false,
        bool allowIku = false)
    {
        // Native locomotion can generate movement even with no directional input.
        // This gate is independent of the MMD collision response.
        var state = player == null ? null : player.Pca?.PlayerState;
        if (!definition.UsesPlayerMovement)
        {
            if (state != null && state.IsAutoChase) return "auto chase";
            if (state != null && state.IsAutoRun) return "auto run";
        }
        return CommonReason(definition, player, uiOpen, allowNativeExit, allowIku,
            providerHandlesMovement: definition.UsesPlayerMovement);
    }

    [HideFromIl2Cpp]
    string CommonReason(ActionDefinition definition, PlayerController player, bool uiOpen, bool allowNativeExit = false,
        bool allowIku = false, bool providerHandlesMovement = false)
    {
        var state = player == null ? null : player.Pca?.PlayerState;
        var game = InGameManager.Instance;
        var temp = game == null ? null : game.TempInGameState;
        var chair = definition.RequiresSitting ? NativeSeatedChair(state) : null;
        if (definition.RequiresSitting && chair == null) return "sit first";
        if (definition.RequiresSitting && Playing && Definition.RequiresSitting && session.SeatedChair != chair)
            return "seat changed";
        bool skipPlayingAction = chair != null || (allowNativeExit && SwitchablePose(state));
        // The Time Stop skill leaves the player active. Actual gameplay pauses are handled by SyncPause.
        var availability = new ActionAvailability(state?.CurrentAction != null, state != null && (int)state.CurrentState == 0,
            !skipPlayingAction && state?.CurrentAction != null && (int)state.CurrentAction.Type != -1, !allowIku && state != null && state.IsEcstasyMotion,
            state != null && state.IsCrouch, state != null && state.IsSit,
            GameState.GameStateData != null && GameStateFacade.IsAttachSomeHandcuffs(), SexManager.Instance != null && SexManager.Instance.IsSexMode,
            !providerHandlesMovement && !PlayerInputBlocked && InputManager.GetVector3(InputManager.InputType.Move).sqrMagnitude > 0.0001f, uiOpen && !Playing,
            player == null || !player.gameObject.activeInHierarchy || temp == null || temp.IsGameOver || temp.IsPlayingSomePerformance);
        var reason = ActionPolicy.BlockReason(definition, availability);
        if (reason != null) return reason;
        if (definition.RequiresFrontExposure)
        {
            var facade = PlayerFacade.Instance;
            if (facade == null || ((int)facade.GetExposedBodyPartsByClothesAndCostume() & FrontExposureMask) == 0)
                return "front covered";
        }
        // The original gate also rejects its own IKU state; all other native
        // hand/posture/state conditions are already represented above.
        if (allowIku && state.IsEcstasyMotion) return null;
        return CanUseNativeHands(definition, false, skipPlayingAction) ? null : "native hand/action gate";
    }

    [HideFromIl2Cpp]
    bool ObserveIku(bool uiOpen)
    {
        if (session.Iku != null) return true;
        if (Definition.RequiresSitting) return false;
        var accessor = Owner?.Pca;
        if (session.Pose is not ActionPose pose || !pose.CanPlayIku || accessor?.PlayerState?.IsEcstasyMotion != true
            || Reason(Definition, Owner, uiOpen, allowIku: true) != null) return false;
        var iku = NativeIkuPlayback.TryStart(accessor.Animator);
        if (iku == null) return false;
        double now = AudioSettings.dspTime;
        session.Iku = iku;
        SyncPause(now);
        try { session.FaceCamera.End(); }
        catch (Exception error) { Plugin.LogSource.LogWarning("ACTION_CAMERA_END_FAILED " + error.Message); }
        Plugin.LogSource.LogInfo(FormattableString.Invariant(
            $"ACTION_IKU_BEGIN id={Definition.Id} asset={Definition.EffectiveIkuClipAsset} mainSeconds={session.Clock.Elapsed(now):F6}"));
        return true;
    }

    [HideFromIl2Cpp]
    bool ApplyIku()
    {
        var accessor = Owner?.Pca;
        var status = session.Iku.Read(accessor?.Animator, accessor?.PlayerState?.IsEcstasyMotion == true, out var progress, out var weight);
        if (status == NativeIkuPlayback.Status.Sampling)
        {
            if (!((ActionPose)session.Pose).ApplyIku(progress, weight))
                StopWithDiagnostics("IKU pose", "IKU pose unavailable");
            else
            {
                session.Props?.UpdateAnchors();
                session.Props?.SyncCameraViews();
                playerParticles.AfterPose(ParticlePlayer);
            }
            return true;
        }
        if (status == NativeIkuPlayback.Status.Interrupted)
        {
            StopWithDiagnostics("IKU pose", "native IKU interrupted");
            return true;
        }
        double now = AudioSettings.dspTime;
        session.Iku = null;
        SyncPause(now);
        if (Plugin.FollowCamera.Value && Definition.FollowFaceCamera)
            try { session.FaceCamera.Begin(Owner); } catch (Exception error) { Plugin.LogSource.LogWarning("ACTION_CAMERA_BEGIN_FAILED " + error.Message); }
        Plugin.LogSource.LogInfo(FormattableString.Invariant(
            $"ACTION_IKU_RESUME id={Definition.Id} mainSeconds={session.Clock.Elapsed(now):F6}"));
        return false;
    }

    [HideFromIl2Cpp]
    bool CanUseNativeHands(ActionDefinition definition, bool showWarning, bool skipPlayingAction = false)
    {
        // Call the original hand gate with only the pack's declared skips. The
        // lease patch is bypassed solely during this owner's availability check.
        bool previous = CheckingAvailability;
        CheckingAvailability = true;
        try { return PlayerFacade.Instance.CanUseHand(showWarning, !definition.RequiresHands, false, skipPlayingAction, !definition.RequiresStanding); }
        finally { CheckingAvailability = previous; }
    }

    [HideFromIl2Cpp]
    bool ShowNativePostureWarning(ActionDefinition definition)
    {
        var state = Owner?.Pca?.PlayerState;
        if (state?.CurrentAction == null || GameState.GameStateData == null || PlayerFacade.Instance == null) return false;
        bool handcuffed = definition.RequiresHands && GameStateFacade.IsAttachSomeHandcuffs();
        bool crouching = definition.RequiresStanding && state.IsCrouch;
        if (!handcuffed && !crouching) return false;
        // Native CanUseHand owns warning priority, localization and Caution
        // styling. Do not use this to report normal custom-action switching.
        return !CanUseNativeHands(definition, true);
    }

    [HideFromIl2Cpp]
    void AbandonNativeExit(string reason)
    {
        if (nativeExit == null) return;
        var previous = nativeExit;
        nativeExit = null;
        Plugin.LogSource?.LogInfo("ACTION_NATIVE_EXIT_CANCELLED id="+previous.Id+" from="+previous.FromType+" reason="+reason);
    }

    [HideFromIl2Cpp]
    void RequeueNativeExit(string id, int revision, NativeExit exit)
    {
        if (requestRevision == revision && nativeExit == exit) requests.Request(id);
    }

    [HideFromIl2Cpp]
    bool PrepareNativePose(ActionDefinition definition, string id, int revision)
    {
        var state = Owner.Pca.PlayerState; var animator = Owner.Pca.Animator;
        if (animator == null || !animator.enabled || !animator.isInitialized)
        { AbandonNativeExit("animator unavailable"); return false; }
        if (definition.RequiresSitting) return NativeSeatedChair(state) != null;
        int type = (int)state.CurrentAction.Type;
        int layer = animator.GetLayerIndex("Action");
        if (layer < 0) throw new InvalidOperationException("Native Action animation layer missing");
        bool idlePose = !animator.IsInTransition(layer) && animator.GetCurrentAnimatorStateInfo(layer).IsName("Action.NoMotion");
        if (nativeExit == null)
        {
            if (type == -1 && idlePose) return true;
            nativeExit = new NativeExit { Id=id, Definition=ActionRegistry.Get(id), FromType=type, Player=Owner, Animator=animator, Accepted=type == -1 };
        }
        var exit = nativeExit;
        if (exit.Id != id || exit.Definition != ActionRegistry.Get(id) || exit.Player != Owner || exit.Animator != animator || Owner != PlayerController.Instance)
        { AbandonNativeExit("target changed"); return false; }
        exit.WaitSeconds += Math.Max(0, Time.deltaTime);
        if (exit.WaitSeconds > 5)
        { AbandonNativeExit("timeout"); return false; }
        if (type != -1)
        {
            if (exit.Accepted || type != exit.FromType || !SwitchablePose(state))
            { AbandonNativeExit("native action changed"); return false; }
            if (!float.IsFinite(state.PoseActionCoolTime))
            { AbandonNativeExit("invalid pose cooldown"); return false; }
            if (state.PoseActionCoolTime > 0) { RequeueNativeExit(id, revision, exit); return false; }
            // Native may reject one same-frame switch. Retry on the next
            // controller frame, never repeatedly reset a pending transition.
            if (exit.Attempts >= 2) { AbandonNativeExit("native exit rejected"); return false; }
            exit.Attempts++;
            Owner.Pca.PlayerAction.ChangeAction(ActionType.None);
            if (requestRevision != revision || nativeExit != exit) return false;
            if ((int)state.CurrentAction.Type == -1)
            {
                exit.Accepted = true;
                Plugin.LogSource?.LogInfo("ACTION_NATIVE_EXIT id="+id+" from="+exit.FromType+" frame="+Time.frameCount);
            }
            RequeueNativeExit(id, revision, exit); return false;
        }
        if (!idlePose) { exit.ReadyFrame = -1; RequeueNativeExit(id, revision, exit); return false; }
        // A further native frame supplies a fresh baseline after NoMotion is
        // reached. Do not capture the old pose immediately after ChangeAction.
        if (exit.ReadyFrame < 0) { exit.ReadyFrame = Time.frameCount; RequeueNativeExit(id, revision, exit); return false; }
        if (Time.frameCount <= exit.ReadyFrame) { RequeueNativeExit(id, revision, exit); return false; }
        nativeExit = null;
        Plugin.LogSource?.LogInfo("ACTION_NATIVE_IDLE_READY id="+id+" from="+exit.FromType+" frame="+Time.frameCount);
        return true;
    }

    [HideFromIl2Cpp]
    internal void StopWithDiagnostics(string phase, string reason, Vector3? expected = null)
    {
        try
        {
            if (Playing)
            {
                bool available = Owner != null;
                var state = available ? Owner.Pca?.PlayerState : null;
                ActionCancellationDiagnostics.Record(Definition.Id, phase, reason, session.Clock.Elapsed(AudioSettings.dspTime),
                    expected ?? session.ExpectedPosition, available ? Owner.transform.position : default, available,
                    PlayerInputBlocked, NativeOperationInputBlocked, InGameUiManager.Instance?.IsOpenSomeUi == true, session.Clock.Paused,
                    state, expected.HasValue, session.ContinueWhenBlocked, Definition.UsesPlayerMovement);
            }
        }
        catch (Exception e) { Plugin.LogSource?.LogWarning("ACTION_CANCEL_DIAGNOSTIC_FAILED "+e.Message); }
        finally { Stop(reason); }
    }

    [HideFromIl2Cpp]
    internal void BeforeNativeUpdate(PlayerController player)
    {
        if (externalAction != null && externalAction.Player == player)
            UpdateExternal(externalAction, refreshCamera: false);
        if (!Playing || Owner != player) return;
        SyncPause();
        (session.Pose as IActionBodyPose)?.RestoreNativeBody();
        (session.Pose as IActionFacePose)?.RestoreNativeFace();
        var ui = InGameUiManager.Instance;
        bool uiOpen = ui != null && ui.IsOpenSomeUi;
        var reason = Reason(Definition, player, uiOpen, allowIku: ObserveIku(uiOpen));
        bool nativeInput = !NativeOperationInputBlocked && (InputResolver.RingShortcutInput != RingMenuParentView.RingItemType.None
            || InputManager.IsDownFrame(InputManager.InputType.OpenClothesA) || InputManager.IsDownFrame(InputManager.InputType.OpenClothesB)
            || InputManager.IsDownFrame(InputManager.InputType.CloseClothesA) || InputManager.IsDownFrame(InputManager.InputType.Crouch)
            || (InputManager.IsDownFrame(InputManager.InputType.Interact) && AlternateClipPose() == null)
            || InputManager.IsDownFrame(InputManager.InputType.DrinkWater)
            || InputManager.IsDownFrame(InputManager.InputType.EyeMask));
        if (reason != null || nativeInput || PlaybackWasDisplaced(player))
            StopWithDiagnostics("before native update", reason ?? (nativeInput ? "native input" : "external displacement"));
    }

    [HideFromIl2Cpp]
    ActionPose AlternateClipPose() => Playing && session.Iku == null && session.Pose is ActionPose { HasAlternateClips: true } pose
        && RingMenuParentView.Instance?.IsOpenRing != true ? pose : null;

    [HideFromIl2Cpp]
    internal void HandleInteraction(InputResolver resolver, InputData input)
    {
        if (input == null || Owner == null || Owner != PlayerController.Instance ||
            Owner.inputResolver?.Pointer != resolver.Pointer || NativeOperationInputBlocked) return;
        var pose = AlternateClipPose();
        if (pose == null) return;
        if (input.JustInteract && session.InteractionFrame != Time.frameCount)
        {
            session.InteractionFrame = Time.frameCount;
            string clip = pose.CycleClip(AdvanceMotionClock(AudioSettings.dspTime));
            Plugin.LogSource.LogInfo("ACTION_VARIANT id=" + Definition.Id + " clip=" + clip);
        }
        input.JustInteract = false;
        input.Interact = false;
    }

    [HideFromIl2Cpp]
    internal void Tick(PlayerController player)
    {
        if (tickFrame == Time.frameCount) return; tickFrame = Time.frameCount;
        if (Owner != player) { StopWithDiagnostics("player update", "player changed"); Owner = player; }
        SyncPause();
        var ui = InGameUiManager.Instance;
        var ring = RingMenuParentView.Instance;
        if (externalAction != null) return;
        var request = requests.Take(ring != null && ring.IsOpenRing, (ui != null && ui.IsOpenSomeUi) || Time.timeScale <= 0);
        if (request != null)
        {
            if (Definition?.Id == request) Stop("selected again");
            else Start(request);
        }
        if (!Playing) return;
        bool uiOpen = ui != null && ui.IsOpenSomeUi;
        var reason = Reason(Definition, Owner, uiOpen, allowIku: ObserveIku(uiOpen));
        if (reason != null || ActionRegistry.Get(Definition.Id) != Definition) { StopWithDiagnostics("request/update", reason ?? "action removed"); return; }
        UpdateVolume();
    }

    [HideFromIl2Cpp]
    void Start(string id)
    {
        var definition = ActionRegistry.Get(id);
        if (definition == null) { AbandonNativeExit("action removed"); return; }
        int request = requestRevision;
        bool switching = Playing;
        bool starting = false;
        try
        {
            string reason = Reason(definition, Owner, InGameUiManager.Instance != null && InGameUiManager.Instance.IsOpenSomeUi, true);
            if (reason != null)
            {
                AbandonNativeExit(reason);
                if (reason == "player unavailable") return;
                if (reason is "auto chase" or "auto run")
                {
                    Plugin.LogSource.LogInfo($"ACTION_START_BLOCKED id={id} reason={reason}");
                    NotifyBlocked(reason);
                    return;
                }
                if (ShowNativePostureWarning(definition)) return;
                if (!definition.RequiresSitting && definition.RequiresStanding && Owner?.Pca?.PlayerState?.IsSit == true) return;
                NotifyBlocked(reason);
                return;
            }
            if (!ActionAssets.TryGet(definition, out var loaded)) { requests.Request(id); return; }
            var target = Owner.Pca.Animator.gameObject;
            if (definition.RuntimeSource is IPreparedActionSource prepared && !prepared.IsPrepared(target)
                && !(switching && prepared is IActionSourceHandoff handoff && handoff.CanTakeOver(target, session.Pose)))
            {
                requests.Request(id);
                return;
            }
            if (loaded.Audio != null && loaded.Audio.loadState != AudioDataLoadState.Loaded) throw new Exception("Audio still loading; select the action again");
            if (request != requestRevision || !PrepareNativePose(definition, id, request)) return;
            if (request != requestRevision || ActionRegistry.Get(id) != definition) return;
            var resolvedStats = NativeActionStats.Resolve(definition);
            int revision = 0;
            var eventClip = loaded.Clip ?? (definition.RuntimeSource as IActionClipSource)?.Clip;
            var embedded = !definition.RequiresSitting && definition.UseClipEvents && eventClip != null
                ? ClipActionEvents.Read(eventClip) : Array.Empty<ActionEventDefinition>();
            var events = new ActionEventRunner(definition, embedded, loaded.Duration,
                () => IsCurrentEventPlayback(revision, loaded),
                message => Plugin.LogSource.LogWarning("id=" + id + " " + message));
            if (request != requestRevision || ActionRegistry.Get(id) != definition) { events.Dispose(); return; }
            if (switching)
            {
                Stop("switch action");
                // Stop callbacks may replace the request, player or registration.
                if (requestRevision != request + 1 || ActionRegistry.Get(id) != definition ||
                    Owner == null || Owner != PlayerController.Instance || Owner.Pca?.Animator?.gameObject != target ||
                    externalAction != null)
                {
                    events.Dispose();
                    return;
                }
            }
            starting = true;
            revision = ++session.Revision;
            session.Events = events;
            var poseTimer = System.Diagnostics.Stopwatch.StartNew();
            session.Pose = loaded.CreatePose(Owner.Pca.Animator.gameObject);
            session.ContinueWhenBlocked = !definition.UsesPlayerMovement && PlaybackSession.ContinueWhenBlockedFor?.Invoke(session.Pose) == true;
            if (loaded.PropTracks != null)
                session.Props = new ActionPropPlayback(id, loaded.PropTracks, Owner.Pca.Animator.transform);
            if (!definition.RequiresSitting && !definition.UsesPlayerMovement && session.Pose is IActionRootMotionPose moving && moving.HasRootMotion)
                session.RootMotion = new ActionRootMotion(Owner.Pca.CharacterController, Owner.transform,
                    () => session.Revision == revision && Playing, session.ContinueWhenBlocked);
            session.SeatedChair = definition.RequiresSitting ? NativeSeatedChair(Owner.Pca.PlayerState) : null;
            session.Clock.Start(AudioSettings.dspTime, loaded.Audio == null ? 0 : definition.AudioDelaySeconds); session.AudioPendingWhenPaused = false;
            if (loaded.Audio != null)
            {
                if (session.Audio == null) { session.Audio = gameObject.AddComponent<AudioSource>(); session.Audio.playOnAwake = false; session.Audio.spatialBlend = 0; session.Audio.pitch = 1; session.Audio.loop = false; }
                session.Audio.Stop(); session.Audio.clip = loaded.Audio; session.Audio.outputAudioMixerGroup = null;
                session.Action = loaded; UpdateVolume(startingAudio: true); session.Audio.PlayScheduled(session.Clock.AudioStartDsp);
            }
            session.Stats = resolvedStats;
            session.Action = loaded; session.ExpectedPosition = Owner.transform.position; session.ApplyFrame = -1;
            if (Plugin.FollowCamera.Value && definition.FollowFaceCamera) try { session.FaceCamera.Begin(Owner); } catch (Exception e) { Plugin.LogSource.LogWarning("ACTION_CAMERA_BEGIN_FAILED " + e.Message); }
            ActionPlaybackApi.Publish(definition, true);
            if (session.Revision != revision || !Playing) return;
            Plugin.LogSource.LogInfo("ACTION_STATS id=" + id + " kind=" + definition.NativeKind + " ecstasy=" + session.Stats.EcstasyPerSecond + " dokidoki=" + session.Stats.DokidokiAdd + " moisture=" + session.Stats.MoisturePerSecond + " stamina=" + session.Stats.StaminaPerSecond + " strange=" + session.Stats.Strange + " scale=" + session.Stats.StrangenessScale + " discomfort=" + session.Stats.Discomfort + " pee=" + session.Stats.CanStartPee + " poseMission=" + definition.PoseMission);
            Plugin.LogSource.LogInfo("ACTION_START id=" + id + " bones=" + session.Pose.BoneCount + " audioDelay=" + definition.AudioDelaySeconds + " poseMs=" + poseTimer.ElapsedMilliseconds + " rootMotion=" + (session.RootMotion != null) + " continueWhenBlocked=" + session.ContinueWhenBlocked + " allowMovement=" + definition.UsesPlayerMovement);
        }
        catch (Exception e)
        {
            // Failed preflight has not acquired any session resources.
            if (starting) Stop("start failed");
            else if (request == requestRevision) AbandonNativeExit("preflight failed");
            Plugin.LogSource.LogError("ACTION_START_FAILED id=" + id + " " + e);
        }
    }

    [HideFromIl2Cpp]
    void NotifyBlocked(string reason)
    {
        if (reason == "stand first" || reason == "player unavailable") return;
        if (reason == "front covered")
        {
            MessagePanelView.AddMessage(Localizer.Trans("log_cant_by_expose_front"), MessagePanelView.MessageType.Caution);
            return;
        }
        bool chinese = GameState.OptionData != null && ((int)GameState.OptionData.Language == 2 || (int)GameState.OptionData.Language == 3);
        if (reason is "auto chase" or "auto run")
        {
            MessagePanelView.AddMessage(chinese ? "请先关闭追踪或自动跑步。" : "Turn off auto-follow or auto-run first.", MessagePanelView.MessageType.Log);
            return;
        }
        string text = chinese ? reason switch { "handcuffed" => "佩戴手铐时无法执行这个动作。", "moving" => "请先停止移动。", "root motion blocked" => "动作走位受阻，已停止。", "sit first" => "请先在椅子上坐定。", _ => "自定义动作暂时无法开始：" + reason }
            : reason == "sit first" ? "Sit down on a chair before starting this action." : "Custom action unavailable: " + reason;
        MessagePanelView.AddMessage(text, MessagePanelView.MessageType.Log);
    }

    int nextMusicRouteFrame;
    bool reportedRouteError;

    [HideFromIl2Cpp]
    bool BindMusicMixer()
    {
        try
        {
            var assets = AssetReferencer.Instance;
            var mixer = assets == null ? null : assets.AudioMixer;
            if (mixer == null) return false;
            foreach (var group in mixer.FindMatchingGroups("Bgm"))
            {
                if (group == null || group.name != "Bgm") continue;
                session.Audio.outputAudioMixerGroup = group;
                return session.Audio.outputAudioMixerGroup != null;
            }
        }
        catch (Exception e)
        {
            if (!reportedRouteError) Plugin.LogSource.LogWarning("ACTION_MUSIC_ROUTE_FAILED " + e.Message);
            reportedRouteError = true;
        }
        return false;
    }

    [HideFromIl2Cpp]
    void UpdateVolume(bool startingAudio = false)
    {
        var action = session.Action;
        var source = session.Audio;
        if (source == null || action?.Audio == null) return;
        bool routed = source.outputAudioMixerGroup != null;
        bool log = startingAudio;
        if (!routed && (startingAudio || Time.frameCount >= nextMusicRouteFrame))
        {
            nextMusicRouteFrame = Time.frameCount + 60;
            routed = BindMusicMixer();
            log |= routed;
        }
        float level = Mathf.Clamp01(Plugin.Volume.Value) * action.Definition.Volume * action.MusicTrim;
        // Only the direct path needs game slider gain in software.
        var options = GameState.OptionData;
        source.volume = !routed && options != null
            ? MusicGain.Direct(level, options.SoundMaster100, options.SoundBgm100) : level;
        if (log)
            Plugin.LogSource.LogInfo(FormattableString.Invariant(
                $"ACTION_MUSIC_ROUTE id={action.Definition.Id} route={(routed ? "Bgm" : "direct")} pack={action.Definition.Volume:R} global={Plugin.Volume.Value:R} trim={action.MusicTrim:R} source={source.volume:R}"));
    }

    [HideFromIl2Cpp]
    internal void Apply()
    {
        if (externalAction != null) { UpdateExternal(externalAction, refreshCamera: true); return; }
        if (!Playing || session.ApplyFrame == Time.frameCount) return; session.ApplyFrame = Time.frameCount;
        SyncPause();
        var ui = InGameUiManager.Instance;
        bool uiOpen = ui != null && ui.IsOpenSomeUi;
        bool iku = ObserveIku(uiOpen);
        string reason = Reason(Definition, Owner, uiOpen, allowIku: iku);
        if (reason != null || PlaybackWasDisplaced(Owner)) { StopWithDiagnostics("before pose", reason ?? "external displacement"); return; }
        if (iku && ApplyIku()) return;
        double now = AudioSettings.dspTime;
        double elapsed = session.Clock.Elapsed(now);
        if (!session.Clock.HasStarted(now)) return;
        var clipPose = session.Pose as ActionPose;
        double motionElapsed = AdvanceMotionClock(now);
        double eventTime = clipPose?.MotionTime(motionElapsed) ?? motionElapsed;
        float time = (float)eventTime;
        int revision = session.Revision;
        var audio = session.Action.Audio;
        bool finished = !session.Clock.Paused && !Definition.Loop && eventTime >= session.Action.Duration &&
            (audio == null || elapsed >= session.Clock.Duration(0, audio.length));
        float poseTime = Definition.Loop ? (float)(eventTime % session.Action.Duration) : Mathf.Min(time, session.Action.Duration);
        float sampleTime = clipPose is { HasAlternateClips: true, UsesBlendTiming: false } ? time : poseTime;
        if (!session.Pose.Apply(sampleTime)) { StopWithDiagnostics("pose apply", "avatar disappeared"); return; }
        if (!session.Clock.Paused) ActionPlaybackApi.SetRootCycleOffset(default);
        if (session.RootMotion != null && !session.Clock.Paused)
        {
            var mover = session.RootMotion;
            var moving = (IActionRootMotionPose)session.Pose;
            double loops = Definition.Loop ? Math.Floor(eventTime / session.Action.Duration) : 0;
            bool arrived = mover.Apply(moving.RootDisplacement, moving.LoopRootDisplacement, loops, out string motionReason);
            if (revision != session.Revision || !Playing) return;
            if (!arrived) { StopWithDiagnostics("root motion", motionReason, mover.HasGoal ? mover.Goal : null); NotifyBlocked(motionReason); return; }
            session.ExpectedPosition = Owner.transform.position;
            var cycle = moving.LoopRootDisplacement;
            ActionPlaybackApi.SetRootCycleOffset(new Vector3((float)(cycle.x * loops), 0, (float)(cycle.z * loops)));
        }
        if (revision != session.Revision || !Playing) return;
        if (session.Props != null)
        {
            float propTime = clipPose?.PropTime(motionElapsed, poseTime) ?? poseTime;
            try { session.Props.Apply(propTime); }
            catch (Exception error) { StopWithDiagnostics("prop tracks", error.Message); return; }
        }
        if (!session.Clock.Paused) session.Events.Advance(eventTime);
        // A native callback may have stopped this playback or changed state.
        if (revision != session.Revision || !Playing) return;
        if (ObserveIku(uiOpen))
        {
            playerParticles.AfterPose(ParticlePlayer);
            return;
        }
        reason = Reason(Definition, Owner, uiOpen);
        if (reason != null) { StopWithDiagnostics("after events", reason); return; }
        if (Plugin.FollowCamera.Value && Definition.FollowFaceCamera)
            try { session.FaceCamera.RefreshAfterPose(); } catch (Exception e) { try { session.FaceCamera.End(); } catch { } Plugin.LogSource.LogWarning("ACTION_CAMERA_FAILED " + e.Message); }
        else session.FaceCamera.End();
        double audioTime = elapsed - (session.Clock.AudioStartDsp - session.Clock.MotionStartDsp);
        double? audioPosition = audio != null && audioTime >= 0 && audioTime < audio.length ? audioTime : null;
        ActionPlaybackApi.PublishPose(Definition.Id, Definition.Loop ? poseTime : eventTime, audioPosition);
        if (revision != session.Revision || !Playing) return;
        // Providers can finish their contact IK in PoseApplied.
        playerParticles.AfterPose(ParticlePlayer);
        if (revision == session.Revision && Playing && finished) Stop("finished", true);
    }

    [HideFromIl2Cpp]
    internal bool DeferFaceCamera(FaceCameraController camera) => externalAction != null ? externalAction.DeferFaceCamera(camera)
        : Playing && Plugin.FollowCamera.Value && Definition.FollowFaceCamera && session.FaceCamera.ShouldDefer(camera);

    [HideFromIl2Cpp]
    internal bool DeferNativeFollowCamera(MonoBehaviour controller) => externalAction != null
        ? followCamera.Defer(externalAction.Player, controller)
        : Playing && session.Iku == null && session.RootMotion != null && followCamera.Defer(Owner, controller);

    [HideFromIl2Cpp]
    internal void FlushNativeFollowCamera() => followCamera.Flush();

    [HideFromIl2Cpp]
    internal void TrackExternalFirstPerson(FPCameraController camera) => externalAction?.TrackFirstPerson(camera);
    [HideFromIl2Cpp]
    internal IActionBodyPose BeginNativeBody(PlayerController player)
    {
        if (!Playing || Owner != player || !session.Clock.HasStarted(AudioSettings.dspTime)) return null;
        var body = session.Pose as IActionBodyPose;
        body?.BeginNativeBody();
        return body;
    }
    [HideFromIl2Cpp]
    internal IDisposable PreserveNativeCorrection(ActionBoneCorrection correction)
        => Playing && session.Iku == null ? (session.Pose as IActionBodyPose)?.PreserveNativeCorrection(correction) : null;
    [HideFromIl2Cpp]
    bool IsCurrentEventPlayback(int revision, LoadedAction action)
    {
        if (revision != session.Revision || session.Action != action || Owner == null || Owner != PlayerController.Instance || !Owner.gameObject.activeInHierarchy || Owner.Pca == null) return false;
        if (!session.Stopping)
        {
            var ui = InGameUiManager.Instance;
            bool uiOpen = ui != null && ui.IsOpenSomeUi;
            if (ObserveIku(uiOpen)) return false;
            string reason = Reason(action.Definition, Owner, uiOpen);
            if (reason != null) { StopWithDiagnostics("event callback", reason); return false; }
        }
        return true;
    }
    [HideFromIl2Cpp]
    internal void Stop(string reason, bool completed = false)
    {
        if (session.Stopping) return;
        session.Stopping = true;
        if (Playing)
        {
            playerParticles.Clear();
            ActionProjectileUpdatePatch.Clear();
            playerParticles.ReleaseEmitters();
        }
        requests.Clear(); requestRevision++; AbandonNativeExit(reason);
        var previous = session.Action; var previousPose = session.Pose; var previousEvents = session.Events; var previousRoot = session.RootMotion;
        var previousProps = session.Props;
        try
        {
            try { if (session.Audio != null) session.Audio.Stop(); } catch (Exception e) { Plugin.LogSource.LogWarning("ACTION_AUDIO_END_FAILED " + e.Message); }
            session.Clock.Stop();
            try { previousEvents?.Close(completed); } catch (Exception e) { Plugin.LogSource.LogWarning("ACTION_EVENT_END_FAILED " + e.Message); }
            session.Action = null; session.Pose = null; session.Iku = null; session.Events = null; session.RootMotion = null; session.ContinueWhenBlocked = false; session.SeatedChair = null; session.Revision++;
            session.Props = null;
            try { previousProps?.Dispose(); } catch (Exception e) { Plugin.LogSource.LogWarning("ACTION_PROPS_END_FAILED " + e.Message); }
            try { previousPose?.Dispose(); } catch (Exception e) { Plugin.LogSource.LogWarning("ACTION_POSE_END_FAILED " + e.Message); }
            try { session.FaceCamera.End(); } catch (Exception e) { Plugin.LogSource.LogWarning("ACTION_CAMERA_END_FAILED " + e.Message); }
            if (previous != null)
            {
                ActionPlaybackApi.Publish(previous.Definition, false);
                Plugin.LogSource.LogInfo("ACTION_STOP id=" + previous.Definition.Id + " reason=" + reason + " rootDistance=" + (previousRoot?.Distance ?? 0).ToString("F3"));
            }
        }
        finally { session.Stopping = false; }
    }
    public void OnDisable() { EndExternal(externalAction, "disabled", true); requests.Clear(); Stop("disabled"); NativeAnimationReplacements.Release(); }
    public void OnDestroy() { EndExternal(externalAction, "destroyed", true); requests.Clear(); Stop("destroyed"); ActionSamplingRigPool.Clear(); if (session.Audio != null) UnityEngine.Object.Destroy(session.Audio); ActionAssets.Clear(); ActionBundleImport.Clear(); NativeAnimationReplacements.Release(); ActionTargetApi.Target = null; ActionTargetApi.IsReady = false; if (Current == this) Current = null; }
}
