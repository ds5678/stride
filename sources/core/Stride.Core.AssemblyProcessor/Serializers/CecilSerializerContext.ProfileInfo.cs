// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net) and Silicon Studio Corp. (https://www.siliconstudio.co.jp)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

using Mono.Cecil;
using Stride.Core.Serialization;
using System.Diagnostics.CodeAnalysis;

namespace Stride.Core.AssemblyProcessor.Serializers;

internal partial class CecilSerializerContext
{
    public class ProfileInfo
    {
        /// <summary>
        /// Serializable types (Mode is always None).
        /// </summary>
        public Dictionary<TypeReference, SerializableTypeInfo> SerializableTypes = new(TypeReferenceEqualityComparer.Default);

        public bool IsFrozen { get; set; }

        /// <summary>
        /// Generic serializable types.
        /// </summary>
        public Dictionary<TypeReference, SerializableTypeInfo> GenericSerializableTypes = new(TypeReferenceEqualityComparer.Default);

        public bool TryGetSerializableTypeInfo(TypeReference type, bool generic, [NotNullWhen(true)] out SerializableTypeInfo? result)
        {
            return generic
                ? GenericSerializableTypes.TryGetValue(type, out result)
                : SerializableTypes.TryGetValue(type, out result);
        }

        public void AddSerializableTypeInfo(TypeReference typeReference, SerializableTypeInfo serializableTypeInfo)
        {
            if (serializableTypeInfo.Mode == DataSerializerGenericMode.None)
            {
                if (IsFrozen)
                {
                    throw new InvalidOperationException(string.Format("Unexpected type [{0}] to add while serializable types are frozen", typeReference));
                }
                SerializableTypes.Add(typeReference, serializableTypeInfo);
            }
            else
            {
                GenericSerializableTypes.Add(typeReference, serializableTypeInfo);
            }
        }
    }
}
