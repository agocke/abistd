using NXTest;
using Xunit;

namespace Abi.Interop.Tests;

/// <summary>Runs every caller against every implementation of <c>fixtures/interop.abi</c>, all
/// compiled against generated bindings. Linux only; needs <c>cc</c>, <c>rustc</c> and
/// <c>dotnet</c> on the path.</summary>
public class CrossLanguageTests
{
    private static readonly Lazy<Task<InteropFixture>> s_fixture = new(InteropFixture.BuildAsync);

    [Theory]
    [InlineData("c", "c")]
    [InlineData("c", "rust")]
    [InlineData("c", "csharp")]
    [InlineData("rust", "c")]
    [InlineData("rust", "rust")]
    [InlineData("rust", "csharp")]
    [InlineData("csharp", "c")]
    [InlineData("csharp", "rust")]
    [InlineData("csharp", "csharp")]
    public async Task CallerAndCalleeAgree(string caller, string callee)
    {
        var fixture = await s_fixture.Value;
        var (exitCode, output) = await fixture.RunAsync(caller, callee);

        Assert.True(exitCode == 0, $"{caller} calling {callee} exited with {exitCode}:\n{output}");
    }
}
