using System;
using System.Linq;
using Stride.Assets.Entities;
using Stride.Core.Assets;
using Stride.Core.Assets.Editor.ViewModel;
using Stride.Engine;

namespace Stride.Assets.Presentation.AssetEditors.EntityHierarchyEditor.ViewModels
{
    public class AddReadOnlyPrefabAssetPolicy : ICreateEntitiesPolicy
    {
        bool IAddAssetPolicy.Accept(Type type)
        {
            return type.IsAssignableTo(typeof(ReadOnlyPrefabAsset));
        }

        bool IAddAssetPolicy.CanAddOrInsert(EntityHierarchyItemViewModel parent, AssetViewModel asset, AddChildModifiers modifiers, int index, out string message, params object[] messageArgs)
        {
            var prefab = (ReadOnlyPrefabAsset)asset.Asset;
            if (prefab.Id == parent.Asset.Asset.Id)
            {
                message = "This prefab depends on this asset and can't be added.";
                return false;
            }

            if (prefab.GetHierarchy().Parts.Count == 0)
            {
                message = "This prefab is empty and can't be added.";
                return false;
            }
            message = (modifiers & AddChildModifiers.Alt) != AddChildModifiers.Alt
                ? string.Format("Add the prefab to {0}\r\n(Hold Alt to add without a container entity)", messageArgs)
                : string.Format("Add the prefab to {0}\r\n(Release Alt to add with a container entity)", messageArgs);
            return true;
        }

        AssetCompositeHierarchyData<EntityDesign, Entity> ICreateEntitiesPolicy.CreateEntitiesFromAsset(EntityHierarchyItemViewModel parent, AssetViewModel viewModel)
        {
            var source = (ReadOnlyPrefabAsset)viewModel.Asset;
            var sourceHierarchy = source.GetHierarchy();
            var sourceParts = sourceHierarchy.Parts.Values.ToDictionary(x => x.Entity.Id);
            var instance = AssetCloner.Clone(
                sourceHierarchy,
                AssetClonerFlags.GenerateNewIdsForIdentifiableObjects,
                out var idRemapping);

            instance.Parts.RefreshKeys();
            var instanceId = Guid.NewGuid();
            var sourceReference = new AssetReference(source.Id, viewModel.Url);
            foreach (var sourcePart in sourceParts)
            {
                var instancePart = instance.Parts[idRemapping[sourcePart.Key]];
                instancePart.Base = new BasePart(sourceReference, sourcePart.Key, instanceId);
            }

            return instance;
        }
    }
}
