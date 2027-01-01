namespace Abi.Generator;

public abstract record TypeRef;

public sealed record NamedTypeRef(string Name) : TypeRef;

/// A function-pointer type (IDL `fn*(...)`). A null <see cref="ReturnType"/> means void.
public sealed record FunctionPointerTypeRef(IReadOnlyList<ParamInfo> Params, TypeRef? ReturnType) : TypeRef;

/// An attribute as written in source. No attributes are defined yet, so
/// <see cref="AbiResolver"/> rejects all of them rather than dropping them silently.
public sealed record AttributeInfo(string Name);

public sealed record FieldInfo(string Name, TypeRef Type)
{
    public IReadOnlyList<AttributeInfo> Attributes { get; init; } = [];
}

public sealed record StructInfo(string Name, IReadOnlyList<FieldInfo> Fields)
{
    public IReadOnlyList<AttributeInfo> Attributes { get; init; } = [];
}

public sealed record ParamInfo(string Name, TypeRef Type)
{
    public IReadOnlyList<AttributeInfo> Attributes { get; init; } = [];
}

/// A top-level `fn` declaration. A null <see cref="ReturnType"/> means void.
public sealed record FunctionInfo(string Name, IReadOnlyList<ParamInfo> Params, TypeRef? ReturnType)
{
    public IReadOnlyList<AttributeInfo> Attributes { get; init; } = [];
}

public sealed record AbiFile(IReadOnlyList<StructInfo> Structs, IReadOnlyList<FunctionInfo> Functions);
