using System;

namespace SFM.Actions;

internal static class MusicGain
{
    // Master and Bgm each reach +6 dB at 100. Leave 1 dB sample headroom
    // there. The trim is constant per clip, independent of all user sliders.
    const float MaxGameGain = 3.9810717f;
    const float Ceiling = .89125094f;
    internal static float Trim(float peak) => peak <= Ceiling / MaxGameGain ? 1f : Ceiling / MaxGameGain / peak;

    internal static float Direct(float level, float master, float bgm)
        => Math.Clamp(level * MaxGameGain * Math.Clamp(master / 100f, 0f, 1f)
            * Math.Clamp(bgm / 100f, 0f, 1f), 0f, 1f);
}
