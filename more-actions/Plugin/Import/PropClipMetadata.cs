using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace SFM.Actions;

internal static class PropClipMetadata
{
    // Unity returns native bool in one byte. The generated Motion bindings
    // marshal a Win32 BOOL and can read garbage above the actual return byte.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate byte MotionFlag(IntPtr motion);

    static readonly MotionFlag isHumanMotion = IL2CPP.ResolveICall<MotionFlag>("UnityEngine.Motion::get_isHumanMotion");
    static readonly MotionFlag isLegacy = IL2CPP.ResolveICall<MotionFlag>("UnityEngine.Motion::get_legacy");

    internal static (bool Human, bool Legacy, float Duration) Read(AnimationClip clip)
    {
        var pointer = IL2CPP.Il2CppObjectBaseToPtrNotNull(clip);
        return (isHumanMotion(pointer) != 0, isLegacy(pointer) != 0, clip.length);
    }
}
