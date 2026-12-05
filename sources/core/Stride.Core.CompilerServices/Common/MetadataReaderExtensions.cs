using System.Reflection.Metadata;

namespace Stride.Core.CompilerServices.Common;

internal static class MetadataReaderExtensions
{
    public static bool IsStrideCoreOrReferencesStrideCore(this MetadataReader reader)
    {
        var assemblyDef = reader.GetAssemblyDefinition();
        if (reader.GetString(assemblyDef.Name) == "Stride.Core")
            return true;
        foreach (var referenceHandle in reader.AssemblyReferences)
        {
            var reference = reader.GetAssemblyReference(referenceHandle);
            if (reader.GetString(reference.Name) == "Stride.Core")
                return true;
        }
        return false;
    }
}
