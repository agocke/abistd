namespace Abi.Generator;

public sealed class AbiSemanticException(string message) : Exception(message);

/// <summary>Validates a parsed document and returns its structs topologically
/// sorted by field-reference dependency (dependencies before dependents), which
/// every backend uses so C's "must be defined before use" requirement is met.</summary>
public static class AbiResolver
{
    public static AbiFile Resolve(AbiFile file)
    {
        var byName = new Dictionary<string, StructInfo>();
        foreach (var s in file.Structs)
        {
            if (!byName.TryAdd(s.Name, s))
            {
                throw new AbiSemanticException($"duplicate struct '{s.Name}'");
            }
        }

        foreach (var s in file.Structs)
        {
            foreach (var field in s.Fields)
            {
                if (!IsKnownType(field.Type, byName))
                {
                    throw new AbiSemanticException(
                        $"struct '{s.Name}' field '{field.Name}' references unknown type '{DescribeType(field.Type)}'");
                }
            }
        }

        var functionNames = new HashSet<string>();
        foreach (var fn in file.Functions)
        {
            if (!functionNames.Add(fn.Name))
            {
                throw new AbiSemanticException($"duplicate function '{fn.Name}'");
            }

            foreach (var param in fn.Params)
            {
                if (!IsKnownType(param.Type, byName))
                {
                    throw new AbiSemanticException(
                        $"function '{fn.Name}' parameter '{param.Name}' references unknown type '{DescribeType(param.Type)}'");
                }
            }

            if (fn.ReturnType is { } returnType && !IsKnownType(returnType, byName))
            {
                throw new AbiSemanticException(
                    $"function '{fn.Name}' return type '{DescribeType(returnType)}' is unknown");
            }
        }

        var sorted = new List<StructInfo>();
        var state = new Dictionary<string, VisitState>();

        void Visit(StructInfo s)
        {
            if (state.TryGetValue(s.Name, out var current))
            {
                if (current == VisitState.Done)
                {
                    return;
                }

                throw new AbiSemanticException($"circular struct reference involving '{s.Name}'");
            }

            state[s.Name] = VisitState.Visiting;

            foreach (var field in s.Fields)
            {
                if (field.Type is NamedTypeRef named && byName.TryGetValue(named.Name, out var dependency))
                {
                    Visit(dependency);
                }
            }

            state[s.Name] = VisitState.Done;
            sorted.Add(s);
        }

        foreach (var s in file.Structs)
        {
            Visit(s);
        }

        return new AbiFile(sorted, file.Functions);
    }

    private static bool IsKnownType(TypeRef type, IReadOnlyDictionary<string, StructInfo> byName) => type switch
    {
        NamedTypeRef named => PrimitiveTypes.Names.Contains(named.Name) || byName.ContainsKey(named.Name),
        FunctionPointerTypeRef fnPtr =>
            fnPtr.Params.All(p => IsKnownType(p.Type, byName))
            && (fnPtr.ReturnType is null || IsKnownType(fnPtr.ReturnType, byName)),
        _ => throw new NotSupportedException($"unknown type ref '{type.GetType()}'"),
    };

    private static string DescribeType(TypeRef type) => type switch
    {
        NamedTypeRef named => named.Name,
        FunctionPointerTypeRef fnPtr => $"fn*({string.Join(", ", fnPtr.Params.Select(p => DescribeType(p.Type)))})"
            + (fnPtr.ReturnType is { } ret ? $" -> {DescribeType(ret)}" : string.Empty),
        _ => throw new NotSupportedException($"unknown type ref '{type.GetType()}'"),
    };

    private enum VisitState
    {
        Visiting,
        Done,
    }
}
