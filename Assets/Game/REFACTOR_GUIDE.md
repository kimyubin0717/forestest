현재 파트별 수정 위치와 작업 범위는 [PARTS.md](../../PARTS.md)를 기준으로 합니다. 이 문서의 이전 전체 연결·설치 메뉴를 부분 수정 때 다시 실행하지 않습니다.

# Forest 객체별 스크립트와 Inspector 연결 안내

각 GameObject에 해당 역할의 MonoBehaviour를 붙이는 구성입니다. 이동은 플레이어, 작업 규칙은 각 작업물, 상점은 상점 오브젝트, 화면은 UI 자식이 담당합니다. 공통 기능은 공유하므로 나무 180개에 서로 다른 소스 파일을 만들 필요는 없습니다.

## 1. 연결하는 방법

1. Hierarchy에서 설정할 오브젝트를 선택합니다.
2. Inspector의 컴포넌트에서 아래 표의 **필드**를 찾습니다. 예를 들어 코드의 `toolPivot`은 Inspector에 `Tool Pivot`으로 보입니다.
3. **연결할 대상**을 Hierarchy에서 해당 필드로 드래그합니다. 같은 오브젝트의 컴포넌트가 여러 개이면 컴포넌트 제목을 드래그해도 됩니다.
4. Project 창의 `.cs` 파일을 참조 필드에 넣지 않습니다. `.cs` 파일은 컴포넌트를 추가할 때 사용합니다. `Input Actions`, 메시, 재질처럼 에셋 타입인 필드에는 Project 창의 해당 에셋을 연결합니다.

이미 전환한 씬은 기존 참조를 사용합니다. 아래 표는 새 오브젝트를 만들거나 연결을 바꿀 때 확인하는 표입니다. 같은 오브젝트/자식에서 찾을 수 있는 일부 참조는 비어 있을 때 자동 보완하지만 Inspector에 명시적으로 연결하면 이해하기 쉽습니다.

기존 씬을 다시 연결할 때는 편집 모드에서 `Forest > Refactor > Connect Scene Components`를 실행합니다. 기존 모델·가격·보상 설정을 옮기고 필요한 컴포넌트를 연결합니다. **씬은 자동 저장하지 않으므로 결과 확인 후 Ctrl+S로 저장하세요.** `TransferExistingSettings()`는 이 전환 과정에서 기존 설정을 한 번 옮기는 함수입니다.

## 2. 담당 오브젝트와 소스

소스 위치는 `Assets/Game/Scripts`입니다. `Assets/Game/Editor`는 씬 제작·전환 도구이며 게임 실행 코드와 구분됩니다.

| 붙일 곳 | 스크립트 | 담당 기능 |
|---|---|---|
| Game Systems | `ForestGameSession` | 시작·일시정지·성공 상태, 새 게임 초기화 |
| Game Systems | `ForestWallet` | 현금, 부채, 보상·지출·상환 계산 |
| Game Systems / Tool Shop | `ForestShop` | 구매 가능 조건과 도구 구매·빚 상환 |
| ForestPlayer | `ForestPlayerController` | 이동·점프 |
| ForestPlayer | `ForestFirstPersonView` | 시선·커서 |
| ForestPlayer | `ForestPlayerInput` | Esc·B·숫자 키 |
| ForestPlayer | `ForestPlayerInventory` | 도구 소유·슬롯 선택·모델·가격·효율 |
| ForestPlayer | `ForestFirstPersonTool` | 도구 담당 컴포넌트 연결, 기존 조정값 보관 |
| ForestPlayer | `ForestToolInteraction` | 바닥 도구 찾기, E키 획득·장착 |
| ForestPlayer | `ForestToolStroke` | 휘두르기와 실제 접촉 타격 |
| ForestPlayer | `ForestToolPresentation` | 손·도구 자세와 반동 |
| ForestPlayer | `ForestToolContactLimiter` | 도구가 표면을 뚫지 않도록 제한 |
| 바닥 도끼 | `ForestToolPickup` | 획득 시 도끼 지급·바닥 모델 숨김 |
| 각 작업물 | `ForestWorkTree` + 대상별 스크립트 | 공통 진행도·보상과 대상별 규칙 |
| Game Systems | `ForestGameUI` | 공통 UI 스타일·배율·그리는 순서 |
| UI / HUD, Hotbar, Shop, Menus | `ForestHUD`, `ForestHotbarUI`, `ForestShopUI`, `ForestMenuUI` | 각 화면 표시와 버튼 |
| 표지판 / 구역 / 덮개 / 타격 효과 | `ForestDirectionSign`, `ForestWorkZone`, `ForestPreparationCover`, `ForestImpactFeedback` | 해당 오브젝트의 표시·효과 |

`ForestWorkTree`는 기존 씬 참조를 보존하기 위해 이름을 유지한 **공통 작업 진행 컴포넌트**입니다. 이제 나무 이외의 작업 규칙은 아래 대상별 스크립트가 담당합니다. `ForestWorkBehaviour`는 이 스크립트들의 공통 기반이므로 직접 추가하지 않습니다.

## 3. 게임과 플레이어 연결

| 컴포넌트 | 필드 | 연결할 대상 | 구분 |
|---|---|---|---|
| ForestGameSession | `player`, `view`, `tool` | ForestPlayer의 해당 컴포넌트 | 필수 |
| ForestGameSession | `inventory` | ForestPlayer의 ForestPlayerInventory | 필수 |
| ForestGameSession | `wallet` | Game Systems의 ForestWallet | 필수 |
| ForestGameSession | `shop` | Tool Shop의 ForestShop | 필수 |
| ForestGameSession | `pickup` | 시작 지점 바닥 도끼의 ForestToolPickup | 필수 |
| ForestGameSession | `trees` | 재시작 때 초기화할 모든 작업물의 ForestWorkTree | 필수 |
| ForestGameSession | `zones` | 지역 안내에 사용할 ForestWorkZone들 | 선택 |
| ForestPlayerController | `inputActions` | Project의 Assets/InputSystem_Actions.inputactions | 필수 |
| ForestPlayerController | `movementCamera`, `game` | Main Camera의 Transform, Game Systems의 ForestGameSession | 필수 |
| ForestFirstPersonView | `player`, `cameraPivot` | ForestPlayer의 Transform, 시점 회전용 카메라 Transform | 필수 |
| ForestFirstPersonView | `tool`, `game` | 같은 플레이어의 ForestFirstPersonTool, ForestGameSession | 필수 |
| ForestFirstPersonView | `worldBody` | 1인칭에서 몸체를 숨기고 그림자만 남길 Renderer들 | 선택 |
| ForestPlayerInput | `game` | Game Systems의 ForestGameSession | 필수 |
| ForestPlayerInventory | `tool` | 같은 플레이어의 ForestFirstPersonTool | 필수 |
| ForestShop | `game`, `inventory`, `wallet` | 위에서 연결한 세 컴포넌트 | 필수 |

금액·빚의 시작값은 **ForestWallet의 `initialMoney`, `initialDebt`**에서 바꿉니다. 도구 이름·가격·효율은 **ForestPlayerInventory의 `toolNames`, `prices`, `efficiencies`**에서 바꿉니다. 기존 ForestGameSession의 관련 값은 이전 씬/제작 도구 호환을 위한 연결 통로입니다.

`toolModels` 배열은 크기 8을 유지하고 **플레이어 Tool Pivot 아래 실제 장착 모델**을 넣습니다. Project의 원본 프리팹이나 바닥 픽업을 넣지 않습니다.

| 배열 인덱스 / 키 | 0 / 1 | 1 / 2 | 2 / 3 | 3 / 4 | 4 / 5 | 5 / 6 | 6 / 7 | 7 / 8 |
|---|---|---|---|---|---|---|---|---|
| 도구 모델 | 도끼 | 곡괭이 | 괭이 | 망치 | 삽 | 개량 도끼 | 비움 | 비움 |

## 4. 손과 도구 연결

아래 세부 컴포넌트는 ForestFirstPersonTool과 **같은 ForestPlayer GameObject**에 붙입니다. 손이나 도구 모델 자식에 각각 붙이는 방식이 아닙니다.

| 컴포넌트 | 필드 | 연결할 대상 | 구분 |
|---|---|---|---|
| ForestFirstPersonTool | `viewCamera` | 플레이어 Main Camera의 Camera | 필수 |
| ForestFirstPersonTool | `view`, `player`, `game` | 시점, 이동, 게임 세션 컴포넌트 | 필수 |
| ForestFirstPersonTool | `toolPivot` | 카메라 아래 Tool Pivot의 Transform | 필수 |
| ForestFirstPersonTool | `rightHand` | 장갑과 도구가 함께 따라갈 손잡이 Transform | 필수 |
| ForestFirstPersonTool | `heldTool` | 시작 도끼 모델; 실행 중 선택 도구로 바뀜 | 필수 |
| ForestFirstPersonTool | `interaction`, `stroke`, `presentation` | 같은 플레이어의 해당 도구 담당 컴포넌트 | 필수·로컬 자동 탐색 |
| ForestFirstPersonTool | `contactLimiter` | 같은 플레이어의 ForestToolContactLimiter | 실제 접촉 작업에 필수 |
| ForestFirstPersonTool | `feedback` | 타격 효과 오브젝트의 ForestImpactFeedback | 효과 사용 시 |
| ForestFirstPersonTool | `armModel`, `armAnimator` | 이전 프리팹 보존용 | 현재 동작에 불필요 |
| ForestToolInteraction / Stroke / Presentation | `tool` | 같은 플레이어의 ForestFirstPersonTool | 필수·로컬 자동 탐색 |
| ForestToolContactLimiter | `tool` | 같은 플레이어의 ForestFirstPersonTool | 필수 |

민감도·손 위치·반동 등 기존 조정값은 ForestFirstPersonTool에서 계속 설정합니다. 바닥 도끼에는 ForestToolPickup과 실제 광선에 맞는 Collider를 붙입니다. 픽업 Collider는 `Is Trigger`를 끕니다. 현재 바닥 픽업은 도끼용이며 다른 도구는 상점에서 구매합니다.

## 5. 새 작업물 추가

1. 빈 부모 GameObject 아래 모델을 넣고 실제 도구가 닿을 Collider를 만듭니다.
2. 부모에 아래 **대상별 스크립트 하나**를 추가합니다. 공통 ForestWorkTree가 함께 필요합니다.
3. 아래 공통 연결을 채우고 `requiredHits`, `reward`, `renewDelay`를 설정합니다.
4. ForestGameSession의 `trees` 배열에도 추가해야 새 게임 때 초기화됩니다. 기존 작업물을 복제할 때도 이 배열을 확인합니다.

| 대상 | 추가할 스크립트 | 도구·특이 사항 |
|---|---|---|
| 나무 | ForestTreeWork | 도끼/개량 도끼, `regrow`로 재생성 선택. 껍질 Collider 사용 |
| 광석 | ForestOreWork | 곡괭이. 광산 입구 준비가 필요하면 `prerequisite` 연결 |
| 밭 | ForestFarmWork | 삽 준비 후 괭이. `needsShovelPreparation` 체크, BoxCollider 사용 |
| 목공 작업물 | ForestCarpentryWork | 망치. 집터 준비가 필요하면 `prerequisite` 연결 |
| 일반 굴착 / 준비 지점 | ForestDiggingWork | 삽. 준비 전용은 `needsShovelPreparation`, `preparationOnly` 모두 체크 |

| ForestWorkTree 필드 | 연결할 대상 | 구분 |
|---|---|---|
| `behaviour` | 같은 부모의 위 대상별 컴포넌트 하나 | 필수·로컬 자동 탐색 |
| `game` | Game Systems의 ForestGameSession | 필수 |
| `visual` | 작업 전 모델 또는 그 모델의 부모 | 필수 |
| `workCollider` | 실제 접촉을 받을 Collider | 필수 |
| `kind` | 연결한 규칙과 같은 Tree / Ore / Soil / Carpentry / Digging | 호환 분류 |
| `prerequisite` | 먼저 삽으로 준비할 입구/집터의 ForestWorkTree | 선행 작업이 있을 때 |
| `preparedVisual` | 삽 준비 후 표시할 모델 부모 | 해당 시각 단계가 있을 때 |
| `finishedVisual` | 경작 완료 작물 등 최종 완료 모델 부모 | 해당 시각 단계가 있을 때 |
| `unlockObjects` | 준비 완료 후 열릴 계단·기초·후속 작업의 부모들 | 준비 지점에 필요 시 |

모델 필드에 **작업물 자기 자신(컴포넌트가 붙은 루트)**을 넣으면 숨길 때 작업 로직도 꺼집니다. 별도 모델 자식을 넣으세요. 준비 전용 지점은 보상을 주지 않으며, 그 지점을 후속 광석·목공의 `prerequisite`에 연결합니다. 밭의 준비/경작 상태와 선행 작업이 있는 대상은 재시작까지 유지됩니다.

## 6. UI 연결

Game Systems 아래 UI 자식을 만들고 그 아래 HUD, Hotbar, Shop, Menus를 나눠 둡니다. 현재 UI는 IMGUI이므로 Canvas, RectTransform, Unity UI Button을 새로 만들 필요가 없습니다. UI 자식은 활성 상태로 두면 게임 상태에 맞춰 해당 화면을 그립니다.

| 컴포넌트 | 필드 | 연결할 대상 |
|---|---|---|
| ForestGameUI | `game` | Game Systems의 ForestGameSession |
| ForestGameUI | `hud`, `hotbar`, `shop`, `menu` | HUD의 ForestHUD, Hotbar의 ForestHotbarUI, Shop의 ForestShopUI, Menus의 ForestMenuUI |
| 위 네 자식 UI 컴포넌트 | `ui` | 부모의 ForestGameUI |

UI 연결은 모두 필요합니다. `uiScale`은 ForestGameUI에서 설정합니다. HUD 자식을 끄면 HUD와 알림이 함께 숨겨집니다. UI의 Shop은 **화면 표시용 ForestShopUI**이고 Tool Shop은 **구매 규칙용 ForestShop**이므로 필드의 컴포넌트 타입을 확인하세요.

## 7. 확인할 동작

편집 후 Play에서 시작 메뉴, E키 도끼 획득, 나무 실제 접촉, 보상, 도구 구매·슬롯 변경, 삽 준비→괭이/광석/목공 선행 조건, 빚 상환, 재시작 초기화를 확인합니다. 컴파일·동작 검증의 실제 결과는 별도 검증 기록을 확인하세요.

현재 `ForestPlayground` 씬은 위 연결을 완료하고 저장했습니다. 지금 실행하기 위해 다시 드래그할 필수 항목은 없습니다. `ForestPlayer` 프리팹도 로컬 연결을 마쳤지만 씬의 Game Systems 참조는 프리팹에 저장할 수 없으므로 새 씬에 배치하면 해당 참조를 연결해야 합니다. 이 프리팹 자체에는 도끼 모델만 있으며 다른 다섯 도구 모델은 현재 게임 씬에 있습니다.

컴파일, 71개 통합 검사, 임시 씬 Play 검사 및 데이터 보존 결과는 [검증 기록](../../Verification/component-refactor.md)에 정리했습니다. 기존 `Builds/Windows` 실행 파일은 이번에 다시 빌드하지 않았으므로 소스 확인과 실행은 Unity Editor에서 진행하세요.
