#include "interop.h"

// Defined with a different return type from the header's, so it lives apart from it.
uint32_t dirty_false_bits(void);

bool negate(bool value) { return !value; }

Line reverse_line(Line l) { return (Line){ l.b, l.a }; }

Small bump_small(Small s) { return (Small){ s.id + 1, s.weight + 1 }; }

Large bump_large(Large l)
{
    return (Large){ l.tag + 1, l.value + 1, l.count + 1, l.total + 1, l.last + 1 };
}

Flags flip_flags(Flags f) { return (Flags){ !f.a, f.n + 1, !f._a }; }

record lock(record in) { return (record){ in.type + 1, in.class + 1, in.match + 1, !in.ref }; }

int64_t sum_ints(int8_t a, uint8_t b, int16_t c, uint16_t d, int32_t e, uint32_t f, int64_t g, uint64_t h)
{
    return a + b + c + d + e + (int64_t)f + g + (int64_t)h;
}

static bool and(bool a, bool b) { return a && b; }

static Point move_point(Point p, float dx) { return (Point){ p.x + dx, p.y }; }

Callbacks get_callbacks(void)
{
    return (Callbacks){ (bool (*)(void))dirty_false_bits, and, flip_flags, move_point };
}

int32_t run_callbacks(Callbacks c)
{
    if (c.dirty_false()) return 1;
    if (!c.and(true, true) || c.and(true, false) || c.and(false, true)) return 2;
    Flags f = c.flip_flags((Flags){ true, 41, false });
    if (f.a || f.n != 42 || !f._a) return 3;
    Point p = c.move_point((Point){ 1, 2 }, 3);
    if (p.x != 4 || p.y != 2) return 4;
    return 0;
}
