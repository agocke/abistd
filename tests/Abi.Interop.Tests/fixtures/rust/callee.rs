#[allow(dead_code, non_camel_case_types)]
mod interop;
use interop::*;

const DIRTY_FALSE: u32 = 0xABCDEF00;

#[unsafe(no_mangle)]
extern "C" fn dirty_false() -> u32 {
    DIRTY_FALSE
}

#[unsafe(no_mangle)]
extern "C" fn negate(value: bool) -> bool {
    !value
}

#[unsafe(no_mangle)]
extern "C" fn reverse_line(l: Line) -> Line {
    Line { a: l.b, b: l.a }
}

#[unsafe(no_mangle)]
extern "C" fn bump_small(s: Small) -> Small {
    Small { id: s.id + 1, weight: s.weight + 1.0 }
}

#[unsafe(no_mangle)]
extern "C" fn bump_large(l: Large) -> Large {
    Large { tag: l.tag + 1, value: l.value + 1.0, count: l.count + 1, total: l.total + 1, last: l.last + 1 }
}

#[unsafe(no_mangle)]
extern "C" fn flip_flags(f: Flags) -> Flags {
    Flags { a: !f.a, n: f.n + 1, _a: !f._a }
}

#[unsafe(no_mangle)]
extern "C" fn lock(r: record) -> record {
    record { r#type: r.r#type + 1, class: r.class + 1, r#match: r.r#match + 1, r#ref: !r.r#ref }
}

#[unsafe(no_mangle)]
extern "C" fn sum_ints(a: i8, b: u8, c: i16, d: u16, e: i32, f: u32, g: i64, h: u64) -> i64 {
    a as i64 + b as i64 + c as i64 + d as i64 + e as i64 + f as i64 + g + h as i64
}

extern "C" fn and(a: bool, b: bool) -> bool {
    a && b
}

extern "C" fn move_point(p: Point, dx: f32) -> Point {
    Point { x: p.x + dx, y: p.y }
}

#[unsafe(no_mangle)]
extern "C" fn get_callbacks() -> Callbacks {
    Callbacks {
        dirty_false: unsafe { std::mem::transmute(dirty_false as extern "C" fn() -> u32) },
        and,
        flip_flags,
        move_point,
    }
}

#[unsafe(no_mangle)]
extern "C" fn run_callbacks(c: Callbacks) -> i32 {
    if (c.dirty_false)() {
        return 1;
    }
    if !(c.and)(true, true) || (c.and)(true, false) || (c.and)(false, true) {
        return 2;
    }
    let f = (c.flip_flags)(Flags { a: true, n: 41, _a: false });
    if f.a || f.n != 42 || !f._a {
        return 3;
    }
    let p = (c.move_point)(Point { x: 1.0, y: 2.0 }, 3.0);
    if p.x != 4.0 || p.y != 2.0 {
        return 4;
    }
    0
}
