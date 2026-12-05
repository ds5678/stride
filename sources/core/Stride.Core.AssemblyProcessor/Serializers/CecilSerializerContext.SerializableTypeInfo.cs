// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net) and Silicon Studio Corp. (https://www.siliconstudio.co.jp)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

using Mono.Cecil;
using Stride.Core.Serialization;

namespace Stride.Core.AssemblyProcessor.Serializers;

internal partial class CecilSerializerContext
{
    internal class SerializableTypeInfo
    {
        public TypeReference? SerializerType { get; internal set; }
        public DataSerializerGenericMode Mode { get; internal set; }

        // True if type is created in current assembly
        public bool Local;

        // True if the serializer is defined manually by a hand-written DataSerializerGlobalAttribute in current assembly
        public bool ExistingLocal;

        /// <summary>
        /// True if serializer is inherited (i.e. DataSerializer(Inherited == true)).
        /// </summary>
        public bool Inherited;

        /// <summary>
        /// True if the serializer is auto-generated (for [DataContract] types).
        /// </summary>
        public bool IsGeneratedSerializer;

        public SerializableTypeInfo(TypeReference? serializerType, bool local, DataSerializerGenericMode mode = DataSerializerGenericMode.None)
        {
            SerializerType = serializerType;
            Mode = mode;
            Local = local;
        }
    }
}
