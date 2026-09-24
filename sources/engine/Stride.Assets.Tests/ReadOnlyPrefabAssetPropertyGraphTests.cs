// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net) and Silicon Studio Corp. (https://www.siliconstudio.co.jp)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

using Stride.Core.Assets;
using Stride.Core.Assets.Quantum;
using Stride.Core.Assets.Quantum.Internal;
using Stride.Core.Yaml;
using Stride.Core.Storage;
using Stride.Engine;
using Stride.Assets.Entities;
using Stride.Assets.Quantum;
using Xunit;

namespace Stride.Assets.Tests;

public class ReadOnlyPrefabAssetPropertyGraphTests
{
    [Fact]
    public void PrepareForSaveUsesOriginalAssetItem()
    {
        var asset = new TestReadOnlyPrefabAsset();
        var assetItem = new AssetItem("ReadOnlyPrefab", asset);
        var container = new AssetPropertyGraphContainer(new AssetNodeContainer { NodeBuilder = { NodeFactory = new AssetNodeFactory() } });
        var graph = new ReadOnlyPrefabAssetPropertyGraph(container, assetItem, null);

        graph.PrepareForSave(null!, assetItem);

        var yamlMetadata = assetItem.YamlMetadata;
        Assert.Null(yamlMetadata.RetrieveMetadata(AssetObjectSerializerBackend.OverrideDictionaryKey));
        Assert.Null(yamlMetadata.RetrieveMetadata(AssetObjectSerializerBackend.ObjectReferencesKey));
    }

    private sealed class TestReadOnlyPrefabAsset : ReadOnlyPrefabAsset
    {
        private readonly AssetCompositeHierarchyData<EntityDesign, Entity> hierarchy = new();

        public TestReadOnlyPrefabAsset()
        {
            var entity = new Entity("GeneratedEntity");
            hierarchy.Parts.Add(new EntityDesign(entity));
            hierarchy.RootParts.Add(entity);
        }

        public override AssetCompositeHierarchyData<EntityDesign, Entity> GetHierarchy() => hierarchy;

        public override ObjectId ContentHash => AssetHash.Compute(hierarchy);
    }
}
