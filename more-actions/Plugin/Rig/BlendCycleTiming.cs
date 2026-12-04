using System;

namespace SFM.Actions;

// A native 1D BlendTree interpolates child durations before applying state speed.
internal static class BlendCycleTiming
{
    internal static void Weights(float value, double small, double middle, double big,
        out float smallWeight, out float bigWeight)
    {
        smallWeight = (float)Math.Clamp((middle - value) / (middle - small), 0d, 1d);
        bigWeight = (float)Math.Clamp((value - middle) / (big - middle), 0d, 1d);
    }

    internal static double CyclesPerSecond(double smallLength, double middleLength, double bigLength,
        float smallWeight, float bigWeight)
    {
        double seconds = smallWeight * smallLength + (1d - smallWeight - bigWeight) * middleLength
            + bigWeight * bigLength;
        return 1d / seconds;
    }
}
