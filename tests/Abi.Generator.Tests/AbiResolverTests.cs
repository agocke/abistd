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
                self: S;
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
}
