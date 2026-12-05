// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

namespace Stride.Core.Serialization;

/// <summary>
/// Specifies the dependent serializers required for a given data type.
/// </summary>
/// <remarks>
/// This attribute is used by source generation and is not intended for direct use in user code.<br/>
/// It will be ignored when applied to any type that is not the assembly's serializer factory (<see cref="AssemblySerializerFactoryAttribute"/>).
/// </remarks>
/// <param name="dataType">The type of data for which the dependent serializers are required.</param>
/// <param name="methodName">The name of the method on the attributed type that provides the dependent serializers.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class DependentSerializersAttribute(Type dataType, string methodName) : Attribute
{
    /// <summary>
    /// Gets the type of data for which the dependent serializers are required.
    /// </summary>
    public Type DataType { get; } = dataType;
    /// <summary>
    /// Gets the name of the method on the attributed type that provides the dependent serializers.
    /// </summary>
    public string MethodName { get; } = methodName;
}
