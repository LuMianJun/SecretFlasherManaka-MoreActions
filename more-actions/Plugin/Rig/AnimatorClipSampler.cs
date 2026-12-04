using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SFM.Actions;

// Native Humanoid/Generic evaluation runs on a script-free, renderer-free
// proxy. Never assign a controller, Avatar or root-motion flag to the player.
internal sealed class AnimatorClipSampler : IDisposable
{
    readonly GameObject proxy;
    PlayableGraph graph;
    PlayableHandle playable;
    PlayableOutputHandle output;
    PlayableHandle[] clips;
    readonly Animator liveAnimator;
    SizeMixer[] sizeMixers;
    int selectedIndex;
    sealed class SizeMixer
    {
        internal PlayableHandle Mixer;
        internal readonly PlayableHandle[] Children = new PlayableHandle[3];
        internal readonly double[] Rates = new double[3];
        internal readonly bool[] ActiveInputs = new bool[3];
        internal double Small, Middle, Big;
        internal float SmallLength, BigLength;

        internal void SetWeight(int index, float weight, double previousTime)
        {
            // A zero-weight input may have stopped advancing. Rejoin it at
            // the current phase before evaluating the next graph step.
            if (weight > 0 && !ActiveInputs[index])
                PlayableHandle.SetTime_Injected(ref Children[index], previousTime * Rates[index]);
            ActiveInputs[index] = weight > 0;
            PlayableHandle.SetInputWeightFromIndex_Injected(ref Mixer, index, weight);
        }
    }
    Vector3 position;
    Quaternion rotation = Quaternion.identity;
    float previous;
    bool disposed;

    internal AnimatorClipSampler(GameObject proxy, Animator original, AnimationClip clip, bool genericWithoutAvatar = false,
        AnimationClip[] alternates = null, LoadedBreastSize[] sizeBlends = null)
    {
        this.proxy = proxy;
        liveAnimator = original;
        string phase = "avatar";
        try
        {
            if (!genericWithoutAvatar && (original == null || original.avatar == null || !original.avatar.isValid))
                throw new InvalidOperationException("Animator playback requires the player's valid Avatar");
            phase = "proxy animator";
            var animator = proxy.GetComponent<Animator>() ?? proxy.AddComponent<Animator>();
            animator.enabled = true;
            animator.avatar = genericWithoutAvatar ? null : original.avatar;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = !genericWithoutAvatar; // Only the private sampling object may move.
            animator.fireEvents = false; // EventRunner owns live sounds/lifecycle.
            proxy.SetActive(true);
            phase = "graph";
            PlayableGraph.Create_Injected("MoreActionsAnimatorSample", out graph);
            PlayableGraph.SetTimeUpdateMode_Injected(ref graph, DirectorUpdateMode.Manual);
            phase = "clip handle";
            // The generated Create helper calls a stripped value-type ctor.
            // Its native injected factory exists; keep the raw handle instead.
            if (sizeBlends != null || alternates is { Length: > 0 })
            {
                clips = new PlayableHandle[1 + (alternates?.Length ?? 0)];
                if (sizeBlends != null) sizeMixers = new SizeMixer[clips.Length];
                for (int i = 0; i < clips.Length; i++)
                {
                    var middle = i == 0 ? clip : alternates[i - 1];
                    if (sizeBlends?[i] is { } group)
                    {
                        var mixer = CreateSizeMixer(middle, group);
                        sizeMixers[i] = mixer;
                        clips[i] = mixer.Mixer;
                    }
                    else clips[i] = CreateClipHandle(middle);
                }
                playable = clips[0];
            }
            else playable = CreateClipHandle(clip);
            phase = "animation output";
            if (!AnimationPlayableGraphExtensions.InternalCreateAnimationOutput(ref graph, "Pose", out output))
                throw new InvalidOperationException("Native animation output creation failed");
            AnimationPlayableOutput.InternalSetTarget(ref output, animator);
            PlayableOutputHandle.SetSourcePlayable_Injected(ref output, ref playable, 0);
            PlayableOutputHandle.SetWeight_Injected(ref output, 1);
            PlayableGraph.Play_Injected(ref graph);
        }
        catch (Exception error)
        {
            try { Dispose(); } catch (Exception cleanup) { Plugin.LogSource?.LogWarning("ANIMATOR_SETUP_CLEANUP_FAILED " + cleanup.Message); }
            throw new InvalidOperationException("Animator setup failed at " + phase, error);
        }
    }

    PlayableHandle CreateClipHandle(AnimationClip clip)
    {
        PlayableHandle handle = default;
        if (!AnimationClipPlayable.CreateHandleInternal_Injected(ref graph, clip, ref handle))
            throw new InvalidOperationException("Native animation clip handle creation failed");
        AnimationClipPlayable.SetApplyFootIKInternal(ref handle, false);
        AnimationClipPlayable.SetApplyPlayableIKInternal(ref handle, false);
        AnimationClipPlayable.SetOverrideLoopTimeInternal(ref handle, true);
        AnimationClipPlayable.SetLoopTimeInternal(ref handle, false);
        PlayableHandle.SetDuration_Injected(ref handle, double.PositiveInfinity);
        return handle;
    }

    SizeMixer CreateSizeMixer(AnimationClip middle, LoadedBreastSize group)
    {
        var mixer = new SizeMixer
        {
            Small = group.SmallThreshold, Middle = group.MiddleThreshold, Big = group.BigThreshold,
            SmallLength = group.Small.length, BigLength = group.Big.length
        };
        if (!AnimationMixerPlayable.CreateHandleInternal_Injected(ref graph, ref mixer.Mixer))
            throw new InvalidOperationException("Native breast size mixer creation failed");
        PlayableHandle.SetInputCount_Injected(ref mixer.Mixer, 3);
        var inputs = new[] { group.Small, middle, group.Big };
        for (int i = 0; i < inputs.Length; i++)
        {
            ref var child = ref mixer.Children[i];
            child = CreateClipHandle(inputs[i]);
            mixer.Rates[i] = (double)inputs[i].length / middle.length;
            PlayableHandle.SetSpeed_Injected(ref child, mixer.Rates[i]);
            if (!PlayableGraph.ConnectInternal_Injected(ref graph, ref child, 0, ref mixer.Mixer, i))
                throw new InvalidOperationException("Cannot connect breast size clip " + inputs[i].name);
        }
        return mixer;
    }

    internal double CyclesPerSecond(float middleLength)
    {
        if (sizeMixers?[selectedIndex] is not { } mixer) return 1d / middleLength;
        BlendCycleTiming.Weights(liveAnimator.GetFloat("BreastSize"), mixer.Small, mixer.Middle, mixer.Big,
            out float small, out float big);
        return BlendCycleTiming.CyclesPerSecond(mixer.SmallLength, middleLength, mixer.BigLength, small, big);
    }

    void ResetTime()
    {
        PlayableHandle.SetTime_Injected(ref playable, 0);
        PlayableHandle.SetDone_Injected(ref playable, false);
        if (sizeMixers?[selectedIndex] is not { } mixer) return;
        for (int i = 0; i < mixer.Children.Length; i++)
        {
            PlayableHandle.SetTime_Injected(ref mixer.Children[i], 0);
            PlayableHandle.SetDone_Injected(ref mixer.Children[i], false);
        }
    }

    internal void SelectClip(int index)
    {
        selectedIndex = index;
        playable = clips[index];
        ResetTime();
        PlayableOutputHandle.SetSourcePlayable_Injected(ref output, ref playable, 0);
        previous = 0;
        position = Vector3.zero;
        rotation = Quaternion.identity;
    }

    internal void Sample(float seconds)
    {
        if (disposed) throw new ObjectDisposedException(nameof(AnimatorClipSampler));
        if (sizeMixers?[selectedIndex] is { } mixer)
        {
            BlendCycleTiming.Weights(liveAnimator.GetFloat("BreastSize"), mixer.Small, mixer.Middle, mixer.Big,
                out float small, out float big);
            mixer.SetWeight(0, small, previous);
            mixer.SetWeight(1, 1f - small - big, previous);
            mixer.SetWeight(2, big, previous);
        }
        proxy.transform.position = position;
        proxy.transform.rotation = rotation;
        if (seconds < previous)
        {
            ResetTime();
            PlayableGraph.Evaluate_Injected(ref graph, 0);
            proxy.transform.position = Vector3.zero;
            proxy.transform.rotation = Quaternion.identity;
            previous = 0;
        }
        PlayableGraph.Evaluate_Injected(ref graph, seconds - previous);
        previous = seconds;
        position = proxy.transform.position;
        rotation = proxy.transform.rotation;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (PlayableGraph.IsValid_Injected(ref graph)) PlayableGraph.Destroy_Injected(ref graph);
    }
}

internal sealed class AnimatorActionSource : IActionClipSource
{
    readonly float duration;
    public AnimationClip Clip { get; }
    internal string ClipName { get; }
    internal string RelativeBundle { get; }
    internal string Group { get; }
    readonly AnimationClip ikuClip;
    public float Duration => duration;
    internal AnimatorActionSource(AnimationClip clip,string relativeBundle="",AnimationClip ikuClip=null)
    {
        Clip=clip;ClipName=clip.name;RelativeBundle=relativeBundle;duration=Math.Max(clip.length,1f/30);
        this.ikuClip=ikuClip;
        var path=relativeBundle.Replace('\\','/');int slash=path.IndexOf('/');Group=slash<0?"Actions":path.Substring(0,slash);
    }
    public IActionPose CreatePose(GameObject target, ActionDefinition definition)
        => new ActionPose(target, new LoadedAction { Definition = definition, Clip = Clip, IkuClip = ikuClip }, true);
}
