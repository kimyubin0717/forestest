# Resource inventory and merchant verification — 2026-11-01

- Saved scene: ForestPlayground; 272 work targets, all requiredHits=20.
- 180 trees and 72 harvestable crop plants. All live-scene tool efficiencies are 1, including improved axe.
- Resource bag component count on player: 1. Merchant count: 1. Missing scripts: 0.
- Regression: 71 existing checks passed, with shop fixture updated to require an actual nearby, visible merchant collider.
- New integration checks: 37 passed. Checks include 19/20 hit boundary for tree/ore/carpentry/digging/crops, duplicate hit/drop rejection, prerequisite farm stages, NPC range/purchase guards, 64-item stacking, slot moves, partial/full bag retention, reset cleanup.
- Play validation used a temporary additive copy of the saved scene. Queued actual I key opened and closed Inventory and released/reacquired the cursor; E at the merchant opened Shop and purchased the pickaxe (1000 -> 700 money). Screenshots captured real Game View GUI.
- Actual tree completion generated 3 wood. Moving onto the drop auto-collected it (28 -> 31). Restart reset bag wood to 0 and remaining drops to 0.
- Source scene restored with one scene loaded, edit mode and isDirty=false. Temporary validation scene deleted.
- Visual verification: equal-height left/right grip, independent of axe-blade yaw. 18 poses across 6 tools had max hand height difference 0.00000191m and lateral separation above 0.04m.
- Windows development rebuild: Succeeded, 0 errors, 485 existing Unity package shader warnings, 250903453 bytes. See Builds/build-result.txt.
- No full manual standalone playthrough is claimed. Saved inventory is in-memory for the current run; restart clears resources.

Captures: inventory-resources.png, merchant-shop.png, merchant-npc.png, two-hand-aligned.png.
Backup: C:/work/forest-backups/20261101-resources-npc.
