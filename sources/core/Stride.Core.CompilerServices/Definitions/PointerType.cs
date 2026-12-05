namespace Stride.Core.CompilerServices.Definitions;

internal sealed record PointerType(TypeBase ElementType) : TypeBase
{
    public override string FullName => $"{ElementType.FullName}*";
    public override TypeBase InstantiateGenericParameters(ReadOnlySpan<TypeBase> genericArguments)
    {
        var newElementType = ElementType.InstantiateGenericParameters(genericArguments);
        if (ReferenceEquals(newElementType, ElementType))
        {
            return this;
        }
        else
        {
            return new PointerType(newElementType);
        }
    }
}
