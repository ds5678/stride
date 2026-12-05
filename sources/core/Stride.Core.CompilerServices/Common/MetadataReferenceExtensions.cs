using System.Collections.Immutable;
using System.Reflection.Metadata;

namespace Stride.Core.CompilerServices.Common;

internal static class MetadataReferenceExtensions
{
    public static ImmutableArray<ModuleMetadata> GetAssemblyModules(this MetadataReference reference)
    {
        if (reference is not PortableExecutableReference pe)
            return [];

        if (pe.GetMetadata() is not AssemblyMetadata assembly)
            return [];

        return assembly.GetModules();
    }
}
abstract class Test : ICustomAttributeTypeProvider<Guid>
{
    public abstract Guid GetPrimitiveType(PrimitiveTypeCode typeCode);
    public abstract Guid GetSystemType();
    public abstract Guid GetSZArrayType(Guid elementType);
    public abstract Guid GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind);
    public abstract Guid GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind);
    public abstract Guid GetTypeFromSerializedName(string name);
    public abstract PrimitiveTypeCode GetUnderlyingEnumType(Guid type);
    public abstract bool IsSystemType(Guid type);
}
