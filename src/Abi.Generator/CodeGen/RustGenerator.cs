using System.Text;

namespace Abi.Generator.CodeGen;

public static class RustGenerator
{
    public static string Generate(AbiFile file)
    {
        var sb = new StringBuilder();
        var wroteAnything = false;

        for (var i = 0; i < file.Structs.Count; i++)
        {
            var s = file.Structs[i];
            if (i > 0)
            {
                sb.AppendLine();
            }

            sb.AppendLine("#[repr(C)]");
            sb.AppendLine($"pub struct {ReservedNames.EscapeRust(s.Name)} {{");
            foreach (var field in s.Fields)
            {
                sb.AppendLine($"    pub {ReservedNames.EscapeRust(field.Name)}: {MapType(field.Type)},");
            }
            sb.AppendLine("}");
            wroteAnything = true;
        }

        if (file.Functions.Count > 0)
        {
            if (wroteAnything)
            {
                sb.AppendLine();
            }

            // Required by the 2024 edition; accepted by every edition since Rust 1.82.
            sb.AppendLine("unsafe extern \"C\" {");
            foreach (var fn in file.Functions)
            {
                var parameters = string.Join(", ", fn.Params.Select(p => $"{ReservedNames.EscapeRust(p.Name)}: {MapType(p.Type)}"));
                sb.AppendLine($"    pub fn {ReservedNames.EscapeRust(fn.Name)}({parameters}){ReturnSuffix(fn.ReturnType)};");
            }
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    /// <summary>Function-pointer types always carry <c>extern "C"</c> — Rust's bare <c>fn(...)</c>
    /// type uses an unspecified calling convention, which would silently break ABI compatibility
    /// with the <c>#[repr(C)]</c> struct the pointer is embedded in.</summary>
    private static string MapType(TypeRef type) => type switch
    {
        NamedTypeRef named => MapPrimitive(named.Name),
        FunctionPointerTypeRef fnPtr =>
            $"extern \"C\" fn({string.Join(", ", fnPtr.Params.Select(p => MapType(p.Type)))}){ReturnSuffix(fnPtr.ReturnType)}",
        _ => throw new NotSupportedException($"unknown type ref '{type.GetType()}'"),
    };

    private static string ReturnSuffix(TypeRef? returnType) => returnType is null ? "" : $" -> {MapType(returnType)}";

    private static string MapPrimitive(string type) => type switch
    {
        "i8" => "i8",
        "i16" => "i16",
        "i32" => "i32",
        "i64" => "i64",
        "u8" => "u8",
        "u16" => "u16",
        "u32" => "u32",
        "u64" => "u64",
        "f32" => "f32",
        "f64" => "f64",
        "bool" => "bool",
        _ => ReservedNames.EscapeRust(type), // struct reference, validated by AbiResolver
    };
}
