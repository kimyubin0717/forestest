# Imported asset audit — 2026-10-03

Read-only source inspection before the home/scenery upgrade. Scene changes and
Unity API operations are performed by the main task, not by this audit.

## Packs and intended organization

| Source folder | Destination folder | Contents |
| --- | --- | --- |
| Assets/Cartoon_Farm_Crops | Assets/Props/Farming/CartoonFarmCrops | 26 prefabs, 14 materials, 2 FBX models, 14 textures, README and demo |
| Assets/Holy Assets Games/3D The Blacksmith's House | Assets/Environment/Buildings/BlacksmithHouse | Smithy prefab, FBX, material, six 2K TIFF textures, README and demo scene |

The farm pack contains Standard and Mobile versions of carrot, corn, eggplant,
pumpkin, tomato and turnip plants/fruits plus a dirt pile. Use Standard crops as
visible farming scenery and completed-field detail. The dirt pile is suitable
for shovel preparation visuals. Preserve the unused Mobile variants and source
demo rather than deleting them.

The house pack includes a single house mesh with separate Anvil, Casket and
Wheel children. Its README reports 3,221 house triangles and 2048px textures.
The prefab has identity rotation, unit scale and no colliders; FBX importer
addColliders is disabled. A static, non-convex MeshCollider per mesh is appropriate
for walkable porch/wall collision without closing the porch as a convex hull.
The main task's rendered preview confirms an open working porch on the +Z side,
with a closed interior door in the same mesh. Start the player on that porch,
at the house's actual ground/floor height, facing the path. The proposed scene
placement is (75, 1, 66), scale 0.7; validate floor and player capsule overlap in
Unity after placement.

Existing asset roles remain Environment/FantasyForest (trees, grass, terrain
textures, sky), Props/Veresen/BasicTools (held tools), Characters/KevinIglesias
(source character), Animations/HumanCrafting (source animation), and
Samples/HumanCrafting (source scenario models/demos). HumanCrafting additionally
provides table, resource camp, building camp, fallen-tree and anvil prefabs,
which can supply workshop/forestry detail without new downloads.

## GUID baseline for relocation

Counts include the pack's root-folder .meta, in addition to all nested .meta
files. Each source pack has unique GUIDs. The hash is SHA-256 of the sorted GUID
strings joined with a single LF and no trailing LF.

| Pack | GUID count | GUID-set SHA-256 before move |
| --- | ---: | --- |
| Farm crops | 67 | 78862cc41914ab9023d1e6144231fcbc6bd39fdf84a55dab543f8fb25e395fbf |
| Blacksmith house | 17 | 6cd647be3b2fa8017841018e258f759fcefa701e197632d14062da65878f1556 |

Relocate complete folders with AssetDatabase.MoveAsset and compare these GUID
sets afterward. This preserves existing prefab, FBX, texture and scene refs.
These are pre-move baselines, not an assertion that a move has already passed.

## Material and rendering findings

- All 14 farm materials and the house material use Built-in Standard. Convert to
  URP/Lit while explicitly copying _MainTex to _BaseMap and _Color to _BaseColor.
  Preserve texture tiling/offsets and the house normal, occlusion, metallic and
  emission maps. Farm README recommends legacy Toon/Lit Outline; that shader is
  unsuitable for this URP project and is not needed for the low-poly look.
- House normal is already imported as a normal map with sRGB disabled. Metallic,
  AO and roughness textures currently have sRGB enabled; set them to linear.
  URP expects smoothness, so a roughness texture needs inversion/packing rather
  than direct assignment to a smoothness input. A modest fixed smoothness is an
  acceptable fallback; avoid making wood/soil uniformly glossy.
- Existing fog is exponential at density 0.009. On this 180m map it masks distant
  routes and gives them a strong green wash. Lower density (around 0.004) or a
  controlled linear range improves route readability while retaining atmosphere.
- Procedural sky exposure is 2.07 and sun size 0.123. Reduce exposure and apparent
  sun size after checking against the house and crops, so outdoor highlights and
  the white glove retain detail.
- PC renderer is deferred and already has SSAO enabled. MSAA is 1x; a camera
  SMAA/FXAA pass is the appropriate edge cleanup with deferred rendering. Keep
  SSAO rather than replacing the render mode merely to enable MSAA.
- Main-light shadow map is 2048 with 50m distance and four cascades. Tune shadows
  conservatively after real player-view screenshots; the close house, tools,
  crops and signs should receive readable contact shadows.

## Review checks needed after integration

Verify the initial/restart spawn is on the porch, the character can leave toward
the junction, sign arrows point toward the real connected dirt routes, lettering
is readable at normal player height, source materials no longer render pink,
and crops do not block existing farm work colliders. Check preparation resets,
tool contact, scene references and build status after the asset relocation.

## Completed integration

Both proposed pack destinations are now in use. AssetDatabase relocation kept
all 67 farm and 17 house GUIDs identical to the baseline hashes above; see
import-guid-preservation.json. Standard materials were converted to URP/Lit with
the original textures/colors preserved. House data textures use linear imports.

The house is at (75, 1.01, 66), scale 0.7. Start/restart uses its open porch at
(77.40, 1.06, 69.10), facing the axe pickup/path. Collider floor and player capsule
checks passed with no measured house penetration. Its interior door remains
closed in the source mesh. The existing carpentry job is a separate workshop.

Imported dirt piles, nine plants per completed field, six crop display varieties,
sample fruits and the HumanCrafting table now appear at the farm. Source mobile
variants and demo scenes remain available. Crop growth/harvesting is not added.
Seven readable Korean route signs, warm lighting, controlled fog, post effects,
65 additional interactive trees and cleared/fenced approaches were integrated.
Final checks and build history are in game-loop.md.
