using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace SFM.Actions;

internal static class ActionAssets
{
    internal sealed class Entry
    {
        internal ActionDefinition Definition;
        internal LoadedAction Assets;
        internal WaveAudio.Loader Wave;
        internal NativeAudioLoad NativeAudio;
        internal AudioPeakScan PeakScan;
        internal Exception Error;
        internal bool Ready;
        internal bool OwnsBundleAssets = true;
        internal long MaxUploadMs;
        internal long MaxWaveStepTicks;
        internal string WaveBackend;
        internal readonly Stopwatch Timer = Stopwatch.StartNew();
        internal void Dispose()
        {
            Wave?.Dispose(); Wave = null;
            NativeAudio?.Dispose(); NativeAudio = null;
            if (Assets?.Audio != null && (OwnsBundleAssets || !string.IsNullOrEmpty(Definition.AudioPath)))
                UnityEngine.Object.Destroy(Assets.Audio);
            if (OwnsBundleAssets && Assets != null)
            {
                if (Assets.Clip != null) NativeAnimationReplacements.Retire(Assets.Clip);
                if (Assets.AlternateClips != null)
                    foreach (var clip in Assets.AlternateClips) NativeAnimationReplacements.Retire(clip);
                if (Assets.SizeClips != null)
                    foreach (var clip in Assets.SizeClips) NativeAnimationReplacements.Retire(clip);
                if (Assets.IkuClip != null) NativeAnimationReplacements.Retire(Assets.IkuClip);
                if (Assets.PropAssets != null)
                    foreach (var asset in Assets.PropAssets) ReleasePropAsset(asset);
            }
            Assets = null;
        }
    }
    static readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    static int revision = -1;
    internal static int ReadyRevision { get; private set; }
    static string requested;

    internal static void ReleasePropAsset(UnityEngine.Object asset)
    {
        if (asset == null) return;
        if (asset is GameObject)
            asset.hideFlags &= ~HideFlags.DontUnloadUnusedAsset;
        else
            UnityEngine.Object.Destroy(asset);
    }
    internal static bool IsReadyForReload
    {
        get
        {
            Refresh();
            return entries.Values.All(entry => entry.Ready || entry.Error != null);
        }
    }

    static void Refresh()
    {
        if (revision == ActionRegistry.Revision) return;
        revision = ActionRegistry.Revision;
        foreach (var id in entries.Keys.ToArray())
            if (!ReferenceEquals(entries[id].Definition, ActionRegistry.Get(id))) { entries[id].Dispose(); entries.Remove(id); }
        foreach (var definition in ActionRegistry.GetAll())
            if (!entries.ContainsKey(definition.Id)) entries.Add(definition.Id, new Entry { Definition = definition });
    }

    internal static bool TryGet(ActionDefinition definition, out LoadedAction loaded)
    {
        Refresh();
        if (!entries.TryGetValue(definition.Id, out var entry) || !ReferenceEquals(entry.Definition, definition)) throw new ArgumentException("Action is no longer registered");
        if (entry.Error != null) throw new InvalidOperationException("Action assets could not be prepared: " + definition.Id, entry.Error);
        loaded = entry.Ready ? entry.Assets : null;
        if (!entry.Ready) requested = definition.Id;
        return entry.Ready;
    }

    // Runs during title/loading too. At most one decode/upload is advanced per
    // frame; a requested action takes priority over speculative preparation.
    internal static void Tick()
    {
        Refresh();
        Entry entry = requested != null && entries.TryGetValue(requested, out var priority) && !priority.Ready && priority.Error == null ? priority : null;
        entry ??= entries.Values.FirstOrDefault(e => !e.Ready && e.Error == null);
        if (entry == null) return;
        Step(entry);
    }

    internal static Entry Accept(Entry entry)
    {
        entries.TryGetValue(entry.Definition.Id, out var previous);
        entries[entry.Definition.Id] = entry;
        ReadyRevision++;
        return previous;
    }

    internal static void Step(Entry entry) => Step(entry, null, null);

    internal static void Step(Entry entry, AssetBundle sharedBundle, Action<UnityEngine.Object> retain)
    {
        try
        {
            var definition = entry.Definition;
            if (entry.Assets == null) entry.Assets = LoadBundleAssets(definition, sharedBundle, retain);
            if (!string.IsNullOrEmpty(definition.AudioPath) && entry.Assets.Audio == null)
            {
                if (NativeAudioLoad.IsMp3(definition.AudioPath))
                {
                    entry.NativeAudio ??= new NativeAudioLoad(definition.AudioPath, AudioType.MPEG);
                    if (!entry.NativeAudio.Step()) return;
                    entry.Assets.Audio = entry.NativeAudio.TakeClip();
                    entry.NativeAudio.Dispose(); entry.NativeAudio = null;
                }
                else
                {
                    long started = Stopwatch.GetTimestamp();
                    entry.Wave ??= new WaveAudio.Loader(definition.AudioPath);
                    bool ready = entry.Wave.Step();
                    entry.MaxWaveStepTicks = Math.Max(entry.MaxWaveStepTicks, Stopwatch.GetTimestamp() - started);
                    if (!ready) return;
                    entry.Assets.Audio = entry.Wave.TakeClip();
                    entry.WaveBackend = entry.Wave.Backend;
                    entry.MaxUploadMs = entry.Wave.MaxUploadMs;
                    if (entry.Wave.FallbackReason != null)
                        Plugin.LogSource.LogWarning("ACTION_WAV_NATIVE_FALLBACK id=" + definition.Id + " reason=" + entry.Wave.FallbackReason);
                    entry.Wave.Dispose(); entry.Wave = null;
                }
            }
            if (entry.Assets.Audio != null && entry.Assets.Audio.loadState == AudioDataLoadState.Failed) throw new Exception("Audio data failed to load");
            if (entry.Assets.Audio != null && entry.Assets.Audio.loadState != AudioDataLoadState.Loaded) return;
            if (entry.Assets.Audio != null)
            {
                var scan = entry.PeakScan ??= new AudioPeakScan();
                if (!scan.Step(entry.Assets.Audio)) return;
                entry.Assets.MusicTrim = MusicGain.Trim(scan.Peak);
                if (scan.Fallback != null)
                    Plugin.LogSource.LogWarning("ACTION_MUSIC_PEAK_FALLBACK id=" + definition.Id + " reason=" + scan.Fallback);
                Plugin.LogSource.LogInfo(FormattableString.Invariant(
                    $"ACTION_MUSIC_PEAK id={definition.Id} peak={scan.Peak:R} measured={scan.Fallback == null} trim={entry.Assets.MusicTrim:R}"));
                entry.PeakScan = null;
            }
            entry.Ready = true;
            if (entries.TryGetValue(definition.Id, out var live) && ReferenceEquals(live, entry))
            {
                ReadyRevision++;
                if (requested == definition.Id) requested = null;
            }
            var audio = entry.Assets.Audio;
            var format = audio == null ? "none" : string.IsNullOrEmpty(definition.AudioPath) ? "bundle" : NativeAudioLoad.IsMp3(definition.AudioPath) ? "mp3" : "wav";
            string waveTiming = entry.WaveBackend == null ? "" : FormattableString.Invariant(
                $" audioLoader={entry.WaveBackend} audioMainStepMaxMs={1000d * entry.MaxWaveStepTicks / Stopwatch.Frequency:F3} audioSamples={audio.samples} audioRate={audio.frequency} audioChannels={audio.channels}");
            Plugin.LogSource.LogInfo("ACTION_ASSETS_READY id=" + definition.Id + " motion=" + entry.Assets.Duration + " audio=" + (audio == null ? 0 : audio.length) + " prepareMs=" + entry.Timer.ElapsedMilliseconds + " uploadStepMaxMs=" + entry.MaxUploadMs + " audioFormat=" + format + waveTiming);
        }
        catch (Exception e)
        {
            entry.Dispose(); entry.Error = e;
            Plugin.LogSource.LogWarning("ACTION_ASSETS_FAILED id=" + entry.Definition.Id + " " + e);
        }
    }

    static LoadedAction LoadBundleAssets(ActionDefinition definition, AssetBundle shared, Action<UnityEngine.Object> retain)
    {
        AssetBundle bundle = shared; AnimationClip clip = null; AnimationClip iku = null; AudioClip audio = null;
        var alternatives = new List<AnimationClip>();
        var sizeClips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, UnityEngine.Object> propAssets = null;
        LoadedPropTrack[] propTracks = null;
        LoadedBreastSize[] sizeBlends = null;
        T Load<T>(string asset) where T : UnityEngine.Object
        {
            var value = bundle.LoadAsset<T>(asset);
            if (value != null) retain?.Invoke(value);
            return value;
        }
        try
        {
            if (definition.RuntimeSource == null)
            {
                bundle ??= AssetBundle.LoadFromFile(definition.BundlePath);
                if (bundle == null) throw new Exception("Cannot load action bundle");
                clip = Load<AnimationClip>(definition.ClipAsset);
                if (clip == null || !float.IsFinite(clip.length) || clip.length <= 0)
                    throw new Exception("Animation clip missing or empty");
                if (definition.Variants?.AlternateClips is { Length: > 0 } references)
                {
                    var names = bundle.GetAllAssetNames();
                    foreach (string reference in references)
                    {
                        var matches = names.Where(asset => ActionIkuAssets.Matches(asset, reference)).ToArray();
                        if (matches.Length != 1) throw new ArgumentException("Missing or ambiguous alternate clip: " + reference);
                        var alternate = Load<AnimationClip>(matches[0]);
                        if (alternate == null || alternate == clip || alternatives.Any(other => other == alternate))
                            throw new ArgumentException("Invalid or repeated alternate clip: " + reference);
                        alternatives.Add(alternate);
                        if (!float.IsFinite(alternate.length) || alternate.length <= 0 || alternate.legacy ||
                            alternate.isHumanMotion != clip.isHumanMotion)
                            throw new ArgumentException("Alternate clip must match the main clip's animation type: " + reference);
                        alternate.hideFlags = HideFlags.HideAndDontSave;
                    }
                }
                if (definition.Variants?.BreastSize is { Count: > 0 } sizes)
                {
                    if (!clip.isHumanMotion || clip.legacy)
                        throw new ArgumentException("Breast size blending requires Humanoid clips");
                    var names = bundle.GetAllAssetNames();
                    var slots = new[] { definition.ClipAsset }.Concat(definition.Variants.AlternateClips).ToArray();
                    sizeBlends = new LoadedBreastSize[slots.Length];
                    AnimationClip LoadSize(string reference)
                    {
                        var matches = names.Where(name => ActionIkuAssets.Matches(name, reference)).ToArray();
                        if (matches.Length != 1) throw new ArgumentException("Missing or ambiguous breastSize clip: " + reference);
                        if (sizeClips.TryGetValue(matches[0], out var cached)) return cached;
                        var child = Load<AnimationClip>(matches[0]);
                        if (child == null || child == clip || alternatives.Contains(child))
                            throw new ArgumentException("Invalid or repeated breastSize clip: " + reference);
                        sizeClips.Add(matches[0], child);
                        if (!child.isHumanMotion || child.legacy || !float.IsFinite(child.length) || child.length <= 0)
                            throw new ArgumentException("Invalid breastSize Humanoid clip: " + reference);
                        child.hideFlags = HideFlags.HideAndDontSave;
                        return child;
                    }
                    foreach (var (reference, size) in sizes)
                    {
                        int index = Array.FindIndex(slots, slot => string.Equals(reference, slot, StringComparison.OrdinalIgnoreCase));
                        var small = LoadSize(size.SmallClip);
                        var big = LoadSize(size.BigClip);
                        if (small == big) throw new ArgumentException("Small and big must use distinct clips: " + reference);
                        sizeBlends[index] = new LoadedBreastSize(small, big, size.Thresholds[0], size.Thresholds[1], size.Thresholds[2]);
                    }
                }
                if (definition.ResolvedIkuClipAsset != null)
                {
                    iku = ActionIkuAssets.Load(bundle, new[] { definition.ResolvedIkuClipAsset },
                        definition.ResolvedIkuClipAsset, definition.Id, out _);
                    if (iku != null) { retain?.Invoke(iku); iku.hideFlags = HideFlags.HideAndDontSave; }
                    else if (shared != null) throw new InvalidOperationException("IKU clip could not be loaded");
                }
                if (definition.PropTracks.Length > 0)
                {
                    propAssets = new Dictionary<string, UnityEngine.Object>(StringComparer.OrdinalIgnoreCase);
                    var names = bundle.GetAllAssetNames();
                    T LoadProp<T>(string reference) where T : UnityEngine.Object
                    {
                        var matches = names.Where(path => ActionIkuAssets.Matches(path, reference)).ToArray();
                        if (matches.Length != 1)
                            throw new ArgumentException("Missing or ambiguous prop asset: " + reference);
                        if (!propAssets.TryGetValue(matches[0], out var asset))
                        {
                            asset = Load<T>(matches[0]);
                            if (asset is AnimationClip animation &&
                                (animation == clip || animation == iku || alternatives.Contains(animation) || sizeClips.ContainsValue(animation)))
                                throw new ArgumentException("A prop clip must be separate from the body clips: " + reference);
                            if (asset != null)
                            {
                                // Unity cannot see these references in the BepInEx
                                // host when it collects unused assets on scene load.
                                propAssets.Add(matches[0], asset);
                                asset.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                            }
                        }
                        if (asset is T typed && typed != null) return typed;
                        throw new ArgumentException("Invalid prop asset type: " + reference);
                    }
                    propTracks = new LoadedPropTrack[definition.PropTracks.Length];
                    for (int i = 0; i < propTracks.Length; i++)
                    {
                        var track = definition.PropTracks[i];
                        var prefab = LoadProp<GameObject>(track.PrefabAsset);
                        var motion = track.ClipAsset == null ? null : LoadProp<AnimationClip>(track.ClipAsset);
                        var metadata = motion == null ? default : PropClipMetadata.Read(motion);
                        if (motion != null)
                        {
                            string details = FormattableString.Invariant(
                                $"asset={track.ClipAsset} clip={motion.name} seconds={metadata.Duration:R} human={metadata.Human} legacy={metadata.Legacy}");
                            if (metadata.Human || !float.IsFinite(metadata.Duration) || metadata.Duration <= 0)
                                throw new ArgumentException("Invalid prop clip: " + details);
                            Plugin.LogSource.LogInfo("ACTION_PROP_CLIP_READY id=" + definition.Id + " " + details);
                        }
                        propTracks[i] = new LoadedPropTrack(prefab, motion, track.BonePath,
                            metadata.Legacy, metadata.Duration, track.ShowInBodyCamera, track.ShowInFaceCamera);
                    }
                }
            }
            if (!string.IsNullOrEmpty(definition.AudioAsset))
            {
                audio = Load<AudioClip>(definition.AudioAsset);
                if (audio == null || !float.IsFinite(audio.length) || audio.length <= 0)
                    throw new Exception("Audio clip missing or empty");
                if (audio.loadState != AudioDataLoadState.Loaded && !audio.LoadAudioData()) throw new Exception("Audio data failed to load");
            }
            if (clip != null) clip.hideFlags = HideFlags.HideAndDontSave;
            if (audio != null) audio.hideFlags = HideFlags.HideAndDontSave;
            return new LoadedAction { Definition = definition, Clip = clip, IkuClip = iku, Audio = audio,
                SizeBlends = sizeBlends, SizeClips = sizeClips.Values.ToArray(), PropTracks = propTracks,
                PropAssets = propAssets?.Values.ToArray(),
                AlternateClips = alternatives.Count == 0 ? null : alternatives.ToArray() };
        }
        catch
        {
            if (shared != null) throw;
            if (audio != null) UnityEngine.Object.Destroy(audio);
            if (clip != null) UnityEngine.Object.Destroy(clip);
            if (iku != null) UnityEngine.Object.Destroy(iku);
            foreach (var child in sizeClips.Values) UnityEngine.Object.Destroy(child);
            foreach (var alternate in alternatives) UnityEngine.Object.Destroy(alternate);
            if (propAssets != null)
                foreach (var asset in propAssets.Values) ReleasePropAsset(asset);
            throw;
        }
        finally { if (bundle != null && shared == null) bundle.Unload(false); }
    }

    internal static void Clear()
    {
        foreach (var entry in entries.Values) entry.Dispose(); entries.Clear(); revision = -1; requested = null;
    }
}
