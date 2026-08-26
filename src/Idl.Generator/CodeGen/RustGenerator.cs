using System.Text;

namespace Idl.Generator.CodeGen;

public static class RustGenerator
{
    public static string Generate(IReadOnlyList<StructInfo> structs)
    {
        var sb = new StringBuilder();

        for (var i = 0; i < structs.Count; i++)
        {
            var s = structs[i];
            if (i > 0)
            {
                sb.AppendLine();
            }

            sb.AppendLine("#[repr(C)]");
            sb.AppendLine($"pub struct {s.Name} {{");
            foreach (var field in s.Fields)
            {
                sb.AppendLine($"    pub {field.Name}: {MapType(field.Type)},");
            }
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    private static string MapType(string type) => type switch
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
        _ => type, // struct reference, validated by IdlResolver
    };
}
