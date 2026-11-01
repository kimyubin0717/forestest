# 최신 변경: 판매 경제·자유로운 구역·수평 도구 자세 (2026-11-01)

작업 완료 시 직접 현금 보상을 없애고 상인의 **자원 판매**로 돈을 벌도록 변경했습니다. 삽으로 구역을 여는 조건을 제거했으며, 모든 도구와 양팔을 앞으로 평행하게 정렬했습니다. 최신 규칙·판매가·조작은 [TRADING_GUIDE.md](TRADING_GUIDE.md)를 확인하세요. 아래의 이전 구현 기록 중 삽 선행 조건과 작업 직접 보상 설명은 현재 버전에 적용되지 않습니다.

---

# 최신 변경: 상인·자원 가방·수확 (2026-11-01)

집 근처 동전 표시가 있는 상인을 바라보고 E로 도구를 구매합니다. B 원격 상점은 제거했습니다.
I로 36칸 자원 가방을 열고 닫습니다. 각 칸은 64개까지 쌓이며, 가까운 드롭을 자동으로 줍습니다.
현재 씬의 모든 작업은 20회입니다. 개량 도끼도 현재는 1회당 진행도 1로 설정했습니다.
72개 작물을 괭이로 수확할 수 있으며, 나무·돌·작물은 실제 아이템을 드롭합니다.
자세한 조작과 제한: [RESOURCE_GUIDE.md](RESOURCE_GUIDE.md).
# Forest Playground — current prototype

농작물 에셋 위치와 농사 구역 Hierarchy: [FARMING_GUIDE.md](FARMING_GUIDE.md).
2026-11-01: 농사 구역에 6품종 × 6개 상시 표시 작물과 수확물 전시를 정리했습니다.
기존 작업 밭 4개는 삽 준비 후 괭이 경작을 완료하면 작물이 나타납니다.
검증 기록: [farm-crops-20261101.json](../../Verification/farm-crops-20261101.json).

Open Assets/Scenes/Gameplay/ForestPlayground.unity, press Play and choose 게임 시작.
Windows build: Builds/Windows/ForestPrototype.exe. Keep the entire Windows folder.

## Controls and tools

WASD moves, Shift sprints, Space jumps. E collects/equips/stows; 1–8 selects acquired
tools; I opens/closes the resource bag; look at the merchant and press E to trade; Esc pauses. Mouse movement controls both the
camera and the white cotton glove/tool. Pickaxe: up prepares, down strikes.
Slots: axe, pickaxe, hoe, hammer, shovel, improved axe, empty, empty.
Pickaxe/hoe/hammer heads run forward/back. Shovel broad XY face is visible to the
player. Axe grip is unchanged. Ground tools are held lower to reach the soil.
The glove and tool share the grip without an Animator or automatic swing.

## World and physical interaction

Terrain: 180 × 180 metres. All 180 visible trees are interactive objects; there
are no decorative Terrain tree instances. Five signed zones separate forestry,
mining, farming, carpentry and digging. There are 272 work targets, including 72 harvestable crop plants.
Every tree uses its original LOD0 bark submesh for collision, excluding leaves.
Convex held-tool meshes are swept with small position/rotation steps, keeping the
last clear pose and resolving multiple contact faces. Work requires actual tool
contact, with no camera aiming assist. Tree effects do not enlarge the visual
beyond its collision surface. Invalid tools bounce without progress. Valid hits
produce recoil, sound and wood/stone/soil debris.

## Shovel preparation

- Four farm plots: 20 shovel hits flatten the earth; 20 hoe hits then make
  persistent cultivated ridges. Preparation pays nothing; cultivation pays the
  configured reward once. Hoe work is blocked before preparation.
- Workshop site near carpentry: shovel preparation reveals a foundation and unlocks
  four hammer jobs. This is foundation preparation, not full house construction.
- Mining entrance near the mining sign: shovel excavation removes the soil cover.
  Steps descend to six ore targets. Pickaxe work is blocked before excavation.
- Prepared sites and farmland persist until restart. Restart resets preparation,
  cover, foundation, tools, cash/debt and player position.

## UI, balance and limitations

Title/help/pause/shop/success screens, debt HUD and eight-slot hotbar are connected.
UI scale: 0.78. Initial debt: $10,000; cash: $0. Prices/rewards are temporary
Inspector values. Trees renew after 35 seconds. Saving, seed planting/growth, full
houses and a full underground mining system are not implemented.
Imported assets are organized under Environment/FantasyForest, Characters/
KevinIglesias, Animations/HumanCrafting, Props/Veresen and Samples/HumanCrafting.
The farm pack is under Props/Farming/CartoonFarmCrops and the house pack under
Environment/Buildings/BlacksmithHouse. All 84 GUIDs in these two newly organized
packs were preserved, in addition to the 242 assets verified previously. Source
demo scenes, alternate prefabs and textures remain available.
Prototype geometry is code-generated. Meshy/Tripo credentials are unconfigured;
no external AI-generated 3D models are claimed.

Editor checks: mouse-driven shovel→hoe completion, prerequisite gates/reset,
corrected grip axes and axe/bark contact with zero measured penetration.
See Verification/game-loop.md and Builds/build-result.txt. Build succeeded with
zero errors; existing Unity package shader warnings remain. No full standalone
manual playtest is claimed. Backups: C:/work/forest-backups/20261002-preparation.


## Organized work yards and paths (2026-10-03)

Map enlarged from 120x120 m to 180x180 m (2.25 times the area). Farming, carpentry
and digging zones each have a 26x24 m graded yard, with a 7 m blended perimeter.
All three yards share terrain elevation 1.007 m (heightmap quantization of 1 m).
Forestry and the mining pit retain their natural/work geometry.
Hub moved to (75,78); farming to (132,104), carpentry to (34,137), digging to
(101,148). Forest and mining remain (25,38) and (88,30). Five dirt routes connect
the hub to the work yards and actual mine entrance, bypassing the pit. Dirt road
centres are about 3.8 m wide with soft edges and cleared grass shoulders. Yard
corners have low visual markers. Ten obstructing trees were relocated; all 115
remain interactive at this stage. Work targets and the workshop prerequisite were re-grounded.
Existing farm shovel preparation remains required even though the surrounding
work yard is level. Overview: Captures/organized-landscape.png.
Backup: C:/work/forest-backups/20261003-layout.

## Player home, imported scenery and readable signs (2026-10-03)

Start/restart now places the player on the imported house's open working porch
at (77.40, 1.06, 69.10), facing the nearby axe pickup and dirt path. The house
has mesh wall collision; its closed interior door is part of the source mesh.
The existing carpentry foundation job is a separate workshop site.

Seven junction signs point along the actual road waypoints. Their wooden boards
show Korean destinations and route distances. Looking at a sign within 5 m
automatically opens a reading panel with the required tools and purpose of each
work area. Reading does not consume the E equipment key.

Imported dirt piles show farm preparation. Cultivated plots reveal nine crop
plants per plot; six crop varieties and sample fruits decorate the farm display.
Crop models now support 20-hit hoe harvesting and item drops. Seed planting and timed growth remain future work.
Fences, porch stepping stones and 65 additional interactive trees frame the
routes without covering their cleared approaches. Current total: 180 trees,
200 work targets. Mining pit walls now use stone.

Converted the newly imported Standard materials to URP/Lit, corrected the house
data-texture color space, and reduced surface gloss. Warm sunlight, a controlled
linear fog range, sky/ambient tuning, SSAO, SMAA and a saved post-processing
profile improve depth and readability. UI is smaller and floating tree-name
clutter is replaced by a focused-target card. World sign lettering uses a saved
depth-tested URP shader, with runtime Korean font binding.

Previews: Captures/player-home-polished.png, farm-imports-polished.png and
junction-sign-polished.png. Verification: Verification/game-loop.md and
import-guid-preservation.json. Backup: C:/work/forest-backups/20261003-home-polish.

## 객체별 코드 분리와 연결 안내

게임 상태, 지갑, 플레이어 인벤토리, 상점, 도구 입력/타격/표현, 대상별 작업 규칙,
각 UI 화면을 담당 컴포넌트로 나눴습니다. Inspector에서 연결할 오브젝트와 필드,
도구 슬롯 순서, 새 작업물 추가 방법은 [REFACTOR_GUIDE.md](REFACTOR_GUIDE.md)를 확인하세요.
가격과 효율은 ForestPlayerInventory에서, 시작 현금과 부채는 ForestWallet에서 설정합니다.

## 양손 도구 자세 (2026-11-01)

현재 플레이어와 ForestPlayer 프리팹은 ForestTwoHandGrip을 사용합니다.
단순한 아이보리색 장갑 두 개가 도구 손잡이의 위아래를 잡고, 어두운 소매가
화면 아래의 몸 쪽으로 이어집니다. 마우스 회전, 충돌 제한과 반동 이후에도
두 손의 위치를 도구의 손잡이 좌표로 맞춥니다. E로 넣으면 팔과 손도 숨깁니다.
삽/괭이는 준비 자세에서 몸 앞에 들고 내리찍을 때만 기존 지면 작업 높이로 낮춥니다.
조정: ForestTwoHandGrip의 upperGrip/lowerGrip/ArmOrigin, 도구의 holdPosition.
임시 additive 씬: 6개 슬롯 × 4개 자세에서 손잡이 위치 오차 0m, 넣기 검사 통과.
기존 게임 흐름/실제 접촉 회귀 검사 71개도 재실행하여 통과했습니다.
미리보기: Captures/two-hand-0.png, two-hand-1.png, two-hand-4.png.
이번 확인은 Unity Editor 기준입니다. Windows 실행 파일은 이번 변경 후 재빌드하지 않았습니다.
백업: C:/work/forest-backups/20261101-two-hand-grip.

최신 Windows 빌드(2026-11-01): 성공, 오류 0개, 기존 Unity 패키지 셰이더 경고 485개.
실행 파일: Builds/Windows/ForestPrototype.exe. Windows 폴더 전체를 함께 유지하세요.
