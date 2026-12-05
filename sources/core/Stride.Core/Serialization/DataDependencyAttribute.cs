// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

namespace Stride.Core.Serialization;

/// <summary>
/// When applied to a generic parameter on a class inheriting from <see cref="DataSerializer"/>,
/// it indicates that the serializer has a data dependency on the generic parameter type.
/// This means that type arguments need to have serializers registered for them also.
/// </summary>
[AttributeUsage(AttributeTargets.GenericParameter)]
public sealed class DataDependencyAttribute : Attribute
{
}
