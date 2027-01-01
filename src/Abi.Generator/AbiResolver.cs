namespace Abi.Generator;

public sealed class AbiSemanticException(string message) : Exception(message);

/// <summary>Validates a parsed document and returns its structs topologically
/// sorted by field-reference dependency (dependencies before dependents), which
/// every backend uses so C's "must be defined before use" requirement is met.</summary>
public static class AbiResolver
{
    public static AbiFile Resolve(AbiFile file)
    {
        ValidateDeclarations(file);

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

    /// <summary>Rejects declarations that parse but that some backend can't represent faithfully.</summary>
    private static void ValidateDeclarations(AbiFile file)
    {
        foreach (var s in file.Structs)
        {
            var owner = $"struct '{s.Name}'";
            CheckName(s.Name, owner);
            CheckAttributes(s.Attributes, owner);

            if (PrimitiveTypes.Names.Contains(s.Name))
            {
                throw new AbiSemanticException($"{owner} has the same name as a primitive type");
            }

            // Zero bytes in Rust and GNU C, one byte in C++ and C#, and not valid ISO C at all.
            if (s.Fields.Count == 0)
            {
                throw new AbiSemanticException($"{owner} has no fields; empty structs have no portable layout");
            }

            foreach (var field in s.Fields)
            {
                var description = $"{owner} field '{field.Name}'";
                CheckName(field.Name, description);
                CheckAttributes(field.Attributes, description);
                CheckType(field.Type, description);
            }
        }

        foreach (var fn in file.Functions)
        {
            var owner = $"function '{fn.Name}'";
            CheckName(fn.Name, owner);
            CheckAttributes(fn.Attributes, owner);
            CheckSignature(fn.Params, fn.ReturnType, owner);
        }
    }

    private static void CheckSignature(IReadOnlyList<ParamInfo> parameters, TypeRef? returnType, string owner)
    {
        foreach (var param in parameters)
        {
            var description = $"{owner} parameter '{param.Name}'";
            CheckName(param.Name, description);
            CheckAttributes(param.Attributes, description);
            CheckType(param.Type, description);
        }

        if (returnType is not null)
        {
            CheckType(returnType, $"{owner} return type");
        }
    }

    private static void CheckType(TypeRef type, string owner)
    {
        if (type is FunctionPointerTypeRef fnPtr)
        {
            CheckSignature(fnPtr.Params, fnPtr.ReturnType, owner);
        }
    }

    private static void CheckName(string name, string description)
    {
        if (ReservedNames.Unescapable.Contains(name))
        {
            throw new AbiSemanticException($"{description} uses a name that is reserved in C or Rust");
        }
    }

    private static void CheckAttributes(IReadOnlyList<AttributeInfo> attributes, string description)
    {
        if (attributes.Count > 0)
        {
            throw new AbiSemanticException($"{description} has unknown attribute '{attributes[0].Name}'");
        }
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
