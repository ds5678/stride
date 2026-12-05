using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Stride.Core.CompilerServices.Common;
using Stride.Core.CompilerServices.Definitions;
using Stride.Core.Serialization;

namespace Stride.Core.CompilerServices.Generators;

[Generator]
public sealed class SerializationGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var assemblyNameProvider = context.CompilationProvider.Select(static (compilation, _) => compilation.AssemblyName ?? string.Empty);

        IncrementalValuesProvider<(TypeBase FactoryType, EquatableArray<(TypeBase DataType, string AddMethod)> AddMethods)> factoryProvider = context.CompilationProvider.SelectMany(static (compilation, cancellationToken) =>
        {
            var factories = ImmutableArray.CreateBuilder<(TypeBase FactoryType, EquatableArray<(TypeBase DataType, string AddMethod)> AddMethods)>();
            foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var attribute = assembly.GetAttributes().FirstOrDefault(a => IsAssemblySerializerFactoryAttribute(a.AttributeClass));
                if (attribute is null || !attribute.TryGetNamedArgument<INamedTypeSymbol>("Type", out var factoryType))
                    continue;

                var addMethods = new List<(TypeBase DataType, string AddMethod)>();
                foreach (var dependent in factoryType.GetAttributes())
                {
                    if (!IsDependentSerializersAttribute(dependent.AttributeClass)
                        || dependent.ConstructorArguments.Length < 2
                        || dependent.ConstructorArguments[0].Value is not ITypeSymbol dataType
                        || dependent.ConstructorArguments[1].Value is not string addMethod
                        || addMethod.Length == 0)
                        continue;

                    addMethods.Add((TypeBase.FromSymbol(dataType), addMethod));
                }

                factories.Add((TypeBase.FromSymbol(factoryType), new EquatableArray<(TypeBase DataType, string AddMethod)>(addMethods.ToArray())));
            }
            return factories.ToImmutable();
        });
        IncrementalValueProvider<EquatableArray<DataSerializerGlobalAttributeData>> referenceDataProvider = context.CompilationProvider.Select(static (compilation, cancellationToken) =>
        {
            var serializerData = new List<DataSerializerGlobalAttributeData>();
            foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
            {
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var attribute in assembly.GetAttributes())
                {
                    if (IsDataSerializerGlobalAttribute(attribute.AttributeClass))
                    {
                        var data = DataSerializerGlobalAttributeData.From(attribute);
                        if (data != default)
                            serializerData.Add(data);
                    }
                }

                foreach (var module in assembly.Modules)
                {
                    if (!module.ReferencedAssemblies.Any(i => i.Name == "Stride.Core") && assembly.Name != "Stride.Core")
                        continue;

                    foreach (var type in module.GetAllTypes())
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        foreach (var attribute in type.GetAttributes())
                        {
                            if (IsDataSerializerGlobalAttribute(attribute.AttributeClass))
                            {
                                var data = DataSerializerGlobalAttributeData.From(attribute);
                                if (data != default)
                                    serializerData.Add(data);
                            }
                        }
                    }
                }
            }
            return new EquatableArray<DataSerializerGlobalAttributeData>(serializerData.ToArray());
        });
        var referenceData = context.MetadataReferencesProvider
            .Select(static (reference, ct) =>
            {
                var modules = reference.GetAssemblyModules();
                if (modules.Length == 0)
                    return false;

                // Assembly
                {
                    var reader = modules[0].GetMetadataReader();
                    var assembly = reader.GetAssemblyDefinition();
                    var customAttributes = assembly.GetCustomAttributes();
                    if (customAttributes.HasAttribute(reader, "Stride.Core.Serialization", "AssemblySerializerFactoryAttribute", out var factoryAttribute))
                    {
                        var values = factoryAttribute.DecodeValue(TypeBaseCustomAttributeTypeProvider.Instance);
                        var factoryType = values.NamedArguments.FirstOrDefault(a => a.Name == "Type").Value as TypeBase;
                    }
                    foreach (var attribute in customAttributes.OfType(reader, "Stride.Core.Serialization", "DataSerializerGlobalAttribute"))
                    {
                    }
                }

                foreach (var module in modules)
                {
                    var reader = module.GetMetadataReader();

                    if (!reader.IsStrideCoreOrReferencesStrideCore())
                        continue;

                    foreach (var handle in reader.TypeDefinitions)
                    {
                        ct.ThrowIfCancellationRequested();
                        var type = reader.GetTypeDefinition(handle);
                        foreach (var attribute in type.GetCustomAttributes().OfType(reader, "Stride.Core.Serialization", "DataSerializerGlobalAttribute"))
                        {
                        }
                    }
                }
                return true;
            })
            .Collect();

        var dataAliasTypes1 = context.SyntaxProvider.ForAttributeWithMetadataName(WellKnownReferences.DataAliasAttributeName, (node, _) => true, (context, cancellationToken) =>
        {
            var attributeData = context.Attributes[0];
            var alias = attributeData.ConstructorArguments.Length > 0 ? attributeData.ConstructorArguments[0].Value as string ?? "" : "";
            if (alias.Length == 0)
                return default;

            if (!context.SemanticModel.Compilation.IsSymbolAccessibleWithinThisAssembly(context.TargetSymbol))
                return default;

            return new DataContractAlias(alias, TypeDefinition.FromSymbol((INamedTypeSymbol)context.TargetSymbol), true);
        }).Where(x => x != default).Collect();
        var dataAliasTypes2 = context.SyntaxProvider.ForAttributeWithMetadataName(WellKnownReferences.DataContractAttributeName, (node, _) => true, (context, cancellationToken) =>
        {
            var attributeData = context.Attributes[0];
            var alias = attributeData.ConstructorArguments.Length > 0 ? attributeData.ConstructorArguments[0].Value as string ?? "" : "";
            if (alias.Length == 0)
                return default;

            if (!context.SemanticModel.Compilation.IsSymbolAccessibleWithinThisAssembly(context.TargetSymbol))
                return default;

            return new DataContractAlias(alias, TypeDefinition.FromSymbol((INamedTypeSymbol)context.TargetSymbol), false);
        }).Where(x => x != default).Collect();
        var dataAliasTypes = dataAliasTypes1.Combine(dataAliasTypes2).Select((pair, cancellationToken) =>
        {
            if (pair.Left.IsDefaultOrEmpty)
                return pair.Right;
            if (pair.Right.IsDefaultOrEmpty)
                return pair.Left;
            return pair.Left.AddRange(pair.Right);
        }).WithComparer(ImmutableArrayEqualityComparer<DataContractAlias>.Instance);

        var inheritedDataContractTypes = context.SyntaxProvider.CreateSyntaxProvider((node, cancellationToken) =>
        {
            return node is ClassDeclarationSyntax or RecordDeclarationSyntax or StructDeclarationSyntax;
        }, (context, cancellationToken) =>
        {
            if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol typeSymbol)
                return default;
            if (!context.Node.IsFirstSyntaxReference(typeSymbol))
                return default;
            if (HasDataContractAttribute(typeSymbol, out _))
                return default; // Handled by another provider
            if (!BaseTypeHasDataContractAttribute(typeSymbol, out var baseAttributeData) || !baseAttributeData.Inherited)
                return default; // No base type with DataContractAttribute

            return new DataContractAttributeData("", true, baseAttributeData.DefaultMemberMode);
        });
        var dataContractTypesInternal = context.SyntaxProvider.ForAttributeWithMetadataName(WellKnownReferences.DataContractAttributeName, (node, _) => node is ClassDeclarationSyntax or RecordDeclarationSyntax or StructDeclarationSyntax, (context, cancellationToken) =>
        {
            // Note: This provider doesn't handle delegates nor enums, both of which can have DataContractAttribute, but they don't have any members to serialize anyway.

            var attributeData = DataContractAttributeData.From(context.Attributes[0]);

            List<(TypeBase Type, DataMemberMode MemberMode)> memberTypes = [];
            foreach (var field in ((INamedTypeSymbol)context.TargetSymbol).GetMembers().OfType<IFieldSymbol>())
            {
                if (field.IsStatic || field.IsReadOnly)
                    continue;

                if (!field.IsVisibleToSerializer())
                    continue;

                if (!context.SemanticModel.Compilation.IsSymbolAccessibleWithinThisAssembly(field.Type))
                    continue;

                var name = field.Name;
                var mode = attributeData.DefaultMemberMode;
                var order = -1;
                var mask = DataMemberAttribute.DefaultMask;
                var dataMemberAttribute = field.GetAttributes().FirstOrDefault(a => a.AttributeClass is { Name: nameof(DataMemberAttribute), ContainingNamespace: { Name: "Core", ContainingNamespace: { Name: "Stride", ContainingNamespace: null or { IsGlobalNamespace: true } } } });
                if (dataMemberAttribute is { })
                {
                    if (dataMemberAttribute.AttributeConstructor is { Parameters.Length: > 0 } dataMemberAttributeConstructor)
                    {
                        for (var i = 0; i < dataMemberAttributeConstructor.Parameters.Length; i++)
                        {
                            var parameter = dataMemberAttributeConstructor.Parameters[i];
                            var argument = dataMemberAttribute.ConstructorArguments[i];
                            if (parameter.Name == "name")
                            {
                                if (argument.Value is string { Length: > 0 } nameValue)
                                {
                                    name = nameValue;
                                }
                            }
                            else if (parameter.Name == "mode")
                            {
                                if (argument.Value is int modeValue)
                                {
                                    mode = (DataMemberMode)modeValue;
                                }
                            }
                            else if (parameter.Name == "order")
                            {
                                if (argument.Value is int orderValue1)
                                {
                                    order = orderValue1;
                                }
                            }
                            // Mask is not a constructor parameter
                        }
                    }
                    if (dataMemberAttribute.TryGetNamedArgument(nameof(DataMemberAttribute.Order), out int orderValue2))
                    {
                        order = orderValue2;
                    }
                    if (dataMemberAttribute.TryGetNamedArgument(nameof(DataMemberAttribute.Mask), out uint maskValue))
                    {
                        mask = maskValue;
                    }
                }
            }

            return attributeData;
        });
        var dataSerializerTypesInternal = context.SyntaxProvider.ForAttributeWithMetadataName(WellKnownReferences.DataSerializerAttributeName, (node, _) => true, (context, cancellationToken) =>
        {
            if (context.TargetSymbol is not ITypeSymbol targetType)
                return default;
            var attributeData = context.Attributes[0];
            if (attributeData.ConstructorArguments.Length == 0)
                return default;
            if (attributeData.ConstructorArguments[0].Value is not ITypeSymbol dataSerializerType)
                return default;
            var mode = (DataSerializerGenericMode)(attributeData.NamedArguments.Where(x => x.Key == "Mode").Select(x => x.Value.Value as int?).FirstOrDefault() ?? 0);

            return (TypeBase.FromSymbol(targetType), TypeBase.FromSymbol(dataSerializerType), mode);
        }).Where(x => x != default)
        .Collect();
        var dataSerializerGlobalTypesInternal = context.SyntaxProvider.ForAttributeWithMetadataName(WellKnownReferences.DataSerializerGlobalAttributeName, (node, _) => true, (context, cancellationToken) =>
        {
            var data = ImmutableArray.CreateBuilder<DataSerializerGlobalAttributeData>();
            foreach (var attribute in context.Attributes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var serializerData = DataSerializerGlobalAttributeData.From(attribute);
                if (serializerData != default)
                    data.Add(serializerData);
            }
            return data.ToImmutable();
        }).WithComparer(ImmutableArrayEqualityComparer<DataSerializerGlobalAttributeData>.Instance)
        .SelectMany(static (data, _) => data)
        .Collect();

        context.RegisterSourceOutput(assemblyNameProvider, GenerateDeclaration);

        context.RegisterImplementationSourceOutput(assemblyNameProvider.Combine(dataAliasTypes), (context, source) =>
        {
            var (assemblyName, dataContractAliases) = source;
            GenerateImplementation(context, assemblyName, dataContractAliases);
        });
    }

    private static void GenerateDeclaration(SourceProductionContext context, string assemblyNameProvider)
    {
        var cleanAssemblyName = assemblyNameProvider.Replace('-', '_').Replace('.', '_');
        context.AddSource("filename.cs", $$"""
            // <auto-generated/>
            namespace Stride.Core.CompilerServices.Generated.DataSerializers
            {
                public static partial class SerializerFactory_{{cleanAssemblyName}}
                {
                }
            }
            """);
    }

    private static void GenerateImplementation(SourceProductionContext context, string assemblyNameProvider, ImmutableArray<DataContractAlias> dataContractAliases)
    {
        if (dataContractAliases.IsDefaultOrEmpty)
            return;
        var cleanAssemblyName = assemblyNameProvider.Replace('-', '_').Replace('.', '_');
        var indent = new string(' ', 12);
        var sb = new StringBuilder();
        foreach (var alias in dataContractAliases)
        {
            sb.AppendLine($"{indent}assemblySerializers.DataContractAliases.Add(new global::Stride.Core.Serialization.AssemblySerializers.DataContractAlias(\"{alias.Name}\", typeof({alias.Type.FullName}), {(alias.IsAlias ? "true" : "false")}));");
        }
        context.AddSource("filename.cs", $$"""
            // <auto-generated/>
            namespace Stride.Core.CompilerServices.Generated.DataSerializers
            {
                public static partial class SerializerFactory_{{cleanAssemblyName}}
                {
                    //[global::System.Runtime.CompilerServices.ModuleInitializer]
                    internal static void Initialize()
                    {
                        global::Stride.Core.Serialization.AssemblySerializers assemblySerializers = new global::Stride.Core.Serialization.AssemblySerializers(typeof(global::Stride.Core.DataSerializers.{{cleanAssemblyName}}_SerializerFactory).Assembly);

                        // DataContractAliases
            {{sb}}
                        // Modules

                        // Profiles
                        // - Default
                        // - Hash
                        // - Content

                        global::Stride.Core.Serialization.DataSerializerFactory.RegisterSerializationAssembly(assemblySerializers);
                        global::Stride.Core.Serialization.AssemblyRegistry.Register(typeof(global::Stride.Core.DataSerializers.SerializerFactory_{{cleanAssemblyName}}).Assembly, "engine");
                    }
                }
            }
            """);
    }

    private readonly record struct DataContractAlias(string Name, TypeDefinition Type, bool IsAlias);

    private readonly record struct DataSerializerGlobalAttributeData(TypeBase SerializerType, TypeBase DataType, DataSerializerGenericMode Mode, bool Inherited, bool ComplexSerializer, string Profile)
    {
        public static DataSerializerGlobalAttributeData From(AttributeData attributeData)
        {
            if (attributeData.ConstructorArguments.Length < 5)
                return default;

            var dataSerializerType = attributeData.ConstructorArguments[0].Value as ITypeSymbol;
            var dataType = attributeData.ConstructorArguments[1].Value as ITypeSymbol;
            if (dataSerializerType is null && dataType is not null)
            {
                if (dataType.GetAttributes().FirstOrDefault(a => IsDataSerializerAttribute(a.AttributeClass)) is { ConstructorArguments.Length: > 0 } dataSerializerAttribute)
                    dataSerializerType = dataSerializerAttribute.ConstructorArguments[0].Value as ITypeSymbol;
            }
            else if (dataSerializerType is not null && dataType is null)
            {
                foreach (var baseType in dataSerializerType.GetAllBaseTypesAscending())
                {
                    if (baseType.OriginalDefinition is { MetadataName: "DataSerializer`1", ContainingNamespace: { Name: "Serialization", ContainingNamespace: { Name: "Core", ContainingNamespace: { Name: "Stride", ContainingNamespace: null or { IsGlobalNamespace: true } } } } })
                    {
                        dataType = baseType.TypeArguments.FirstOrDefault();
                        break;
                    }
                }
            }
            if (dataSerializerType is null or IErrorTypeSymbol || dataType is null or IErrorTypeSymbol or ITypeParameterSymbol)
                return default;

            var mode = (DataSerializerGenericMode)((attributeData.ConstructorArguments[2].Value as int?) ?? 0);
            var inherited = (attributeData.ConstructorArguments[3].Value as bool?) ?? false;
            var complexSerializer = (attributeData.ConstructorArguments[4].Value as bool?) ?? false;
            var profile = attributeData.NamedArguments.FirstOrDefault(x => x.Key == "Profile").Value.Value as string;
            if (profile is null or { Length: 0 })
                profile = "Default";

            return new DataSerializerGlobalAttributeData(TypeBase.FromSymbol(dataSerializerType), TypeBase.FromSymbol(dataType), mode, inherited, complexSerializer, profile);
        }
    }

    private readonly record struct DataContractAttributeData(string Alias, bool Inherited, DataMemberMode DefaultMemberMode)
    {
        public static DataContractAttributeData From(AttributeData attributeData)
        {
            var alias = attributeData.ConstructorArguments.Length > 0 ? attributeData.ConstructorArguments[0].Value as string : null;
            var inherited = attributeData.NamedArguments.Where(x => x.Key == "Inherited").Select(x => x.Value.Value as bool?).FirstOrDefault() ?? false;
            var defaultMemberMode = (DataMemberMode)(attributeData.NamedArguments.Where(x => x.Key == "DefaultMemberMode").Select(x => x.Value.Value as int?).FirstOrDefault() ?? 0);
            return new DataContractAttributeData(alias ?? "", inherited, defaultMemberMode);
        }
    }

    private static bool BaseTypeHasDataContractAttribute(INamedTypeSymbol symbol, out DataContractAttributeData attributeData)
    {
        var baseType = symbol.BaseType?.OriginalDefinition;
        while (baseType is not null)
        {
            if (HasDataContractAttribute(baseType, out var baseAttributeData))
            {
                attributeData = DataContractAttributeData.From(baseAttributeData);
                return true;
            }
            baseType = baseType.BaseType?.OriginalDefinition;
        }
        attributeData = default;
        return false;
    }

    private static bool HasDataContractAttribute(INamedTypeSymbol symbol, [NotNullWhen(true)] out AttributeData? attributeData)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (IsDataContractAttribute(attribute.AttributeClass))
            {
                attributeData = attribute;
                return true;
            }
        }
        attributeData = null;
        return false;
    }

    private static bool IsDataContractAttribute(INamedTypeSymbol? symbol)
    {
        return symbol is
        {
            Name: "DataContractAttribute",
            IsGenericType: false,
            ContainingNamespace:
            {
                Name: "Core",
                ContainingNamespace:
                {
                    Name: "Stride",
                    ContainingNamespace.IsGlobalNamespace: true
                }
            }
        };
    }

    private static bool IsAssemblySerializerFactoryAttribute(INamedTypeSymbol? symbol)
    {
        return symbol is
        {
            Name: "AssemblySerializerFactoryAttribute",
            IsGenericType: false,
            ContainingNamespace:
            {
                Name: "Serialization",
                ContainingNamespace:
                {
                    Name: "Core",
                    ContainingNamespace:
                    {
                        Name: "Stride",
                        ContainingNamespace.IsGlobalNamespace: true
                    }
                }
            }
        };
    }

    private static bool IsDependentSerializersAttribute(INamedTypeSymbol? symbol)
    {
        return symbol is
        {
            Name: "DependentSerializersAttribute",
            IsGenericType: false,
            ContainingNamespace:
            {
                Name: "Serialization",
                ContainingNamespace:
                {
                    Name: "Core",
                    ContainingNamespace:
                    {
                        Name: "Stride",
                        ContainingNamespace.IsGlobalNamespace: true
                    }
                }
            }
        };
    }

    private static bool IsDataSerializerGlobalAttribute(INamedTypeSymbol? symbol)
    {
        return symbol is
        {
            Name: "DataSerializerGlobalAttribute",
            IsGenericType: false,
            ContainingNamespace:
            {
                Name: "Serialization",
                ContainingNamespace:
                {
                    Name: "Core",
                    ContainingNamespace:
                    {
                        Name: "Stride",
                        ContainingNamespace.IsGlobalNamespace: true
                    }
                }
            }
        };
    }

    private static bool IsDataSerializerAttribute(INamedTypeSymbol? symbol)
    {
        return symbol is
        {
            Name: "DataSerializerAttribute",
            IsGenericType: false,
            ContainingNamespace:
            {
                Name: "Serialization",
                ContainingNamespace:
                {
                    Name: "Core",
                    ContainingNamespace:
                    {
                        Name: "Stride",
                        ContainingNamespace.IsGlobalNamespace: true
                    }
                }
            }
        };
    }
}
