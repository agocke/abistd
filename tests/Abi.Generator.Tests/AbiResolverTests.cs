using NXTest;
using Xunit;

namespace Abi.Generator.Tests;

public class AbiResolverTests
{
    [Fact]
    public void OrdersDependenciesBeforeDependents()
    {
        var file = AbiDocument.ParseStrict("""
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

        var resolved = AbiResolver.Resolve(file);

        Assert.Equal(["Point", "Line"], resolved.Structs.Select(s => s.Name));
    }

    [Fact]
    public void ThrowsOnUnknownFieldType()
    {
        var file = AbiDocument.ParseStrict("""
            struct S
            {
                x: DoesNotExist;
            }
            """);

        Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnDuplicateStructName()
    {
        var file = AbiDocument.ParseStrict("""
            struct S
            {
                x: f32;
            }

            struct S
            {
                y: f32;
            }
            """);

        Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnDirectSelfReference()
    {
        var file = AbiDocument.ParseStrict("""
            struct S
            {
                inner: S;
            }
            """);

        Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnIndirectCircularReference()
    {
        var file = AbiDocument.ParseStrict("""
            struct A
            {
                b: B;
            }

            struct B
            {
                a: A;
            }
            """);

        Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnDuplicateFunctionName()
    {
        var file = AbiDocument.ParseStrict("""
            fn add(a: i32) -> i32;
            fn add(b: i32) -> i32;
            """);

        Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnUnknownFunctionParamType()
    {
        var file = AbiDocument.ParseStrict("fn add(a: DoesNotExist) -> i32;");

        Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnUnknownFunctionReturnType()
    {
        var file = AbiDocument.ParseStrict("fn add(a: i32) -> DoesNotExist;");

        Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnUnknownTypeNestedInsideFunctionPointerField()
    {
        var file = AbiDocument.ParseStrict("""
            struct Handlers
            {
                on_click: fn*(x: DoesNotExist) -> bool;
            }
            """);

        Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(file));
    }

    [Fact]
    public void AcceptsFunctionReferencingStructType()
    {
        var file = AbiDocument.ParseStrict("""
            struct Point
            {
                x: f32;
            }

            fn make_point() -> Point;
            """);

        var resolved = AbiResolver.Resolve(file);

        var fn = Assert.Single(resolved.Functions);
        Assert.Equal(new NamedTypeRef("Point"), fn.ReturnType);
    }

    [Fact]
    public void FunctionPointerFieldDoesNotParticipateInStructDependencySort()
    {
        var file = AbiDocument.ParseStrict("""
            struct Handlers
            {
                self_ref: fn*() -> Handlers;
            }
            """);

        var resolved = AbiResolver.Resolve(file);

        var handlers = Assert.Single(resolved.Structs);
        Assert.Equal("Handlers", handlers.Name);
    }

    [Theory]
    [InlineData("[Foo] struct S { x: i32; }", "struct 'S' has unknown attribute 'Foo'")]
    [InlineData("struct S { [Foo] x: i32; }", "struct 'S' field 'x' has unknown attribute 'Foo'")]
    [InlineData("[Foo] fn f();", "function 'f' has unknown attribute 'Foo'")]
    [InlineData("fn f([Foo] x: i32);", "function 'f' parameter 'x' has unknown attribute 'Foo'")]
    [InlineData("struct S { cb: fn*([Foo] x: i32); }", "struct 'S' field 'cb' parameter 'x' has unknown attribute 'Foo'")]
    public void RejectsUnknownAttributes(string source, string message)
    {
        var ex = Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(AbiDocument.ParseStrict(source)));

        Assert.Equal(message, ex.Message);
    }

    [Theory]
    [InlineData("struct int { x: i32; }")]
    [InlineData("struct S { int: i32; }")]
    [InlineData("struct S { self: i32; }")]
    [InlineData("fn register();")]
    [InlineData("fn f(default: i32);")]
    [InlineData("fn f() -> fn*(default: i32);")]
    public void RejectsNamesThatCannotBeEscaped(string source)
        => Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(AbiDocument.ParseStrict(source)));

    [Theory]
    [InlineData("struct Empty { }")]
    [InlineData("struct i32 { x: f32; }")]
    public void RejectsEmptyStructsAndStructsNamedAfterPrimitives(string source)
        => Assert.Throws<AbiSemanticException>(() => AbiResolver.Resolve(AbiDocument.ParseStrict(source)));
}
