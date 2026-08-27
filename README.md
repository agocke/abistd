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
- `examples/` — sample `.abi` files

## Building

```
dotnet build Abi.slnx
dotnet test tests/Abi.Generator.Tests
```
