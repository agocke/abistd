using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static NativeMethods;

public static unsafe class Caller
{
    private static int s_failures;

    private static void Check(bool condition, [CallerArgumentExpression(nameof(condition))] string? text = null)
    {
        if (!condition)
        {
            s_failures++;
            Console.WriteLine($"FAILED: {text}");
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint DirtyFalse() => 0xABCDEF00;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte And(byte a, byte b) => a != 0 && b != 0 ? (byte)1 : (byte)0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static Flags Flip(Flags f) => new() { a = !f.a, n = f.n + 1, _a = !f._a };

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static Point Move(Point p, float dx) => new() { x = p.x + dx, y = p.y };

    public static int Main()
    {
        Check(!dirty_false());
        Check(negate(false));
        Check(!negate(true));

        var line = reverse_line(new() { a = new() { x = 1, y = 2 }, b = new() { x = 3, y = 4 } });
        Check(line.a.x == 3 && line.a.y == 4 && line.b.x == 1 && line.b.y == 2);

        var small = bump_small(new() { id = 1, weight = 2.5f });
        Check(small.id == 2 && small.weight == 3.5f);

        var large = bump_large(new() { tag = 1, value = 2.5, count = -3, total = 1ul << 40, last = 5 });
        Check(large.tag == 2 && large.value == 3.5 && large.count == -2);
        Check(large.total == (1ul << 40) + 1 && large.last == 6);

        var flags = flip_flags(new() { a = true, n = 41, _a = false });
        Check(!flags.a && flags.n == 42 && flags._a);

        var r = @lock(new() { type = 1, @class = 2, match = 3, @ref = false });
        Check(r.type == 2 && r.@class == 3 && r.match == 4 && r.@ref);

        Check(sum_ints(-1, 200, -300, 60000, -70000, 4000000000, -5, 6) == 3999989900);

        var c = get_callbacks();
        Check(c.dirty_false() == 0);
        Check(c.and(1, 1) != 0 && c.and(1, 0) == 0 && c.and(0, 1) == 0);
        flags = c.flip_flags(new() { a = false, n = 1, _a = true });
        Check(flags.a && flags.n == 2 && !flags._a);
        var p = c.move_point(new() { x = 1, y = 2 }, 3);
        Check(p.x == 4 && p.y == 2);

        Check(run_callbacks(new()
        {
            dirty_false = (delegate* unmanaged[Cdecl]<byte>)(delegate* unmanaged[Cdecl]<uint>)&DirtyFalse,
            and = &And,
            flip_flags = &Flip,
            move_point = &Move,
        }) == 0);

        return s_failures == 0 ? 0 : 1;
    }
}
