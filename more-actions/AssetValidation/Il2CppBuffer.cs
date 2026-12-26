namespace Il2CppInterop.Runtime.InteropTypes.Arrays;
public sealed class Il2CppStructArray<T>(int count) where T : struct
{
    readonly T[] data = new T[count];
    public int Length => data.Length;
    public Span<T> AsSpan() => data;
}
