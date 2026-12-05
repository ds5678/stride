using System.Reflection.Metadata;

namespace Stride.Core.CompilerServices.Definitions;

internal sealed class TypeBaseCustomAttributeTypeProvider : ICustomAttributeTypeProvider<TypeBase>
{
    public static readonly TypeBaseCustomAttributeTypeProvider Instance = new();
    public TypeBase GetPrimitiveType(PrimitiveTypeCode typeCode)
    {
        // The enum values have the same names as the primitive types, so we can use that to create a TypeDefinition for the primitive type.
        return new TypeDefinition(typeCode.ToString(), 0, new Namespace("System", new Assembly("System.Runtime")));
    }

    public TypeBase GetSystemType()
    {
        return new TypeDefinition("Type", 0, new Namespace("System", new Assembly("System.Runtime")));
    }

    public TypeBase GetSZArrayType(TypeBase elementType)
    {
        return new ArrayType(elementType, 1);
    }

    public TypeBase GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        return TypeDefinition.FromHandle(handle, reader);
    }

    public TypeBase GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        throw new NotImplementedException();
    }

    public TypeBase GetTypeFromSerializedName(string name)
    {
        var typeName = TypeName.Parse(name);
        return TypeBase.FromTypeName(typeName);
    }

    public PrimitiveTypeCode GetUnderlyingEnumType(TypeBase type)
    {
        // All enums that we use in the attributes for this source generator are Int32
        return PrimitiveTypeCode.Int32;
    }

    public bool IsSystemType(TypeBase type)
    {
        return type is TypeDefinition
        {
            Name: "Type",
            Arity: 0,
            Parent.Value: Namespace
            {
                Name: "System",
                Parent.Value: Assembly
            }
        };
    }
}
