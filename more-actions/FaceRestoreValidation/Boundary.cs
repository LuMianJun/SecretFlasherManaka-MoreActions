namespace UnityEngine
{
    public sealed class AnimationClip : Object
    {
        public string name="fixture-clip";public float length=2;public bool isHumanMotion;public Action<GameObject,float> Evaluate;
        public void SampleAnimation(GameObject target,float seconds)=>Evaluate?.Invoke(target,seconds);
    }
}
namespace SFM.Actions
{
    public sealed class ActionDefinition
    {
        public float StateSpeed { get; set; } = 1f;
        public bool UseMotionSpeedScale { get; set; }
        public string ExpressionFile { get; set; }
        internal System.Collections.Generic.IReadOnlyDictionary<int, float> ExpressionWeights { get; set; }
        public string Id="face-fixture", EffectiveIkuClipAsset="";
        public bool AllowMovement { get; set; }
        public bool RequiresSitting { get; set; }
        internal bool UsesPlayerMovement => AllowMovement && !RequiresSitting;
        public bool WriteHipTranslation=true,WriteFaceMorphs=true,KeepGameExpressions=true,Loop;
        public string[] BonePaths=Array.Empty<string>();
    }
    public static class ActionPolicy
    {
        public static bool WritesBone(ActionDefinition action,string path)=>action.BonePaths.Length==0||action.BonePaths.Contains(path);
    }
    internal sealed record LoadedBreastSize(UnityEngine.AnimationClip Small, UnityEngine.AnimationClip Big, float SmallThreshold, float MiddleThreshold, float BigThreshold);
    internal sealed class LoadedAction
    {
        public ActionDefinition Definition;public UnityEngine.AnimationClip Clip;
        public UnityEngine.AnimationClip IkuClip {get;set;}
        public LoadedBreastSize[] SizeBlends {get;set;}
        public UnityEngine.AnimationClip[] AlternateClips {get;set;}
        public float Duration=>Clip.length;
    }
    // The native graph has its own interop/clock validation. This boundary only
    // supplies pose samples so real ActionPose transfer/restore code is tested.
    internal sealed class AnimatorClipSampler : IDisposable
    {
        internal static bool FailConstruction,FailDisposal;
        internal static UnityEngine.GameObject LastProxy;
        readonly UnityEngine.GameObject proxy;readonly UnityEngine.AnimationClip clip;
        internal AnimatorClipSampler(UnityEngine.GameObject target,UnityEngine.Animator animator,UnityEngine.AnimationClip clip,bool genericWithoutAvatar=false,UnityEngine.AnimationClip[] alternates=null,LoadedBreastSize[] sizeBlends=null){proxy=target;this.clip=clip;LastProxy=target;if(FailConstruction)throw new InvalidOperationException("fixture graph setup/cleanup failure");}
        internal double CyclesPerSecond(float length) => 1d / length;
        internal void SelectClip(int index)=>throw new NotSupportedException();
        internal void Sample(float seconds)=>clip.SampleAnimation(proxy,seconds);
        public void Dispose(){if(FailDisposal)throw new InvalidOperationException("fixture graph disposal failure");}
    }
    internal static class ActionIkuAssets {internal static void Warn(string owner,string asset,string reason)=>Plugin.LogSource.LogWarning(reason);}
    public sealed class Logger {public void LogWarning(string value){} public void LogInfo(string value){} }
    public static class Plugin {public static Logger LogSource=new();}
}
