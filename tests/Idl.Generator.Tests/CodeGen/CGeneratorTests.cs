using Idl.Generator.CodeGen;
using NXTest;
using Xunit;

namespace Idl.Generator.Tests.CodeGen;

public class CGeneratorTests
{
    [Fact]
    public void GeneratesHeaderGuardAndStdintInclude()
    {
        var output = CGenerator.Generate([], "POINT_H");

        Assert.Contains("#ifndef POINT_H", output);
        Assert.Contains("#define POINT_H", output);
        Assert.Contains("#include <stdint.h>", output);
        Assert.Contains("#endif // POINT_H", output);
    }

    [Fact]
    public void OnlyIncludesStdboolWhenBoolFieldPresent()
    {
        var withoutBool = CGenerator.Generate(
            [new StructInfo("S", [new FieldInfo("x", "f32")])], "H");
        var withBool = CGenerator.Generate(
            [new StructInfo("S", [new FieldInfo("x", "bool")])], "H");

        Assert.DoesNotContain("stdbool.h", withoutBool);
        Assert.Contains("#include <stdbool.h>", withBool);
    }

    [Fact]
    public void MapsPrimitiveTypesToFixedWidthCTypes()
    {
        var output = CGenerator.Generate(
            [new StructInfo("S", [
                new FieldInfo("a", "i8"), new FieldInfo("b", "u32"),
                new FieldInfo("c", "f64"), new FieldInfo("d", "bool"),
            ])], "H");

        Assert.Contains("int8_t a;", output);
        Assert.Contains("uint32_t b;", output);
        Assert.Contains("double c;", output);
        Assert.Contains("bool d;", output);
    }

    [Fact]
    public void EmitsStructReferenceFieldsByValueUsingStructName()
    {
        var output = CGenerator.Generate(
            [new StructInfo("Line", [new FieldInfo("a", "Point")])], "H");

        Assert.Contains("Point a;", output);
    }

    [Fact]
    public void DependenciesAppearBeforeDependents()
    {
        var resolved = IdlResolver.Resolve(IdlDocument.ParseStrict("""
            struct Line
            {
                a: Point;
            }

            struct Point
            {
                x: f32;
            }
            """));

        var output = CGenerator.Generate(resolved, "H");

        Assert.True(output.IndexOf("typedef struct Point", StringComparison.Ordinal)
            < output.IndexOf("typedef struct Line", StringComparison.Ordinal));
    }
}
