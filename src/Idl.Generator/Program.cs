using Idl.Generator;
using Idl.Generator.CodeGen;

if (args.Length is not (1 or 2))
{
    Console.Error.WriteLine("usage: idlc <path-to-idl-file> [output-dir]");
    return 1;
}

var inputPath = args[0];
var outputDir = args.Length == 2 ? args[1] : Path.GetDirectoryName(Path.GetFullPath(inputPath))!;
Directory.CreateDirectory(outputDir);

var stem = Path.GetFileNameWithoutExtension(inputPath);
var text = File.ReadAllText(inputPath);

IReadOnlyList<StructInfo> structs;
try
{
    structs = IdlResolver.Resolve(IdlDocument.ParseStrict(text));
}
catch (Exception ex) when (ex is IdlSyntaxException or IdlSemanticException)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}

var headerGuard = stem.ToUpperInvariant().Replace('-', '_').Replace('.', '_') + "_H";

File.WriteAllText(Path.Combine(outputDir, $"{stem}.h"), CGenerator.Generate(structs, headerGuard));
File.WriteAllText(Path.Combine(outputDir, $"{stem}.cs"), CSharpGenerator.Generate(structs));
File.WriteAllText(Path.Combine(outputDir, $"{stem}.rs"), RustGenerator.Generate(structs));

return 0;
