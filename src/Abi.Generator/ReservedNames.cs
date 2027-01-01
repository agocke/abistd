namespace Abi.Generator;

/// <summary>Names that mean something else in a target language. C# and Rust can escape nearly all
/// of theirs, so those stay usable in <c>.abi</c> files; C can't escape any.</summary>
public static class ReservedNames
{
    /// <summary>C keywords (through C23) and the Rust names that <c>r#</c> doesn't accept.</summary>
    public static readonly IReadOnlySet<string> Unescapable = new HashSet<string>
    {
        "alignas", "alignof", "auto", "bool", "break", "case", "char", "const", "constexpr", "continue",
        "default", "do", "double", "else", "enum", "extern", "false", "float", "for", "goto", "if",
        "inline", "int", "long", "nullptr", "register", "restrict", "return", "short", "signed",
        "sizeof", "static", "static_assert", "struct", "switch", "thread_local", "true", "typedef",
        "typeof", "typeof_unqual", "union", "unsigned", "void", "volatile", "while",
        "_Alignas", "_Alignof", "_Atomic", "_BitInt", "_Bool", "_Complex", "_Decimal128", "_Decimal32",
        "_Decimal64", "_Generic", "_Imaginary", "_Noreturn", "_Static_assert", "_Thread_local",

        "_", "crate", "self", "Self", "super",
    };

    private static readonly HashSet<string> s_csharp =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class",
        "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event",
        "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if",
        "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new",
        "null", "object", "operator", "out", "override", "params", "private", "protected", "public",
        "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static",
        "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong",
        "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",

        // Contextual keywords that can't be used bare as a type name.
        "await", "dynamic", "extension", "file", "nint", "notnull", "nuint", "partial", "record",
        "required", "scoped", "unmanaged", "var", "where", "yield",
    ];

    private static readonly HashSet<string> s_rust =
    [
        "abstract", "as", "async", "await", "become", "box", "break", "const", "continue", "do", "dyn",
        "else", "enum", "extern", "false", "final", "fn", "for", "gen", "if", "impl", "in", "let",
        "loop", "macro", "match", "mod", "move", "mut", "override", "priv", "pub", "ref", "return",
        "static", "struct", "trait", "true", "try", "type", "typeof", "unsafe", "unsized", "use",
        "virtual", "where", "while", "yield",
    ];

    public static string EscapeCSharp(string name) => s_csharp.Contains(name) ? $"@{name}" : name;

    public static string EscapeRust(string name) => s_rust.Contains(name) ? $"r#{name}" : name;
}
