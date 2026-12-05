using Stride.Core.CompilerServices.Common;
using Stride.Core.CompilerServices.Definitions;

namespace Stride.Core.CompilerServices.Generators;

public partial class UnifiedGenerator
{
    private sealed record TypeData(
        TypeDefinition ThisType,
        EquatableArray<TypeDefinition> Interfaces,
        EquatableArray<TypeDefinition> BaseTypes,
        EquatableArray<TypeDefinition> Attributes);
}
