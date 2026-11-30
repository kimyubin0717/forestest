"use strict";

const model = ForestPreview;
const screenLabels = {
  title: "시작 화면", playing: "플레이 HUD", inventory: "가방",
  dialogue: "주민 대화", quests: "퀘스트", market: "판매·상환", pause: "휴식", help: "조작 안내", success: "엔딩", sleeping: "수면"
};
let state = model.createState();
model.resources.forEach((_, item) => model.addResource(state, item, 64));
let screen = "inventory";
let selectedStack = -1;
let dialogueLine = 0;
let sleepDots = 0;
let renderedScreen = null;
const locations = ["마을 광장", "집", "농장", "광산", "숲"];
let currentLocation = null;
let arrivalVisible = false;
let arrivalTimer;
let questCompleteVisible = false;
let questCompleteTimer;
let confirmation = null;
const checkpoint = null;

const content = document.querySelector("#screen-content");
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
  const shapes = [
    '<path d="m5 10 18-5 5 16-18 6Z"/><ellipse cx="10" cy="19" rx="5" ry="8" fill="#c9945b" transform="rotate(-16 10 19)"/><path d="m14 12 9-3m-8 9 9-3m-7 9 9-3" stroke="#59381f" stroke-width="1.2"/>',
    '<path d="m3 21 5-13 12-3 10 13-6 10H10Z"/><path d="m8 8 7 10 5-13M15 18l9 10M3 21l12-3 15 0" fill="none" stroke="#cbd3de" stroke-width="1.3"/>',
    '<path d="M9 11Q16 6 24 13L10 29Z"/><path d="m16 10-4-7m5 7 6-7m-6 7V2" stroke="#5d9652" stroke-width="2.5"/><path d="m12 15 4 2m-3 5 3 1" stroke="#ffc27b" stroke-width="1.4"/>',
    '<path d="M9 9Q17 3 23 10l-2 15q-6 5-12-2Z"/><path d="M11 11h10m-10 5h10m-10 5h9m-4-12v17" stroke="#ffeeb0" stroke-width="1.2"/><path d="m9 17-5-5 4 15 7 3 10-6 3-12-7 9" fill="#82ad5b"/>',
    '<path d="M16 10C2 2 0 27 14 28h4C32 26 30 3 16 10Z"/><path d="M16 10v17m0-17c-7 1-8 15-2 17m2-17c7 1 8 15 2 17" fill="none" stroke="#bd622c" stroke-width="1.3"/><path d="m16 10 2-7" stroke="#688a48" stroke-width="3"/>',
    '<path d="M16 10C0 1-1 29 16 29S32 1 16 10Z"/><path d="m16 11-7-6 7 1 5-4-2 7 7 4-9-2-5 6Z" fill="#588e50"/>',
    '<path d="M7 13q9-10 18 0 3 10-9 16Q4 23 7 13Z"/><path d="M7 17q9 5 18 0c1 5-4 10-9 12-6-3-10-7-9-12Z" fill="#f8edff"/><path d="m16 9-5-6m6 6 6-5m-7 5V2" stroke="#709d56" stroke-width="2.5"/>',
    '<path d="M19 9C34 12 22 30 4 28c10-4 3-14 15-19Z"/><path d="m18 12-3-6 7 2 5-4-2 9Z" fill="#658c50"/><path d="m12 22 5-8" stroke="#ac8dce" stroke-width="2" stroke-linecap="round"/>',
    '<path d="m3 25 4-9 8-4 7 3 7 11-12 3Z"/><path d="m8 20 4-1m6 4 3-2m-7 4h2" stroke="#b99570" stroke-width="2" stroke-linecap="round"/>',
    '<path d="M16 29V5m0 7-7-5m7 11-8-5m8 11-8-5m8-7 7-5m-7 11 8-5m-8 11 8-5" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round"/>',
    '<path d="M8 9C21-2 34 16 23 27 7 35-3 18 8 9Z"/><path d="m11 13 1 1m9 4 1 1m-10 6 1-1" stroke="#c9a87a" stroke-width="2.5" stroke-linecap="round"/>',
    '<circle cx="16" cy="18" r="12"/><path d="M17 7C3 6 4 28 17 28 6 16 24 12 25 22M16 11c13-7 17 15 1 17m-1-17c-7 1-8 12-2 16" fill="none" stroke="#c0dc91" stroke-width="1.5"/>',
    '<path d="M6 11q10-7 20 0C28 20 18 29 16 29S3 20 6 11Z"/><path d="m16 11-9-5 8 1 3-5 1 5 8 1-7 4Z" fill="#63934c"/><path d="M10 15h1m10 0h1m-7 5h1m-4 3h1m7-2h1" stroke="#ffe3a8" stroke-width="1.5" stroke-linecap="round"/>'
  ];
  let shape = shapes[item];
  if (item === 19) {
    shape = '<path d="m3 11 6-7h14l6 7-13 18Z"/><path d="m9 4 3 7h8l3-7Z" fill="#d9faff"/><path d="M3 11h26M9 4l3 7 4 18 4-18 3-7" fill="none" stroke="#338cae" stroke-width="1.2"/><path d="m5 10 4-4 2 4Z" fill="#f1fdff"/>';
  } else if (item >= 13) {
    shape = item === 18
      ? '<path d="m16 2 8 7-2 17-6 5-7-6-1-16Z"/><path d="m16 2-3 10 3 19 4-19Z" fill="#c6d8ff"/><path d="m8 9 5 3h7l4-3" fill="none" stroke="#627bbd" stroke-width="1.2"/>'
      : '<path d="m3 22 4-13 13-4 9 13-5 10H10Z" fill="#70798b"/><path d="m8 9 7 9 5-13m-5 13 9 10" fill="none" stroke="#aeb6c4" stroke-width="1.2"/><path d="m8 12 6-3 4 6-6 5Zm9 7 6-4 3 7-7 4Z"/>';
  }
  return `<svg xmlns="http://www.w3.org/2000/svg" class="resource-icon ${large ? "large-resource" : ""}" viewBox="0 0 32 32" width="24" height="24" preserveAspectRatio="xMidYMid meet" fill="${resource.color}" color="${resource.color}" aria-hidden="true">${shape}</svg>`;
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
  return checkpoint ? `${clockText(checkpoint)} · 이야기 ${checkpoint.step}/3` : "새로운 숲 생활을 시작하세요";
}

function titleScreen() {
  return `<section class="card title-card" aria-labelledby="screen-heading">
    <div class="chapter-tag">✦ &nbsp; SPRING CHAPTER &nbsp; / &nbsp; 봄 축제 이야기</div>
    <div class="title-columns"><div class="title-main">
      <h1 id="screen-heading">숲에서 모으고,<br><span class="title-highlight">마을에서 나누다.</span></h1>
      <p class="subtitle">도구를 챙기고, 이웃을 만나보세요.</p>
      <p class="muted checkpoint-summary">${escape(checkpointSummary())}</p>
      <div class="button-row">${button("이야기 시작 &nbsp; ↗", "new-game", { primary: true })}${button("이어하기", "load-now", { disabled: !checkpoint })}${button("조작 안내", "help")}</div>
    </div></div>
    <div class="celestial-art" aria-hidden="true">
      <svg viewBox="0 0 400 400" fill="none">
        <defs>
          <linearGradient id="orb-fill" x1="80" y1="65" x2="305" y2="320" gradientUnits="userSpaceOnUse"><stop stop-color="#fff"/><stop offset=".47" stop-color="#d2dfff"/><stop offset="1" stop-color="#b4a7e6"/></linearGradient>
          <linearGradient id="star-fill" x1="148" y1="100" x2="263" y2="265" gradientUnits="userSpaceOnUse"><stop stop-color="#94acf0"/><stop offset="1" stop-color="#7f69c3"/></linearGradient>
          <radialGradient id="orb-glow"><stop stop-color="#d2c9ff" stop-opacity=".8"/><stop offset="1" stop-color="#e5eaff" stop-opacity="0"/></radialGradient>
        </defs>
        <circle cx="200" cy="200" r="190" fill="url(#orb-glow)"/>
        <ellipse cx="200" cy="200" rx="174" ry="66" transform="rotate(-31 200 200)" stroke="#aebae9" stroke-width="1" stroke-dasharray="3 7"/>
        <ellipse cx="200" cy="200" rx="153" ry="130" transform="rotate(25 200 200)" stroke="#c7c7e9"/>
        <circle cx="200" cy="200" r="106" fill="url(#orb-fill)" stroke="white" stroke-width="2"/>

        <g stroke="#6879bd" stroke-width="2" stroke-linejoin="round">
          <g transform="translate(122 152)"><path d="M25-14 3 23h13L-2 49h54L34 23h13Z" fill="#b5cfe6"/><path d="M25 49v21" stroke-width="7"/></g>
          <g transform="translate(218 147)"><path d="M10 4 48 42" stroke-width="7"/><path d="M-3 24Q12-4 40-3L19 13Z" fill="#d2c3ed"/></g>
          <g transform="translate(220 236) rotate(-18)"><path d="M0 0Q20-8 31 5L9 40Z" fill="#e0c4e9"/><path d="m15 0-5-19m8 17 12-16m-13 15 2-23" stroke="#8fb4b3" stroke-width="4"/></g>
        </g>
        <path d="M65 267C116 303 247 270 339 162" stroke="white" stroke-width="5" stroke-linecap="round"/>
        <path d="M65 267C116 303 247 270 339 162" stroke="#b1bde9" stroke-width="1" stroke-linecap="round"/>
        <circle cx="59" cy="253" r="7" fill="#9caee5" stroke="white" stroke-width="3"/>
        <circle cx="321" cy="115" r="5" fill="#b29bd8"/>
        <circle cx="283" cy="331" r="3" fill="#9aafe1"/>
        <path d="M92 102h14m-7-7v14M300 289h12m-6-6v12" stroke="#9daee0" stroke-width="1.5"/>
      </svg>
      <span class="sparkle one">✧</span><span class="sparkle two">✦</span>
      <div class="floating-label first"><small>EXPLORE</small><strong>숲 · 광산 · 농장</strong></div>
      <div class="floating-label second"><small>OUR VILLAGE</small><strong>이웃과 함께</strong></div>
      <div class="orbit-note">WOOD · STONE · HARVEST</div>
    </div>
    <div class="hero-bottom">CHOP THE WOOD. MINE THE STONE. GROW TOGETHER.</div>
  </section>`;
}

function helpScreen() {
  return `<section class="card help-card"><p class="eyebrow">FIELD GUIDE &nbsp; / &nbsp; 숲 생활 안내서</p><h2 id="screen-heading">숲 생활 안내</h2>
    <div class="help-columns"><p class="control-list">WASD 이동 · Shift 달리기 · Space 점프<br>마우스 시점 · 도구 조작<br>좌클릭 · 우클릭 펀치<br>E 상호작용<br>1~3 도구 선택 · I 가방<br>Esc 휴식</p><div class="help-steps"><h3>다음 할 일</h3><p>마을 주민에게 말을 걸어보세요.</p></div></div>
    ${button("시작 화면으로", "title")}</section>`;
}

function pauseScreen() {
  return `<section class="card pause-card"><p class="eyebrow">TAKE A BREATH &nbsp; / &nbsp; 잠깐의 휴식</p><h2 id="screen-heading">숲은 기다려 줍니다</h2><p class="subtitle muted">완료한 작업 ${state.jobs}회</p><div class="stack-buttons">${button("계속하기 · Esc", "playing", { primary: true })}${button("저장 시점으로 돌아가기", "confirm-load", { disabled: !checkpoint })}${button("새로 시작하기", "confirm-restart")}${button("시작 화면으로", "title")}</div><p class="menu-note">${escape(checkpointSummary())}</p></section>`;
}

function confirmationScreen() {
  const loading = confirmation === "load";
  return `<section class="card ${loading ? "load-card" : "confirm-card"}" role="dialog" aria-modal="true" aria-labelledby="screen-heading">${loading ? "" : '<p class="eyebrow gold">A FRESH START &nbsp; / &nbsp; 다시 시작</p>'}<h2 id="screen-heading">${loading ? "저장 시점으로 돌아갈까요?" : "새 하루를 시작할까요?"}</h2><p class="subtitle">${loading ? "저장 이후의 진행은 사라집니다.<br>저장한 진행을 불러옵니다.<br>" + escape(checkpointSummary()) : "도구·자원·작업 진행을 초기화합니다."}</p><div class="button-row">${button(loading ? "취소" : "취소 · 돌아가기", "cancel-confirm")}${button(loading ? "불러오기" : "초기화하고 시작", loading ? "load-now" : "new-game", { primary: true })}</div></section>`;
}

function successScreen() {
  return `<section class="card ending-card" aria-labelledby="screen-heading"><span class="ending-emblem" aria-hidden="true">✦</span><p class="eyebrow">A NEW BEGINNING</p><h2 id="screen-heading">빚을 모두 갚았습니다.</h2><p class="ending-thanks">플레이해 주셔서 감사합니다.</p><div class="button-row">${button("계속 살아가기", "playing", { primary: true })}${button("시작 화면으로", "title")}</div></section>`;
}

function conversationTabs(active) {
  return `<div class="conversation-tabs" role="tablist" aria-label="주민 대화 탭">${[['dialogue', '대화'], ['quests', '퀘스트']].map(([name, label]) => `<button type="button" id="conversation-tab-${name}" role="tab" aria-selected="${active === name}" aria-controls="conversation-pane" data-action="${name}">${label}</button>`).join("")}</div>`;
}

function dialogueLines() {
  const greetings = [
    ["안녕~~! 나는 이 마을 이장, 나루야~~!", "아침마다 광장을 한 바퀴 돌면서 이웃들 안부를 묻곤 해.", "길이 헷갈리면 나한테 와! 마을 구석구석 모르는 곳이 없거든~~!"],
    ["안녕~~! 나는 석공 단이야. 돌 다듬는 일을 하지!", "똑똑, 망치 소리 들려? 돌마다 울리는 소리가 다르다니까~~!", "거친 돌도 천천히 다듬으면 멋진 작품이 돼. 그게 이 일의 재미야!"],
    ["안녕~~! 나는 농부 봄이야~~! 흙냄새가 참 좋지?", "아침 이슬 맺힌 밭을 보면 하루가 기분 좋게 시작돼!", "작물도 저마다 성격이 있어. 햇살이랑 물을 챙겨 주며 친해지는 거야~~!"]
  ];
  return greetings[state.step] || greetings[0];
}

function dialogueScreen() {
  const chapter = currentChapter();
  const lines = dialogueLines();
  dialogueLine = Math.min(dialogueLine, lines.length - 1);
  return `<section class="card dialogue-card"><div class="conversation-heading"><h2 id="screen-heading">${chapter ? chapter.npc : "이장 나루"}</h2>${conversationTabs('dialogue')}</div>
    <p class="dialogue-line" id="conversation-pane" role="tabpanel" aria-labelledby="conversation-tab-dialogue" aria-live="polite">${escape(lines[dialogueLine])}</p>
    <div class="dialogue-actions"><div class="dialogue-pager">${button('<svg class="next-dialogue-icon" viewBox="0 0 24 24" fill="none" aria-hidden="true"><path d="M4 12h15m-6-6 6 6-6 6" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>', 'dialogue-next', { disabled: dialogueLine >= lines.length - 1, attributes: 'id="dialogue-next" aria-label="다음 대화"' })}<span>${dialogueLine + 1} / ${lines.length}</span></div><div class="dialogue-buttons">${button("퀘스트 보기", "quests", { primary: true })}${button("대화 종료 · Esc", "playing")}</div></div>
  </section>`;
}

function questScreen() {
  const chapter = currentChapter();
  const have = chapter ? model.resourceCount(state, chapter.item) : 0;
  return `<section class="card quest-card"><div class="conversation-heading"><h2 id="screen-heading">${chapter ? chapter.npc : "이장 나루"}</h2>${conversationTabs('quests')}</div>
    <div id="conversation-pane" role="tabpanel" aria-labelledby="conversation-tab-quests">
      <h3 class="quest-title">${chapter ? escape(chapter.title) : "봄 축제 준비 완료"}</h3>
      <p class="quest-description">${chapter ? escape(chapter.request) : "모든 주민의 부탁을 마쳤습니다."}</p>
      ${chapter ? `<div class="quest-requirement">${resourceIcon(chapter.item)}<span>${model.resources[chapter.item].name}</span><strong>${have} / ${chapter.amount}</strong><span class="quest-status">${state.accepted ? '진행 중' : '수락 전'}</span></div>` : ""}
      <div class="quest-actions">${chapter && !state.accepted ? button('수락', 'quest-accept', { primary: true }) + button('거절', 'quest-decline') : (chapter ? button('아이템 전달', 'quest-deliver', { primary: true, disabled: have < chapter.amount }) : '') + button('대화로 돌아가기', 'dialogue')}</div>
    </div>
  </section>`;
}

function equipmentSlot(index, hotbar = false) {
  const owned = state.owned[index];
  return `<button type="button" id="${hotbar ? "hotbar" : "equipment"}-${index}" class="${hotbar ? "hotbar-slot" : "equipment-slot"} ${state.selected === index ? "selected" : ""} ${owned ? "owned" : ""}" data-action="equip" data-index="${index}" aria-label="${index + 1}번 ${owned ? model.tools[index].name : "비어 있음"}" aria-pressed="${state.selected === index}" ${owned ? "" : "disabled"}><span class="key">${index + 1}</span>${owned ? toolIcon(index) : '<span class="empty-tool">—</span>'}<span class="equipment-name slot-label">${owned ? model.tools[index].name : "비어 있음"}</span></button>`;
}

function inventoryScreen() {
  return `<section class="card inventory-card inventory-simple" aria-label="가방">
    <header class="panel-header"><h2 id="screen-heading">가방</h2>${button("닫기 · I", "playing")}</header>
    <div class="inventory-columns">
      <aside class="equipment-panel">
        <h3>장비</h3>
        <div class="equipment-grid">${[0, 1, 2].map(index => equipmentSlot(index)).join("")}</div>
        <h3 class="mount-heading">탈것</h3>
        <div class="mount-slot" role="group" aria-label="탈것 칸 · 비어 있음"><span aria-hidden="true">—</span></div>
      </aside>
      <div class="bag-panel"><div class="bag-grid" aria-label="아이템 36칸">${state.bag.map((item, index) => `<button type="button" class="bag-slot" id="bag-${index}" data-action="bag" data-index="${index}" aria-pressed="${selectedStack === index}" aria-label="${index + 1}번 칸 ${item ? model.resources[item.item].name + ' ' + item.count + '개' : '비어 있음'}">${item ? resourceIcon(item.item) + `<span class="slot-label">${model.resources[item.item].name}</span><span class="slot-count">${item.count}</span>` : ""}</button>`).join("")}</div></div>
    </div>
  </section>`;
}

function gameplayScreen() {
  return `<section aria-label="플레이 HUD"><div class="card hud-quest"><h2>봄 축제 · 주민들의 부탁</h2><p class="objective">${escape(objective())}</p><p class="muted quest-step">이야기 ${state.step}/3</p></div><div class="card hud-clock"><p class="clock-time">${clockText()}</p></div>${arrivalVisible ? `<div class="card hud-location" role="status" aria-live="polite">${escape(currentLocation)}</div>` : ""}<div class="crosshair" aria-hidden="true"></div><p class="interaction-prompt">E · ${currentChapter()?.npc || "이장 나루"}와 대화</p><p class="tool-prompt">${model.tools[state.selected].name} · 마우스로 휘두르기</p><div class="card hotbar" aria-label="보유 도구">${[0, 1, 2].map(index => equipmentSlot(index, true)).join("")}</div></section>`;
}

function marketScreen() {
  const won = amount => amount.toLocaleString("ko-KR") + "원";
  return `<section class="card market-card"><header class="panel-header"><h2 id="screen-heading">마을 거래소</h2>${button("닫기", "playing")}</header>
    <div class="market-wallet"><strong>보유 ${won(state.money)}</strong><span>남은 대출 ${won(state.debt)}</span>${button("보유금으로 상환", "repay", { disabled: !state.money || !state.debt })}</div>
    <p class="market-note">작물 시세는 매일 변동 · 같은 작물을 많이 팔수록 하락</p>
    <div class="market-list">${model.resources.map((resource, item) => {
      if (item === 8) return "";
      const count = model.resourceCount(state, item);
      const ore = model.mining.find(entry => entry.item === item);
      return `<div class="market-row">${resourceIcon(item)}<span>${resource.name}<small>${ore ? '채광 ' + ore.chance + '%' : item === 0 ? '나무당 2개' : '수확당 3개'}</small></span><strong>${won(model.salePrice(state, item))}</strong><span>${count}개</span>${button("1개 판매", "sell-one", { disabled: !count, attributes: `data-index="${item}"` })}${button("모두 판매", "sell-all", { disabled: !count, attributes: `data-index="${item}"` })}</div>`;
    }).join("")}</div><div class="market-bottom"><span>작물 100~5,000원 · 5,000원 추첨 확률 약 0.67%</span>${button("다음 날 시세 보기", "next-market-day")}</div></section>`;
}

function updateSeasonTheme() {
  const theme = model.seasonTheme(state.day, state.hour);
  for (const key of ["accent", "secondary", "wash", "background"]) document.documentElement.style.setProperty("--season-" + key, theme[key]);
  document.querySelector("#season-date").textContent = clockText();
  document.querySelector("#season-progress").value = (state.day - 1) % 28 + state.hour / 24;
  for (const tab of document.querySelectorAll("[data-season]")) tab.setAttribute("aria-pressed", String(Number(tab.dataset.season) === theme.index));
}

function render() {
  updateSeasonTheme();
  const focusedId = document.activeElement?.id;
  const pages = { title: titleScreen, playing: gameplayScreen, inventory: inventoryScreen,
    dialogue: dialogueScreen, quests: questScreen, market: marketScreen, pause: pauseScreen, help: helpScreen,
    success: successScreen, sleeping: () => `<section class="sleep-screen"><span class="sleep-glyph" aria-hidden="true">☾</span><h2 id="screen-heading" aria-label="잠자는 중">잠자는 중<span class="sleep-dots" aria-hidden="true">${".".repeat(sleepDots)}</span></h2><p>다음 날 아침을 준비합니다</p></section>` };
  content.innerHTML = screen === "playing" && !confirmation ? gameplayScreen() :
    `<div class="menu-shade"></div><div class="menu-space">${confirmation ? confirmationScreen() : pages[screen]()}</div>`;
  if (questCompleteVisible) content.innerHTML += '<div class="quest-complete" role="status" aria-live="polite"><strong>퀘스트 완료</strong></div>';
  const view = screen + (confirmation || "");
  if (renderedScreen !== view && !globalThis.matchMedia?.("(prefers-reduced-motion: reduce)").matches) {
    content.animate?.([{ opacity: 0, transform: "translateY(8px)" }, { opacity: 1, transform: "translateY(0)" }], { duration: 320, easing: "ease-out" });
  }
  renderedScreen = view;
  for (const tab of document.querySelectorAll("[data-screen]")) {
    if (tab.dataset.screen === screen) tab.setAttribute("aria-current", "page");
    else tab.removeAttribute("aria-current");
  }
  document.querySelector("#screen-caption").textContent = screenLabels[screen] + " · Forest UI";
  document.querySelector("#location-preview").disabled = screen !== "playing";
  document.querySelector("#work-swing").disabled = screen !== "playing";
  document.querySelector("#location-preview").value = currentLocation || locations[0];
  if (focusedId) document.getElementById(focusedId)?.focus({ preventScroll: true });
  const dialog = content.querySelector('[role="dialog"]');
  if (dialog && !dialog.contains(document.activeElement)) dialog.querySelector("button")?.focus();
}

function setScreen(next) {
  if (!screenLabels[next]) return;
  if (next === "success") {
    clearTimeout(questCompleteTimer);
    questCompleteVisible = false;
  }
  if (next === "sleeping" && screen !== "sleeping") sleepDots = 0;
  if (screen !== next) { selectedStack = -1; }
  if (next === "dialogue" && screen !== "dialogue" && screen !== "quests") dialogueLine = 0;
  screen = next;
  confirmation = null;
  if (next === "playing" && currentLocation === null) { arriveAt(locations[0]); return; }
  render();
}

function arriveAt(location) {
  if (!locations.includes(location) || currentLocation === location) return;
  clearTimeout(arrivalTimer);
  currentLocation = location;
  arrivalVisible = true;
  arrivalTimer = setTimeout(() => {
    arrivalVisible = false;
    if (screen === "playing") render();
  }, 10000);
  render();
}

function handleAction(action, index) {
  if (Object.hasOwn(screenLabels, action)) { setScreen(action); return; }
  switch (action) {
    case "work-swing":
      if (screen !== "playing") return;
      model.swing(state, state.selected, Number(document.querySelector("#crop-preview").value || 2));
      break;
    case "sell-one":
    case "sell-all":
      if (screen !== "market") return;
      model.sell(state, index, action === "sell-one" ? 1 : model.resourceCount(state, index));
      break;
    case "repay":
      if (screen !== "market") return;
      if (model.repay(state) > 0 && state.debt === 0) { setScreen("success"); return; }
      break;
    case "next-market-day":
      if (screen !== "market") return;
      model.advanceTime(state, 2400);
      break;
    case "new-game":
      clearTimeout(questCompleteTimer);
      questCompleteVisible = false;
      state = model.createState();
      dialogueLine = 0;
      currentLocation = null;
      setScreen("playing"); return;
    case "equip":
      if (!state.owned[index]) return;
      state.selected = index; break;
    case "bag":
      if (selectedStack < 0) { if (state.bag[index]) selectedStack = index; }
      else { model.moveStack(state, selectedStack, index); selectedStack = -1; }
      break;
    case "dialogue-next":
      if (screen !== "dialogue" || dialogueLine >= dialogueLines().length - 1) return;
      dialogueLine++;
      break;
    case "quest-accept":
      if (screen !== "quests" || state.accepted || !currentChapter()) return;
      model.actOnQuest(state);
      dialogueLine = 0;
      break;
    case "quest-decline":
      if (screen !== "quests" || state.accepted) return;
      setScreen("dialogue");
      return;
    case "quest-deliver":
      if (screen !== "quests" || !state.accepted || !model.actOnQuest(state)) return;
      dialogueLine = 0;
      clearTimeout(questCompleteTimer);
      questCompleteVisible = true;
      questCompleteTimer = setTimeout(() => {
        questCompleteVisible = false;
        render();
      }, 3000);
      setScreen("playing");
      return;
    case "confirm-restart": confirmation = "restart"; break;
    case "confirm-load": if (checkpoint) confirmation = "load"; break;
    case "cancel-confirm": confirmation = null; break;
    default: return;
  }
  render();
}

document.addEventListener("click", event => {
  const season = event.target.closest("[data-season]");
  if (season) {
    state.day = Number(season.dataset.season) * 7 + 1;
    state.hour = 0;
    render();
    return;
  }
  const tab = event.target.closest("[data-screen]");
  if (tab) { setScreen(tab.dataset.screen); return; }
  const target = event.target.closest("button[data-action]");
  if (target && !target.disabled) handleAction(target.dataset.action, Number(target.dataset.index));
});

document.querySelector("#season-progress").addEventListener("input", event => {
  const elapsed = Number(event.target.value);
  state.day = Math.floor(elapsed) + 1;
  state.hour = elapsed % 1 * 24;
  render();
});

document.querySelector("#location-preview").addEventListener("change", event => {
  if (screen === "playing") arriveAt(event.target.value);
});

content.addEventListener("contextmenu", event => {
  const slot = event.target.closest('[data-action="bag"]');
  if (!slot) return;
  event.preventDefault();
  const index = Number(slot.dataset.index);
  if (model.dropOne(state, index)) {
    if (!state.bag[index]) selectedStack = -1;
    render();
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

setInterval(() => {
  if (screen === "sleeping") {
    sleepDots = (sleepDots + 1) % 6;
    const dots = content.querySelector(".sleep-dots");
    if (dots) dots.textContent = ".".repeat(sleepDots);
    return;
  }
  if (screen !== "playing" || confirmation) return;
  model.advanceTime(state, 1);
  updateSeasonTheme();
  const clock = content.querySelector(".clock-time");
  if (clock) clock.textContent = clockText();
}, 1000);

