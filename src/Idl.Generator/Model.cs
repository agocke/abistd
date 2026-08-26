namespace Idl.Generator;

public sealed record FieldInfo(string Name, string Type);

public sealed record StructInfo(string Name, IReadOnlyList<FieldInfo> Fields);
