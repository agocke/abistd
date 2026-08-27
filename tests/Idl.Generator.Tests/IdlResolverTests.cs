using NXTest;
using Xunit;

namespace Idl.Generator.Tests;

public class IdlResolverTests
{
    [Fact]
    public void OrdersDependenciesBeforeDependents()
    {
        var file = IdlDocument.ParseStrict("""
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

        var resolved = IdlResolver.Resolve(file);

        Assert.Equal(["Point", "Line"], resolved.Structs.Select(s => s.Name));
    }

    [Fact]
    public void ThrowsOnUnknownFieldType()
    {
        var file = IdlDocument.ParseStrict("""
            struct S
            {
                x: DoesNotExist;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnDuplicateStructName()
    {
        var file = IdlDocument.ParseStrict("""
            struct S
            {
                x: f32;
            }

            struct S
            {
                y: f32;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnDirectSelfReference()
    {
        var file = IdlDocument.ParseStrict("""
            struct S
            {
                self: S;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnIndirectCircularReference()
    {
        var file = IdlDocument.ParseStrict("""
            struct A
            {
                b: B;
            }

            struct B
            {
                a: A;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnDuplicateFunctionName()
    {
        var file = IdlDocument.ParseStrict("""
            fn add(a: i32) -> i32;
            fn add(b: i32) -> i32;
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnUnknownFunctionParamType()
    {
        var file = IdlDocument.ParseStrict("fn add(a: DoesNotExist) -> i32;");

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnUnknownFunctionReturnType()
    {
        var file = IdlDocument.ParseStrict("fn add(a: i32) -> DoesNotExist;");

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(file));
    }

    [Fact]
    public void ThrowsOnUnknownTypeNestedInsideFunctionPointerField()
    {
        var file = IdlDocument.ParseStrict("""
            struct Handlers
            {
                on_click: fn*(x: DoesNotExist) -> bool;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(file));
    }

    [Fact]
    public void AcceptsFunctionReferencingStructType()
    {
        var file = IdlDocument.ParseStrict("""
            struct Point
            {
                x: f32;
            }

            fn make_point() -> Point;
            """);

        var resolved = IdlResolver.Resolve(file);

        var fn = Assert.Single(resolved.Functions);
        Assert.Equal(new NamedTypeRef("Point"), fn.ReturnType);
    }

    [Fact]
    public void FunctionPointerFieldDoesNotParticipateInStructDependencySort()
    {
        var file = IdlDocument.ParseStrict("""
            struct Handlers
            {
                self_ref: fn*() -> Handlers;
            }
            """);

        var resolved = IdlResolver.Resolve(file);

        var handlers = Assert.Single(resolved.Structs);
        Assert.Equal("Handlers", handlers.Name);
    }
}
