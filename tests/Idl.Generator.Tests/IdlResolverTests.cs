using NXTest;
using Xunit;

namespace Idl.Generator.Tests;

public class IdlResolverTests
{
    [Fact]
    public void OrdersDependenciesBeforeDependents()
    {
        var structs = IdlDocument.ParseStrict("""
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

        var resolved = IdlResolver.Resolve(structs);

        Assert.Equal(["Point", "Line"], resolved.Select(s => s.Name));
    }

    [Fact]
    public void ThrowsOnUnknownFieldType()
    {
        var structs = IdlDocument.ParseStrict("""
            struct S
            {
                x: DoesNotExist;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(structs));
    }

    [Fact]
    public void ThrowsOnDuplicateStructName()
    {
        var structs = IdlDocument.ParseStrict("""
            struct S
            {
                x: f32;
            }

            struct S
            {
                y: f32;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(structs));
    }

    [Fact]
    public void ThrowsOnDirectSelfReference()
    {
        var structs = IdlDocument.ParseStrict("""
            struct S
            {
                self: S;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(structs));
    }

    [Fact]
    public void ThrowsOnIndirectCircularReference()
    {
        var structs = IdlDocument.ParseStrict("""
            struct A
            {
                b: B;
            }

            struct B
            {
                a: A;
            }
            """);

        Assert.Throws<IdlSemanticException>(() => IdlResolver.Resolve(structs));
    }
}
