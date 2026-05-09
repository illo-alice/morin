# Game Content Architecture

## Content

Game content is stored in one `CMS` asset. Authored content is a list of `CMSContentDefinition` assets. Each content definition has a string id and a list of `CMSFeature` assets.
Assign the CMS to `WorldConfig.Content` or to `GameContentBoot` so it is registered during boot.

Use stable string ids for all CMS content. Query content by id, then require features:

```csharp
if (CMS.TryGet("ingredient.purple.0").With<IItemData, IngredientData>(out var content, out var item, out var ingredient))
{
    // content has both required features
}
```

Generated runtime content is registered with `CMS.RegisterRuntime(new CMSContent(id, features))`. Ingredient generation removes only runtime content with the `IngredientData` feature before regenerating, not all runtime CMS content.

Inventory now stores `CMSContent`, not raw item data. Stack rules come from the `IItemData` feature. Ingredient behavior comes from the `IngredientData` feature.

## Structures

World-spawned content is any `CMSContentDefinition` with a `ProceduralSpawnFeature`. The chunk generator queries CMS directly:

```csharp
var spawnable = CMS.GetAllWith<ProceduralSpawnFeature>();
```

Use features for the content role:

- `ProceduralSpawnFeature` for prefab, biome, radius, density, priority, and optional per-region placement;
- `StructureTypeFeature` for type id, map color, structure flag, and goal-target flag;
- `BuildingFeature` when this spawned content should be included in building pre-generation;
- `ContentDisplayFeature` for visible name and description;
- `MinimapIconFeature` for minimap icon;
- `StructureEnergyPriceFeature` for authored energy price data.

`Props` and structure definition/type definition lists are no longer part of generation.

At runtime `ChunkStreamer` calls `StructureRuntimeBootstrap.Initialize`. It adds a `StructureRoot` and `StructureIdentity` if the prefab does not already have them, then initializes every child component implementing `IStructureRuntimeModule`.

This means structure behavior should be built from small components on the prefab, for example:

- `StructureIdentity` for stable id, region, content id;
- `StructureInstanceData` for all generated instance data visible on the scene GameObject;
- `StructureEnergyWallet` for region energy access;
- `EnergyStructureInfo` for structure UI and price display;
- custom interaction/production/consumption modules for new gameplay.

Old enum migration tools were removed. Create structure types and structure definitions directly in the inspector.

## Services

`GameServices` is a small service registry used as a local composition layer. New systems should depend on interfaces, for example `IEnergyService`, instead of reaching directly into concrete singletons.

Existing singleton fields can remain during migration, but new code should prefer:

```csharp
if (GameServices.TryGet<IEnergyService>(out var energy))
    energy.TryConsumeEnergy(regionId, cost);
```

## Audio

Create a `SoundLibrary` asset, fill it with `SoundCue` entries, then place `SoundManager` in the boot scene and assign the library.

Common calls:

```csharp
SoundManager.Play("ui.click");
SoundManager.PlayAt("furnace.burn", transform.position, gameObject);
SoundManager.PlayMusic("music.explore");
SoundManager.SetVolume(SoundCategory.Sfx, 0.8f);
```

`SoundTrigger` is for inspector events and animation events. `SoundVolumeSlider` binds a UI slider to a sound category.
