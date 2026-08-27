using Idl.Generator.CodeGen;
using NXTest;
using Xunit;

namespace Idl.Generator.Tests.CodeGen;

public class CGeneratorTests
{
    [Fact]
    public void GeneratesHeaderGuardAndStdintInclude()
    {
        var output = CGenerator.Generate(new IdlFile([], []), "POINT_H");

        Assert.Contains("#ifndef POINT_H", output);
        Assert.Contains("#define POINT_H", output);
        Assert.Contains("#include <stdint.h>", output);
        Assert.Contains("#endif // POINT_H", output);
    }

    [Fact]
    public void OnlyIncludesStdboolWhenBoolFieldPresent()
    {
        var withoutBool = CGenerator.Generate(
            new IdlFile([new StructInfo("S", [new FieldInfo("x", new NamedTypeRef("f32"))])], []), "H");
        var withBool = CGenerator.Generate(
            new IdlFile([new StructInfo("S", [new FieldInfo("x", new NamedTypeRef("bool"))])], []), "H");

        Assert.DoesNotContain("stdbool.h", withoutBool);
        Assert.Contains("#include <stdbool.h>", withBool);
    }

    [Fact]
    public void MapsPrimitiveTypesToFixedWidthCTypes()
    {
        var output = CGenerator.Generate(
            new IdlFile([new StructInfo("S", [
                new FieldInfo("a", new NamedTypeRef("i8")), new FieldInfo("b", new NamedTypeRef("u32")),
                new FieldInfo("c", new NamedTypeRef("f64")), new FieldInfo("d", new NamedTypeRef("bool")),
            ])], []), "H");

        Assert.Contains("int8_t a;", output);
        Assert.Contains("uint32_t b;", output);
        Assert.Contains("double c;", output);
        Assert.Contains("bool d;", output);
    }

    [Fact]
    public void EmitsStructReferenceFieldsByValueUsingStructName()
    {
        var output = CGenerator.Generate(
            new IdlFile([new StructInfo("Line", [new FieldInfo("a", new NamedTypeRef("Point"))])], []), "H");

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

    [Fact]
    public void EmitsFunctionPrototype()
    {
        var output = CGenerator.Generate(
            new IdlFile([], [new FunctionInfo("add",
                [new ParamInfo("a", new NamedTypeRef("i32")), new ParamInfo("b", new NamedTypeRef("i32"))],
                new NamedTypeRef("i32"))]),
            "H");

        Assert.Contains("int32_t add(int32_t a, int32_t b);", output);
    }

    [Fact]
    public void EmitsVoidReturnAndVoidParamListForZeroParamFunction()
    {
        var output = CGenerator.Generate(
            new IdlFile([], [new FunctionInfo("tick", [], null)]), "H");

        Assert.Contains("void tick(void);", output);
    }

    [Fact]
    public void EmitsFunctionPointerFieldAsCDeclarator()
    {
        var output = CGenerator.Generate(
            new IdlFile([new StructInfo("Handlers", [
                new FieldInfo("on_click", new FunctionPointerTypeRef(
                    [new ParamInfo("x", new NamedTypeRef("i32")), new ParamInfo("y", new NamedTypeRef("i32"))],
                    new NamedTypeRef("bool"))),
            ])], []),
            "H");

        Assert.Contains("bool (*on_click)(int32_t x, int32_t y);", output);
    }
}
