using Antlr4.Runtime;
using Abi.Generator.Parsing;

namespace Abi.Generator;

public static class AbiDocument
{
    public static AbiFile Parse(string source) => Parse(source, strict: false);

    /// <summary>Parses <paramref name="source"/>, throwing on any lexer/parser syntax error
    /// instead of silently recovering (ANTLR's default behavior).</summary>
    public static AbiFile ParseStrict(string source) => Parse(source, strict: true);

    private static AbiFile Parse(string source, bool strict)
    {
        var lexer = new AbiLexer(new AntlrInputStream(source));
        var tokens = new CommonTokenStream(lexer);
        var parser = new AbiParser(tokens);

        if (strict)
        {
            lexer.RemoveErrorListeners();
            parser.RemoveErrorListeners();
            lexer.AddErrorListener(ThrowingErrorListener.Instance);
            parser.AddErrorListener(ThrowingErrorListener.Instance);
        }

        var fileCtx = parser.file();
        var structs = new List<StructInfo>();
        var functions = new List<FunctionInfo>();

        foreach (var decl in fileCtx.declaration())
        {
            if (decl.structDecl() is { } structDecl)
            {
                var fields = structDecl.field()
                    .Select(f => new FieldInfo(f.IDENTIFIER().GetText(), ParseType(f.type()))
                    {
                        Attributes = ParseAttributes(f.attribute()),
                    })
                    .ToList();

                structs.Add(new StructInfo(structDecl.IDENTIFIER().GetText(), fields)
                {
                    Attributes = ParseAttributes(structDecl.attribute()),
                });
            }
            else if (decl.fnDecl() is { } fnDecl)
            {
                functions.Add(new FunctionInfo(
                    fnDecl.IDENTIFIER().GetText(),
                    ParseParams(fnDecl.paramList()),
                    fnDecl.type() is { } returnType ? ParseType(returnType) : null)
                {
                    Attributes = ParseAttributes(fnDecl.attribute()),
                });
            }
        }

        return new AbiFile(structs, functions);
    }

    private static IReadOnlyList<ParamInfo> ParseParams(AbiParser.ParamListContext? paramList)
        => paramList?.param()
            .Select(p => new ParamInfo(p.IDENTIFIER().GetText(), ParseType(p.type()))
            {
                Attributes = ParseAttributes(p.attribute()),
            })
            .ToList()
            ?? [];

    private static IReadOnlyList<AttributeInfo> ParseAttributes(AbiParser.AttributeContext[] attributes)
        => attributes.Select(a => new AttributeInfo(a.IDENTIFIER().GetText())).ToArray();

    private static TypeRef ParseType(AbiParser.TypeContext ctx)
        => ctx.IDENTIFIER() is { } identifier
            ? new NamedTypeRef(identifier.GetText())
            : new FunctionPointerTypeRef(
                ParseParams(ctx.paramList()),
                ctx.type() is { } returnType ? ParseType(returnType) : null);
}

public sealed class AbiSyntaxException(int line, int column, string message)
    : Exception($"line {line}:{column} {message}");

file sealed class ThrowingErrorListener : IAntlrErrorListener<int>, IAntlrErrorListener<IToken>
{
    public static readonly ThrowingErrorListener Instance = new();

    public void SyntaxError(TextWriter output, IRecognizer recognizer, int offendingSymbol,
        int line, int charPositionInLine, string msg, RecognitionException e)
        => throw new AbiSyntaxException(line, charPositionInLine, msg);

    public void SyntaxError(TextWriter output, IRecognizer recognizer, IToken offendingSymbol,
        int line, int charPositionInLine, string msg, RecognitionException e)
        => throw new AbiSyntaxException(line, charPositionInLine, msg);
}
