#[allow(dead_code, non_camel_case_types)]
mod interop;
use interop::*;

extern "C" fn my_dirty_false() -> u32 {
    0xABCDEF00
}

extern "C" fn my_and(a: bool, b: bool) -> bool {
    a && b
}

extern "C" fn my_flip(f: Flags) -> Flags {
    Flags { a: !f.a, n: f.n + 1, _a: !f._a }
}

extern "C" fn my_move(p: Point, dx: f32) -> Point {
    Point { x: p.x + dx, y: p.y }
}

fn main() {
    let mut failures = 0;
    macro_rules! check {
        ($condition:expr) => {
            if !$condition {
                failures += 1;
                println!("FAILED: {}", stringify!($condition));
            }
        };
    }

    unsafe {
        check!(!dirty_false());
        check!(negate(false));
        check!(!negate(true));

        let line = reverse_line(Line { a: Point { x: 1.0, y: 2.0 }, b: Point { x: 3.0, y: 4.0 } });
        check!(line.a.x == 3.0 && line.a.y == 4.0 && line.b.x == 1.0 && line.b.y == 2.0);

        let small = bump_small(Small { id: 1, weight: 2.5 });
        check!(small.id == 2 && small.weight == 3.5);

        let large = bump_large(Large { tag: 1, value: 2.5, count: -3, total: 1 << 40, last: 5 });
        check!(large.tag == 2 && large.value == 3.5 && large.count == -2);
        check!(large.total == (1 << 40) + 1 && large.last == 6);

        let flags = flip_flags(Flags { a: true, n: 41, _a: false });
        check!(!flags.a && flags.n == 42 && flags._a);

        let r = lock(record { r#type: 1, class: 2, r#match: 3, r#ref: false });
        check!(r.r#type == 2 && r.class == 3 && r.r#match == 4 && r.r#ref);

        check!(sum_ints(-1, 200, -300, 60000, -70000, 4000000000, -5, 6) == 3999989900);

        let c = get_callbacks();
        check!(!(c.dirty_false)());
        check!((c.and)(true, true) && !(c.and)(true, false) && !(c.and)(false, true));
        let flags = (c.flip_flags)(Flags { a: false, n: 1, _a: true });
        check!(flags.a && flags.n == 2 && !flags._a);
        let p = (c.move_point)(Point { x: 1.0, y: 2.0 }, 3.0);
        check!(p.x == 4.0 && p.y == 2.0);

        let mine = Callbacks {
            dirty_false: std::mem::transmute(my_dirty_false as extern "C" fn() -> u32),
            and: my_and,
            flip_flags: my_flip,
            move_point: my_move,
        };
        check!(run_callbacks(mine) == 0);
    }

    std::process::exit(if failures == 0 { 0 } else { 1 });
}
