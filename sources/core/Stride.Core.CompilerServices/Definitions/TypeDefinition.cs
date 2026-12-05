using System.Reflection.Metadata;

namespace Stride.Core.CompilerServices.Definitions;

internal sealed record TypeDefinition(string Name, int Arity, TypeDefinitionParent Parent) : TypeBase
{
    public int TotalArity => Arity + (Parent.Value is TypeDefinition parentType ? parentType.TotalArity : 0);
    private string AritySuffix => Arity > 0 ? $"<{new string(',', Arity - 1)}>" : "";
    public override string FullName => Parent.Value switch
    {
        Namespace ns => $"{ns.FullName}.{Name}{AritySuffix}",
        TypeDefinition parentType => $"{parentType.FullName}.{Name}{AritySuffix}",
        _ => $"global::{Name}{AritySuffix}",
    };
    public override TypeBase InstantiateGenericParameters(ReadOnlySpan<TypeBase> genericArguments) => this;
    public static TypeDefinition FromSymbol(INamedTypeSymbol typeSymbol) => new TypeDefinition(EscapeIdentifier(typeSymbol.Name), typeSymbol.Arity, GetParent(typeSymbol));

    private static TypeDefinitionParent GetParent(INamedTypeSymbol typeSymbol)
    {
        if (typeSymbol.ContainingType is { } containingType)
        {
            return FromSymbol(containingType.OriginalDefinition);
        }
        else if (typeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespace)
        {
            return Namespace.FromSymbol(containingNamespace);
        }
        else
        {
            return Assembly.FromSymbol(typeSymbol.ContainingAssembly);
        }
    }

    public static TypeDefinition FromHandle(TypeDefinitionHandle handle, MetadataReader reader)
    {
        var typeDef = reader.GetTypeDefinition(handle);
        var name = reader.GetString(typeDef.Name);
        var arity = typeDef.GetGenericParameters().Count;
        TypeDefinitionParent parent;
        if (!typeDef.GetDeclaringType().IsNil)
        {
            parent = FromHandle(typeDef.GetDeclaringType(), reader);
        }
        else if (!typeDef.NamespaceDefinition.IsNil)
        {
            parent = Namespace.FromHandle(typeDef.NamespaceDefinition, reader);
        }
        else
        {
            var assembly = reader.GetAssemblyDefinition();
            parent = new Assembly(reader.GetString(assembly.Name));
        }
        return new TypeDefinition(name, arity, parent);
    }
}
