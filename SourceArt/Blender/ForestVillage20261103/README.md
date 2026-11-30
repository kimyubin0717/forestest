# Map and village — first pass
Created locally on 2026-11-03; no GitHub upload.

- Overall ground footprint: 600 x 600 metres, X/Z -210 to 390.
- Village centre: Unity (-75, 1, 78), west of the original home.
- 15 building exteriors: 10 homes, bakery, general store, inn, workshop, town hall.
- Square, roofed well, market stalls, fenced gardens, fields, creek and walkable bridge.
- Old 180 x 180 metre gameplay area, NPCs, shops, work targets and white player are retained.
- Six existing trees were repositioned to clear the western gateway; their geometry is unchanged.
- Player models, materials, source files and prefab: all 146 protected file hashes unchanged.

## Assets
Blender source: ForestMapVillage600.blend.
Authoring scene: MapVillage600_Work.
Export collection: CodexExport / ForestMapVillage600.
Automatic export is OFF.
Unity FBX: Assets/Generated/Blender/ForestMapVillage600.fbx.
Unity prefab: Assets/Game/World/MapVillage600/MapVillage600.prefab.
Gameplay hierarchy: Map and Village 600m.
Terrain gate clone: Assets/Game/World/MapVillage600/LegacyTerrainWithVillageGate.asset.
The original OrganizedForestGround.asset was not edited.
Scene before this work: ForestPlayground.before-village.unity.

## Validation
- 1,340 material, geometry, existing-connection and route checks.
- 270 ground and clearance samples.
- A CharacterController matching the player traversed the home/square/bridge route in 1,871 moves.
- Existing systems regression: 49 checks pass.
- UnityVillageOverview.png shows the integrated Unity scene.
- VillageOverview.png is the Blender authoring preview.

## Remaining scope
Buildings currently provide exterior scenery and solid collision; interiors and new shop gameplay are not implemented.
NPC derivative designs and tree redesign are separate checklist items.
The expanded terrain has mountain/meadow foundations; new cave interiors and detailed outer-forest dressing remain for later.
