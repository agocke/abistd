using Antlr4.Runtime;
using Idl.Generator.Parsing;

namespace Idl.Generator;

public static class IdlDocument
{
    public static IReadOnlyList<StructInfo> Parse(string source) => Parse(source, strict: false);

    /// <summary>Parses <paramref name="source"/>, throwing on any lexer/parser syntax error
    /// instead of silently recovering (ANTLR's default behavior).</summary>
    public static IReadOnlyList<StructInfo> ParseStrict(string source) => Parse(source, strict: true);

    private static IReadOnlyList<StructInfo> Parse(string source, bool strict)
    {
        var lexer = new IdlLexer(new AntlrInputStream(source));
        var tokens = new CommonTokenStream(lexer);
        var parser = new IdlParser(tokens);

        if (strict)
        {
            lexer.RemoveErrorListeners();
            parser.RemoveErrorListeners();
            lexer.AddErrorListener(ThrowingErrorListener.Instance);
            parser.AddErrorListener(ThrowingErrorListener.Instance);
        }

        var fileCtx = parser.file();
        var structs = new List<StructInfo>();

        foreach (var decl in fileCtx.declaration())
        {
            var structDecl = decl.structDecl();
            if (structDecl is null)
            {
                continue;
            }

            var fields = structDecl.field()
                .Select(f => new FieldInfo(f.IDENTIFIER().GetText(), f.type().GetText()))
                .ToList();

            structs.Add(new StructInfo(structDecl.IDENTIFIER().GetText(), fields));
        }

        return structs;
    }
}

public sealed class IdlSyntaxException(int line, int column, string message)
    : Exception($"line {line}:{column} {message}");

file sealed class ThrowingErrorListener : IAntlrErrorListener<int>, IAntlrErrorListener<IToken>
{
    public static readonly ThrowingErrorListener Instance = new();

    public void SyntaxError(TextWriter output, IRecognizer recognizer, int offendingSymbol,
        int line, int charPositionInLine, string msg, RecognitionException e)
        => throw new IdlSyntaxException(line, charPositionInLine, msg);

    public void SyntaxError(TextWriter output, IRecognizer recognizer, IToken offendingSymbol,
        int line, int charPositionInLine, string msg, RecognitionException e)
        => throw new IdlSyntaxException(line, charPositionInLine, msg);
}
