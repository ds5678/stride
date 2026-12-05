using System.Reflection.Metadata;

namespace Stride.Core.CompilerServices.Definitions;

internal sealed record Namespace(string Name, NamespaceParent Parent)
{
    public string FullName => Parent.Value switch
    {
        Namespace ns => $"{ns.FullName}.{Name}",
        _ => $"global::{Name}",
    };

    public static Namespace FromSymbol(INamespaceSymbol namespaceSymbol)
    {
        if (namespaceSymbol.IsGlobalNamespace)
            throw new ArgumentException("The provided namespace symbol is the global namespace.", nameof(namespaceSymbol));
        NamespaceParent parent = namespaceSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespace
            ? FromSymbol(containingNamespace)
            : Assembly.FromSymbol(namespaceSymbol.ContainingAssembly);
        return new Namespace(TypeBase.EscapeIdentifier(namespaceSymbol.Name), parent);
    }

    public static Namespace FromHandle(NamespaceDefinitionHandle handle, MetadataReader reader)
    {
        var definition = reader.GetNamespaceDefinition(handle);
        NamespaceParent parent;
        if (!definition.Parent.IsNil)
        {
            parent = FromHandle(definition.Parent, reader);
        }
        else
        {
            var assembly = reader.GetAssemblyDefinition();
            parent = new Assembly(reader.GetString(assembly.Name));
        }
        return new Namespace(reader.GetString(definition.Name), parent);
    }
}
