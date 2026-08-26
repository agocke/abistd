using NXTest;
using Xunit;

namespace Idl.Generator.Tests;

public class IdlDocumentTests
{
    [Fact]
    public void ParsesSingleStructWithPrimitiveFields()
    {
        var structs = IdlDocument.Parse("""
            struct Point
            {
                x: f32;
                y: f32;
            }
            """);

        var point = Assert.Single(structs);
        Assert.Equal("Point", point.Name);
        Assert.Equal(
            [new FieldInfo("x", "f32"), new FieldInfo("y", "f32")],
            point.Fields);
    }

    [Fact]
    public void ParsesStructReferencingAnotherStructByName()
    {
        var structs = IdlDocument.Parse("""
            struct Point
            {
                x: f32;
                y: f32;
            }

            struct Line
            {
                a: Point;
                b: Point;
            }
            """);

        Assert.Equal(2, structs.Count);

        var line = structs.Single(s => s.Name == "Line");
        Assert.Equal(
            [new FieldInfo("a", "Point"), new FieldInfo("b", "Point")],
            line.Fields);
    }

    [Fact]
    public void AllowsForwardReferenceToStructDeclaredLater()
    {
        var structs = IdlDocument.Parse("""
            struct Line
            {
                a: Point;
                b: Point;
            }

            struct Point
            {
                x: f32;
                y: f32;
            }
            """);

        Assert.Equal(2, structs.Count);
        Assert.Contains(structs, s => s.Name == "Point");
        Assert.Contains(structs, s => s.Name == "Line");
    }

    [Fact]
    public void ParsesEmptyStruct()
    {
        var structs = IdlDocument.Parse("""
            struct Empty
            {
            }
            """);

        var empty = Assert.Single(structs);
        Assert.Equal("Empty", empty.Name);
        Assert.Empty(empty.Fields);
    }

    [Theory]
    [InlineData("i8")]
    [InlineData("i16")]
    [InlineData("i32")]
    [InlineData("i64")]
    [InlineData("u8")]
    [InlineData("u16")]
    [InlineData("u32")]
    [InlineData("u64")]
    [InlineData("f32")]
    [InlineData("f64")]
    [InlineData("bool")]
    public void ParsesAllFixedWidthPrimitiveTypes(string primitive)
    {
        var structs = IdlDocument.Parse($$"""
            struct S
            {
                value: {{primitive}};
            }
            """);

        var s = Assert.Single(structs);
        var field = Assert.Single(s.Fields);
        Assert.Equal(primitive, field.Type);
    }

    [Fact]
    public void ParsesAttributeOnStructAndField()
    {
        // Attributes are grammar-level only right now (no semantic effect),
        // so this asserts they don't break parsing of the underlying struct/field.
        var structs = IdlDocument.ParseStrict("""
            [Layout(Packed)]
            struct Point
            {
                [Foo]
                x: f32;
            }
            """);

        var point = Assert.Single(structs);
        Assert.Equal("Point", point.Name);
        var field = Assert.Single(point.Fields);
        Assert.Equal("x", field.Name);
        Assert.Equal("f32", field.Type);
    }

    [Theory]
    [InlineData("[Foo]")]
    [InlineData("[Foo()]")]
    [InlineData("[Foo(1)]")]
    [InlineData("[Foo(\"bar\")]")]
    [InlineData("[Foo(true)]")]
    [InlineData("[Foo(Bar)]")]
    [InlineData("[Foo(name: 1, Bar)]")]
    public void ParsesAttributeArgumentForms(string attribute)
    {
        var structs = IdlDocument.ParseStrict($$"""
            {{attribute}}
            struct S
            {
            }
            """);

        Assert.Single(structs);
    }
}
