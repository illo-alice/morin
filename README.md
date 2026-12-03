# Morinville

A first-person exploration and survival game built in Unity as my diploma project. Explore a procedurally generated world, gather clues and ingredients, and decide how to use the spirits you catch to complete each run's objectives.

## Gameplay

| Gathering ingredients | An encounter indoors |
| :---: | :---: |
| ![Picking up an ingredient inside a building](docs/media/morin-ingredient-pickup.gif) | ![An NPC approaches the player inside a building](docs/media/morin-encounter.gif) |

| Procedural objectives | Transferring energy |
| :---: | :---: |
| ![Using a structure tied to a generated objective](docs/media/morin-objectives.gif) | ![Using the map interface to transfer energy](docs/media/morin-energy-transfer.gif) |

*Footage from the diploma build. The in-game interface shown here is in Russian.*

## How it plays

Find clues while exploring, then use your backpack to connect ingredients, recipes, and objectives. Catch spirits and decide where to use them: hold one in a cage, burn one in a furnace, or deliver energy to a collector. The objectives depend on what the world generates, so finding an item is only the first step; you still have to work out where it belongs.

## Systems in the project

| System | Implementation |
| --- | --- |
| [Procedural world](Assets/Game/World/Procedural) | Generates terrain and zones, places buildings and interactive structures, and streams the world in chunks as the player explores. Spirits are assigned to generated locations, and each zone uses different weights for weak, normal, and strong enemies in buildings. |
| [Procedural ingredients and recipes](Assets/Game/Gameplay/Recipe) | Builds recipes from biome-specific ingredients. The bottled ingredients get their own names, liquid colors, and visual properties. |
| [Objectives](Assets/Game/Systems/Goals) and gameplay | Connects spirit capture, inventory, clues, recipes, and interactive structures to a generated set of objectives. |
| [NPC behavior and editor tooling](Assets/Game/Core/FSM) | NPCs use a finite state machine with vision and hearing conditions. The project includes a Unity graph editor for inspecting and editing states and transitions. |
| [Save system](Assets/Game/Save) | Save slots and autosave preserve inventory, player vitals, position, and changes to world objects. |
| Gameplay interface | Backpack views for inventory, recipes, clues, and objectives. |

## Open the project

This repository contains the Unity source for the diploma project. Open it with **Unity 6000.3.9f1** and let Package Manager restore the dependencies in [`Packages/manifest.json`](Packages/manifest.json). Start from [`Menu.unity`](Assets/Game/Scenes/Menu.unity) for the normal menu flow.

**Stack:** C#, Unity 6, URP, Unity Input System, UniTask.
