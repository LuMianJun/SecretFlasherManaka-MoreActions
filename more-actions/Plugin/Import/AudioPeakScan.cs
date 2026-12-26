using System;
using System.Diagnostics;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace SFM.Actions;

// Unity's clip APIs are main-thread only. Both startup and incremental reload
// use this reader, borrowing one small buffer for the duration of each Step.
internal sealed class AudioPeakScan
{
    const int BlockSamples = 131072;
    static Il2CppStructArray<float> scratch;
    int nextFrame;
    float peak;
    internal string Fallback { get; private set; }
    internal float Peak => peak;

    internal bool Step(AudioClip clip)
    {
        try
        {
            int frames = clip.samples, channels = clip.channels;
            if (frames <= 0 || channels <= 0 || channels > BlockSamples) return Unreadable("invalid format");
            if (clip.loadType != AudioClipLoadType.DecompressOnLoad) return Unreadable("not decompressed");
            int block = Math.Min(frames, BlockSamples / channels);
            int count = block * channels;
            if (scratch == null || scratch.Length != count) scratch = new Il2CppStructArray<float>(count);
            var buffer = scratch;
            long start = Stopwatch.GetTimestamp();
            for (int n = 0; n < 4; n++)
            {
                // Offsets are in frames, buffer length is interleaved samples.
                // Overlap the tail so no read relies on Unity wrapping at EOF.
                int offset = Math.Min(nextFrame, frames - block);
                if (!clip.GetData(buffer, offset)) return Unreadable("GetData returned false");
                var samples = buffer.AsSpan();
                for (int i = 0; i < samples.Length; i++)
                {
                    float value = Math.Abs(samples[i]);
                    if (!float.IsFinite(value)) return Unreadable("non-finite sample");
                    if (value > peak) peak = value;
                }
                GC.KeepAlive(buffer);
                nextFrame = offset + block;
                if (nextFrame >= frames) return true;
                if (Stopwatch.GetTimestamp() - start >= Stopwatch.Frequency / 500) break;
            }
            return false;
        }
        catch (Exception e) { return Unreadable(e.GetType().Name + ": " + e.Message); }
    }

    bool Unreadable(string reason)
    {
        Fallback = reason;
        // Unknown compressed peaks: reserve an additional 3 dB for decoder overshoot.
        peak = 1.4125376f;
        return true;
    }
}
