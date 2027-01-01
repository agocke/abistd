using System.Diagnostics;
using System.Runtime.CompilerServices;
using Abi.Generator;
using Abi.Generator.CodeGen;

namespace Abi.Interop.Tests;

/// <summary>Generates bindings for <c>fixtures/interop.abi</c> and compiles one caller program and
/// one <c>libinterop.so</c> per language. Callers find the library through the loader path, so any
/// caller can be pointed at any implementation.</summary>
internal sealed class InteropFixture
{
    private readonly string _output;

    private InteropFixture(string output) => _output = output;

    public static async Task<InteropFixture> BuildAsync()
    {
        var fixtures = Path.Combine(SourceDirectory(), "fixtures");
        // Under bin/, so it is ignored by git and replaced by each run.
        var output = Path.Combine(AppContext.BaseDirectory, "interop");
        if (Directory.Exists(output))
        {
            Directory.Delete(output, recursive: true);
        }

        var generated = CreateDirectory(output, "generated");
        var file = AbiResolver.Resolve(AbiDocument.ParseStrict(
            await File.ReadAllTextAsync(Path.Combine(fixtures, "interop.abi"))));
        await File.WriteAllTextAsync(Path.Combine(generated, "interop.h"), CGenerator.Generate(file, "INTEROP_H"));
        await File.WriteAllTextAsync(Path.Combine(generated, "interop.cs"), CSharpGenerator.Generate(file, "interop"));
        await File.WriteAllTextAsync(Path.Combine(generated, "interop.rs"), RustGenerator.Generate(file));

        foreach (var language in (string[])["c", "rust", "csharp"])
        {
            CreateDirectory(output, language);
        }

        await BuildCAsync(Path.Combine(fixtures, "c"), generated, Path.Combine(output, "c"));
        await BuildRustAsync(Path.Combine(fixtures, "rust"), generated, Path.Combine(output, "rust"), Path.Combine(output, "c"));
        await BuildCSharpAsync(Path.Combine(fixtures, "csharp"), generated, Path.Combine(output, "csharp"));

        return new InteropFixture(output);
    }

    public Task<(int ExitCode, string Output)> RunAsync(string caller, string callee)
    {
        var program = Path.Combine(_output, caller, "caller");
        return RunProcessAsync(program, [], _output, libraryPath: Path.Combine(_output, callee));
    }

    private static async Task BuildCAsync(string sources, string generated, string output)
    {
        string[] common = ["-std=c11", "-Wall", "-Werror", "-O2", "-I", generated];
        var dirty = Path.Combine(sources, "dirty.c");

        await RunToolAsync("cc", [.. common, "-shared", "-fPIC", "-o", Path.Combine(output, "libinterop.so"),
            Path.Combine(sources, "callee.c"), dirty], output);

        // dirty.c also defines dirty_false, which would hide the library's, so give the caller its own copy
        // under another name.
        await RunToolAsync("cc", [.. common, "-Ddirty_false=unused_dirty_false", "-c",
            "-o", Path.Combine(output, "dirty.o"), dirty], output);
        await RunToolAsync("cc", [.. common, "-o", Path.Combine(output, "caller"),
            Path.Combine(sources, "caller.c"), Path.Combine(output, "dirty.o"), "-L", output, "-linterop"], output);
    }

    private static async Task BuildRustAsync(string sources, string generated, string output, string linkAgainst)
    {
        // `mod interop;` resolves next to the source file.
        foreach (var source in (string[])["callee.rs", "caller.rs"])
        {
            File.Copy(Path.Combine(sources, source), Path.Combine(output, source));
        }
        File.Copy(Path.Combine(generated, "interop.rs"), Path.Combine(output, "interop.rs"));

        string[] common = ["--edition", "2024", "-D", "warnings", "-O"];
        await RunToolAsync("rustc", [.. common, "--crate-type", "cdylib", "-o", "libinterop.so", "callee.rs"], output);
        await RunToolAsync("rustc", [.. common, "-L", $"native={linkAgainst}", "-l", "dylib=interop",
            "-o", "caller", "caller.rs"], output);
    }

    private static async Task BuildCSharpAsync(string sources, string generated, string output)
    {
        foreach (var project in (string[])["caller", "callee"])
        {
            await RunToolAsync("dotnet", ["publish", Path.Combine(sources, project, $"{project}.csproj"),
                "--use-current-runtime", "--self-contained", project == "callee" ? "true" : "false",
                "--artifacts-path", Path.Combine(output, "artifacts"),
                "-o", project == "caller" ? output : Path.Combine(output, "native"),
                $"-p:GeneratedSource={Path.Combine(generated, "interop.cs")}"], sources);
        }

        File.Copy(Path.Combine(output, "native", "libcallee.so"), Path.Combine(output, "libinterop.so"));
    }

    private static async Task RunToolAsync(string tool, IEnumerable<string> arguments, string workingDirectory)
    {
        var args = arguments.ToList();
        var (exitCode, output) = await RunProcessAsync(tool, args, workingDirectory);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"{tool} {string.Join(' ', args)} exited with {exitCode}:\n{output}");
        }
    }

    private static async Task<(int ExitCode, string Output)> RunProcessAsync(
        string program, IEnumerable<string> arguments, string workingDirectory, string? libraryPath = null)
    {
        var startInfo = new ProcessStartInfo(program, arguments)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        if (libraryPath is not null)
        {
            startInfo.Environment["LD_LIBRARY_PATH"] = libraryPath;
        }

        using var process = Process.Start(startInfo)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await stdout + await stderr);
    }

    private static string CreateDirectory(string parent, string name)
        => Directory.CreateDirectory(Path.Combine(parent, name)).FullName;

    private static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}
