using System.Diagnostics;
using System.Reflection.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Stride.Core.CompilerServices.Common;

namespace Stride.Core.CompilerServices.Definitions;

internal abstract record TypeBase
{
    public abstract string FullName { get; }

    public static TypeBase FromSymbol(ITypeSymbol typeSymbol)
    {
        switch (typeSymbol)
        {
            case INamedTypeSymbol namedTypeSymbol:
                if (namedTypeSymbol.IsGenericType)
                {
                    List<TypeBase> genericArguments = new List<TypeBase>();
                    foreach (var containingType in namedTypeSymbol.GetAllContainingTypesDescending())
                    {
                        if (containingType.IsGenericType)
                        {
                            genericArguments.AddRange(containingType.TypeArguments.Select(FromSymbol));
                        }
                    }
                    genericArguments.AddRange(namedTypeSymbol.TypeArguments.Select(FromSymbol));
                    return new GenericInstanceType(
                        TypeDefinition.FromSymbol(namedTypeSymbol.ConstructedFrom),
                        genericArguments.ToArray()
                    );
                }
                else
                {
                    return TypeDefinition.FromSymbol(namedTypeSymbol);
                }
            case IArrayTypeSymbol arrayTypeSymbol:
                return new ArrayType(FromSymbol(arrayTypeSymbol.ElementType), arrayTypeSymbol.Rank);
            case ITypeParameterSymbol typeParameterSymbol:
                return new GenericParameter(typeParameterSymbol.Ordinal + GetTotalArity(typeParameterSymbol.DeclaringType?.ContainingType));
            default:
                throw new NotSupportedException($"Unsupported type symbol: {typeSymbol.GetType().Name}");
        }
    }

    public static TypeBase FromTypeName(TypeName typeName)
    {
        if (typeName.IsArray)
        {
            return new ArrayType(FromTypeName(typeName.GetElementType()), typeName.GetArrayRank());
        }
        else if (typeName.IsPointer)
        {
            return new PointerType(FromTypeName(typeName.GetElementType()));
        }
        else if (typeName.IsConstructedGenericType)
        {
            var genericArguments = typeName.GetGenericArguments().Select(FromTypeName).ToArray();
            return new GenericInstanceType(
                TypeDefinitionFromTypeName(typeName.GetGenericTypeDefinition()),
                genericArguments
            );
        }
        else
        {
            return TypeDefinitionFromTypeName(typeName);
        }
    }

    private static TypeDefinition TypeDefinitionFromTypeName(TypeName typeName)
    {
        ExtractArity(typeName.Name, out string baseName, out int arity);
        if (typeName.IsNested)
        {
            return new TypeDefinition(
                baseName,
                arity,
                TypeDefinitionFromTypeName(typeName.DeclaringType)
            );
        }
        else
        {
            var fullName = typeName.FullName;
            Debug.Assert(fullName.EndsWith(typeName.Name, StringComparison.Ordinal));
            string[] parts;
            if (fullName.Length == typeName.Name.Length)
            {
                parts = [];
            }
            else
            {
                parts = fullName[..^(typeName.Name.Length + 1)].Split('.');
            }
            NamespaceParent parent = new Assembly(typeName.AssemblyName?.Name ?? "");
            for (int i = parts.Length - 1; i >= 0; i--)
            {
                parent = new Namespace(parts[i], parent);
            }
            return new TypeDefinition(
                baseName,
                arity,
                (TypeDefinitionParent)parent
            );
        }

        static void ExtractArity(string name, out string baseName, out int arity)
        {
            int backtickIndex = name.LastIndexOf('`');
            if (backtickIndex >= 0)
            {
                baseName = name.Substring(0, backtickIndex);
                arity = int.Parse(name.Substring(backtickIndex + 1));
            }
            else
            {
                baseName = name;
                arity = 0;
            }
        }
    }

    private static int GetTotalArity(INamedTypeSymbol? typeSymbol)
    {
        int totalArity = 0;
        for (var current = typeSymbol; current != null; current = current.ContainingType?.OriginalDefinition)
        {
            totalArity += current.Arity;
        }
        return totalArity;
    }

    public abstract TypeBase InstantiateGenericParameters(ReadOnlySpan<TypeBase> genericArguments);

    internal static string EscapeIdentifier(string name)
    {
        return SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None
            || SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None
                ? "@" + name
                : name;
    }
}
