namespace Stride.Core.CompilerServices.Definitions;

internal readonly record struct NamespaceParent
{
    public object Value { get; }

    public NamespaceParent(Assembly value) => Value = value;
    public NamespaceParent(Namespace value) => Value = value;

    public static implicit operator NamespaceParent(Assembly value) => new NamespaceParent(value);
    public static implicit operator NamespaceParent(Namespace value) => new NamespaceParent(value);
}
