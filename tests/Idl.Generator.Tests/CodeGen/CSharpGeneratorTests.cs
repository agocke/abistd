using Idl.Generator.CodeGen;
using NXTest;
using Xunit;

namespace Idl.Generator.Tests.CodeGen;

public class CSharpGeneratorTests
{
    [Fact]
    public void EmitsSequentialLayoutStruct()
    {
        var output = CSharpGenerator.Generate(new IdlFile(
            [new StructInfo("Point", [new FieldInfo("x", new NamedTypeRef("f32")), new FieldInfo("y", new NamedTypeRef("f32"))])],
            []),
            "point");

        Assert.Contains("using System.Runtime.InteropServices;", output);
        Assert.Contains("[StructLayout(LayoutKind.Sequential)]", output);
        Assert.Contains("public struct Point", output);
        Assert.Contains("public float x;", output);
    }

    [Fact]
    public void MapsPrimitiveTypesToClrTypes()
    {
        var output = CSharpGenerator.Generate(new IdlFile(
            [new StructInfo("S", [
                new FieldInfo("a", new NamedTypeRef("i8")), new FieldInfo("b", new NamedTypeRef("u32")),
                new FieldInfo("c", new NamedTypeRef("f64")),
            ])],
            []),
            "s");

        Assert.Contains("public sbyte a;", output);
        Assert.Contains("public uint b;", output);
        Assert.Contains("public double c;", output);
    }

    [Fact]
    public void MarksBoolFieldsWithExplicitOneByteMarshaling()
    {
        var output = CSharpGenerator.Generate(new IdlFile(
            [new StructInfo("S", [new FieldInfo("flag", new NamedTypeRef("bool"))])],
            []),
            "s");

        Assert.Contains("[MarshalAs(UnmanagedType.I1)]", output);
        Assert.Contains("public bool flag;", output);
    }

    [Fact]
    public void EmitsStructReferenceFieldsByValueUsingStructName()
    {
        var output = CSharpGenerator.Generate(new IdlFile(
            [new StructInfo("Line", [new FieldInfo("a", new NamedTypeRef("Point"))])],
            []),
            "line");

        Assert.Contains("public Point a;", output);
    }

    [Fact]
    public void EmitsDllImportForFunction()
    {
        var output = CSharpGenerator.Generate(new IdlFile([], [new FunctionInfo("add",
            [new ParamInfo("a", new NamedTypeRef("i32")), new ParamInfo("b", new NamedTypeRef("i32"))],
            new NamedTypeRef("i32"))]),
            "mylib");

        Assert.Contains("[DllImport(\"mylib\")]", output);
        Assert.Contains("public static extern int add(int a, int b);", output);
    }

    [Fact]
    public void EmitsVoidReturnForVoidFunction()
    {
        var output = CSharpGenerator.Generate(new IdlFile([], [new FunctionInfo("log",
            [new ParamInfo("message", new NamedTypeRef("i32"))], null)]),
            "mylib");

        Assert.Contains("public static extern void log(int message);", output);
    }

    [Fact]
    public void EmitsFunctionPointerFieldAsUnmanagedDelegatePointer()
    {
        var output = CSharpGenerator.Generate(new IdlFile(
            [new StructInfo("Handlers", [
                new FieldInfo("on_click", new FunctionPointerTypeRef(
                    [new ParamInfo("x", new NamedTypeRef("i32")), new ParamInfo("y", new NamedTypeRef("i32"))],
                    new NamedTypeRef("bool"))),
            ])],
            []),
            "handlers");

        Assert.Contains("public unsafe struct Handlers", output);
        Assert.Contains("public delegate* unmanaged[Cdecl]<int, int, bool> on_click;", output);
    }
}
