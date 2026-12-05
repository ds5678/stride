// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net) and Silicon Studio Corp. (https://www.siliconstudio.co.jp)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.
#pragma warning disable SA1402 // File may only contain a single class

using System.Diagnostics.CodeAnalysis;

namespace Stride.Core.Serialization;

public static class MemberSerializer
{
    public static readonly Dictionary<string, Type> CachedTypes = [];
    public static readonly Dictionary<Type, string> ReverseCachedTypes = [];

    // Holds object references during serialization, useful when same object is referenced multiple time in same serialization graph.
    public static PropertyKey<Dictionary<object, int>> ObjectSerializeReferences = new("ObjectSerializeReferences", typeof(SerializerExtensions), DefaultValueMetadata.Delegate(delegate { return new Dictionary<object, int>(ReferenceEqualityComparer.Instance); }));

    public static PropertyKey<Dictionary<Guid, IIdentifiable>> ExternalIdentifiables = new("ExternalIdentifiables", typeof(SerializerExtensions), DefaultValueMetadata.Delegate(delegate { return new Dictionary<Guid, IIdentifiable>(); }));

    public static PropertyKey<List<object?>> ObjectDeserializeReferences = new("ObjectDeserializeReferences", typeof(SerializerExtensions), DefaultValueMetadata.Delegate(delegate { return new List<object?>(); }));

    public static PropertyKey<Action<int, object?>> ObjectDeserializeCallback = new("ObjectDeserializeCallback", typeof(SerializerExtensions));
}

/// <summary>
/// Helper for serializing members of a class.
/// </summary>
/// <typeparam name="T">The type of member to serialize.</typeparam>
public abstract class MemberSerializer<T> : DataSerializer<T>
{
    // For now we hardcode here that Type subtypes should be ignored, but this should probably be a DataSerializerAttribute flag?
    private protected static readonly bool IsSealed = typeof(T).IsSealed || typeof(T) == typeof(Type);

    protected DataSerializer<T> dataSerializer;

    protected MemberSerializer(DataSerializer<T> dataSerializer)
    {
        this.dataSerializer = dataSerializer;
    }

    public override void PreSerialize([AllowNull] ref T obj, ArchiveMode mode, SerializationStream stream)
    {
    }

    public override void Serialize([AllowNull] ref T obj, ArchiveMode mode, SerializationStream stream)
    {
        throw new NotImplementedException();
    }

    public static MemberSerializer<T> Create(SerializerSelector serializerSelector, bool nullable = true)
    {
        var dataSerializer = serializerSelector.GetSerializer<T>() ?? NullSerializer<T>.Instance;
        if (typeof(T).IsValueType)
        {
            return new MemberValueTypeSerializer(dataSerializer);
        }
        else
        {
            if (serializerSelector.ReuseReferences)
                return typeof(T) == typeof(object) ? new MemberReuseSerializerObject<T>(dataSerializer) : new MemberReuseSerializer<T>(dataSerializer);
            else if (!IsSealed)
                return typeof(T) == typeof(object) ? new MemberNonSealedSerializerObject<T>(dataSerializer) : new MemberNonSealedSerializer<T>(dataSerializer);
            else if (nullable)
                return new MemberNullableSerializer<T>(dataSerializer);
            else
                return new MemberReferenceTypeSerializer(dataSerializer);
        }
    }

    private sealed class MemberValueTypeSerializer : MemberSerializer<T>
    {
        public MemberValueTypeSerializer(DataSerializer<T> dataSerializer) : base(dataSerializer)
        {
        }
        public override void Serialize([AllowNull] ref T obj, ArchiveMode mode, SerializationStream stream)
        {
            dataSerializer.Serialize(ref obj!, mode, stream);
        }
    }

    private sealed class MemberReferenceTypeSerializer : MemberSerializer<T>
    {
        public MemberReferenceTypeSerializer(DataSerializer<T> dataSerializer) : base(dataSerializer)
        {
        }
        public override void Serialize([AllowNull] ref T obj, ArchiveMode mode, SerializationStream stream)
        {
            ArgumentNullException.ThrowIfNull(obj);
            dataSerializer.Serialize(ref obj!, mode, stream);
        }
    }
}
