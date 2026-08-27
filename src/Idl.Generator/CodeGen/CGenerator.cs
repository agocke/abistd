using System.Text;

namespace Idl.Generator.CodeGen;

public static class CGenerator
{
    public static string Generate(IdlFile file, string headerGuard)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"#ifndef {headerGuard}");
        sb.AppendLine($"#define {headerGuard}");
        sb.AppendLine();
        sb.AppendLine("#include <stdint.h>");
        if (UsesBool(file))
        {
            sb.AppendLine("#include <stdbool.h>");
        }

        foreach (var s in file.Structs)
        {
            sb.AppendLine();
            sb.AppendLine($"typedef struct {s.Name}");
            sb.AppendLine("{");
            foreach (var field in s.Fields)
            {
                sb.AppendLine($"    {Declare(field.Type, field.Name)};");
            }
            sb.AppendLine($"}} {s.Name};");
        }

        foreach (var fn in file.Functions)
        {
            sb.AppendLine();
            sb.AppendLine($"{Declare(fn.ReturnType, $"{fn.Name}({DeclareParams(fn.Params)})")};");
        }

        sb.AppendLine();
        sb.AppendLine($"#endif // {headerGuard}");
        return sb.ToString();
    }

    /// <summary>Builds a C declarator for <paramref name="type"/> around <paramref name="inner"/>
    /// (a name, or a name already wrapped by an enclosing declarator), following C's inside-out
    /// declarator syntax. A null <paramref name="type"/> means void.</summary>
    private static string Declare(TypeRef? type, string inner) => type switch
    {
        null => $"void {inner}",
        NamedTypeRef named => $"{MapType(named.Name)} {inner}",
        FunctionPointerTypeRef fnPtr => Declare(fnPtr.ReturnType, $"(*{inner})({DeclareParams(fnPtr.Params)})"),
        _ => throw new NotSupportedException($"unknown type ref '{type.GetType()}'"),
    };

    private static string DeclareParams(IReadOnlyList<ParamInfo> parameters)
        => parameters.Count == 0
            ? "void"
            : string.Join(", ", parameters.Select(p => Declare(p.Type, p.Name)));

    private static bool UsesBool(IdlFile file)
        => file.Structs.SelectMany(s => s.Fields).Any(f => TypeUsesBool(f.Type))
        || file.Functions.Any(fn =>
            fn.Params.Any(p => TypeUsesBool(p.Type)) || (fn.ReturnType is { } r && TypeUsesBool(r)));

    private static bool TypeUsesBool(TypeRef type) => type switch
    {
        NamedTypeRef named => named.Name == "bool",
        FunctionPointerTypeRef fnPtr =>
            fnPtr.Params.Any(p => TypeUsesBool(p.Type)) || (fnPtr.ReturnType is { } r && TypeUsesBool(r)),
        _ => throw new NotSupportedException($"unknown type ref '{type.GetType()}'"),
    };

    private static string MapType(string type) => type switch
    {
        "i8" => "int8_t",
        "i16" => "int16_t",
        "i32" => "int32_t",
        "i64" => "int64_t",
        "u8" => "uint8_t",
        "u16" => "uint16_t",
        "u32" => "uint32_t",
        "u64" => "uint64_t",
        "f32" => "float",
        "f64" => "double",
        "bool" => "bool",
        _ => type, // struct reference, validated by IdlResolver
    };
}
