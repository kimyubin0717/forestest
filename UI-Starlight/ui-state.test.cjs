"use strict";

const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");
const path = require("node:path");

function preview(filledBag = false) {
  const nodes = new Map();
  const timers = new Map();
  const intervals = [];
  const animations = [];
  let nextTimer = 0;
  function element(selector) {
    if (!nodes.has(selector)) nodes.set(selector, {
      innerHTML: "", textContent: "", value: "", disabled: false,
      style: { setProperty() {} }, addEventListener() {},
      querySelector(selector) { return selector === ".sleep-dots" ? element("#sleep-dots") : null; }, querySelectorAll() { return []; },
      animate(frames, options) { animations.push({ frames, options }); }
    });
    return nodes.get(selector);
  }
  const context = vm.createContext({
    ForestPreview: require("./preview-model.js"), structuredClone,
    document: { documentElement: element("root"), querySelector: element, querySelectorAll: () => [], activeElement: {}, addEventListener() {} },
    ResizeObserver: class { observe() {} },
    setTimeout(callback, delay) { const id = ++nextTimer; timers.set(id, { callback, delay }); return id; },
    clearTimeout(id) { timers.delete(id); },
    setInterval(callback, delay) { intervals.push({ callback, delay }); }
  });
  vm.runInContext(fs.readFileSync(path.join(__dirname, "app.js"), "utf8"), context);
  if (!filledBag) vm.runInContext("state = model.createState(); render();", context);
  return { run: code => vm.runInContext(code, context), html: () => element("#screen-content").innerHTML, timers, intervals, animations, element };
}

test("HTML을 열면 가방에 전체 자원과 광석 20종이 각각 64개 표시된다", () => {
  const ui = preview(true);
  assert.equal(ui.run("model.resources[19].name"), "다이아몬드");
  assert.notEqual(ui.run("resourceIcon(19)"), ui.run("resourceIcon(18)"));
  assert.equal(ui.run("screen"), "inventory");
  assert.equal(ui.run("state.bag.filter(Boolean).length"), 20);
  assert.equal(ui.run("model.resources.every((_,item)=>model.resourceCount(state,item)===64)"), true);
  assert.equal((ui.html().match(/class="resource-icon /g) || []).length, 20);
});

test("대화 화살표는 다음 문장만 표시하며 퀘스트를 수락하지 않는다", () => {
  const ui = preview();
  ui.run("setScreen('dialogue')");
  const firstLine = ui.run("dialogueLines()[dialogueLine]");
  assert.ok(!ui.html().includes('data-action="quest-accept"'));
  assert.match(ui.html(), /aria-label="다음 대화"/);
  ui.run("handleAction('dialogue-next')");
  assert.notEqual(ui.run("dialogueLines()[dialogueLine]"), firstLine);
  assert.equal(ui.run("state.accepted"), false);
  ui.run("dialogueLine=dialogueLines().length-1;handleAction('dialogue-next');render()");
  assert.equal(ui.run("dialogueLine"), ui.run("dialogueLines().length-1"));
});

test("주민은 직업별 일상 인사를 하고 퀘스트 설명은 퀘스트 탭에서만 표시한다", () => {
  const ui = preview();
  for (let step = 0; step < 3; step++) {
    ui.run(`state.step=${step};dialogueLine=0;setScreen('dialogue')`);
    assert.match(ui.html(), /안녕~~!/);
    assert.ok(ui.html().includes(ui.run("currentChapter().npc")));
    for (const accepted of [false, true]) {
      ui.run(`state.accepted=${accepted};render()`);
      assert.ok(!ui.html().includes(ui.run("currentChapter().request")));
      assert.equal(ui.run("dialogueLines().length"), 3);
    }
    assert.ok(ui.html().indexOf('data-action="dialogue-next"') < ui.html().indexOf('class="dialogue-buttons"'));
    assert.match(ui.html(), /class="dialogue-buttons">.*data-action="quests".*data-action="playing"/);
    ui.run("setScreen('quests')");
    assert.ok(ui.html().includes(ui.run("currentChapter().request")));
  }
});

test("수면 로딩 점은 매초 하나씩 다섯 개까지 늘어난 뒤 사라지고 재입장 시 초기화된다", () => {
  const ui = preview();
  ui.run("setScreen('sleeping')");
  assert.match(ui.html(), /잠자는 중<span class="sleep-dots" aria-hidden="true"><\/span>/);
  const timer = ui.intervals.find(timer => timer.delay === 1000);
  for (let seconds = 1; seconds <= 12; seconds++) {
    timer.callback();
    assert.equal(ui.element("#sleep-dots").textContent, ".".repeat(seconds % 6));
  }
  timer.callback();
  ui.run("setScreen('playing');setScreen('sleeping')");
  assert.equal(ui.run("sleepDots"), 0);
});

test("화면 전환 때만 부드러운 등장 효과를 적용하고 같은 화면 갱신은 반복하지 않는다", () => {
  const ui = preview();
  const count = ui.animations.length;
  ui.run("setScreen('title')");
  assert.equal(ui.animations.length, count + 1);
  assert.equal(ui.animations.at(-1).options.duration, 320);
  ui.run("render();render()");
  assert.equal(ui.animations.length, count + 1);
});

test("퀘스트 탭에서 거절하면 진행과 아이템을 보존한다", () => {
  const ui = preview();
  ui.run("model.addResource(state,0,2);setScreen('dialogue');handleAction('quests')");
  assert.match(ui.html(), /data-action="quest-accept"/);
  assert.match(ui.html(), /data-action="quest-decline"/);
  ui.run("handleAction('quest-decline')");
  assert.equal(ui.run("screen"), "dialogue");
  assert.equal(ui.run("state.accepted"), false);
  assert.equal(ui.run("state.step"), 0);
  assert.equal(ui.run("model.resourceCount(state,0)"), 2);
  ui.run("handleAction('quest-accept')");
  assert.equal(ui.run("state.accepted"), false);
});

test("퀘스트 수락 후 충분한 아이템을 전달할 때만 다음 단계로 간다", () => {
  const ui = preview();
  ui.run("setScreen('quests');handleAction('quest-accept')");
  assert.equal(ui.run("state.accepted"), true);
  assert.ok(!ui.html().includes('data-action="quest-decline"'));
  ui.run("handleAction('quest-deliver')");
  assert.equal(ui.run("state.step"), 0);
  ui.run("model.addResource(state,0,6);handleAction('quest-deliver')");
  assert.equal(ui.run("state.step"), 1);
  assert.equal(ui.run("screen"), "playing");
  assert.equal(ui.run("model.resourceCount(state,0)"), 0);
});

test("각 퀘스트의 성공 때만 중앙 완료 안내가 3초간 표시되고 새 게임에서 초기화된다", () => {
  const ui = preview();
  for (let step = 0; step < 3; step++) {
    ui.run("setScreen('quests');handleAction('quest-accept');handleAction('quest-deliver')");
    assert.ok(!ui.html().includes('class="quest-complete"'));
    ui.run("model.addResource(state,currentChapter().item,currentChapter().amount);handleAction('quest-deliver')");
    assert.equal(ui.run("state.step"), step + 1);
    assert.match(ui.html(), /class="quest-complete"[^>]*>.*퀘스트 완료/);
    ui.run("render()");
    assert.match(ui.html(), /class="quest-complete"/);
    const [id, timer] = [...ui.timers].find(([, timer]) => timer.delay === 3000);
    ui.timers.delete(id);
    timer.callback();
    assert.ok(!ui.html().includes('class="quest-complete"'));
  }
  assert.equal(ui.run("screen"), "playing");
  ui.run("handleAction('new-game');setScreen('quests');handleAction('quest-accept');model.addResource(state,0,6);handleAction('quest-deliver');handleAction('new-game')");
  assert.ok(!ui.html().includes('class="quest-complete"'));
  assert.ok(![...ui.timers.values()].some(timer => timer.delay === 3000));
});

test("도착 안내는 다섯 지역에 표시되고 10초 후 사라진다", () => {
  const ui = preview();
  ui.run("setScreen('playing')");
  assert.match(ui.html(), /class="card hud-location"/);
  assert.equal(ui.timers.size, 1);
  ui.run("render();handleAction('equip',1)");
  assert.equal(ui.timers.size, 1);
  for (const location of ["집", "농장", "광산", "숲", "마을 광장"]) {
    ui.run(`arriveAt('${location}')`);
    assert.equal(ui.run("currentLocation"), location);
    assert.equal(ui.timers.size, 1);
    const [id, timer] = [...ui.timers][0];
    assert.equal(timer.delay, 10000);
    ui.timers.delete(id);
    timer.callback();
    assert.equal(ui.run("arrivalVisible"), false);
    assert.ok(!ui.html().includes('class="card hud-location"'));
  }
  ui.run("arriveAt('존재하지 않는 지역')");
  assert.equal(ui.timers.size, 0);
});

test("모든 아이템이 SVG 아이콘과 수량을 별도 칸에 표시하고 이동한다", () => {
  const ui = preview();
  ui.run("model.resources.forEach((_,index)=>model.addResource(state,index,64));setScreen('inventory')");
  assert.equal((ui.html().match(/class="resource-icon /g) || []).length, 20);
  assert.equal((ui.html().match(/class="slot-count">64/g) || []).length, 20);
  assert.equal((ui.html().match(/preserveAspectRatio="xMidYMid meet"/g) || []).length, 20);
  ui.run("handleAction('bag',0);handleAction('bag',20)");
  assert.equal(ui.run("state.bag[0]"), null);
  assert.equal(ui.run("state.bag[20].count"), 64);
});

test("대출을 전액 상환할 때만 엔딩으로 전환되고 이후에도 계속 플레이할 수 있다", () => {
  const ui = preview();
  ui.run("setScreen('market');handleAction('repay')");
  assert.equal(ui.run("screen"), "market");
  ui.run("state.money=9999900;handleAction('repay')");
  assert.equal(ui.run("state.debt"), 100);
  assert.equal(ui.run("screen"), "market");
  ui.run("state.money=150;questCompleteVisible=true;handleAction('repay')");
  assert.equal(ui.run("screen"), "success");
  assert.equal(ui.run("state.debt"), 0);
  assert.equal(ui.run("state.money"), 50);
  assert.match(ui.html(), /빚을 모두 갚았습니다\./);
  assert.match(ui.html(), /플레이해 주셔서 감사합니다\./);
  assert.ok(!ui.html().includes("축제"));
  assert.ok(!ui.html().includes('class="quest-complete"'));
  ui.run("handleAction('playing')");
  assert.equal(ui.run("state.debt"), 0);
  ui.run("setScreen('market');handleAction('repay')");
  assert.equal(ui.run("screen"), "market");
  ui.run("setScreen('success')");
  assert.match(ui.html(), /class="card ending-card"/);
  assert.equal(ui.run("state.money"), 50);
});

test("HTML 작업·판매·상환이 연결되고 작업 진행 게이지는 표시하지 않는다", () => {
  const ui = preview();
  ui.run("setScreen('playing')");
  for (let hit = 0; hit < 9; hit++) ui.run("handleAction('work-swing')");
  assert.equal(ui.run("model.resourceCount(state,0)"), 0);
  assert.ok(!ui.html().includes('progressbar'));
  assert.ok(!ui.html().includes('9 / 10'));
  ui.run("handleAction('work-swing');setScreen('market')");
  assert.equal(ui.run("model.resourceCount(state,0)"), 2);
  assert.match(ui.html(), /10,000,000원/);
  assert.match(ui.html(), /채광 0.3%/);
  ui.run("handleAction('sell-all',0)");
  assert.equal(ui.run("state.money"), 200);
  assert.equal(ui.run("model.resourceCount(state,0)"), 0);
  ui.run("handleAction('repay')");
  assert.equal(ui.run("state.debt"), 9999800);
  ui.run("handleAction('next-market-day')");
  assert.equal(ui.run("state.day"), 2);
});

test("사계절 팔레트가 복원되고 경계에서 부드럽게 이어진다", () => {
  const ui = preview();
  const expected = ["185, 83, 131", "45, 132, 182", "171, 91, 44", "98, 120, 145"];
  for (let index = 0; index < 4; index++) {
    assert.equal(ui.run(`model.seasonTheme(${index * 7 + 1},0).accent`), expected[index]);
    ui.run(`state.day=${index * 7 + 1};state.hour=0;render()`);
  }
  assert.equal(ui.run("model.seasonTheme(29,0).accent"), expected[0]);
  const before = ui.run("model.seasonTheme(7,23.99).accent").split(", ").map(Number);
  const after = expected[1].split(", ").map(Number);
  assert.ok(before.every((value, index) => Math.abs(value - after[index]) <= 1));
  ui.run("state.day=7;state.hour=23.99;model.advanceTime(state,2)");
  assert.equal(ui.run("state.day"), 8);
});
