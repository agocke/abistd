using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

public static unsafe class Callee
{
    [UnmanagedCallersOnly(EntryPoint = "dirty_false", CallConvs = [typeof(CallConvCdecl)])]
    private static uint DirtyFalse() => 0xABCDEF00;

    [UnmanagedCallersOnly(EntryPoint = "negate", CallConvs = [typeof(CallConvCdecl)])]
    private static byte Negate(byte value) => value == 0 ? (byte)1 : (byte)0;

    [UnmanagedCallersOnly(EntryPoint = "reverse_line", CallConvs = [typeof(CallConvCdecl)])]
    private static Line ReverseLine(Line l) => new() { a = l.b, b = l.a };

    [UnmanagedCallersOnly(EntryPoint = "bump_small", CallConvs = [typeof(CallConvCdecl)])]
    private static Small BumpSmall(Small s) => new() { id = s.id + 1, weight = s.weight + 1 };

    [UnmanagedCallersOnly(EntryPoint = "bump_large", CallConvs = [typeof(CallConvCdecl)])]
    private static Large BumpLarge(Large l) => new()
    {
        tag = (byte)(l.tag + 1),
        value = l.value + 1,
        count = (short)(l.count + 1),
        total = l.total + 1,
        last = (byte)(l.last + 1),
    };

    [UnmanagedCallersOnly(EntryPoint = "flip_flags", CallConvs = [typeof(CallConvCdecl)])]
    private static Flags FlipFlags(Flags f) => new() { a = !f.a, n = f.n + 1, _a = !f._a };

    [UnmanagedCallersOnly(EntryPoint = "lock", CallConvs = [typeof(CallConvCdecl)])]
    private static @record Lock(@record r) => new()
    {
        type = r.type + 1,
        @class = (byte)(r.@class + 1),
        match = r.match + 1,
        @ref = !r.@ref,
    };

    [UnmanagedCallersOnly(EntryPoint = "sum_ints", CallConvs = [typeof(CallConvCdecl)])]
    private static long SumInts(sbyte a, byte b, short c, ushort d, int e, uint f, long g, ulong h)
        => a + b + c + d + e + (long)f + g + (long)h;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte And(byte a, byte b) => a != 0 && b != 0 ? (byte)1 : (byte)0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static Point MovePoint(Point p, float dx) => new() { x = p.x + dx, y = p.y };

    [UnmanagedCallersOnly(EntryPoint = "get_callbacks", CallConvs = [typeof(CallConvCdecl)])]
    private static Callbacks GetCallbacks() => new()
    {
        dirty_false = (delegate* unmanaged[Cdecl]<byte>)(delegate* unmanaged[Cdecl]<uint>)&DirtyFalse,
        and = &And,
        flip_flags = &FlipFlags,
        move_point = &MovePoint,
    };

    [UnmanagedCallersOnly(EntryPoint = "run_callbacks", CallConvs = [typeof(CallConvCdecl)])]
    private static int RunCallbacks(Callbacks c)
    {
        if (c.dirty_false() != 0) return 1;
        if (c.and(1, 1) == 0 || c.and(1, 0) != 0 || c.and(0, 1) != 0) return 2;
        var f = c.flip_flags(new() { a = true, n = 41, _a = false });
        if (f.a || f.n != 42 || !f._a) return 3;
        var p = c.move_point(new() { x = 1, y = 2 }, 3);
        if (p.x != 4 || p.y != 2) return 4;
        return 0;
    }
}
