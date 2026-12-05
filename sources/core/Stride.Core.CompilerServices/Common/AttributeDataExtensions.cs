using System.Diagnostics.CodeAnalysis;

namespace Stride.Core.CompilerServices.Common;

internal static class AttributeDataExtensions
{
    public static bool TryGetNamedArgument<T>(this AttributeData attributeData, string argumentName, [MaybeNullWhen(false)] out T value)
    {
        var namedArgument = attributeData.NamedArguments.FirstOrDefault(arg => arg.Key == argumentName);
        if (namedArgument.Key is null)
        {
            value = default;
            return false;
        }
        if (namedArgument.Value.Value is T typedValue)
        {
            value = typedValue;
            return true;
        }
        value = default;
        return false;
    }
}
