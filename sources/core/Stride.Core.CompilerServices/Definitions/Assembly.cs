namespace Stride.Core.CompilerServices.Definitions;

internal sealed record Assembly(string Name)
{
    public static Assembly FromSymbol(IAssemblySymbol? assemblySymbol)
    {
        return new Assembly(assemblySymbol?.Name ?? "");
    }
}
