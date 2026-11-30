# Medieval village and tool districts
The gameplay scene is C:/work/forest/Assets/Scenes/Gameplay/ForestPlayground.unity.
This work remains local. Do not upload to GitHub until the user explicitly requests it.

## Layout
- Village: (-75, 1, 78), housing, general store merchant and town-hall checkpoint.
- Forestry: (90, 1, 90), 180 existing trees with bark contact colliders.
- Mine: (215, 8, 235), shovel-cleared entrance, walk-in supported tunnel, 6 pickaxe ore targets.
- Agriculture: (-70, 1, -50), 4 large shovel/hoe plots and 72 harvestable crop plants.
- Construction: (90, 1, -65), shovel foundation preparation, 4 hammer scaffolds that become finished wall sections.
- Excavation: (235, 3, -25), 4 large shovel work mounds.

The old home, fences and junction signs were removed from the scene.
Existing NPCs and trading were relocated to the new village and mine.
All 272 existing work objects remain registered, with prerequisite connections repaired.
Houses retain the approved player design unchanged; no player geometry or player prefab was replaced.

## Art
MedievalWorldDistricts.blend is the editable Blender source.
CodexExport/MedievalWorldDistricts is the landscape export collection.
MedievalWorkKit is the local-coordinate interactive construction kit.
Textures use photographic 2K diffuse, normal and roughness maps from Poly Haven.
Source pages and file hashes are in texture-sources.json.
License: https://polyhaven.com/license (CC0).
Unity materials include normal maps and packed smoothness maps.
Individual roof tiles, bracing, stonework, grass clumps, roads, mine supports and work-yard fences were added.
Automatic Blender export remains off.

## Validation
Actual Play mode verification: 232 checks covering traversal, mining entrance and ore, shovel/hoe stages, crops, hammer construction, excavation, forestry, trading, NPC focus/dialogue and checkpoint round-trip.
Existing systems verification: 49 checks pass.
Protected player/source/prefab assets: 146 hashes unchanged.

## Saves and scope
Old checkpoints use hierarchy-derived work IDs. The reorganized world needs a new checkpoint; old files are not overwritten by this setup.
ForestPlayground.before-districts.unity is the scene backup.
If an old checkpoint file existed, it was copied to checkpoint-before-districts.json (and its backup beside it).
House interiors and individually operable residential doors are not part of this pass.
NPC redesign and tree mesh redesign remain separate checklist tasks.
