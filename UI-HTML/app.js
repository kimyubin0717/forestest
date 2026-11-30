"use strict";

const model = ForestPreview;
const screenLabels = {
  title: "시작 화면", playing: "플레이 HUD", inventory: "가방", shop: "상점 · 코드 화면",
  dialogue: "주민 대화", pause: "휴식", help: "조작 안내", success: "완료", sleeping: "수면"
};
const regions = [
  { name: "마을 광장", hint: "주민과 이야기하세요", target: "", item: 0, slot: 0, hits: 4 },
  { name: "서쪽 숲", hint: "도끼 · 목재 채집", target: "나무 작업", item: 0, slot: 0, hits: 4 },
  { name: "북쪽 광산", hint: "곡괭이 · 돌 채집", target: "광석 채굴", item: 1, slot: 1, hits: 3 },
  { name: "동쪽 농장", hint: "괭이 · 작물 수확", target: "당근 수확", item: 2, slot: 2, hits: 3 }
];
// shortcut: 시세는 화면 확인용 고정 예시이며, Unity 연동 시 실제 시세로 교체합니다.
const marketPercent = [103, 96, 112, 108, 91, 104, 98, 110, 100, 105, 94, 106, 117];
const storageKey = "forest-ui-html-checkpoint-v1";
let state = model.createState();
let screen = "title";
let selectedStack = -1;
let selling = false;
let region = 0;
let workProgress = 0;
let confirmation = null;
let sampleData = false;
let checkpoint = readCheckpoint();
let toastTimer;

const content = document.querySelector("#screen-content");
const controls = document.querySelector("#preview-controls");
const toast = document.querySelector("#toast");
const currency = amount => "$" + amount.toLocaleString("ko-KR");
const escape = text => String(text).replace(/[&<>"']/g, char => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[char]));

function button(label, action, options = {}) {
  const attributes = options.attributes || "";
  return `<button type="button" class="button ${options.primary ? "primary" : ""}" data-action="${action}" ${attributes} ${options.disabled ? "disabled" : ""}>${label}</button>`;
}

function toolIcon(slot) {
  const heads = [
    '<path d="M13 4h9l4 5-4 6h-9Z" fill="currentColor"/>',
    '<path d="m2 12 12-8 12 8-12-4Z" fill="currentColor"/>',
    '<path d="M5 7h20M5 7v9" stroke="currentColor" stroke-width="4"/>',
    '<rect x="4" y="3" width="21" height="9" rx="1" fill="currentColor"/>',
    '<path d="M9 2h10l-5 7Zm0 15h10v6l-5 5-5-5Z" stroke="currentColor" fill="none" stroke-width="2"/>',
    '<path d="M13 4h9l4 5-4 6h-9Z" fill="currentColor"/><path d="M7 5v7" stroke="currentColor" stroke-width="2"/>'
  ];
  return `<svg class="tool-icon" viewBox="0 0 28 30" aria-hidden="true"><path d="M14 7v21" stroke="currentColor" stroke-width="2.4"/>${heads[slot] || ""}</svg>`;
}

function resourceIcon(item, large = false) {
  const resource = model.resources[item];
  let shape;
  if (item === 0) shape = '<rect x="3" y="8" width="23" height="16" rx="1"/><path d="M20 8v16M6 14h10" stroke="#efba52" stroke-width="2"/>';
  else if (item === 1 || item === 8) shape = '<path d="m3 20 4-11 12-3 8 9-3 10H8Z"/><path d="m8 11 10-2 4 5-11 1Z" fill="#fff" opacity=".2"/>';
  else shape = '<path d="M8 10q-6 12 6 17 13-3 8-16Z"/><path d="M14 12V3m0 4 9-3" stroke="#599745" stroke-width="3"/>';
  return `<svg class="resource-icon ${large ? "large-resource" : ""}" viewBox="0 0 30 30" fill="${resource.color}" aria-hidden="true">${shape}</svg>`;
}

function currentChapter() { return model.chapters[state.step]; }

function objective() {
  const chapter = currentChapter();
  if (!chapter) return "봄 축제 준비 완료 · 마을의 새로운 이웃";
  if (!state.accepted) return chapter.npc + "와 대화 · 퀘스트 수락";
  const have = model.resourceCount(state, chapter.item);
  return have >= chapter.amount ? chapter.npc + "에게 돌아가 아이템 전달" :
    `${chapter.destination} · ${model.resources[chapter.item].name} ${have}/${chapter.amount}`;
}

function clockText(saved = state) {
  const season = ["봄", "여름", "가을", "겨울"][Math.floor((saved.day - 1) / 7) % 4];
  const hour = Math.floor(saved.hour).toString().padStart(2, "0");
  const minute = Math.floor(saved.hour % 1 * 60).toString().padStart(2, "0");
  return `${season} · ${saved.day}일째 · ${hour}:${minute} ${saved.hour < 6 || saved.hour >= 18 ? "밤" : "낮"}`;
}

function checkpointSummary() {
  return checkpoint ? `${clockText(checkpoint)} · ${currency(checkpoint.money)} · 이야기 ${checkpoint.step}/3` : "새로운 숲 생활을 시작하세요";
}

function titleScreen() {
  return `<section class="card title-card" aria-labelledby="screen-heading">
    <p class="eyebrow">FOREST WORK &nbsp; / &nbsp; A LITTLE LIFE IN THE WOODS</p>
    <div class="title-columns"><div class="title-main">
      <h1 id="screen-heading">봄을 함께 만드는<br>작은 마을</h1>
      <p class="subtitle">초록 들판 너머에서 만난 새로운 이웃들.<br>세 일터의 수확물로 봄 축제를 준비하세요.</p>
      <p class="muted checkpoint-summary">${escape(checkpointSummary())}</p>
      <div class="button-row">${button("새로 시작", "new-game", { primary: true })}${button("이어하기", "load-now", { disabled: !checkpoint })}${button("조작 안내", "help")}</div>
    </div><aside class="title-aside"><h2>오늘도, 한 걸음씩</h2><p>01 &nbsp; 광장의 주민에게 퀘스트 받기<br><br>02 &nbsp; 서쪽 숲 · 북쪽 광산 · 동쪽 농장<br><br>03 &nbsp; 아이템을 주워 주민에게 전달</p><p class="goal-label">나의 목표</p><p class="goal">봄 축제 준비</p></aside></div>
    <p class="menu-note">새 게임은 현재 진행을 초기화합니다. 이전 체크포인트는 다시 저장할 때까지 유지됩니다.</p>
  </section>`;
}

function helpScreen() {
  return `<section class="card help-card"><p class="eyebrow">FIELD GUIDE &nbsp; / &nbsp; 숲 생활 안내서</p><h2 id="screen-heading">도구 하나면 충분한 시작</h2>
    <div class="help-columns"><p class="control-list">WASD 이동 · Shift 달리기 · Space 점프<br>좌클릭 왼손 · 우클릭 오른손 펀치<br>E 도구 획득 · 장착 / 주민 대화<br>1~8 도구 선택 · I 자원 가방<br>마우스 시선과 도구 움직이기<br>도구가 부딪히면 시선도 멈춥니다<br>E 분수대 저장 · 집 침대에서 자고 저장<br>Esc 휴식 · 저장 시점으로 돌아가기</p><div class="help-steps"><h3>작업의 순서</h3><p>1 도끼 · 서쪽 숲에서 목재<br>2 곡괭이 · 북쪽 광산에서 돌<br>3 괭이 · 동쪽 농장에서 채소<br><br>주민에게 퀘스트를 수락한 뒤<br>아이템을 전달하세요 · 저장은 분수대나 침대</p></div></div>
    ${button("시작 화면으로", "title")}</section>`;
}

function pauseScreen() {
  return `<section class="card pause-card"><p class="eyebrow">TAKE A BREATH &nbsp; / &nbsp; 잠깐의 휴식</p><h2 id="screen-heading">숲은 기다려 줍니다</h2><p class="subtitle muted">완료한 작업 ${state.jobs}회 &nbsp; · &nbsp; 보유 ${currency(state.money)}</p><div class="stack-buttons">${button("계속하기 · Esc", "playing", { primary: true })}${button("저장 시점으로 돌아가기", "confirm-load", { disabled: !checkpoint })}${button("새로 시작하기", "confirm-restart")}${button("시작 화면으로", "title")}</div><p class="menu-note">${escape(checkpointSummary())}</p></section>`;
}

function confirmationScreen() {
  const loading = confirmation === "load";
  return `<section class="card ${loading ? "load-card" : "confirm-card"}" role="dialog" aria-modal="true" aria-labelledby="screen-heading">${loading ? "" : '<p class="eyebrow gold">A FRESH START &nbsp; / &nbsp; 다시 시작</p>'}<h2 id="screen-heading">${loading ? "저장 시점으로 돌아갈까요?" : "새 하루를 시작할까요?"}</h2><p class="subtitle">${loading ? "저장 이후의 진행은 사라집니다.<br>위치 · 돈 · 도구 · 자원 · 날짜 · 시세를 복원합니다.<br>" + escape(checkpointSummary()) : "돈과 빚, 획득한 도구와 자원,<br>밭과 작업 진행이 처음 상태로 돌아갑니다.<br>이 작업은 되돌릴 수 없습니다."}</p><div class="button-row">${button(loading ? "취소" : "취소 · 돌아가기", "cancel-confirm")}${button(loading ? "불러오기" : "초기화하고 시작", loading ? "load-now" : "new-game", { primary: true })}</div></section>`;
}

function successScreen() {
  return `<section class="card success-card"><p class="eyebrow gold">A DAY WELL SPENT &nbsp; / &nbsp; 당신이 해냈어요</p><h2 id="screen-heading">이제, 온전히 나의 숲</h2><p class="subtitle">마을의 봄 축제 준비를 마쳤습니다!<br>완료한 작업 ${state.jobs}회 &nbsp; · &nbsp; 남은 돈 ${currency(state.money)}</p><div class="button-row">${button("마을로 돌아가기", "playing", { primary: true })}${button("시작 화면으로", "title")}</div></section>`;
}

function dialogueScreen() {
  const chapter = currentChapter();
  const ready = chapter && model.resourceCount(state, chapter.item) >= chapter.amount;
  const line = !chapter ? "당신이 가져온 목재와 돌, 싱싱한 채소로 봄 축제 준비가 끝났어요. 이제 이 마을은 당신의 집이기도 해요!" :
    !state.accepted ? chapter.request : ready ? "모두 모아 왔군요! 아래 ‘아이템 전달’을 눌러 주세요." :
      `${chapter.request}\n가방 ${model.resourceCount(state, chapter.item)} / ${chapter.amount}개`;
  return `<section class="card dialogue-card"><h2 id="screen-heading">${chapter ? chapter.npc : "이장 나루"}</h2><p class="dialogue-line">${escape(line).replace(/\n/g, "<br>")}</p><div class="dialogue-actions">${button(state.accepted ? "아이템 전달" : "퀘스트 수락", "quest", { disabled: !chapter || (state.accepted && !ready), primary: true })}${button("대화 종료 · Esc", "playing")}</div><p class="dialogue-foot muted">저장은 광장 분수대와 집 침대에서 할 수 있어요.</p></section>`;
}

function equipmentSlot(index, hotbar = false) {
  const owned = state.owned[index];
  return `<button type="button" id="${hotbar ? "hotbar" : "equipment"}-${index}" class="${hotbar ? "hotbar-slot" : "equipment-slot"} ${state.selected === index ? "selected" : ""} ${owned ? "owned" : ""}" data-action="equip" data-index="${index}" aria-label="${index + 1}번 ${owned ? model.tools[index].name : "비어 있음"}" aria-pressed="${state.selected === index}" ${owned ? "" : "disabled"}><span class="key">${index + 1}</span>${owned ? toolIcon(index) : '<span class="empty-tool">—</span>'}<span class="equipment-name slot-label">${owned ? model.tools[index].name : "비어 있음"}</span></button>`;
}

function inventoryScreen() {
  const used = state.bag.filter(Boolean).length;
  const stack = state.bag[selectedStack];
  return `<section class="card inventory-card"><header class="panel-header"><div><p class="eyebrow">FIELD JOURNAL &nbsp; / &nbsp; 나의 작업 가방</p><h2 id="screen-heading">챙기고, 나가고, 만들어 보세요</h2></div>${button("닫기 · I", "playing")}</header><div class="inventory-columns"><aside class="equipment-panel"><h3>숲의 일꾼</h3><p class="muted">작업 ${state.jobs}회 완료<br>보유 ${currency(state.money)}</p><p class="muted equipment-label">장비 · 1~8</p><div class="equipment-grid">${model.tools.map((_, index) => equipmentSlot(index)).join("")}</div></aside><div class="bag-panel"><div class="bag-heading"><h3>수집한 자원</h3><span class="gold">${used} / 36 칸</span></div><div class="bag-grid" aria-label="자원 가방 36칸">${state.bag.map((item, index) => `<button type="button" class="bag-slot" id="bag-${index}" data-action="bag" data-index="${index}" aria-pressed="${selectedStack === index}" aria-label="${index + 1}번 칸 ${item ? model.resources[item.item].name + ' ' + item.count + '개' : '비어 있음'}">${item ? resourceIcon(item.item) + `<span class="slot-label">${model.resources[item.item].name}</span><span class="slot-count">${item.count}</span>` : ""}</button>`).join("")}</div><p class="bag-hint menu-note muted">좌클릭 선택 · 다른 칸으로 이동 · 우클릭 1개 내려놓기</p></div><aside class="detail-panel"><p class="muted">자원 정보</p>${stack ? `${resourceIcon(stack.item, true)}<h3 class="resource-name">${model.resources[stack.item].name}</h3><p class="gold resource-count">보유 ${model.resourceCount(state, stack.item)}개 · 선택 ${stack.count}개</p><p class="muted detail-copy">다른 칸을 누르면 이동합니다.<br>같은 자원은 최대 64개까지 합쳐집니다.<br>우클릭하면 한 개를 내려놓습니다.</p>` : '<h3 class="empty-heading">오늘의 수확을<br>차곡차곡</h3><p class="muted detail-copy">자원을 선택하면 정보를 볼 수 있어요.<br><br>가방이 가득 차면 남은 자원은 바닥에 유지됩니다.</p>'}</aside></div></section>`;
}

function shopScreen() {
  const descriptions = ["", "광산에서 돌 채집", "밭 경작 · 작물 수확", "목공 작업 · 목재 획득", "굴착장에서 흙 채집", "벌목용 개량 도끼"];
  const listings = selling ? `<p class="sale-heading muted">자원 &nbsp; &nbsp; &nbsp; 개당 판매가 / 시세 &nbsp; &nbsp; 변동 &nbsp; 보유</p><div class="resource-list" tabindex="0" aria-label="판매할 자원 목록">${model.resources.map((item, index) => {
    const count = model.resourceCount(state, index);
    const percent = marketPercent[index];
    const price = model.salePrice(index, percent);
    return `<div class="sale-row">${resourceIcon(index)}<span>${item.name}</span><span class="gold">$${price} (${percent}%)</span><span class="muted">${percent >= 100 ? "▲" : "▼"} ${Math.abs(percent - 100)}%</span><span>${count}개</span>${button("1개 판매", "sell-one", { disabled: !count, attributes: `data-index="${index}"` })}${button("전부 판매", "sell-all", { disabled: !count, attributes: `data-index="${index}"` })}</div>`;
  }).join("")}</div>` : `<div class="tool-list">${model.tools.slice(1, 6).map((tool, offset) => {
    const index = offset + 1;
    return `<div class="tool-row"><span>${tool.name}</span><span class="muted">${descriptions[index]}</span>${button(state.owned[index] ? "구매 완료" : currency(tool.price), "buy", { disabled: state.owned[index] || state.money < tool.price, attributes: `data-index="${index}"` })}</div>`;
  }).join("")}</div><p class="gold shop-flow menu-note">작업 → 아이템 줍기 → 자원 판매 → 도구 구매</p>`;
  return `<section class="card shop-card"><div class="shop-heading"><p class="eyebrow">ROBIN'S WORKSHOP &nbsp; / &nbsp; 수확을 나누는 도구점</p><h2 id="screen-heading">잡화점 로빈</h2><p class="shop-balance">보유 ${currency(state.money)} &nbsp; / &nbsp; 남은 빚 ${currency(state.debt)}</p></div><div class="shop-tabs">${button(selling ? "도구 구매" : "도구 구매 · 선택", "shop-buy", { primary: !selling })}${button(selling ? "자원 판매 · 선택" : "자원 판매", "shop-sell", { primary: selling })}<span class="muted">매일 자정 시세 갱신 · 거래 중 시간 정지</span></div><div class="shop-body"><div>${listings}</div><aside class="debt-panel"><h3>나의 목표 · 빚 상환</h3>${button("$1,000 상환", "repay-1000", { disabled: state.money <= 0 || state.debt <= 0 })}${button("가능한 금액 전부 상환", "repay-all", { disabled: state.money <= 0 || state.debt <= 0 })}<p class="muted">작업 자체는 돈을 주지 않습니다.<br>모은 자원을 판매해 수익을 얻으세요.</p></aside></div></section><div class="shop-return">${button("작업으로 돌아가기 · Esc", "playing")}</div>`;
}

function gameplayScreen() {
  const place = regions[region];
  return `<section aria-label="플레이 HUD"><div class="card hud-quest"><h2>봄 축제 · 주민들의 부탁</h2><p class="objective">${escape(objective())}</p><p class="muted quest-step">이야기 ${state.step}/3</p></div><div class="card hud-clock"><p class="clock-time">${clockText()}</p><p class="muted clock-controls">I 가방 · E 상호작용 · Esc 휴식</p></div><div class="card hud-location">${place.name} · ${place.hint}</div><div class="crosshair" aria-hidden="true"></div>${place.target ? `<div class="card target-card"><div class="target-heading"><strong>${place.target}</strong><span class="gold">${workProgress} / ${place.hits}</span></div><p class="${state.selected === place.slot ? "gold" : "muted"}">${place.slot + 1} ${model.tools[place.slot].name}${region === 1 ? " / 6 개량 도끼" : ""}</p><div class="work-progress"><span style="width:${workProgress / place.hits * 100}%"></span></div></div>` : `<p class="interaction-prompt">E · ${currentChapter()?.npc || "이장 나루"}와 대화</p>`}<p class="tool-prompt">${model.tools[state.selected].name}${state.selected === 1 ? " · 마우스 위로 준비 / 아래로 찍기" : " · 마우스로 휘두르기"} · 클릭하면 맨손 펀치</p><div class="card hotbar" aria-label="보유 도구">${[0, 1, 2].map(index => equipmentSlot(index, true)).join("")}</div></section>`;
}

function render() {
  const focusedId = document.activeElement?.id;
  const pages = { title: titleScreen, playing: gameplayScreen, inventory: inventoryScreen,
    shop: shopScreen, dialogue: dialogueScreen, pause: pauseScreen, help: helpScreen,
    success: successScreen, sleeping: () => '<section class="sleep-screen"><span class="sleep-glyph" aria-hidden="true">☾</span><h2 id="screen-heading">잠을 자는 중…</h2><p>다음 날 아침을 준비합니다</p></section>' };
  content.innerHTML = screen === "playing" && !confirmation ? gameplayScreen() :
    `<div class="menu-shade"></div><div class="menu-space">${confirmation ? confirmationScreen() : pages[screen]()}</div>`;
  for (const tab of document.querySelectorAll("[data-screen]")) {
    if (tab.dataset.screen === screen) tab.setAttribute("aria-current", "page");
    else tab.removeAttribute("aria-current");
  }
  document.querySelector("#screen-caption").textContent = screenLabels[screen] + (sampleData ? " · 예시 진행 데이터" : " · 봄 축제 UI");
  controls.innerHTML = `<span class="muted">UI 예시 조작</span>${screen === "playing" ? regions.map((place, index) => button(place.name, "region", { attributes: `data-index="${index}"`, primary: region === index })).join("") + button(region ? "타격 예시" : "주민과 대화", region ? "work" : "dialogue") : ""}${screen === "sleeping" ? button("다음 날 아침 보기", "wake", { primary: true }) : ""}${button("가방·거래 예시 데이터", "sample")}${button("분수대 저장 예시", "save")}${button("초기 설정으로", "new-game")}`;
  toast.style.top = screen === "shop" || screen === "dialogue" ? "505px" : "378px";
  if (focusedId) document.getElementById(focusedId)?.focus({ preventScroll: true });
  const dialog = content.querySelector('[role="dialog"]');
  if (dialog && !dialog.contains(document.activeElement)) dialog.querySelector("button")?.focus();
}

function setScreen(next) {
  if (!screenLabels[next]) return;
  if (screen !== next) { selectedStack = -1; selling = false; }
  screen = next;
  confirmation = null;
  render();
}

function notify(message) {
  clearTimeout(toastTimer);
  toast.textContent = message;
  toast.hidden = false;
  toastTimer = setTimeout(() => { toast.hidden = true; }, 3200);
}

function readCheckpoint() {
  try {
    const saved = JSON.parse(localStorage.getItem(storageKey));
    return model.validCheckpoint(saved) ? saved : null;
  } catch { return null; }
}

function saveCheckpoint() {
  checkpoint = structuredClone(state);
  try {
    localStorage.setItem(storageKey, JSON.stringify(checkpoint));
    notify("HTML 미리보기의 체크포인트를 저장했습니다");
  } catch { notify("이 창에 체크포인트를 보관했습니다 · 브라우저 저장 공간 사용 불가"); }
  render();
}

function handleAction(action, index) {
  if (Object.hasOwn(screenLabels, action)) { setScreen(action); return; }
  switch (action) {
    case "new-game":
      state = model.createState(); sampleData = false; workProgress = 0; region = 0;
      setScreen("playing"); notify("도끼 · 곡괭이 · 괭이를 챙겼습니다"); return;
    case "sample":
      state = model.createState(); state.money = 750; state.debt = 10000; state.jobs = 12;
      [[0, 12], [1, 8], [2, 6], [4, 2], [9, 4], [12, 3]].forEach(([item, count]) => model.addResource(state, item, count));
      sampleData = true; selectedStack = -1;
      if (screen === "title" || screen === "help" || screen === "sleeping") screen = "inventory";
      notify("가방과 거래 버튼을 확인할 예시 데이터를 넣었습니다"); break;
    case "equip":
      if (!state.owned[index]) return;
      state.selected = index; notify(model.tools[index].name + " 선택"); break;
    case "bag":
      if (selectedStack < 0) { if (state.bag[index]) selectedStack = index; }
      else { model.moveStack(state, selectedStack, index); selectedStack = -1; }
      break;
    case "shop-buy": selling = false; break;
    case "shop-sell": selling = true; break;
    case "buy":
      if (model.buyTool(state, index)) notify(model.tools[index].name + " 구매 완료");
      else notify("잔액과 도구 보유 상태를 확인하세요");
      break;
    case "sell-one": case "sell-all": {
      const income = model.sell(state, index, action === "sell-one" ? 1 : Number.MAX_SAFE_INTEGER, marketPercent[index]);
      if (income) notify(model.resources[index].name + " 판매 · +" + currency(income));
      break;
    }
    case "repay-1000": case "repay-all": {
      const amount = model.repay(state, action === "repay-1000" ? 1000 : Number.MAX_SAFE_INTEGER);
      notify(amount ? currency(amount) + " 상환했습니다" : "상환할 금액을 확인하세요");
      break;
    }
    case "quest": {
      const wasAccepted = state.accepted;
      const chapter = currentChapter();
      if (!model.actOnQuest(state)) return;
      if (state.step === model.chapters.length) { setScreen("success"); notify("봄 축제 준비 완료 · 마을의 새로운 이웃"); return; }
      notify(wasAccepted ? chapter.npc + "에게 아이템을 전달했습니다" : chapter.title + " · 퀘스트 수락");
      break;
    }
    case "confirm-restart": confirmation = "restart"; break;
    case "confirm-load": if (checkpoint) confirmation = "load"; break;
    case "cancel-confirm": confirmation = null; break;
    case "load-now":
      if (!checkpoint) return;
      state = structuredClone(checkpoint); workProgress = 0;
      setScreen("playing"); notify("HTML 체크포인트를 불러왔습니다"); return;
    case "region": region = index; workProgress = 0; break;
    case "work": {
      const place = regions[region];
      if (state.selected !== place.slot && !(place.slot === 0 && state.selected === 5)) {
        notify(place.target + "에는 " + model.tools[place.slot].name + "를 사용하세요"); break;
      }
      if (workProgress + 1 < place.hits) { workProgress++; break; }
      const stored = model.addResource(state, place.item, 1);
      if (!stored) { notify("가방이 가득 찼습니다 · 자원은 예시 일터에 유지됩니다"); break; }
      workProgress = 0; state.jobs++;
      notify(model.resources[place.item].name + " 1개 획득 · I 가방");
      break;
    }
    case "save": saveCheckpoint(); return;
    case "wake": state.day++; state.hour = 8; setScreen("playing"); saveCheckpoint(); return;
    default: return;
  }
  render();
}

document.addEventListener("click", event => {
  const tab = event.target.closest("[data-screen]");
  if (tab) { setScreen(tab.dataset.screen); return; }
  const target = event.target.closest("button[data-action]");
  if (target && !target.disabled) handleAction(target.dataset.action, Number(target.dataset.index));
});

content.addEventListener("contextmenu", event => {
  const slot = event.target.closest('[data-action="bag"]');
  if (!slot) return;
  event.preventDefault();
  const index = Number(slot.dataset.index);
  if (model.dropOne(state, index)) {
    if (!state.bag[index]) selectedStack = -1;
    notify("1개 내려놓기 예시"); render();
  }
});

document.addEventListener("keydown", event => {
  if (event.key === "Tab" && confirmation) {
    const buttons = content.querySelectorAll('[role="dialog"] button:not(:disabled)');
    const first = buttons[0];
    const last = buttons[buttons.length - 1];
    if (first && event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
    else if (last && !event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
    return;
  }
  if (event.repeat || event.ctrlKey || event.altKey || event.metaKey || /^(INPUT|SELECT|TEXTAREA)$/.test(event.target.tagName)) return;
  const key = event.key.toLowerCase();
  if (key === "escape") {
    event.preventDefault();
    if (confirmation) { confirmation = null; render(); }
    else if (screen === "help") setScreen("title");
    else setScreen(screen === "playing" ? "pause" : "playing");
  } else if (key === "i" && (screen === "playing" || screen === "inventory")) {
    event.preventDefault(); setScreen(screen === "inventory" ? "playing" : "inventory");
  } else if (key === "e" && screen === "playing") {
    event.preventDefault(); setScreen("dialogue");
  } else if (/^[1-3]$/.test(key) && screen === "playing") {
    handleAction("equip", Number(key) - 1);
  }
});

new ResizeObserver(entries => {
  document.querySelector("#stage-base").style.setProperty("--stage-scale", entries[0].contentRect.width / 960);
}).observe(document.querySelector("#stage"));

render();
