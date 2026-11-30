"use strict";

const test = require("node:test");
const assert = require("node:assert/strict");
const model = require("./preview-model.js");

test("새 게임은 현재 봄 축제 씬의 돈·빚·도구로 시작한다", () => {
  const state = model.createState();
  assert.equal(state.money, 0);
  assert.equal(state.debt, 0);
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
  for (const [item, amount] of [[-1, 2], [13, 2], [0, -1], [0, 1.5]])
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

test("구매 실패와 중복 구매는 잔액·도구를 바꾸지 않는다", () => {
  const state = model.createState();
  state.money = 249;
  assert.equal(model.buyTool(state, 3), false);
  assert.equal(state.money, 249);
  state.money = 750;
  assert.ok(model.buyTool(state, 3));
  assert.equal(state.money, 500);
  assert.equal(state.selected, 3);
  assert.equal(state.owned[3], true);
  const before = structuredClone(state);
  for (const slot of [-1, 0, 1, 2, 3, 6, 7, 8, 3.5, NaN])
    assert.equal(model.buyTool(state, slot), false);
  assert.deepEqual(state, before);
});

test("판매는 보유량으로 제한하고 Unity와 같은 정수 시세를 적용한다", () => {
  const state = model.createState();
  model.addResource(state, 0, 3);
  model.addResource(state, 1, 2);
  // Mathf.RoundToInt는 .5를 가장 가까운 짝수로 반올림합니다.
  assert.equal(model.sell(state, 0, 100, 110), 3 * 38);
  assert.equal(model.resourceCount(state, 0), 0);
  assert.equal(model.sell(state, 1, 1, 110), 28);
  assert.equal(model.resourceCount(state, 1), 1);
  assert.equal(state.money, 142);
});

test("잘못된 판매와 부족한 자원 제거는 거래를 부분 실행하지 않는다", () => {
  const state = model.createState();
  model.addResource(state, 1, 2);
  const before = structuredClone(state);
  for (const [item, amount, percent] of [[1, -1, 100], [1, 1.5, 100], [-1, 1, 100],
    [13, 1, 100], [1, 1, 59], [1, 1, 161], [1, 1, NaN]])
    assert.equal(model.sell(state, item, amount, percent), 0);
  assert.equal(model.removeResource(state, 1, 3), false);
  assert.equal(model.removeResource(state, 1, -1), false);
  assert.deepEqual(state, before);
});

test("상환은 잔액과 부채 중 작은 값까지만 처리한다", () => {
  const state = model.createState();
  state.money = 750;
  state.debt = 1000;
  assert.equal(model.repay(state, -1), 0);
  assert.equal(model.repay(state, 1.5), 0);
  assert.equal(model.repay(state, 1000), 750);
  assert.equal(state.money, 0);
  assert.equal(state.debt, 250);
  state.money = 500;
  assert.equal(model.repay(state, Number.MAX_SAFE_INTEGER), 250);
  assert.equal(state.money, 250);
  assert.equal(state.debt, 0);
  assert.equal(model.repay(state, 1000), 0);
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
    state => { state.debt = -1; },
    state => { state.hour = NaN; },
    state => { state.day = 0; },
    state => { state.owned[0] = "true"; },
    state => { state.bag.pop(); },
    state => { state.bag[0] = { item: 0, count: 65 }; },
    state => { state.bag[0] = { item: 13, count: 1 }; },
    state => { state.step = 4; },
    state => { state.step = 3; state.accepted = true; }
  ]) {
    const state = model.createState();
    corrupt(state);
    assert.equal(model.validCheckpoint(state), false);
  }
  for (const value of [null, false, "{}", {}, []]) assert.equal(model.validCheckpoint(value), false);
});
