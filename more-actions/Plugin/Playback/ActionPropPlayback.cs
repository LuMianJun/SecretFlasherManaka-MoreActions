using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SFM.Actions;

internal sealed class ActionPropPlayback : IDisposable
{
    sealed record Instance(GameObject Model, Transform Pivot, Transform Bone, LoadedPropTrack Track);

    readonly string actionId;
    readonly GameObject root;
    readonly Instance[] instances;
    ActionPropCameraViews cameraViews;
    bool sampled;

    internal ActionPropPlayback(string actionId, LoadedPropTrack[] tracks, Transform actor)
    {
        this.actionId = actionId;
        root = new GameObject("More Actions props");
        root.SetActive(false);
        root.transform.SetPositionAndRotation(actor.position, actor.rotation);
        instances = new Instance[tracks.Length];
        Object unparented = null;
        try
        {
            var bones = Array.Exists(tracks, track => track.BonePath != null)
                ? MotionSkeleton.ResolveBones(actor) : null;
            for (int i = 0; i < tracks.Length; i++)
            {
                var track = tracks[i];
                if (track.Prefab == null)
                    throw new InvalidOperationException("Preloaded prop prefab was unloaded before playback: track " + (i + 1));
                if (track.Clip is not null && track.Clip == null)
                    throw new InvalidOperationException("Preloaded prop clip was unloaded before playback: track " + (i + 1));
                Transform bone = null;
                if (track.BonePath != null && (!bones.TryGetValue(track.BonePath, out bone) || bone == null))
                    throw new InvalidOperationException("Prop anchor not found: " + track.BonePath);
                var pivot = new GameObject("Prop " + (i + 1)).transform;
                pivot.SetParent(root.transform, false);
                // The game's Instantiate-with-parent wrapper fails here. Use the
                // native clone entry also used by Instantiate(original).
                unparented = Object.Internal_CloneSingle(track.Prefab);
                var model = unparented?.TryCast<GameObject>();
                if (model == null)
                    throw new InvalidOperationException("Cannot instantiate prop prefab: " + track.Prefab.name);
                model.transform.SetParent(pivot, false);
                unparented = null;
                if (track.Clip != null && !track.Legacy)
                {
                    var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
                    animator.runtimeAnimatorController = null;
                    animator.applyRootMotion = false;
                    animator.fireEvents = false;
                    animator.enabled = true;
                }
                instances[i] = new Instance(model, pivot, bone, track);
            }
            if (Array.Exists(tracks, track => track.ShowInBodyCamera || track.ShowInFaceCamera))
                cameraViews = ActionPropCameraViews.Open(actionId,
                    instances.Select(instance => (instance.Model, instance.Track)));
        }
        catch
        {
            if (unparented != null) Object.Destroy(unparented);
            Dispose();
            throw;
        }
    }

    internal void Apply(float time)
    {
        UpdateAnchors();
        if (!sampled) root.SetActive(true);
        foreach (var instance in instances)
        {
            if (instance.Track.Clip != null)
                AnimationClip.SampleAnimation(instance.Model, instance.Track.Clip,
                    Mathf.Min(time, instance.Track.Duration), WrapMode.ClampForever);
        }
        SyncCameraViews();
        if (!sampled)
        {
            sampled = true;
            Plugin.LogSource.LogInfo(FormattableString.Invariant(
                $"ACTION_PROP_FIRST_SAMPLE id={actionId} tracks={instances.Length} seconds={time:F6}"));
        }
    }

    internal void UpdateAnchors()
    {
        foreach (var instance in instances)
            if (instance.Bone != null)
                instance.Pivot.SetPositionAndRotation(instance.Bone.position, instance.Bone.rotation);
    }

    internal void SyncCameraViews()
    {
        if (cameraViews == null) return;
        try { cameraViews.Sync(); }
        catch (Exception error)
        {
            Plugin.LogSource.LogWarning($"ACTION_PROP_CAMERA_SYNC_FAILED id={actionId} {error.Message}");
            cameraViews.Dispose();
            cameraViews = null;
        }
    }

    public void Dispose()
    {
        try { cameraViews?.Dispose(); }
        finally
        {
            cameraViews = null;
            if (root != null)
            {
                root.SetActive(false);
                Object.Destroy(root);
                if (sampled)
                    Plugin.LogSource.LogInfo($"ACTION_PROP_TRACKS_STOPPED id={actionId} tracks={instances.Length}");
            }
        }
    }
}
