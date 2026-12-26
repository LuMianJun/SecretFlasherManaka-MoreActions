#pragma warning disable CS9113 // Adapter constructor parameters mirror production signatures.
// Offline boundaries only: production driver, scheduler, native adapters and
// optional NPC registration are linked unchanged by EventValidation.csproj.
global using ExposureUnnoticed2.Object3D.IngameManager;
using SFM.Actions;
using ExposureUnnoticed2.Scripts.Base;
namespace Il2CppInterop.Runtime.Attributes
{
    [AttributeUsage(AttributeTargets.Method|AttributeTargets.Property|AttributeTargets.Constructor|AttributeTargets.Event)]
    public sealed class HideFromIl2CppAttribute : Attribute {}
}
namespace BepInEx
{
    [AttributeUsage(AttributeTargets.Class)] public sealed class BepInPlugin(string id, string name, string version) : Attribute {}
    public sealed class PluginInfo { public string Location { get; init; } }
}
namespace BepInEx.Configuration
{
    public sealed class ConfigEntry<T> { public event EventHandler SettingChanged { add {} remove {} } public T Value; public ConfigEntry(T value) { Value = value; } }
    public sealed class ConfigFile { public ConfigEntry<T> Bind<T>(string section, string key, T value, string description) => new(value); }
}
namespace BepInEx.Logging
{
    public sealed class ManualLogSource
    {
        public List<string> Messages = new(); public void LogInfo(object text) => Messages.Add(text.ToString());
        public void LogWarning(object text) => Messages.Add(text.ToString()); public void LogError(object text) => Messages.Add(text.ToString());
    }
}
namespace BepInEx.Unity.IL2CPP
{
    public sealed class IL2CPPChainloader
    {
        public static IL2CPPChainloader Instance { get; } = new();
        public Dictionary<string,BepInEx.PluginInfo> Plugins { get; } = new();
    }
    public abstract class BasePlugin
    {
        public BepInEx.Configuration.ConfigFile Config = new(); public BepInEx.Logging.ManualLogSource Log = new();
        public abstract void Load(); public T AddComponent<T>() => (T)Activator.CreateInstance(typeof(T), IntPtr.Zero);
    }
}
namespace HarmonyLib
{
    [AttributeUsage(AttributeTargets.Class)] public sealed class HarmonyPatch(Type owner, string method) : Attribute {}
    [AttributeUsage(AttributeTargets.Class)] public sealed class HarmonyAfter(params string[] owners) : Attribute {}
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)] public sealed class HarmonyPriority(int value) : Attribute {}
    public static class Priority { public const int First = 800, Last = 0; }
    public sealed class Harmony(string id) { public void PatchAll(System.Reflection.Assembly assembly) {} }
}
namespace UnityEngine
{
    public class Object { public bool Destroyed; public static void Destroy(Object value) { value.Destroyed = true; } public static implicit operator bool(Object value) => value is { Destroyed: false }; public static T FindObjectOfType<T>() => default; public T TryCast<T>() where T : class => this as T; }
    public class ScriptableObject : Object { public HideFlags hideFlags; public static T CreateInstance<T>() where T : ScriptableObject, new() => new(); }
    public enum HideFlags { HideAndDontSave }
    public sealed class GameObject : Object
    {
        public GameObject(string name = "") { transform = new Transform { gameObject = this }; }
        public Transform transform { get; }
        public bool activeInHierarchy = true;
        public T AddComponent<T>() where T : new() => new();
    }
    public class MonoBehaviour(IntPtr pointer) : Object { public GameObject gameObject = new(); public Transform transform => gameObject.transform; public bool isActiveAndEnabled => gameObject.activeInHierarchy && !Destroyed; }
    public readonly struct AnimatorStateInfo(string name, float progress = 0f) {public bool IsName(string value)=>name==value; public float normalizedTime => progress;}
    public struct AnimatorTransitionInfo { public float normalizedTime { get; set; } }
    public sealed class Animator
    {
        public GameObject gameObject = new(); public bool enabled = true, isInitialized = true;
        public Transform transform => gameObject.transform;
        public bool ActionLayerPresent=true,Transitioning;public string ActionState="Action.NoMotion";
        public float MotionSpeedScale { get; set; } = 1f;
        public float GetFloat(string name) => name == "MotionSpeedScale" ? MotionSpeedScale : 0f;
        public int GetLayerIndex(string name)=>name=="Action"&&ActionLayerPresent?1:-1;
        public bool IsInTransition(int layer)=>Transitioning;
        public int layerCount => ActionLayerPresent ? 2 : 1;
        public float Progress { get; set; }
        public AnimatorStateInfo NextState { get; set; } = new("Action.NoMotion");
        public AnimatorTransitionInfo TransitionInfo { get; set; }
        public AnimatorStateInfo GetCurrentAnimatorStateInfo(int layer)=>new(ActionState, Progress);
        public AnimatorStateInfo GetNextAnimatorStateInfo(int layer)=>NextState;
        public AnimatorTransitionInfo GetAnimatorTransitionInfo(int layer)=>TransitionInfo;
    }
    public struct Vector3(float x, float y, float z)
    {
        public float x = x, y = y, z = z; public float sqrMagnitude => x*x+y*y+z*z;
        public static Vector3 operator *(Vector3 value, float scale) => new(value.x*scale,value.y*scale,value.z*scale);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
    }
    public struct Quaternion
    {
        public System.Numerics.Quaternion Value;
        public static Quaternion operator *(Quaternion a, Quaternion b) => new() { Value = a.Value * b.Value };
    }
    public sealed class Transform : Object
    {
        public Transform parent { get; private set; }
        public GameObject gameObject { get; internal set; }
        public Vector3 position, localPosition, localScale = new(1,1,1);
        public Quaternion rotation = new() { Value = System.Numerics.Quaternion.Identity }, localRotation = new() { Value = System.Numerics.Quaternion.Identity };
        public void SetParent(Transform target, bool worldPositionStays) => parent = target;
        public Vector3 TransformPoint(Vector3 value)
        {
            var offset = System.Numerics.Vector3.Transform(new(value.x * localScale.x,value.y * localScale.y,value.z * localScale.z), rotation.Value);
            return new(position.x+offset.X,position.y+offset.Y,position.z+offset.Z);
        }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; }
    }
    public enum ParticleSystemScalingMode { Hierarchy, Local, Shape }
    public enum ParticleSystemSimulationSpace { Local, World, Custom }
    public sealed class ParticleSystem : Object
    {
        public Transform transform => gameObject.transform;
        public GameObject gameObject { get; } = new();
        public bool isPlaying { get; set; }
        public MainModule main { get; } = new();
        public sealed class MainModule
        {
            public ParticleSystemScalingMode scalingMode { get; set; }
            public ParticleSystemSimulationSpace simulationSpace { get; set; }
        }
    }
    public sealed class AssetBundle : Object
    {
        public static Dictionary<string,AssetBundle> Bundles { get; } = new();
        public Dictionary<string,Object> Assets { get; } = new();
        public static AssetBundle LoadFromFile(string path) => Bundles.GetValueOrDefault(path);
        public IEnumerable<string> GetAllAssetNames() => Assets.Keys;
        public T LoadAsset<T>(string key) where T : Object => Assets.GetValueOrDefault(key) as T;
        public void Unload(bool unloadAllLoadedObjects) { }
    }
    public enum CollisionFlags { None, Sides }
    public sealed class CharacterController : Object
    {
        public bool enabled=true; public Transform transform;
        public Func<Vector3,Vector3> Resolve;public List<Vector3> Moves=new();
        public CollisionFlags Move(Vector3 delta)
        {
            Moves.Add(delta);var actual=Resolve==null?delta:Resolve(delta);var p=transform.position;
            transform.position=new Vector3(p.x+actual.x,p.y+actual.y,p.z+actual.z);return CollisionFlags.None;
        }
    }
    public static class Time { public static int frameCount; public static float timeScale=1,deltaTime=1/60f; public static float time => (float)AudioSettings.dspTime; }
    public static class Mathf { public static float Min(float a, float b) => Math.Min(a,b); public static float Clamp01(float value) => Math.Clamp(value,0,1); }
    public static class AudioSettings { public static double dspTime; }
    public enum AudioDataLoadState { Loaded }
    public sealed class AudioClip : Object { public float length; public AudioDataLoadState loadState = AudioDataLoadState.Loaded; }
    public sealed class AudioMixerGroup { public string name = "Bgm"; }
    public sealed class AudioMixer { public AudioMixerGroup[] FindMatchingGroups(string name) => Array.Empty<AudioMixerGroup>(); }
    public sealed class AudioSource : Object
    {
        public static readonly List<AudioSource> Created=new();
        public readonly List<double> Scheduled=new();public int Stops,Pauses,Resumes;
        public AudioSource(){Created.Add(this);}
        public bool playOnAwake, loop; public float spatialBlend, pitch, volume; public AudioClip clip; public AudioMixerGroup outputAudioMixerGroup;
        public void Stop() {Stops++;} public void PlayScheduled(double time) {Scheduled.Add(time);}
        public void Pause(){Pauses++;}public void UnPause(){Resumes++;}
    }
    public sealed class AnimationEvent { public Object objectReferenceParameter; public string functionName; public int intParameter; public float time; }
    public sealed class AnimationClip : Object { public AnimationEvent[] events = Array.Empty<AnimationEvent>(); public float length = 1; }
}
namespace ExposureUnnoticed2.Scripts.Base
{
    public static class Constant { public enum Direct { Forward, Back, Left, Right, ForwardLeft, ForwardRight, BackLeft, BackRight } }
    public static class GameState
    {
        public static object GameStateData = new(); public static Options OptionData = new();
        public sealed class Options { public int Language = 2; public float SoundMaster100 = 100, SoundBgm100 = 100; }
    }
    public static class GameStateFacade { public static bool Handcuffed; public static bool IsAttachSomeHandcuffs() => Handcuffed; }
    public static class Localizer {public static string Trans(string key)=>"native:"+GameState.OptionData.Language+":"+key;}
    public static class InputManager
    {
        public enum InputType { Cancel, OpenClothesA, OpenClothesB, CloseClothesA, Crouch, Interact, DrinkWater, EyeMask, Move, SystemMenu, GameMenu }
        public static HashSet<InputType> Down = new(); public static UnityEngine.Vector3 Move;
        public static bool IsDownFrame(InputType input) => Down.Contains(input); public static UnityEngine.Vector3 GetVector3(InputType input) => Move;
    }
}
namespace ExposureUnnoticed2.Scripts.InGame
{
    public sealed class EventMethodManager { public void LateUpdate() {} }
    public sealed class UiOptionApplyer { public UnityEngine.AudioMixer audioMixer; }
    public sealed class SexManager { public static SexManager Instance; public bool IsSexMode; }
}
namespace ExposureUnnoticed2.Scripts.Sound { public static class InGameSoundManager { public enum SeType { FootStepHeel=1, FootStepSneaker=31, Shiofuki=8 } } }
namespace ExposureUnnoticed2.Master.Action { public enum ActionType { None=-1, SitDown=10026 } }
namespace ExposureUnnoticed2.Object3D.ScenePlops.ChairSitController { public sealed class ChairSitController {} }
namespace ExposureUnnoticed2.Object3D.IngameManager
{
    public sealed class AssetReferencer { public static AssetReferencer Instance; public UnityEngine.AudioMixer AudioMixer; }
    public sealed class InGameManager
    {
        public static InGameManager Instance = new();
        public Temp TempInGameState = new();
        public sealed class Temp { public bool IsGameOver, IsPlayingSomePerformance, IsTimeStop; }
    }
    public sealed class InGameUiManager
    {
        public static InGameUiManager Instance = new();public bool IsOpenSomeCancelInputUi,IsOpenFade;
        bool allowInputUi;
        public bool IsOpenSomeUi {get=>allowInputUi||IsOpenSomeCancelInputUi;set=>allowInputUi=value;}
    }
}
namespace ExposureUnnoticed2.Object3D.Camera
{
    public sealed class FaceCameraController {}
    public sealed class TPCameraController() : UnityEngine.MonoBehaviour(IntPtr.Zero)
    { public UnityEngine.Transform cameraTarget = new(); public Action Tick; public void OnLateUpdate()=>Tick?.Invoke(); }
    public sealed class FPCameraController() : UnityEngine.MonoBehaviour(IntPtr.Zero)
    { public Action Tick; public void OnLateUpdate()=>Tick?.Invoke(); }
    public sealed class BaseCameraController() : UnityEngine.MonoBehaviour(IntPtr.Zero)
    {
        public sealed class RenderCamera { public bool isActiveAndEnabled = true; }
        public RenderCamera Camera = new();
        public bool IsLockCamera;
        public Action Tick;
        public void OnLateUpdate()=>Tick?.Invoke();
    }
}
namespace ExposureUnnoticed2.ObjectUI.InGame.RingMenu
{
    public sealed class RingMenuParentView { public enum RingItemType { None } public static RingMenuParentView Instance = new(); public bool IsOpenRing; }
}
namespace ExposureUnnoticed2.ObjectUI.InGame.MessagePanel
{
    public static class MessagePanelView
    {
        public enum MessageType { Log, Caution }
        public static List<string> Messages = new(); public static List<MessageType> Types = new();
        public static void AddMessage(string message, MessageType type) { Messages.Add(message); Types.Add(type); }
    }
}
namespace ExposureUnnoticed2.Object3D.Player.ScriptableObject
{
    public sealed class MFootAnimationEventRecord : UnityEngine.ScriptableObject
    {
        public ExposureUnnoticed2.Scripts.Sound.InGameSoundManager.SeType SeType; public ExposureUnnoticed2.Scripts.Base.Constant.Direct Direct; public bool IsMoveAction;
    }
}
namespace ExposureUnnoticed2.Object3D.Player.Scripts
{
    public abstract class NativeController
    {
        private static int next;
        public IntPtr Pointer { get; } = new(++next);
    }
    public sealed class PlayerBreathController : NativeController { public void _PlayBreath_b__16_0() {} public void OnLateUpdate() {} }
    public sealed class PlayerShiofukiController : NativeController { public void EmitShiofuki() {} }
    public sealed class PlayerPeeController : NativeController { public void StartPee() {} }
    public sealed class PlayerAvatarObjectReferencer
    {
        public UnityEngine.ParticleSystem ShiofukiParticle { get; } = new();
        public UnityEngine.ParticleSystem SpermParticle { get; } = new();
        public UnityEngine.ParticleSystem PeeParticle { get; } = new();
        public Object3D.Camera.FPCameraController FPCameraController { get; init; }
    }
    public sealed class PlayerKneeAdjuster {}
    public sealed class PlayerToeHeelController {}
    public sealed class LookAtController {}
    public sealed class InputData { public bool JustInteract, Interact; }
    public sealed class InputResolver
    {
        public static ExposureUnnoticed2.ObjectUI.InGame.RingMenu.RingMenuParentView.RingItemType RingShortcutInput;
        public IntPtr Pointer;
        public InputData Resolve() => new();
    }
    public sealed class PlayerController
    {
        public static PlayerController Instance; public UnityEngine.GameObject gameObject = new(); public UnityEngine.Transform transform = new(); public PlayerClassAccessor Pca = new();
        public InputResolver inputResolver = new();
        public PlayerController() { Pca.CharacterController.transform=transform; Pca.PlayerAction.Pca=Pca; }
    }
    public sealed class PlayerClassAccessor
    {
        public PlayerClassAccessor() { PlayerAvatarObjectReferencer = new() { FPCameraController = PlayerLocomotion.fpCameraController }; }
        public PlayerBreathController PlayerBreathController { get; } = new();
        public PlayerShiofukiController PlayerShiofukiController { get; } = new();
        public PlayerPeeController PlayerPeeController { get; } = new();
        public Other.FutanariController FutanariController { get; } = new();
        public PlayerAvatarObjectReferencer PlayerAvatarObjectReferencer { get; }
        public PlayerStateModel PlayerState = new(); public UnityEngine.Animator Animator = new(); public PlayerAction PlayerAction = new(); public UnityEngine.CharacterController CharacterController=new();
        public PlayerSoundManager PlayerSoundManager = new(); public PlayerAnimationReceiver PlayerAnimationReceiver = new();
        public CameraRig PlayerLocomotion=new();
        public sealed class CameraRig
        {
            public Object3D.Camera.TPCameraController tpCameraController = new();
            public Object3D.Camera.FPCameraController fpCameraController = new();
            public Object3D.Camera.BaseCameraController baseCameraController = new();
        }
    }
    public sealed class PlayerStateModel
    {
        public enum PlayerState { Idle, Busy } public IntPtr Pointer = (IntPtr)1; public PlayerState CurrentState;
        public bool IsEcstasyMotion, IsCrouch, IsSit, IsGamanBaibu, IsAutoChase, IsAutoRun;public float PoseActionCoolTime; public ActionRecord CurrentAction = new();
        public ExposureUnnoticed2.Master.Action.ActionType TransAction = ExposureUnnoticed2.Master.Action.ActionType.None;
        public ExposureUnnoticed2.Object3D.ScenePlops.ChairSitController.ChairSitController LastChairSitController;
        public sealed class ActionRecord { public ExposureUnnoticed2.Master.Action.ActionType Type = ExposureUnnoticed2.Master.Action.ActionType.None; }
    }
    public sealed class PlayerAction
    {
        public IntPtr Pointer;public PlayerClassAccessor Pca;public int Rejections;
        public readonly List<ExposureUnnoticed2.Master.Action.ActionType> Changes=new();
        public Action OnChange;
        public void ChangeAction(ExposureUnnoticed2.Master.Action.ActionType next)
        {
            typeof(NativeActionEntryPatch).GetMethod("Prefix",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!.Invoke(null,new object[]{this,next});
            Changes.Add(next);
            if(Rejections>0){Rejections--;return;}
            Pca.PlayerState.CurrentAction.Type=next;Pca.Animator.Transitioning=true;Pca.Animator.ActionState="Action.Pose";
            OnChange?.Invoke();
        }
    }
    public sealed class PlayerFacade
    {
        public static PlayerFacade Instance = new(); public PlayerClassAccessor pca;
        public int GetExposedBodyPartsByClothesAndCostume() => 1;
        public readonly List<(bool ShowWarning,bool SkipHandcuff,bool SkipCrouch,bool CheckingAvailability)> HandChecks=new();
        public bool CanUseHand(bool showWarning, bool skipHandcuff, bool skipBasket, bool skipPlayingAction, bool skipCrouch)
        {
            HandChecks.Add((showWarning,skipHandcuff,skipCrouch,ActionDriver.Current?.CheckingAvailability==true));
            // Controlled boundary for the original gate's order and warning
            // ownership; production invokes the game's actual native method.
            string key=!skipHandcuff&&GameStateFacade.Handcuffed?"log_cant_use_hand_by_handcuff":
                !skipCrouch&&pca.PlayerState.IsCrouch?"log_cant_use_hand_by_crouch":
                (!skipPlayingAction&&pca.PlayerState.CurrentAction.Type!=ExposureUnnoticed2.Master.Action.ActionType.None)||pca.PlayerState.CurrentState!=PlayerStateModel.PlayerState.Idle||pca.PlayerState.IsEcstasyMotion||ExposureUnnoticed2.Scripts.InGame.SexManager.Instance?.IsSexMode==true?"log_cant_use_hand_by_other":null;
            if(showWarning&&key!=null)
                ExposureUnnoticed2.ObjectUI.InGame.MessagePanel.MessagePanelView.AddMessage(
                    "native:"+GameState.OptionData.Language+":"+key,
                    ExposureUnnoticed2.ObjectUI.InGame.MessagePanel.MessagePanelView.MessageType.Caution);
            return key==null;
        }
    }
    public sealed class PlayerSoundManager
    {
        public List<ExposureUnnoticed2.Scripts.Sound.InGameSoundManager.SeType> Calls = new(); public Action Callback;
        public void PlaySe(ExposureUnnoticed2.Scripts.Sound.InGameSoundManager.SeType value) { Calls.Add(value); Callback?.Invoke(); }
    }
    public sealed class PlayerAnimationReceiver
    {
        public List<ExposureUnnoticed2.Scripts.Sound.InGameSoundManager.SeType> Sounds = new();
        public List<(string side, ExposureUnnoticed2.Object3D.Player.ScriptableObject.MFootAnimationEventRecord record)> Feet = new();
        public void OnPlaySe(ExposureUnnoticed2.Scripts.Sound.InGameSoundManager.SeType value) => Sounds.Add(value);
        public void FootL(UnityEngine.AnimationEvent value) => Feet.Add(("Left",(ExposureUnnoticed2.Object3D.Player.ScriptableObject.MFootAnimationEventRecord)value.objectReferenceParameter));
        public void FootR(UnityEngine.AnimationEvent value) => Feet.Add(("Right",(ExposureUnnoticed2.Object3D.Player.ScriptableObject.MFootAnimationEventRecord)value.objectReferenceParameter));
    }
}
namespace ExposureUnnoticed2.Object3D.Player.Scripts.Other
{
    public sealed class FutanariController : NativeController { public void FireSperm() {} }
}
namespace ExposureUnnoticed2.Object3D.SpermBullet
{
    public sealed class SpermBullet : UnityEngine.Object
    {
        public bool isFirstFrame = true;
        public void Awake() {}
        public void Update() => isFirstFrame = false;
    }
}
namespace UnityEngine.SceneManagement
{
    public struct Scene { public int handle { get; set; } }
    public static class SceneManager
    {
        public static Scene ActiveScene { get; set; }
        public static Scene GetActiveScene() => ActiveScene;
    }
}
namespace SFM.ModSettings
{
    public static class ModOptions
    {
        public static Action<string> Log; public static void Toggle(string a,string b,string c,BepInEx.Configuration.ConfigEntry<bool> d,string e,string f) {}
        public static void Number(string a,string b,string c,BepInEx.Configuration.ConfigEntry<float> d,int e,int f,float g,string h,string i,string j) {}
    }
}
namespace SFM.Actions
{
    internal static class ActionSamplingRigPool { internal static void Prune(){} internal static void Clear(){} }
    internal static class NativeAnimationReplacements { internal static void Configure(BepInEx.Configuration.ConfigFile config){}internal static void Tick(UnityEngine.Animator animator){}internal static void Release(){} internal static void CollectRetired(){} }
    internal static class ActionSettingsApi
    {
        internal static void Initialize(){}
        internal static void Toggle(string id,string zh,string en,BepInEx.Configuration.ConfigEntry<bool> value,string a,string b){}
        internal static void Number(string id,string zh,string en,BepInEx.Configuration.ConfigEntry<float> value,int min,int max,float unit,string suffix,string a,string b){}
    }
    public static class ActionFaceSettings { public static bool KeepGameExpressions {get;set;}=true; }
    public static class RingActionMenu { public static BepInEx.Configuration.ConfigEntry<string> LastActions; }
    internal static class ActionBundleImport { internal static void Begin(string directory,string provider,Action<string,string,ActionDefinition[],UnityEngine.AnimationClip[]> loaded){} internal static void Tick(){} internal static void Clear(){} }
    internal static class UnityActionReload
    {
        internal static void Configure(string directory) { }
        internal static void TrackExplicit(string bundle, ActionPackLoader.Pack[] packs) { }
        internal static void TrackAuto(string bundle,string json,ActionDefinition[] definitions,UnityEngine.AnimationClip[] clips) { }
    }
    internal static class ActionReload { internal static void Tick() { } }
    internal sealed class MotionFaceCamera { public bool Begin(ExposureUnnoticed2.Object3D.Player.Scripts.PlayerController owner) => owner != null; public void RefreshAfterPose() {} public void End() {} public bool ShouldDefer(ExposureUnnoticed2.Object3D.Camera.FaceCameraController camera) => true; }
    internal sealed class LoadedAction
    {
        public float MusicTrim = 1f;
        internal ActionPropTrackDefinition[] PropTracks => Definition?.PropTracks is { Length: > 0 } tracks ? tracks : null;
        public ActionDefinition Definition; public UnityEngine.AudioClip Audio; public UnityEngine.AnimationClip Clip; public float Duration = 1;
        public TestPose LastPose;public IActionPose NextPose;public Exception CreateError;public int Creates;
        public IActionPose CreatePose(UnityEngine.GameObject target)
        { Creates++;if(CreateError!=null)throw CreateError;return NextPose ?? (LastPose = new TestPose()); }
    }
    // Event fixtures do not supply Unity prefabs.
    internal sealed class ActionPropPlayback : IDisposable
    {
        internal ActionPropPlayback(string id, ActionPropTrackDefinition[] tracks, UnityEngine.Transform actor)
            => throw new NotSupportedException("Prop playback requires a Unity scene.");
        internal void Apply(float seconds) => throw new NotSupportedException();
        internal void UpdateAnchors() => throw new NotSupportedException();
        internal void SyncCameraViews() => throw new NotSupportedException();
        public void Dispose() { }
    }
    // Skeletal samples are a Unity boundary. Keep native IKU state/timing in the linked player.
    internal abstract class ActionPose : IActionPose
    {
        internal bool HasAlternateClips => false;
        internal bool UsesBlendTiming => false;
        internal double MotionTime(double elapsed) => elapsed;
        internal float PropTime(double elapsed, float mainTime) => mainTime;
        internal string CycleClip(double playbackTime) => throw new NotSupportedException();
        internal abstract bool CanPlayIku { get; }
        internal abstract bool ApplyIku(float progress, float weight);
        public abstract int BoneCount { get; }
        public abstract bool Apply(float seconds);
        public abstract void Dispose();
    }
    internal sealed class TestPose : ActionPose
    {
        internal override bool CanPlayIku => false;
        internal override bool ApplyIku(float progress, float weight) => throw new NotSupportedException();
        public override int BoneCount => 1; public List<float> Samples = new(); public bool Disposed, ThrowOnDispose;
        public override bool Apply(float seconds) { Samples.Add(seconds); return true; }
        public override void Dispose() { Disposed = true; if (ThrowOnDispose) throw new Exception("fixture pose cleanup failure"); }
    }
    internal static class ActionAssets
    {
        public static Dictionary<string, LoadedAction> Items = new(); public static HashSet<string> Pending = new(); public static bool TryGet(ActionDefinition definition, out LoadedAction loaded) { loaded = Pending.Contains(definition.Id) ? null : Items[definition.Id]; return loaded != null; } public static void Tick() {} public static void Clear() {}
    }
}

namespace SFM.Actions { internal static class NativeActionStats { internal static ActionStatValues Resolve(ActionDefinition a)=>ActionStatsSchema.Resolve(a,_=>ActionStatValues.Empty); } }

namespace SFM.Actions { internal static class ReplacementService {internal static void Configure(BepInEx.Configuration.ConfigFile config){}} internal static class ReplacementSettings {internal static void Register(){}} }
