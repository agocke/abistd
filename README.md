# abistd

A small ABI description language and code generator. Write a data/function
layout once in a `.abi` file, and generate matching C, C#, and Rust bindings
from it so all three agree on the same memory layout and signatures.

## Example

```
struct Point
{
    x: f32;
    y: f32;
}

fn make_point(x: f32, y: f32) -> Point;
```

See `examples/point.abi` for a fuller example, including function pointers.

## Rules

- `bool` is one byte. In C#, functions and struct fields use `bool`, but
  function-pointer types use `byte`: compare results with `!= 0`.
- Names can be C# or Rust keywords, which are escaped in the output (`@type`,
  `r#type`). C keywords, and the few Rust names that can't be escaped, are errors.
- Empty structs are errors, because their size differs between languages.
- Attributes are part of the syntax, but none are defined yet, so using one is
  an error.

The generated Rust needs Rust 1.82 or later.

## Install

```
dotnet tool install --global abigen
```

## Usage

```
abigen <path-to-abi-file> [output-dir]
```

This generates `<name>.h`, `<name>.cs`, and `<name>.rs` in the output
directory (default: the input file's directory).

## Project layout

- `grammar/Abi.g4` — the ANTLR grammar for `.abi` files
- `src/Abi.Generator` — parser, resolver, and codegen (`abigen` CLI)
- `tests/Abi.Generator.Tests` — unit tests
- `tests/Abi.Interop.Tests` — compiles the generated bindings and calls between every pair of languages
- `examples/` — sample `.abi` files

## Building

```
dotnet build Abi.slnx
dotnet test --solution Abi.slnx
```

`Abi.Interop.Tests` runs on Linux and needs `cc`, `rustc` (1.85 or later) and the
.NET NativeAOT prerequisites. To skip it, run
`dotnet test --project tests/Abi.Generator.Tests`.
