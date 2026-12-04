using SFM.Actions;
using UnityEngine;

int count = 0;
void Check(bool ok, string name) { count++; if (!ok) throw new Exception(name); }
void Reject(Action action, string name) { bool failed = false; try { action(); } catch { failed = true; } Check(failed, name); }
string root = Path.Combine(Path.GetTempPath(), "more-actions-runtime-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root); File.WriteAllBytes(Path.Combine(root, "BGM.wav"), new byte[] { 1 });
try
{
    var source = new Source(22.3f);
    var definition = new ActionDefinition { Id = "shake", DisplayName = "Shake", AudioFile = "BGM.wav", Stats=new(){EcstasyPerSecond=.03f} };
    ActionRegistry.RegisterRuntime(definition, source, root, "mmd");
    var registered = ActionRegistry.Get("shake");
    Check(registered.RuntimeSource == source && registered.BundlePath == "" && registered.ProviderId == "mmd", "Source registration does not require a bundle");
    Check(registered.AudioPath == Path.Combine(root, "BGM.wav"), "Runtime imports retain shared audio loading");
    definition.RequiresHands = false; definition.DisplayName = "changed";definition.Stats.EcstasyPerSecond=.9f;
    Check(registered.RequiresHands && registered.DisplayName == "Shake", "Registry snapshots provider rules");
    Check(registered.Stats.EcstasyPerSecond==.03f,"Registry owns an independent snapshot of nested stat configuration");
    Reject(() => ActionRegistry.RegisterRuntime(new ActionDefinition { Id = "shake", DisplayName = "duplicate" }, source, root, "mmd"), "Duplicate runtime IDs rejected");
    Reject(() => ActionRegistry.Register(new ActionDefinition { Id = "missing", DisplayName = "Missing" }, root, "base"), "Clip packs still require clip assets");
    Reject(() => ActionRegistry.RegisterRuntime(new ActionDefinition { Id = "escape", DisplayName = "Escape", AudioFile = "../outside.wav" }, source, root, "mmd"), "Runtime audio cannot escape package");
    Reject(() => ActionRegistry.RegisterRuntime(new ActionDefinition { Id = "invalid", DisplayName = "Invalid" }, new Source(float.NaN), root, "mmd"), "Invalid source duration rejected");
    Reject(() => ActionRegistry.RegisterRuntime(new ActionDefinition { Id = "mixed", DisplayName = "Mixed", Bundle = "bundle" }, source, root, "mmd"), "Ambiguous clip/runtime sources rejected");
    const string eye="Armature/Hips/Spine/Chest/Neck/Head/LeftEye";
    const string toe="Armature/Hips/UpperLeg_L/LowerLeg_L/Foot_L/Toe_L";
    const string twist="Armature/Hips/Spine/Chest/Shoulder_L/UpperArm_L/UpperArm_twist_L";
    ActionRegistry.RegisterRuntime(new(){Id="additional-bones",DisplayName="Additional bones",BonePaths=[eye,toe,twist]},source,root,"mmd");
    Check(ActionRegistry.Get("additional-bones").BonePaths.SequenceEqual(new[]{eye,toe,twist}),"Ordinary runtime sources can select preset eye, toe and twist bones");
    int presetIndex=0;
    foreach(var path in MotionRig.BonePaths())
    {
        string id="preset-"+presetIndex++;
        ActionRegistry.RegisterRuntime(new(){Id=id,DisplayName="Preset bone",BonePaths=[path]},source,root,"mmd");
        Check(ActionRegistry.Get(id).BonePaths.Single()==path,"Every preset bone is selectable through ordinary runtime registration: "+path);
    }
    ActionRegistry.RegisterRuntime(new(){Id="lower-toe",DisplayName="Toe",BonePaths=[toe],BodyMask=ActionBodyMask.LowerBody},source,root,"mmd");
    Check(ActionRegistry.Get("lower-toe").BonePaths.Single()==toe,"Preset toes remain available to lower-body actions");
    Reject(()=>ActionRegistry.RegisterRuntime(new(){Id="unknown-bone",DisplayName="Unknown",BonePaths=["Armature/Hips/Unknown"]},source,root,"mmd"),"Unknown bone paths rejected");
    Reject(()=>ActionRegistry.RegisterRuntime(new(){Id="spoofed-descendant",DisplayName="Spoofed",BonePaths=[eye+"/InjectedBone"]},source,root,"mmd"),"Preset path prefixes do not authorize arbitrary descendants");
    Reject(()=>ActionRegistry.RegisterRuntime(new(){Id="spoofed-parent",DisplayName="Spoofed",BonePaths=["Armature/Hips/LeftEye"]},source,root,"mmd"),"A valid bone name under an unrecognized parent is rejected");
    Reject(()=>ActionRegistry.RegisterRuntime(new(){Id="duplicate-bones",DisplayName="Duplicate",BonePaths=[eye,eye]},source,root,"mmd"),"Duplicate preset bone paths rejected");
    Reject(()=>ActionRegistry.RegisterRuntime(new(){Id="null-bones",DisplayName="Null",BonePaths=null},source,root,"mmd"),"Null bone path lists rejected");
    Reject(()=>ActionRegistry.RegisterRuntime(new(){Id="null-bone",DisplayName="Null",BonePaths=[null]},source,root,"mmd"),"Null bone path entries rejected");
    Reject(()=>ActionRegistry.RegisterRuntime(new(){Id="masked-eye",DisplayName="Eye",BonePaths=[eye],BodyMask=ActionBodyMask.LowerBody},source,root,"mmd"),"Preset eyes retain lower-body mask validation");
    Reject(()=>ActionRegistry.RegisterRuntime(new(){Id="masked-toe",DisplayName="Toe",BonePaths=[toe],BodyMask=ActionBodyMask.UpperBody},source,root,"mmd"),"Preset toes retain upper-body mask validation");
    var idle = new ActionAvailability(true, true, false, false, false, false, false, false, false, false, false);
    Check(ActionPolicy.BlockReason(registered, idle) == null && ActionPolicy.BlockReason(registered, idle with { Handcuffed = true }) == "handcuffed", "Runtime actions retain native handcuff restrictions");
    Check(ActionPolicy.BlockReason(registered, idle with { Sitting = true }) == "stand first" && ActionPolicy.BlockReason(registered, idle with { Moving = true }) == "moving", "Runtime actions retain posture/movement restrictions");
    ActionRegistry.UnregisterProvider("mmd"); Check(ActionRegistry.Get("shake") == null, "Runtime provider cleanup");
    var pack=Path.Combine(root,"MyPack");Directory.CreateDirectory(pack);
    File.WriteAllBytes(Path.Combine(pack,"pose.bundle"),new byte[]{1});
    File.WriteAllText(Path.Combine(pack,"pose.action.json"),"{\"bundle\":\"pose.bundle\",\"clipAsset\":\"Pose\"}");
    Check(ActionRegistry.LoadPacks(root,"unity")==1,"Unity JSON can omit id and displayName");
    var imported=ActionRegistry.Get("MyPack/Pose");
    Check(imported!=null&&imported.DisplayName=="Pose","Default identity uses relative folder plus clip name");
    ActionRegistry.RegisterAlias("legacy-unity-id",imported.Id);
    Check(ReferenceEquals(ActionRegistry.Get("legacy-unity-id"),imported),"Legacy IDs resolve to the registered action snapshot");
    Check(UnityActionIdentity.ForClip(root,root,"Pose")==new DirectoryInfo(root).Name+"/Pose","Root clips use the root folder name");
    Check(UnityActionIdentity.ClipKey("assets/animations/Pose.anim")=="Pose","Full resource paths resolve the clip key");
    Check(UnityActionIdentity.ForClip(root,pack,"Pose.v2")=="MyPack/Pose.v2","Clip suffixes other than .anim remain part of the identity");
    Check(!UnityActionIdentity.ForClip(root,pack,"Pose,variant").Contains(','),"Generated IDs cannot corrupt comma-delimited shortcuts");
    Reject(()=>UnityActionIdentity.ForClip(root,Path.GetDirectoryName(root),"Pose"),"Default IDs cannot escape the action root");
    File.Delete(Path.Combine(pack,"pose.action.json"));
    string explicitManifest = Path.Combine(pack, "explicit.action.json");
    File.WriteAllText(explicitManifest, """{"id":"stable-id","displayName":"Custom name","bundle":"pose.bundle","clipAsset":"Pose","author":"Legacy author","notes":{"revision":1}}""");
    Check(ActionRegistry.LoadPacks(root,"unity")==1&&ActionRegistry.Get("stable-id").DisplayName=="Custom name","Explicit identity and display labels take priority");
    Check(Plugin.LogSource.Warnings.Count(line => line.Contains("ACTION_PACK_UNKNOWN_FIELD") && line.Contains(explicitManifest)) == 2,
        "Explicit packs warn for both unknown fields and keep importing");
    ActionRegistry.UnregisterProvider("unity");
    Check(ActionRegistry.Get("legacy-unity-id")==null,"Provider removal also removes legacy aliases");
    File.Delete(Path.Combine(pack,"explicit.action.json"));File.Delete(Path.Combine(pack,"pose.bundle"));Directory.Delete(pack);
    var samples=Path.Combine(root,"examples");Directory.CreateDirectory(samples);
    foreach(var name in new[]{"catpose","v-sign"})
    {
        File.WriteAllText(Path.Combine(samples,name),"UnityFS sample boundary");
        File.Copy(Path.Combine(AppContext.BaseDirectory,"examples",name+".action.json"),Path.Combine(samples,name+".action.json"));
    }
    Check(ActionRegistry.LoadPacks(samples,"samples")==0,"Sparse sidecars wait for asynchronous bundle metadata instead of guessing resource names");
    foreach(var pair in new[]{("catpose","CatPose"),("v-sign","V-sign")})
    {
        var sparse=UnityActionOverrides.Apply(new ActionDefinition{Id="Actions/"+pair.Item2,DisplayName=pair.Item2,Loop=true},UnityActionOverrides.Read(Path.Combine(samples,pair.Item1)));
        ActionRegistry.RegisterRuntime(sparse,source,samples,"samples");
    }
    var cat=ActionRegistry.Get("Actions/CatPose");var sign=ActionRegistry.Get("Actions/V-sign");
    Check(cat.Loop&&cat.PoseMission&&cat.Stats.EcstasyPerSecond==.1f,"Minimal CatPose config inherits looping, identity and native clip display name");
    Check(sign.Loop&&sign.PoseMission&&sign.Stats.CanStartPee==true,"Minimal V-sign config retains independent pee and pose flags");
    Check(ActionConfiguration.Parse("{\"stats\":{\"ecstasyPerSecond\":0.03},\"ecstasyPerSecond\":0.1}").Stats.EcstasyPerSecond==.1f,"Flat stat parameters override their legacy nested equivalent");
    string automaticManifest = Path.Combine(samples, "catpose.action.json");
    var defaults = new ActionDefinition { Id = "Actions/legacy", DisplayName = "Legacy", Loop = true };
    File.WriteAllText(automaticManifest, """{"author":"Legacy author","stateSpeed":1.2}""");
    var legacy = UnityActionOverrides.Apply(defaults, UnityActionOverrides.Read(Path.Combine(samples, "catpose")));
    Check(legacy.Loop && legacy.StateSpeed == 1.2f,
        "Automatic import keeps known settings alongside unknown legacy metadata");
    Check(Plugin.LogSource.Warnings.Any(line => line.Contains(automaticManifest) && line.Contains("field=author")),
        "Automatic import logs the unknown key and source file");
    foreach (var (configuration, detail) in new[]
    {
        ("""{"author":"legacy","stateSpeed":"fast"}""", "known field with wrong type"),
        ("""{"author":"legacy","stateSpeed":0}""", "known field outside the valid range"),
        ("""{"author":"legacy","loop":true,"Loop":false}""", "duplicate known field")
    })
    {
        File.WriteAllText(automaticManifest, configuration);
        Reject(() =>
        {
            var invalid = UnityActionOverrides.Apply(defaults, UnityActionOverrides.Read(Path.Combine(samples, "catpose")));
            ActionRegistry.RegisterRuntime(invalid, source, samples, "invalid");
        }, "Automatic import rejects " + detail);
    }
    ActionRegistry.UnregisterProvider("samples");
    foreach(var file in Directory.GetFiles(samples))File.Delete(file);Directory.Delete(samples);
    Console.WriteLine("PASS " + count + " assertions: runtime registration, audio paths, snapshots, invalid packs, native restrictions, provider cleanup");
}
finally { File.Delete(Path.Combine(root, "BGM.wav")); Directory.Delete(root); }

sealed class Source(float duration) : IActionSource
{
    public float Duration => duration;
    public IActionPose CreatePose(GameObject target, ActionDefinition action) => throw new NotSupportedException();
}
namespace UnityEngine { public sealed class GameObject {} public struct Vector3 { public float x,y,z; } }
namespace SFM.Actions
{
    public sealed class Logger
    {
        public List<string> Warnings { get; } = new();
        public void LogWarning(string message) => Warnings.Add(message);
    }
    public static class Plugin { public static Logger LogSource = new(); }
    public sealed class ActionDriver { public static ActionDriver Current; public void Request(string id) {} public void Stop(string reason) {} }
}
