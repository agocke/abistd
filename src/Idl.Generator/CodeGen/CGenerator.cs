using System.Text;

namespace Idl.Generator.CodeGen;

public static class CGenerator
{
    public static string Generate(IReadOnlyList<StructInfo> structs, string headerGuard)
    {
        var usesBool = structs.SelectMany(s => s.Fields).Any(f => f.Type == "bool");

        var sb = new StringBuilder();
        sb.AppendLine($"#ifndef {headerGuard}");
        sb.AppendLine($"#define {headerGuard}");
        sb.AppendLine();
        sb.AppendLine("#include <stdint.h>");
        if (usesBool)
        {
            sb.AppendLine("#include <stdbool.h>");
        }

        foreach (var s in structs)
        {
            sb.AppendLine();
            sb.AppendLine($"typedef struct {s.Name}");
            sb.AppendLine("{");
            foreach (var field in s.Fields)
            {
                sb.AppendLine($"    {MapType(field.Type)} {field.Name};");
            }
            sb.AppendLine($"}} {s.Name};");
        }

        sb.AppendLine();
        sb.AppendLine($"#endif // {headerGuard}");
        return sb.ToString();
    }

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
