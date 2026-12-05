namespace Stride.Core.CompilerServices.Definitions;

internal sealed record ArrayType(TypeBase ElementType, int Rank) : TypeBase
{
    public override string FullName => $"{ElementType.FullName}[{new string(',', Rank - 1)}]";
    public override TypeBase InstantiateGenericParameters(ReadOnlySpan<TypeBase> genericArguments)
    {
        var newElementType = ElementType.InstantiateGenericParameters(genericArguments);
        if (ReferenceEquals(newElementType, ElementType))
        {
            return this;
        }
        else
        {
            return new ArrayType(newElementType, Rank);
        }
    }
}
