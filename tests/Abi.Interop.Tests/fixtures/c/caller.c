#include <stdio.h>
#include "interop.h"

uint32_t dirty_false_bits(void);

static int failures;

#define CHECK(condition) \
    do { if (!(condition)) { failures++; printf("FAILED: %s\n", #condition); } } while (0)

static bool and(bool a, bool b) { return a && b; }
static Flags flip(Flags f) { return (Flags){ !f.a, f.n + 1, !f._a }; }
static Point move_point(Point p, float dx) { return (Point){ p.x + dx, p.y }; }

int main(void)
{
    CHECK(!dirty_false());
    CHECK(negate(false));
    CHECK(!negate(true));

    Line line = reverse_line((Line){ { 1, 2 }, { 3, 4 } });
    CHECK(line.a.x == 3 && line.a.y == 4 && line.b.x == 1 && line.b.y == 2);

    Small small = bump_small((Small){ 1, 2.5f });
    CHECK(small.id == 2 && small.weight == 3.5f);

    Large large = bump_large((Large){ 1, 2.5, -3, 1ull << 40, 5 });
    CHECK(large.tag == 2 && large.value == 3.5 && large.count == -2);
    CHECK(large.total == (1ull << 40) + 1 && large.last == 6);

    Flags flags = flip_flags((Flags){ true, 41, false });
    CHECK(!flags.a && flags.n == 42 && flags._a);

    record r = lock((record){ 1, 2, 3, false });
    CHECK(r.type == 2 && r.class == 3 && r.match == 4 && r.ref);

    CHECK(sum_ints(-1, 200, -300, 60000, -70000, 4000000000u, -5, 6) == 3999989900);

    Callbacks c = get_callbacks();
    CHECK(!c.dirty_false());
    CHECK(c.and(true, true) && !c.and(true, false) && !c.and(false, true));
    flags = c.flip_flags((Flags){ false, 1, true });
    CHECK(flags.a && flags.n == 2 && !flags._a);
    Point p = c.move_point((Point){ 1, 2 }, 3);
    CHECK(p.x == 4 && p.y == 2);

    CHECK(run_callbacks((Callbacks){ (bool (*)(void))dirty_false_bits, and, flip, move_point }) == 0);

    return failures != 0;
}
