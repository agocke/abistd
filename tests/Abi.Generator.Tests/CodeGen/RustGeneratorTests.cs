using Abi.Generator.CodeGen;
using NXTest;
using Xunit;

namespace Abi.Generator.Tests.CodeGen;

public class RustGeneratorTests
{
    [Fact]
    public void EmitsReprCStruct()
    {
        var output = RustGenerator.Generate(new AbiFile(
            [new StructInfo("Point", [new FieldInfo("x", new NamedTypeRef("f32")), new FieldInfo("y", new NamedTypeRef("f32"))])],
            []));

        Assert.Contains("#[repr(C)]", output);
        Assert.Contains("pub struct Point {", output);
        Assert.Contains("pub x: f32,", output);
    }

    [Fact]
    public void MapsPrimitiveTypesToRustTypes()
    {
        var output = RustGenerator.Generate(new AbiFile(
            [new StructInfo("S", [
                new FieldInfo("a", new NamedTypeRef("i8")), new FieldInfo("b", new NamedTypeRef("u32")),
                new FieldInfo("c", new NamedTypeRef("bool")),
            ])],
            []));

        Assert.Contains("pub a: i8,", output);
        Assert.Contains("pub b: u32,", output);
        Assert.Contains("pub c: bool,", output);
    }

    [Fact]
    public void EmitsStructReferenceFieldsByValueUsingStructName()
    {
        var output = RustGenerator.Generate(new AbiFile(
            [new StructInfo("Line", [new FieldInfo("a", new NamedTypeRef("Point"))])],
            []));

        Assert.Contains("pub a: Point,", output);
    }

    [Fact]
    public void EmitsFunctionsInsideExternCBlock()
    {
        var output = RustGenerator.Generate(new AbiFile([], [new FunctionInfo("add",
            [new ParamInfo("a", new NamedTypeRef("i32")), new ParamInfo("b", new NamedTypeRef("i32"))],
            new NamedTypeRef("i32"))]));

        Assert.Contains("unsafe extern \"C\" {", output);
        Assert.Contains("pub fn add(a: i32, b: i32) -> i32;", output);
    }

    [Fact]
    public void EmitsVoidFunctionWithNoArrow()
    {
        var output = RustGenerator.Generate(new AbiFile([], [new FunctionInfo("log",
            [new ParamInfo("message", new NamedTypeRef("i32"))], null)]));

        Assert.Contains("pub fn log(message: i32);", output);
        Assert.DoesNotContain("->", output);
    }

    [Fact]
    public void EmitsFunctionPointerFieldAsExternCFnType()
    {
        var output = RustGenerator.Generate(new AbiFile(
            [new StructInfo("Handlers", [
                new FieldInfo("on_click", new FunctionPointerTypeRef(
                    [new ParamInfo("x", new NamedTypeRef("i32")), new ParamInfo("y", new NamedTypeRef("i32"))],
                    new NamedTypeRef("bool"))),
            ])],
            []));

        Assert.Contains("pub on_click: extern \"C\" fn(i32, i32) -> bool,", output);
    }
}
