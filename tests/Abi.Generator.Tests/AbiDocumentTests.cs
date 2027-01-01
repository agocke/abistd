using NXTest;
using Xunit;

namespace Abi.Generator.Tests;

public class AbiDocumentTests
{
    [Fact]
    public void ParsesSingleStructWithPrimitiveFields()
    {
        var structs = AbiDocument.Parse("""
            struct Point
            {
                x: f32;
                y: f32;
            }
            """).Structs;

        var point = Assert.Single(structs);
        Assert.Equal("Point", point.Name);
        Assert.Equal(
            [new FieldInfo("x", new NamedTypeRef("f32")), new FieldInfo("y", new NamedTypeRef("f32"))],
            point.Fields);
    }

    [Fact]
    public void ParsesStructReferencingAnotherStructByName()
    {
        var structs = AbiDocument.Parse("""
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
            """).Structs;

        Assert.Equal(2, structs.Count);

        var line = structs.Single(s => s.Name == "Line");
        Assert.Equal(
            [new FieldInfo("a", new NamedTypeRef("Point")), new FieldInfo("b", new NamedTypeRef("Point"))],
            line.Fields);
    }

    [Fact]
    public void AllowsForwardReferenceToStructDeclaredLater()
    {
        var structs = AbiDocument.Parse("""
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
            """).Structs;

        Assert.Equal(2, structs.Count);
        Assert.Contains(structs, s => s.Name == "Point");
        Assert.Contains(structs, s => s.Name == "Line");
    }

    [Fact]
    public void ParsesEmptyStruct()
    {
        var structs = AbiDocument.Parse("""
            struct Empty
            {
            }
            """).Structs;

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
        var structs = AbiDocument.Parse($$"""
            struct S
            {
                value: {{primitive}};
            }
            """).Structs;

        var s = Assert.Single(structs);
        var field = Assert.Single(s.Fields);
        Assert.Equal(new NamedTypeRef(primitive), field.Type);
    }

    [Fact]
    public void ParsesAttributeOnStructAndField()
    {
        // No attributes are defined yet; AbiResolver rejects them, but the parser keeps them.
        var structs = AbiDocument.ParseStrict("""
            [Layout(Packed)]
            struct Point
            {
                [Foo]
                x: f32;
            }
            """).Structs;

        var point = Assert.Single(structs);
        Assert.Equal("Point", point.Name);
        var field = Assert.Single(point.Fields);
        Assert.Equal("x", field.Name);
        Assert.Equal(new NamedTypeRef("f32"), field.Type);
        Assert.Equal([new AttributeInfo("Layout")], point.Attributes);
        Assert.Equal([new AttributeInfo("Foo")], field.Attributes);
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
        var structs = AbiDocument.ParseStrict($$"""
            {{attribute}}
            struct S
            {
            }
            """).Structs;

        Assert.Single(structs);
    }

    [Fact]
    public void ParsesFunctionWithParamsAndReturnType()
    {
        var functions = AbiDocument.Parse("fn add(a: i32, b: i32) -> i32;").Functions;

        var add = Assert.Single(functions);
        Assert.Equal("add", add.Name);
        Assert.Equal(
            [new ParamInfo("a", new NamedTypeRef("i32")), new ParamInfo("b", new NamedTypeRef("i32"))],
            add.Params);
        Assert.Equal(new NamedTypeRef("i32"), add.ReturnType);
    }

    [Fact]
    public void ParsesVoidFunctionWithNoReturnType()
    {
        var functions = AbiDocument.Parse("fn log(message: i32);").Functions;

        var log = Assert.Single(functions);
        Assert.Null(log.ReturnType);
    }

    [Fact]
    public void ParsesZeroParamFunction()
    {
        var functions = AbiDocument.Parse("fn tick();").Functions;

        var tick = Assert.Single(functions);
        Assert.Empty(tick.Params);
    }

    [Fact]
    public void ParsesAttributeOnFnAndParam()
    {
        var functions = AbiDocument.ParseStrict("""
            [Foo]
            fn add([Bar] a: i32) -> i32;
            """).Functions;

        var add = Assert.Single(functions);
        var param = Assert.Single(add.Params);
        Assert.Equal("a", param.Name);
        Assert.Equal([new AttributeInfo("Foo")], add.Attributes);
        Assert.Equal([new AttributeInfo("Bar")], param.Attributes);
    }

    [Fact]
    public void ParsesFunctionPointerFieldWithParamsAndReturnType()
    {
        var structs = AbiDocument.Parse("""
            struct Handlers
            {
                on_click: fn*(x: i32, y: i32) -> bool;
            }
            """).Structs;

        var field = Assert.Single(Assert.Single(structs).Fields);
        var fnPtr = Assert.IsType<FunctionPointerTypeRef>(field.Type);
        Assert.Equal(
            [new ParamInfo("x", new NamedTypeRef("i32")), new ParamInfo("y", new NamedTypeRef("i32"))],
            fnPtr.Params);
        Assert.Equal(new NamedTypeRef("bool"), fnPtr.ReturnType);
    }

    [Fact]
    public void ParsesVoidFunctionPointerFieldWithNoParamsOrReturnType()
    {
        var structs = AbiDocument.Parse("""
            struct Handlers
            {
                on_close: fn*();
            }
            """).Structs;

        var field = Assert.Single(Assert.Single(structs).Fields);
        var fnPtr = Assert.IsType<FunctionPointerTypeRef>(field.Type);
        Assert.Empty(fnPtr.Params);
        Assert.Null(fnPtr.ReturnType);
    }

    [Fact]
    public void ParsesFunctionPointerReturningFunctionPointer()
    {
        var structs = AbiDocument.Parse("""
            struct Handlers
            {
                get_handler: fn*() -> fn*(x: i32) -> bool;
            }
            """).Structs;

        var field = Assert.Single(Assert.Single(structs).Fields);
        var outer = Assert.IsType<FunctionPointerTypeRef>(field.Type);
        Assert.Empty(outer.Params);
        var inner = Assert.IsType<FunctionPointerTypeRef>(outer.ReturnType);
        var param = Assert.Single(inner.Params);
        Assert.Equal("x", param.Name);
        Assert.Equal(new NamedTypeRef("i32"), param.Type);
        Assert.Equal(new NamedTypeRef("bool"), inner.ReturnType);
    }
}
