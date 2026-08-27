namespace Abi.Generator;

public abstract record TypeRef;

public sealed record NamedTypeRef(string Name) : TypeRef;

/// A function-pointer type (IDL `fn*(...)`). A null <see cref="ReturnType"/> means void.
public sealed record FunctionPointerTypeRef(IReadOnlyList<ParamInfo> Params, TypeRef? ReturnType) : TypeRef;

public sealed record FieldInfo(string Name, TypeRef Type);

public sealed record StructInfo(string Name, IReadOnlyList<FieldInfo> Fields);

public sealed record ParamInfo(string Name, TypeRef Type);

/// A top-level `fn` declaration. A null <see cref="ReturnType"/> means void.
public sealed record FunctionInfo(string Name, IReadOnlyList<ParamInfo> Params, TypeRef? ReturnType);

public sealed record AbiFile(IReadOnlyList<StructInfo> Structs, IReadOnlyList<FunctionInfo> Functions);
