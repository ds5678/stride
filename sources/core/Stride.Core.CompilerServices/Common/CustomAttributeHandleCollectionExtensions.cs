using System.Reflection.Metadata;

namespace Stride.Core.CompilerServices.Common;

internal static class CustomAttributeHandleCollectionExtensions
{
    public static bool IsType(this CustomAttribute attribute, MetadataReader reader, string @namespace, string name)
    {
        EntityHandle typeHandle;
        switch (attribute.Constructor.Kind)
        {
            case HandleKind.MemberReference:
                typeHandle = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
                break;
            case HandleKind.MethodDefinition:
                typeHandle = reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType();
                break;
            default:
                return false;
        }
        switch (typeHandle.Kind)
        {
            case HandleKind.TypeReference:
                var tr = reader.GetTypeReference((TypeReferenceHandle)typeHandle);
                return reader.StringComparer.Equals(tr.Name, name) &&
                       reader.StringComparer.Equals(tr.Namespace, @namespace);
            case HandleKind.TypeDefinition:
                var td = reader.GetTypeDefinition((TypeDefinitionHandle)typeHandle);
                return reader.StringComparer.Equals(td.Name, name) &&
                       reader.StringComparer.Equals(td.Namespace, @namespace);
            default:
                return false;
        }
    }
    public static bool HasAttribute(this CustomAttributeHandleCollection attributes, MetadataReader reader, string @namespace, string name, out CustomAttribute attribute)
    {
        foreach (var attributeHandle in attributes)
        {
            attribute = reader.GetCustomAttribute(attributeHandle);
            if (attribute.IsType(reader, @namespace, name))
                return true;
        }
        attribute = default;
        return false;
    }
    public static IEnumerable<CustomAttribute> OfType(this CustomAttributeHandleCollection attributes, MetadataReader reader, string @namespace, string name)
    {
        foreach (var attributeHandle in attributes)
        {
            var attribute = reader.GetCustomAttribute(attributeHandle);
            if (attribute.IsType(reader, @namespace, name))
                yield return attribute;
        }
    }
}
