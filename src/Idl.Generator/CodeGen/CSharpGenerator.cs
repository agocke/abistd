using System.Text;

namespace Idl.Generator.CodeGen;

public static class CSharpGenerator
{
    public static string Generate(IReadOnlyList<StructInfo> structs)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using System.Runtime.InteropServices;");

        foreach (var s in structs)
        {
            sb.AppendLine();
            sb.AppendLine("[StructLayout(LayoutKind.Sequential)]");
            sb.AppendLine($"public struct {s.Name}");
            sb.AppendLine("{");
            foreach (var field in s.Fields)
            {
                if (field.Type == "bool")
                {
                    sb.AppendLine("    [MarshalAs(UnmanagedType.I1)]");
                }

                sb.AppendLine($"    public {MapType(field.Type)} {field.Name};");
            }
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    private static string MapType(string type) => type switch
    {
        "i8" => "sbyte",
        "i16" => "short",
        "i32" => "int",
        "i64" => "long",
        "u8" => "byte",
        "u16" => "ushort",
        "u32" => "uint",
        "u64" => "ulong",
        "f32" => "float",
        "f64" => "double",
        "bool" => "bool",
        _ => type, // struct reference, validated by IdlResolver
    };
}
