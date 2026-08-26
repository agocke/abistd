namespace Idl.Generator;

public sealed class IdlSemanticException(string message) : Exception(message);

/// <summary>Validates a parsed document and returns its structs topologically
/// sorted by field-reference dependency (dependencies before dependents), which
/// every backend uses so C's "must be defined before use" requirement is met.</summary>
public static class IdlResolver
{
    public static IReadOnlyList<StructInfo> Resolve(IReadOnlyList<StructInfo> structs)
    {
        var byName = new Dictionary<string, StructInfo>();
        foreach (var s in structs)
        {
            if (!byName.TryAdd(s.Name, s))
            {
                throw new IdlSemanticException($"duplicate struct '{s.Name}'");
            }
        }

        foreach (var s in structs)
        {
            foreach (var field in s.Fields)
            {
                if (!PrimitiveTypes.Names.Contains(field.Type) && !byName.ContainsKey(field.Type))
                {
                    throw new IdlSemanticException(
                        $"struct '{s.Name}' field '{field.Name}' references unknown type '{field.Type}'");
                }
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

                throw new IdlSemanticException($"circular struct reference involving '{s.Name}'");
            }

            state[s.Name] = VisitState.Visiting;

            foreach (var field in s.Fields)
            {
                if (byName.TryGetValue(field.Type, out var dependency))
                {
                    Visit(dependency);
                }
            }

            state[s.Name] = VisitState.Done;
            sorted.Add(s);
        }

        foreach (var s in structs)
        {
            Visit(s);
        }

        return sorted;
    }

    private enum VisitState
    {
        Visiting,
        Done,
    }
}
