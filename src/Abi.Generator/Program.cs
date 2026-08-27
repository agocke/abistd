using Abi.Generator;
using Abi.Generator.CodeGen;

if (args.Length is not (1 or 2))
{
    Console.Error.WriteLine("usage: abigen <path-to-abi-file> [output-dir]");
    return 1;
}

var inputPath = args[0];
var outputDir = args.Length == 2 ? args[1] : Path.GetDirectoryName(Path.GetFullPath(inputPath))!;
Directory.CreateDirectory(outputDir);

var stem = Path.GetFileNameWithoutExtension(inputPath);
var text = File.ReadAllText(inputPath);

AbiFile file;
try
{
    file = AbiResolver.Resolve(AbiDocument.ParseStrict(text));
}
catch (Exception ex) when (ex is AbiSyntaxException or AbiSemanticException)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}

var headerGuard = stem.ToUpperInvariant().Replace('-', '_').Replace('.', '_') + "_H";

File.WriteAllText(Path.Combine(outputDir, $"{stem}.h"), CGenerator.Generate(file, headerGuard));
File.WriteAllText(Path.Combine(outputDir, $"{stem}.cs"), CSharpGenerator.Generate(file, stem));
File.WriteAllText(Path.Combine(outputDir, $"{stem}.rs"), RustGenerator.Generate(file));

return 0;
