// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net) and Silicon Studio Corp. (https://www.siliconstudio.co.jp)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

using Stride.Core.Assets;
using Stride.Core.Assets.Quantum;
using Stride.Core.Diagnostics;
using Stride.Assets.Entities;

namespace Stride.Assets.Quantum
{
    [AssetPropertyGraph(typeof(ReadOnlyPrefabAsset))]
    public sealed class ReadOnlyPrefabAssetPropertyGraph : AssetPropertyGraph
    {
        public ReadOnlyPrefabAssetPropertyGraph(AssetPropertyGraphContainer container, AssetItem assetItem, ILogger logger)
            : base(container, assetItem, logger)
        {
        }
    }
}
