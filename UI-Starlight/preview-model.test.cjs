"use strict";

const test = require("node:test");
const assert = require("node:assert/strict");
const model = require("./preview-model.js");

test("새 게임은 대출 1천만 원과 기본 도구로 시작한다", () => {
  const state = model.createState();
  assert.equal(state.money, 0);
  assert.equal(state.debt, 10000000);
  assert.deepEqual(state.owned, [true, true, true, false, false, false, false, false]);
  assert.equal(state.selected, 0);
  assert.equal(state.day, 1);
  assert.equal(state.hour, 10);
  assert.equal(state.bag.length, 36);
  assert.ok(state.bag.every(stack => stack === null));
  assert.ok(model.validCheckpoint(state));
});

test("자원 추가는 기존 스택부터 채우고 스택당 64개를 넘기지 않는다", () => {
  const state = model.createState();
  model.addResource(state, 0, 60);
  assert.equal(model.addResource(state, 0, 70), 70);
  assert.deepEqual(state.bag.slice(0, 3), [
    { item: 0, count: 64 }, { item: 0, count: 64 }, { item: 0, count: 2 }
  ]);
  assert.equal(model.resourceCount(state, 0), 130);
  const before = structuredClone(state);
  for (const [item, amount] of [[-1, 2], [model.resources.length, 2], [0, -1], [0, 1.5]])
    assert.equal(model.addResource(state, item, amount), 0);
  assert.deepEqual(state, before);
});

test("가득 찬 가방은 들어간 수량만 반환하고 기존 자원을 보존한다", () => {
  const state = model.createState();
  state.bag = Array.from({ length: 36 }, () => ({ item: 1, count: 64 }));
  state.bag[0] = { item: 0, count: 63 };
  assert.equal(model.addResource(state, 0, 5), 1);
  assert.equal(model.resourceCount(state, 0), 64);
  assert.equal(model.resourceCount(state, 1), 35 * 64);
  const before = structuredClone(state);
  assert.equal(model.addResource(state, 2, 10), 0);
  assert.deepEqual(state, before);
});

test("가방 이동은 부분 병합·교환·빈칸 이동을 처리한다", () => {
  const state = model.createState();
  state.bag[0] = { item: 0, count: 20 };
  state.bag[1] = { item: 0, count: 60 };
  state.bag[2] = { item: 1, count: 3 };
  assert.ok(model.moveStack(state, 0, 1));
  assert.deepEqual(state.bag[0], { item: 0, count: 16 });
  assert.deepEqual(state.bag[1], { item: 0, count: 64 });
  assert.ok(model.moveStack(state, 0, 2));
  assert.deepEqual(state.bag[0], { item: 1, count: 3 });
  assert.deepEqual(state.bag[2], { item: 0, count: 16 });
  assert.ok(model.moveStack(state, 2, 3));
  assert.equal(state.bag[2], null);
  assert.equal(model.resourceCount(state, 0), 80);
  const before = structuredClone(state);
  for (const [from, to] of [[0, 0], [-1, 0], [0, 36], [2, 4], [0.5, 1]])
    assert.equal(model.moveStack(state, from, to), false);
  assert.deepEqual(state, before);
});

test("한 개 내려놓기는 수량만 줄이고 마지막 아이템의 칸을 비운다", () => {
  const state = model.createState();
  model.addResource(state, 2, 2);
  assert.ok(model.dropOne(state, 0));
  assert.deepEqual(state.bag[0], { item: 2, count: 1 });
  assert.ok(model.dropOne(state, 0));
  assert.equal(state.bag[0], null);
  const before = structuredClone(state);
  for (const index of [0, -1, 36, 0.5]) assert.equal(model.dropOne(state, index), false);
  assert.deepEqual(state, before);
});

test("세 퀘스트는 수락·충분한 자원·전달 순서를 지킨다", () => {
  const state = model.createState();
  assert.ok(model.actOnQuest(state));
  assert.equal(state.accepted, true);
  model.addResource(state, 0, 5);
  const before = structuredClone(state);
  assert.equal(model.actOnQuest(state), false);
  assert.deepEqual(state, before);
  model.addResource(state, 0, 1);
  assert.ok(model.actOnQuest(state));
  assert.equal(state.step, 1);
  assert.equal(state.accepted, false);
  assert.equal(model.resourceCount(state, 0), 0);
  for (const [item, amount] of [[1, 6], [2, 3]]) {
    model.addResource(state, item, amount);
    assert.ok(model.actOnQuest(state));
    assert.equal(model.resourceCount(state, item), amount);
    assert.ok(model.actOnQuest(state));
    assert.equal(model.resourceCount(state, item), 0);
  }
  assert.equal(state.step, 3);
  assert.equal(state.accepted, false);
  assert.equal(model.actOnQuest(state), false);
  assert.equal(state.money, 0);
  assert.ok(model.validCheckpoint(state));
});

test("체크포인트는 잘못된 수량·진행도·배열·숫자를 거부한다", () => {
  for (const corrupt of [
    state => { state.money = Number.MAX_SAFE_INTEGER; },
    state => { state.cropPrices[2] = 5100; },
    state => { state.sold[2] = -1; },
    state => { state.hits[0] = 10; },
    state => { state.pending = { item: 19, count: 0 }; },
    state => { state.debt = -1; },
    state => { state.hour = NaN; },
    state => { state.day = 0; },
    state => { state.owned[0] = "true"; },
    state => { state.bag.pop(); },
    state => { state.bag[0] = { item: 0, count: 65 }; },
    state => { state.bag[0] = { item: model.resources.length, count: 1 }; },
    state => { state.step = 4; },
    state => { state.step = 3; state.accepted = true; }
  ]) {
    const state = model.createState();
    corrupt(state);
    assert.equal(model.validCheckpoint(state), false);
  }
  for (const value of [null, false, "{}", {}, []]) assert.equal(model.validCheckpoint(value), false);
});

test("작업은 나무 10회·채광 20회·작물 6회에만 각각 2·1·3개 드롭한다", () => {
  for (const [slot, hits, item, count] of [[0, 10, 0, 2], [1, 20, 1, 1], [2, 6, 12, 3]]) {
    const state = model.createState();
    for (let hit = 1; hit < hits; hit++) assert.equal(model.swing(state, slot, 12, () => 0), false);
    assert.equal(model.resourceCount(state, item), 0);
    assert.equal(state.jobs, 0);
    assert.equal(model.swing(state, slot, 12, () => 0), true);
    assert.equal(model.resourceCount(state, item), count);
    assert.equal(state.jobs, 1);
    assert.equal(state.hits[slot], 0);
    assert.ok(model.validCheckpoint(state));
  }
});

test("광물 확률은 합계 100%이며 실제 추첨이 가격별 확률표와 일치한다", () => {
  assert.equal(model.mining.reduce((sum, ore) => sum + ore.chance, 0), 100);
  const state = model.createState();
  const counts = new Map();
  for (let roll = 0; roll < 10000; roll++) {
    state.hits[1] = 19;
    model.swing(state, 1, 2, () => (roll + .5) / 10000);
    const item = state.bag[0].item;
    counts.set(item, (counts.get(item) || 0) + 1);
    state.bag[0] = null;
  }
  for (const ore of model.mining) {
    assert.equal(counts.get(ore.item), ore.chance * 100);
    assert.equal(model.salePrice(state, ore.item), ore.price);
  }
  assert.equal(model.salePrice(state, 0), 100);
});

test("가방이 가득 차도 작업 완료 드롭을 보존하고 재추첨하거나 중복 지급하지 않는다", () => {
  const state = model.createState();
  state.bag = Array.from({ length: 36 }, () => ({ item: 0, count: 64 }));
  state.hits[1] = 19;
  assert.equal(model.swing(state, 1, 2, () => .999), false);
  assert.deepEqual(state.pending, { item: 19, count: 1 });
  state.bag[0] = null;
  assert.equal(model.swing(state, 1, 2, () => 0), true);
  assert.equal(model.resourceCount(state, 19), 1);
  assert.equal(state.jobs, 1);
  assert.equal(state.hits[1], 0);
});

test("작물 시세는 100~5000원이며 최고가가 가장 드물고 판매량이 많으면 하락한다", () => {
  const bins = Array(50).fill(0);
  for (let i = 0; i < 100000; i++) bins[model.cropPrice(() => (i + .5) / 100000) / 100 - 1]++;
  assert.ok(bins.every(count => count >= bins[49]));
  assert.ok(bins[49] / 100000 < .007);
  const state = model.createState();
  model.refreshMarket(state, () => .999);
  assert.equal(model.salePrice(state, 2), 5000);
  model.addResource(state, 2, 64);
  const otherCropPrice = model.salePrice(state, 3);
  const split = structuredClone(state);
  const revenue = model.sell(state, 2, 64);
  let splitRevenue = 0;
  for (let i = 0; i < 64; i++) splitRevenue += model.sell(split, 2, 1);
  assert.equal(revenue, splitRevenue);
  assert.equal(model.resourceCount(state, 2), 0);
  assert.ok(model.salePrice(state, 2) < 5000);
  assert.equal(model.salePrice(state, 3), otherCropPrice);
  model.refreshMarket(state, () => 0);
  assert.equal(model.salePrice(state, 2), 100);
  model.refreshMarket(state, () => .999);
  assert.ok(model.salePrice(state, 2) > 100);
  assert.ok(model.salePrice(state, 2) < 5000);
  assert.equal(state.sold[2], 64);
  assert.ok(model.validCheckpoint(state));
});

test("판매는 보유 수량만 처리하고 대출 상환은 보유금과 잔액을 초과하지 않는다", () => {
  const state = model.createState();
  model.addResource(state, 19, 2);
  assert.equal(model.sell(state, 19, 3), 0);
  assert.equal(model.sell(state, 19, -1), 0);
  assert.equal(model.sell(state, 19, 1), 10000);
  assert.equal(model.repay(state), 10000);
  assert.equal(state.money, 0);
  assert.equal(state.debt, 9990000);
  state.money = 10000000;
  assert.equal(model.repay(state), 9990000);
  assert.equal(state.money, 10000);
  assert.equal(state.debt, 0);
  assert.equal(model.repay(state), 0);
});
