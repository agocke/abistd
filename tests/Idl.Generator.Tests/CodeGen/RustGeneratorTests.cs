using Idl.Generator.CodeGen;
using NXTest;
using Xunit;

namespace Idl.Generator.Tests.CodeGen;

public class RustGeneratorTests
{
    [Fact]
    public void EmitsReprCStruct()
    {
        var output = RustGenerator.Generate(
            [new StructInfo("Point", [new FieldInfo("x", "f32"), new FieldInfo("y", "f32")])]);

        Assert.Contains("#[repr(C)]", output);
        Assert.Contains("pub struct Point {", output);
        Assert.Contains("pub x: f32,", output);
    }

    [Fact]
    public void MapsPrimitiveTypesToRustTypes()
    {
        var output = RustGenerator.Generate(
            [new StructInfo("S", [
                new FieldInfo("a", "i8"), new FieldInfo("b", "u32"), new FieldInfo("c", "bool"),
            ])]);

        Assert.Contains("pub a: i8,", output);
        Assert.Contains("pub b: u32,", output);
        Assert.Contains("pub c: bool,", output);
    }

    [Fact]
    public void EmitsStructReferenceFieldsByValueUsingStructName()
    {
        var output = RustGenerator.Generate(
            [new StructInfo("Line", [new FieldInfo("a", "Point")])]);

        Assert.Contains("pub a: Point,", output);
    }
}
