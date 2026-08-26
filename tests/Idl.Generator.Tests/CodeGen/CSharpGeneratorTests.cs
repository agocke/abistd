using Idl.Generator.CodeGen;
using NXTest;
using Xunit;

namespace Idl.Generator.Tests.CodeGen;

public class CSharpGeneratorTests
{
    [Fact]
    public void EmitsSequentialLayoutStruct()
    {
        var output = CSharpGenerator.Generate(
            [new StructInfo("Point", [new FieldInfo("x", "f32"), new FieldInfo("y", "f32")])]);

        Assert.Contains("using System.Runtime.InteropServices;", output);
        Assert.Contains("[StructLayout(LayoutKind.Sequential)]", output);
        Assert.Contains("public struct Point", output);
        Assert.Contains("public float x;", output);
    }

    [Fact]
    public void MapsPrimitiveTypesToClrTypes()
    {
        var output = CSharpGenerator.Generate(
            [new StructInfo("S", [
                new FieldInfo("a", "i8"), new FieldInfo("b", "u32"), new FieldInfo("c", "f64"),
            ])]);

        Assert.Contains("public sbyte a;", output);
        Assert.Contains("public uint b;", output);
        Assert.Contains("public double c;", output);
    }

    [Fact]
    public void MarksBoolFieldsWithExplicitOneByteMarshaling()
    {
        var output = CSharpGenerator.Generate(
            [new StructInfo("S", [new FieldInfo("flag", "bool")])]);

        Assert.Contains("[MarshalAs(UnmanagedType.I1)]", output);
        Assert.Contains("public bool flag;", output);
    }

    [Fact]
    public void EmitsStructReferenceFieldsByValueUsingStructName()
    {
        var output = CSharpGenerator.Generate(
            [new StructInfo("Line", [new FieldInfo("a", "Point")])]);

        Assert.Contains("public Point a;", output);
    }
}
