using System.Text;

namespace Idl.Generator.CodeGen;

public static class CSharpGenerator
{
    public static string Generate(IdlFile file, string libraryName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using System.Runtime.InteropServices;");

        foreach (var s in file.Structs)
        {
            sb.AppendLine();
            sb.AppendLine("[StructLayout(LayoutKind.Sequential)]");
            var unsafeModifier = HasFunctionPointerField(s) ? "unsafe " : "";
            sb.AppendLine($"public {unsafeModifier}struct {s.Name}");
            sb.AppendLine("{");
            foreach (var field in s.Fields)
            {
                if (field.Type is NamedTypeRef { Name: "bool" })
                {
                    sb.AppendLine("    [MarshalAs(UnmanagedType.I1)]");
                }

                sb.AppendLine($"    public {MapType(field.Type)} {field.Name};");
            }
            sb.AppendLine("}");
        }

        if (file.Functions.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("public static unsafe class NativeMethods");
            sb.AppendLine("{");
            for (var i = 0; i < file.Functions.Count; i++)
            {
                var fn = file.Functions[i];
                if (i > 0)
                {
                    sb.AppendLine();
                }

                var parameters = string.Join(", ", fn.Params.Select(p => $"{MapType(p.Type)} {p.Name}"));
                sb.AppendLine($"    [DllImport(\"{libraryName}\")]");
                sb.AppendLine($"    public static extern {MapReturnType(fn.ReturnType)} {fn.Name}({parameters});");
            }
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    private static bool HasFunctionPointerField(StructInfo s) => s.Fields.Any(f => f.Type is FunctionPointerTypeRef);

    private static string MapReturnType(TypeRef? type) => type is null ? "void" : MapType(type);

    private static string MapType(TypeRef type) => type switch
    {
        NamedTypeRef named => MapPrimitive(named.Name),
        FunctionPointerTypeRef fnPtr => $"delegate* unmanaged[Cdecl]<{string.Join(", ",
            fnPtr.Params.Select(p => MapType(p.Type)).Append(MapReturnType(fnPtr.ReturnType)))}>",
        _ => throw new NotSupportedException($"unknown type ref '{type.GetType()}'"),
    };

    private static string MapPrimitive(string type) => type switch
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
