# Game loop verification — 2026-10-02

Unity 6000.3.11f1, scene Assets/Scenes/Gameplay/ForestPlayground.unity.
Tests ran in the live Editor Play mode using Unity API calls and queued Input
System events; screenshots captured the actual Game View including UI.

- Title starts with $0 / $10,000 and an unlocked cursor; movement is gated.
- Start resets the run. A queued E event aimed at Axe Pickup acquired/equipped slot 1.
- Queued digit 6 selected the acquired improved axe.
- Mouse-driven hit: first stroke progressed 1; continued same-direction stroke
  remained 1; reverse stroke progressed 2. Four strokes paid exactly $1,000.
- Completed target rejected an extra hit and did not pay twice.
- $0 purchase failed; improved axe cost $500; repeat purchase rejected.
- Improved axe progressed 2 per hit; two hits completed a four-hit job.
- Pickaxe did not progress a tree job.
- 11 completed jobs yielded $11,000; full repayment paid exactly $10,000,
  left $1,000 / $0 debt, opened Success and rejected another repayment.
- Restart restored money 0, debt 10,000, jobs 0, unowned tools, active/uncollected
  pickup, zero-progress trees and hidden held tool. Return to title blocked control.
- Script compilation: no C# errors.

Temporary balance is exposed on ForestGameSession / ForestWorkTree Inspector.
Later expansion: chainsaw and dedicated hammer/shovel jobs; no save/NPC/stamina systems.
Screenshots are under Captures. Windows build result is in Builds/build-result.txt.

Windows development build succeeded: 0 errors, 501 warnings (including existing
Unity Inference Engine compute shader variant warnings), 218,810,861 bytes.
The executable started in batch/no-graphics mode for six seconds; Input System,
Mono and PhysX initialized without runtime exception entries in the startup log.
Visuals and the gameplay loop were verified in Editor, not via this headless run.

## Mining/impact update

- UI reduced to 0.78 scale; pickaxe grip turned 90 degrees around pitch.
- Pickaxe horizontal input: 0 hits. Upstroke: 0 hits. Downstroke: 1 hit.
- Four downstrokes completed ore and paid exactly $700.
- Tree strike gave progress 1, recoil 1, exactly one feedback emission.
- Same stroke continuation did not create another feedback emission.
- Glove/tool position difference remained 0.
- Models are code-generated low-poly prototypes; Meshy/Tripo are unconfigured.
- Soil gesture progressed, completed and paid $450; restart reset all seven targets.
- Latest gameplay screenshot: Captures/mining-compact-final.png.
- Windows executable rebuilt after mining/impact changes; see current build-result.txt.

## Expanded world and preparation update (2026-10-02)

- Saved scene: 120 x 120 metres, 115 interactive trees, five zones, 135 total jobs.
- All tree capsules replaced by original LOD0 bark submesh colliders.
- Tree scale flashing and camera aiming assist removed. Convex tool sweep plus
  multi-face separation: 36 mouse gesture samples, 34 bark contacts, progress 3,
  maximum measured penetration 0 metres.
- Pickaxe/hoe/hammer/shovel forward-to-grip forward dot product: 1.000.
- Hoe rejected before preparation; three shovel hits flatten with no reward;
  three hoe hits produce persistent farmland and pay $450 once.
- Mining and carpentry rejected before shovel preparation and accepted afterward.
  Restart resets prerequisites and farmland. All eight stage assertions passed.
- Actual farm mouse gestures at 1.4 m distance and 25-degree camera pitch completed
  shovel preparation and hoe cultivation, progress 3 and $450 reward.
- Mining pit has terrain hole, floor, walls and descending steps. Soil cover stays
  until excavation and returns on restart. House site reveals a foundation.
- Ground-tool hold adjusted after reach checks; no Animator used.
- Windows rebuild succeeded: 0 errors, 485 existing package warnings.
- Game-script console filter: no errors. Unity AI package separately logged
  NoSubscription errors. Checks above were in Editor Play mode, not a full manual
  standalone playtest.

## Work-yard and road layout (2026-10-03)

- Terrain 180x180 m. Each 26x24 m farm/carpentry/digging yard sampled over a grid:
  min=max=1.007 m; height range 0.00000 m in all three yards.
- Five polyline road routes connect hub to all work areas; mine route bypasses pit.
- 165 road-centre alpha samples have minimum dirt weight 1.0 after saving.
- Corrected terrain control-texture persistence after cloned TerrainData creation.
- Grass removed from yard/road shoulders. Ten tree roots moved out of access paths;
  zero remaining tree roots inside the 4.5 m route clearance. All 115 trees retained.
- Re-grounded farm, carpentry and digging targets: maximum elevation offset 0 m.
- Editor Play checks after layout: actual shovel→hoe gestures completed farmland;
  mine work blocked before shovel preparation and accepted afterward; restart reset
  both stages. Existing work/component references retained.
- Temporary additive camera overview visually checked: dirt routes, three work
  pads, forest and covered pit rendered. Preview camera/scene closed afterward.
- Rebuilt Windows executable; current Builds/build-result.txt records result.

## Imported assets, player home and presentation (2026-10-03)

- Relocated both complete imported packs through AssetDatabase.MoveAsset.
  Farm GUID set (67) and house GUID set (17), including pack-root metadata,
  exactly match the pre-move SHA-256 baselines. See import-guid-preservation.json.
- Converted 14 farm materials and the house material from Standard to URP/Lit.
  House AO/metallic/roughness imports use linear color space; normal map retained.
- Player starts at (77.40, 1.06, 69.10), in the imported home's open work porch.
  Terrain floor sample is 1.007 m; measured player/house mesh penetration is 0.
  Initial camera pickup ray reaches the axe stand. Restart returns to this spawn.
- House has static mesh colliders, stepping stones and boundary fencing. Four
  farm preparation visuals use imported dirt piles. Completed plots each show
  nine imported crops; the farm display includes six plant varieties and fruit.
- Added 65 interactive trees outside cleared approaches: 180 trees and 200 work
  targets in the saved scene. Yard preparation gameplay remains separate from
  decorative crop displays. Mine walls use stone; workshop site remains a job.
- Seven signs follow actual road waypoints, with Korean destinations, distances
  and close-range tool/purpose reading panels. Source-board labels on both sides
  use a depth-tested URP material. Renderer font-material changes are corrected
  before camera rendering, preventing lettering from showing through the boards.
- Warm sun, adjusted sky and ambient colors, 65–220 m linear fog, 95 m shadow
  distance, SMAA and a persistent four-component volume profile visually checked.
  UI retains scale 0.78 with a compact hotbar and focused-target information.
- Checks ran in a temporary additive copy of the gameplay scene with original
  roots temporarily disabled. Initial axe collection/equip, readable sign lookup,
  mouse-driven shovel→hoe completion and restart reset all passed. Finished farm
  visual contains imported crop meshes. Temporary test scene was closed/deleted,
  original root states restored, and the source scene left saved in edit mode.
- Temporary camera previews verified the home, farm and signs. Preview scenes
  were closed afterward. Captures: player-home-polished.png,
  farm-imports-polished.png and junction-sign-polished.png.
- A build/domain-reload font-material null reference was discovered during the
  final build and is recorded here to distinguish the earlier successful checks
  from the subsequent font lifecycle repair and rebuild recorded below.
- Backup: C:/work/forest-backups/20261003-home-polish.

Final font lifecycle repair: recreate and rebind the OS font if Unity releases
its material during a build/domain reload; check font, material and atlas before
use. Skip renderer maintenance during compilation/build. Subsequent edit-mode
check found 7 signs, 72 labels, 72 custom-shader renderers, 72 enabled labels and
72 atlas bindings, with fontReady=true. No ForestDirectionSign exception remains;
the six console errors in that query were the existing Unity AI NoSubscription
package messages. Final source check: one scene, edit mode, isDirty=false, home
present, spawn (77.40, 1.06, 69.10), 180 trees, 200 jobs and four volume components.

Windows development rebuild after the repair: Succeeded, 0 errors, 0 warnings,
250,712,129 bytes (incremental build using cached shaders). Build report is
Builds/build-result.txt. Existing package warnings in previous full builds were
485; the incremental result does not assert that those packages were repaired.
