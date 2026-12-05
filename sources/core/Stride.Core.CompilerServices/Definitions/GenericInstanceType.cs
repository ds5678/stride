using System.Diagnostics;
using System.Text;
using Stride.Core.CompilerServices.Common;

namespace Stride.Core.CompilerServices.Definitions;

internal sealed record GenericInstanceType(TypeDefinition GenericType, EquatableArray<TypeBase> GenericArguments) : TypeBase
{
    public override string FullName
    {
        get
        {
            string result = "";
            ReadOnlySpan<TypeBase> remainingGenericArguments = GenericArguments;
            TypeDefinitionParent current = GenericType;
            while (current.Value is TypeDefinition typeDefinition)
            {
                if (typeDefinition.Arity > 0)
                {
                    var genericArgsForThisType = remainingGenericArguments[^typeDefinition.Arity..];
                    var sb = new StringBuilder();
                    sb.Append(typeDefinition.Name);
                    sb.Append("<");
                    for (int i = 0; i < genericArgsForThisType.Length; i++)
                    {
                        if (i > 0)
                            sb.Append(", ");
                        sb.Append(genericArgsForThisType[i].FullName);
                    }
                    sb.Append(">");
                    if (result.Length > 0)
                        sb.Append(".");
                    sb.Append(result);
                    result = sb.ToString();
                    remainingGenericArguments = remainingGenericArguments[..^typeDefinition.Arity];
                }
                else if (result.Length == 0)
                {
                    result = typeDefinition.Name;
                }
                else
                {
                    result = $"{typeDefinition.Name}.{result}";
                }
                current = typeDefinition.Parent;
            }
            if (current.Value is Namespace ns)
            {
                result = $"{ns.FullName}.{result}";
            }
            else
            {
                Debug.Assert(current.Value is Assembly);
                result = $"global::{result}";
            }
            return result;
        }
    }

    public override TypeBase InstantiateGenericParameters(ReadOnlySpan<TypeBase> genericArguments)
    {
        bool anyChanged = false;
        var newGenericArguments = new TypeBase[GenericArguments.Count];
        for (int i = 0; i < GenericArguments.Count; i++)
        {
            var newArg = GenericArguments[i].InstantiateGenericParameters(genericArguments);
            newGenericArguments[i] = newArg;
            if (!ReferenceEquals(newArg, GenericArguments[i]))
            {
                anyChanged = true;
            }
        }
        if (anyChanged)
        {
            return new GenericInstanceType(GenericType, newGenericArguments);
        }
        else
        {
            return this;
        }
    }
}
