using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using ExposureUnnoticed2.Scripts.InGame;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SFM.Actions;

// Each extra renderer is a child of the original animated node, so both
// cameras see the same prop pose and animation sample.
internal sealed class ActionPropCameraViews : IDisposable
{
    sealed record Visual(Renderer Source, Renderer Copy, SkinnedMeshRenderer Skin, SkinnedMeshRenderer SkinCopy, int Shapes);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate byte ReadRendererFlag(IntPtr renderer);

    // This generated getter uses Win32 BOOL. Unity returns a one-byte bool.
    static readonly ReadRendererFlag forceRenderingOff =
        IL2CPP.ResolveICall<ReadRendererFlag>("UnityEngine.Renderer::get_forceRenderingOff");

    readonly string actionId;
    readonly List<(Camera Camera, string Kind, int Layer)> masks = new();
    readonly List<GameObject> objects = new();
    readonly List<Visual> visuals = new();
    ActionPropCameraViews(string actionId) => this.actionId = actionId;

    internal static ActionPropCameraViews Open(string actionId, IEnumerable<(GameObject Model, LoadedPropTrack Track)> models)
    {
        var view = new ActionPropCameraViews(actionId);
        try
        {
            var body = InGameManager.Instance?.InGameReferencer?.BodyCameraObject?.GetComponent<Camera>();
            var face = PlayerController.Instance?.faceCameraController?.camera;
            int bodyMask = body != null ? body.cullingMask : 0;
            int faceMask = face != null ? face.cullingMask : 0;
            // Gather original renderers before attaching any children. Both
            // cameras can share one copy if their visibility requests match.
            var groups = new Dictionary<(bool Body, bool Face), List<Renderer>>();
            foreach (var (model, track) in models)
            {
                if (!track.ShowInBodyCamera && !track.ShowInFaceCamera) continue;
                if (track.ShowInBodyCamera && body == null)
                    Plugin.LogSource.LogWarning($"ACTION_PROP_BODY_CAMERA_UNAVAILABLE id={actionId} model={model.name}");
                if (track.ShowInFaceCamera && face == null)
                    Plugin.LogSource.LogWarning($"ACTION_PROP_FACE_CAMERA_UNAVAILABLE id={actionId} model={model.name}");
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer == null) continue;
                    int sourceBit = 1 << renderer.gameObject.layer;
                    bool needsBody = track.ShowInBodyCamera && body != null && (bodyMask & sourceBit) == 0;
                    bool needsFace = track.ShowInFaceCamera && face != null && (faceMask & sourceBit) == 0;
                    if (!needsBody && !needsFace) continue;
                    var key = (needsBody, needsFace);
                    if (!groups.TryGetValue(key, out var sources))
                        groups.Add(key, sources = new List<Renderer>());
                    sources.Add(renderer);
                }
            }
            if (groups.Count == 0) return null;
            int occupied = bodyMask | faceMask;
            foreach (var current in Object.FindObjectsOfType<Camera>())
                if (current != null) occupied |= current.cullingMask;
            foreach (var renderer in Object.FindObjectsOfType<Renderer>(true))
                if (renderer != null) occupied |= 1 << renderer.gameObject.layer;
            foreach (var (key, sources) in groups)
            {
                int layer = 29;
                while (layer <= 31 && (occupied & (1 << layer)) != 0) layer++;
                if (layer > 31) throw new InvalidOperationException("No exclusive prop render layer is available.");
                int previous = view.visuals.Count;
                foreach (var renderer in sources) view.Add(renderer, layer);
                int copies = view.visuals.Count - previous;
                if (copies == 0) throw new InvalidOperationException("Opted-in props have no supported mesh renderers.");
                occupied |= 1 << layer;
                if (key.Body) view.Include(body, "BODY", layer, copies);
                if (key.Face) view.Include(face, "FACE", layer, copies);
            }
            return view;
        }
        catch (Exception error)
        {
            view.Dispose();
            Plugin.LogSource.LogWarning($"ACTION_PROP_CAMERA_UNAVAILABLE id={actionId} {error.Message}");
            return null;
        }
    }

    void Include(Camera camera, string kind, int layer, int copies)
    {
        int bit = 1 << layer;
        if ((camera.cullingMask & bit) != 0) return;
        masks.Add((camera, kind, layer));
        camera.cullingMask |= bit;
        Plugin.LogSource.LogInfo($"ACTION_PROP_{kind}_CAMERA_READY id={actionId} camera={camera.name} copies={copies} layer={layer}");
    }

    void Add(Renderer renderer, int layer)
    {
        if (renderer.TryCast<MeshRenderer>() is { } meshRenderer)
        {
            var mesh = meshRenderer.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) return;
            var node = NewChild(renderer, layer);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var copy = node.AddComponent<MeshRenderer>();
            MirrorAppearance(renderer, copy);
            visuals.Add(new Visual(renderer, copy, null, null, 0));
            return;
        }
        var skin = renderer.TryCast<SkinnedMeshRenderer>();
        if (skin == null || skin.sharedMesh == null) return;
        var skinnedCopy = NewChild(renderer, layer).AddComponent<SkinnedMeshRenderer>();
        skinnedCopy.sharedMesh = skin.sharedMesh;
        skinnedCopy.bones = skin.bones;
        skinnedCopy.rootBone = skin.rootBone;
        skinnedCopy.localBounds = skin.localBounds;
        skinnedCopy.updateWhenOffscreen = true;
        MirrorAppearance(skin, skinnedCopy);
        visuals.Add(new Visual(skin, skinnedCopy, skin, skinnedCopy, skin.sharedMesh.blendShapeCount));
    }

    GameObject NewChild(Renderer source, int layer)
    {
        var child = new GameObject("More Actions camera prop") { layer = layer };
        objects.Add(child);
        child.SetActive(false);
        child.transform.SetParent(source.transform, false);
        return child;
    }

    static void MirrorAppearance(Renderer source, Renderer copy)
    {
        copy.sharedMaterials = source.sharedMaterials;
        copy.shadowCastingMode = ShadowCastingMode.Off;
        copy.receiveShadows = false;
        copy.enabled = false;
        copy.gameObject.SetActive(true);
    }

    internal void Sync()
    {
        foreach (var visual in visuals)
        {
            if (visual.Copy == null) continue;
            bool visible = visual.Source != null && visual.Source.enabled &&
                forceRenderingOff(visual.Source.Pointer) == 0;
            visual.Copy.enabled = visible;
            if (visible)
                for (int shape = 0; shape < visual.Shapes; shape++)
                    visual.SkinCopy.SetBlendShapeWeight(shape, visual.Skin.GetBlendShapeWeight(shape));
        }
    }

    public void Dispose()
    {
        try
        {
            foreach (var item in objects)
            {
                if (item == null) continue;
                item.SetActive(false);
                Object.Destroy(item);
            }
            objects.Clear();
            visuals.Clear();
        }
        finally
        {
            foreach (var (camera, kind, layer) in masks)
            {
                try
                {
                    if (camera != null) camera.cullingMask &= ~(1 << layer);
                    Plugin.LogSource.LogInfo($"ACTION_PROP_{kind}_CAMERA_RELEASED id={actionId} layer={layer}");
                }
                catch (Exception error)
                {
                    Plugin.LogSource.LogWarning($"ACTION_PROP_{kind}_CAMERA_RELEASE_FAILED id={actionId} {error.Message}");
                }
            }
            masks.Clear();
        }
    }
}
