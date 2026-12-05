namespace Stride.Core.CompilerServices.Definitions;

internal readonly record struct TypeDefinitionParent
{
    public object? Value { get; }

    public TypeDefinitionParent(Assembly value) => Value = value;
    public TypeDefinitionParent(Namespace value) => Value = value;
    public TypeDefinitionParent(TypeDefinition value) => Value = value;

    public static implicit operator TypeDefinitionParent(Assembly value) => new TypeDefinitionParent(value);
    public static implicit operator TypeDefinitionParent(Namespace value) => new TypeDefinitionParent(value);
    public static implicit operator TypeDefinitionParent(TypeDefinition value) => new TypeDefinitionParent(value);
    public static explicit operator TypeDefinitionParent(NamespaceParent value) => value.Value switch
    {
        Assembly assembly => new TypeDefinitionParent(assembly),
        Namespace ns => new TypeDefinitionParent(ns),
        _ => default,
    };
}
