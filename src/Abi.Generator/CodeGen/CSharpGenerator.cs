using System.Text;

namespace Abi.Generator.CodeGen;

/// <remarks>
/// <c>bool</c> is always <c>byte</c> at the native boundary. Under .NET's default marshalling a
/// <c>bool</c> in a signature is a 4-byte Win32 BOOL, which reads bits the callee is allowed to leave
/// undefined, and a <c>bool</c> field makes its struct non-blittable, which
/// <c>UnmanagedCallersOnly</c> rejects. Struct fields and functions convert to and from <c>bool</c>;
/// function-pointer types have nowhere to put a conversion, so they expose the <c>byte</c>.
/// </remarks>
public static class CSharpGenerator
{
    public static string Generate(AbiFile file, string libraryName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using System.Runtime.InteropServices;");

        foreach (var s in file.Structs)
        {
            sb.AppendLine();
            sb.AppendLine("[StructLayout(LayoutKind.Sequential)]");
            var unsafeModifier = HasFunctionPointerField(s) ? "unsafe " : "";
            sb.AppendLine($"public {unsafeModifier}struct {ReservedNames.EscapeCSharp(s.Name)}");
            sb.AppendLine("{");
            var memberNames = s.Fields.Select(f => f.Name).ToHashSet();
            foreach (var field in s.Fields)
            {
                var name = ReservedNames.EscapeCSharp(field.Name);
                if (IsBool(field.Type))
                {
                    var storage = AddUniqueName(memberNames, $"_{field.Name}");
                    sb.AppendLine($"    private byte {storage};");
                    sb.AppendLine($"    public bool {name} {{ readonly get => {storage} != 0; set => {storage} = value ? (byte)1 : (byte)0; }}");
                }
                else
                {
                    sb.AppendLine($"    public {MapType(field.Type)} {name};");
                }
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

                AppendFunction(sb, fn, libraryName);
            }
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    private static void AppendFunction(StringBuilder sb, FunctionInfo fn, string libraryName)
    {
        var name = ReservedNames.EscapeCSharp(fn.Name);
        var nativeParams = string.Join(", ", fn.Params.Select(p => $"{MapType(p.Type)} {ReservedNames.EscapeCSharp(p.Name)}"));
        var nativeReturn = MapReturnType(fn.ReturnType);

        var returnsBool = IsBool(fn.ReturnType);
        if (!returnsBool && !fn.Params.Any(p => IsBool(p.Type)))
        {
            sb.AppendLine($"    [DllImport(\"{libraryName}\")]");
            sb.AppendLine($"    public static extern {nativeReturn} {name}({nativeParams});");
            return;
        }

        var native = AddUniqueName(fn.Params.Select(p => p.Name).ToHashSet(), "native");
        var publicParams = string.Join(", ", fn.Params.Select(p =>
            $"{(IsBool(p.Type) ? "bool" : MapType(p.Type))} {ReservedNames.EscapeCSharp(p.Name)}"));
        var arguments = string.Join(", ", fn.Params.Select(p =>
            ReservedNames.EscapeCSharp(p.Name) + (IsBool(p.Type) ? " ? (byte)1 : (byte)0" : "")));
        var call = $"{native}({arguments})" + (returnsBool ? " != 0" : "");

        sb.AppendLine($"    public static {(returnsBool ? "bool" : nativeReturn)} {name}({publicParams})");
        sb.AppendLine("    {");
        sb.AppendLine($"        {(fn.ReturnType is null ? "" : "return ")}{call};");
        sb.AppendLine();
        sb.AppendLine($"        [DllImport(\"{libraryName}\", EntryPoint = \"{fn.Name}\")]");
        sb.AppendLine($"        static extern {nativeReturn} {native}({nativeParams});");
        sb.AppendLine("    }");
    }

    private static bool IsBool(TypeRef? type) => type is NamedTypeRef { Name: "bool" };

    private static string AddUniqueName(HashSet<string> taken, string candidate)
    {
        while (!taken.Add(candidate))
        {
            candidate = $"_{candidate}";
        }

        return candidate;
    }

    private static bool HasFunctionPointerField(StructInfo s) => s.Fields.Any(f => f.Type is FunctionPointerTypeRef);

    private static string MapReturnType(TypeRef? type) => type is null ? "void" : MapType(type);

    /// <summary>Maps to the type used at the native boundary, where <c>bool</c> is <c>byte</c>.</summary>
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
        "bool" => "byte",
        _ => ReservedNames.EscapeCSharp(type), // struct reference, validated by AbiResolver
    };
}
