namespace Stride.Core.CompilerServices.Definitions;

internal sealed record GenericParameter(int Index) : TypeBase
{
    public override string FullName => $"T{Index}";
    public override TypeBase InstantiateGenericParameters(ReadOnlySpan<TypeBase> genericArguments)
    {
        return genericArguments[Index];
    }
}
