using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SFM.Actions;
using UnityEngine;

namespace SFM.Mmd;

public sealed class MmdPackPreparation : MonoBehaviour
{
    public MmdPackPreparation(IntPtr pointer) : base(pointer) { }
    sealed record Result(RuntimeVmdSource Source, Exception FaceError, Exception LipError, CameraPack Camera, Exception CameraError,
        string CameraWarning, MmdLyricTrack Lyrics, Exception LyricsError, long ParseMs);
    sealed record Job(MmdActionPack Pack, Task<Result> Task, ActionReloadFiles Files);
    readonly List<Job> jobs = new();
    static readonly Dictionary<string, MmdLyricTrack> lyrics = new(StringComparer.Ordinal);
    static readonly SemaphoreSlim gate = new(1);
    int completed, registered;
    bool announced;
    internal static MmdLyricTrack GetLyrics(string id) => lyrics.TryGetValue(id, out var track) ? track : null;
    internal static MmdMotion ReadFace(string directory, string json)
        => ReadMorphFile(directory, json, "faceVmdFile", "face.vmd", false);
    internal static MmdMotion ReadLip(string directory, string json)
        => ReadMorphFile(directory, json, "lipVmdFile", "lip.vmd", true);
    static MmdMotion ReadMorphFile(string directory, string json, string field, string defaultName, bool mouthOnly)
    {
        using var document = JsonDocument.Parse(json);
        string path = MmdActionPacks.OptionalFile(directory, document.RootElement, field, defaultName);
        if (path == null) return null;
        var motion = MmdMotion.Read(path);
        if (mouthOnly)
            foreach (string name in motion.morphs.Keys.Where(name => !MmdMorphBindings.IsMouthMorph(name)).ToArray())
                motion.morphs.Remove(name);
        if (motion.morphs.Count == 0) throw new InvalidDataException(mouthOnly
            ? "Lip VMD contains no supported mouth tracks" : "Face VMD contains no expression tracks");
        // Only morphs are retained. Bone/IK/camera data never drives the actor.
        motion.tracks.Clear();
        return motion;
    }
    internal int Configure(string directory)
    {
        ActionReload.AddProvider(() => announced, previous => Scan(directory));
        foreach (var folder in MmdActionPacks.FindFolders(directory))
        {
            try
            {
                var pack = MmdActionPacks.Read(folder);
                ActionReloadFiles files = null;
                try { files = GetFiles(pack); }
                catch (Exception error) { global::Plugin.LogSource.LogWarning("MMD_RELOAD_BASELINE_REJECTED folder=" + folder + " " + error.Message); }
                jobs.Add(new Job(pack, ReadPack(pack), files));
            }
            catch (Exception e) { global::Plugin.LogSource.LogWarning("MMD_PACK_REJECTED folder=" + folder + " reason=" + e.Message); }
        }
        return jobs.Count;
    }

    static Task<Result> ReadPack(MmdActionPack pack)
        => Task.Run(async () =>
        {
            await gate.WaitAsync().ConfigureAwait(false);
            try
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                MmdMotion face = null; Exception faceError = null;
                try { face = ReadFace(pack.Directory, pack.Json); } catch (Exception e) { faceError = e; }
                MmdMotion lip = null; Exception lipError = null;
                try { lip = ReadLip(pack.Directory, pack.Json); } catch (Exception e) { lipError = e; }
                var source = new RuntimeVmdSource(pack.MotionPath, pack.ReferencePose, face, lip)
                {
                    DisableLegIK = pack.DisableLegIK
                };
                CameraPack camera = null; Exception cameraError = null; string cameraWarning = null;
                try { camera = MmdCameraPacks.Read(pack.Directory, pack.Json, message => cameraWarning = message); } catch (Exception e) { cameraError = e; }
                MmdLyricTrack lyrics = null; Exception lyricsError = null;
                if (!string.IsNullOrEmpty(pack.Action.AudioFile))
                {
                    try { lyrics = MmdLyricTrack.Read(pack.Directory, pack.Json); } catch (Exception e) { lyricsError = e; }
                }
                return new Result(source, faceError, lipError, camera, cameraError, cameraWarning, lyrics, lyricsError, timer.ElapsedMilliseconds);
            }
            finally { gate.Release(); }
        });

    static string Key(string folder) => "mmd:" + folder;
    static string Manifest(string folder) => Path.Combine(folder, "action.json");
    static bool Absent(string folder) => !File.Exists(Manifest(folder)) && !File.Exists(Path.Combine(folder, "motion.vmd"));

    static ActionReloadFiles GetFiles(MmdActionPack pack)
    {
        using var document = JsonDocument.Parse(pack.Json);
        var root = document.RootElement;
        string Optional(JsonElement options, string name, string fallback)
        {
            if (!MmdActionPacks.TryField(options, name, out var field)) return fallback;
            if (field.ValueKind != JsonValueKind.String) return fallback; // The strict reload parser reports this.
            return field.GetString();
        }
        string Asset(string file) => string.IsNullOrEmpty(file) ? null : ActionReloadFiles.Relative(pack.Directory, file);

        string camera = "camera.vmd";
        if (MmdActionPacks.TryField(root, "camera", out var settings) && settings.ValueKind == JsonValueKind.Object)
            camera = Optional(settings, "vmdFile", camera);
        camera = Optional(root, "cameraVmdFile", camera);
        var paths = new[]
        {
            pack.MotionPath, Asset(pack.Action.AudioFile), Asset(Optional(root, "faceVmdFile", "face.vmd")),
            Asset(Optional(root, "lipVmdFile", "lip.vmd")), Asset(camera),
            Asset(Optional(root, "lyricsFile", "lyrics.lrc"))
        };
        return ActionReloadFiles.Capture(new[] { Manifest(pack.Directory) }
            .Concat(ActionReloadFiles.Expression(pack.Directory, pack.Action)), paths);
    }

    static IReadOnlyList<ActionReloadCandidate> Scan(string directory)
    {
        // Avoid Directory.Exists masking access errors and turning them into deletions.
        try { _ = File.GetAttributes(directory); }
        catch (DirectoryNotFoundException) { return Array.Empty<ActionReloadCandidate>(); }
        catch (FileNotFoundException) { return Array.Empty<ActionReloadCandidate>(); }
        var candidates = new List<ActionReloadCandidate>();
        foreach (var folder in MmdActionPacks.FindFolders(directory))
        {
            try
            {
                var manifest = new[] { Manifest(folder) };
                var before = ActionReloadFiles.Capture(manifest, Array.Empty<string>());
                var pack = MmdActionPacks.Read(folder);
                var files = GetFiles(pack);
                before.VerifyUnchanged();
                candidates.Add(new ActionReloadCandidate(Key(folder), files, manifest, stage => Stage(pack, stage),
                    StillAbsent: () => Absent(folder)));
            }
            catch (Exception error) { candidates.Add(new ActionReloadCandidate(Key(folder), null, null, null, error)); }
        }
        return candidates;
    }

    static IEnumerator<bool> Stage(MmdActionPack pack, StagedActionPack stage)
    {
        var task = ReadPack(pack);
        while (!task.IsCompleted) yield return true;
        var result = task.GetAwaiter().GetResult();
        var error = result.FaceError ?? result.LipError ?? result.CameraError ?? result.LyricsError;
        if (error != null) throw error;
        var definition = ActionRegistry.PrepareDefinition(pack.Action, pack.Directory, global::Plugin.Guid, result.Source, true);
        var entry = new ActionAssets.Entry { Definition = definition };
        stage.Entries.Add(entry);
        while (!entry.Ready)
        {
            ActionAssets.Step(entry);
            if (entry.Error != null) throw entry.Error;
            yield return true;
        }
        stage.Remove = () => RemoveMetadata(definition.Id);
        stage.Publish = () =>
        {
            MmdCameraPacks.Replace(definition.Id, result.Camera);
            if (result.Lyrics == null) lyrics.Remove(definition.Id);
            else lyrics[definition.Id] = result.Lyrics;
        };
    }

    static void RemoveMetadata(string id)
    {
        MmdCameraPacks.Remove(id);
        lyrics.Remove(id);
    }
    public void Update()
    {
        // Never wait for decoding here; publish at most one pack per frame.
        if (completed < jobs.Count)
        {
            var job = jobs[completed];
            if (!job.Task.IsCompleted) return;
            completed++;
            try
            {
                var result = job.Task.GetAwaiter().GetResult();
                ActionRegistry.RegisterRuntime(job.Pack.Action, result.Source, job.Pack.Directory, global::Plugin.Guid); registered++;
                MmdCameraPacks.RegisterLoaded(job.Pack.Action.Id, result.Camera);
                if (result.Lyrics != null)
                {
                    lyrics[job.Pack.Action.Id] = result.Lyrics;
                    global::Plugin.LogSource.LogInfo("MMD_LYRICS_READY id=" + job.Pack.Action.Id + " cues=" + result.Lyrics.Count);
                }
                else lyrics.Remove(job.Pack.Action.Id);
                var files = job.Files;
                try { files?.VerifyUnchanged(); }
                catch (Exception error)
                {
                    files = null;
                    global::Plugin.LogSource.LogWarning("MMD_RELOAD_BASELINE_CHANGED folder=" + job.Pack.Directory + " " + error.Message);
                }
                string id = job.Pack.Action.Id;
                ActionReload.Track(new LoadedActionPack(Key(job.Pack.Directory), files,
                    new[] { Manifest(job.Pack.Directory) }, new[] { ActionRegistry.Get(id) }, () => RemoveMetadata(id), null,
                    () => Absent(job.Pack.Directory)));
                global::Plugin.LogSource.LogInfo("MMD_VMD_READY id=" + job.Pack.Action.Id + " seconds=" + result.Source.Duration + " tracks=" + result.Source.RetainedTracks + " ignoredTracks=" + result.Source.IgnoredTracks + " parseMs=" + result.ParseMs + " skeleton=" + result.Source.SkeletonKey);
                if (result.FaceError != null) global::Plugin.LogSource.LogWarning("MMD_FACE_REJECTED id=" + job.Pack.Action.Id + " fallback=motion reason=" + result.FaceError.Message);
                if (result.LipError != null) global::Plugin.LogSource.LogWarning("MMD_LIP_REJECTED id=" + job.Pack.Action.Id + " fallback=previous reason=" + result.LipError.Message);
                if (result.CameraWarning != null) global::Plugin.LogSource.LogWarning("MMD_CAMERA_FILE_OVERRIDE id=" + job.Pack.Action.Id + " reason=" + result.CameraWarning);
                if (result.CameraError != null) global::Plugin.LogSource.LogWarning("MMD_CAMERA_PACK_REJECTED id=" + job.Pack.Action.Id + " reason=" + result.CameraError.Message);
                if (result.LyricsError != null) global::Plugin.LogSource.LogWarning("MMD_LYRICS_REJECTED id=" + job.Pack.Action.Id + " reason=" + result.LyricsError.Message);
            }
            catch (Exception e) { global::Plugin.LogSource.LogWarning("MMD_PACK_REJECTED folder=" + job.Pack.Directory + " " + e); }
        }
        if (!announced && completed == jobs.Count)
        {
            announced = true;
            global::Plugin.LogSource.LogInfo("MMD_ACTIONS_READY version=" + global::Plugin.Version + " packs=" + registered + " directVmd=true asyncPreparation=true");
        }
    }
}
