"use strict";

const ForestPreview = (() => {
  const tools = [
    { name: "도끼", price: 0 }, { name: "곡괭이", price: 300 },
    { name: "괭이", price: 300 }, { name: "망치", price: 250 },
    { name: "삽", price: 250 }, { name: "개량 도끼", price: 500 },
    { name: "빈 칸", price: 0 }, { name: "빈 칸", price: 0 }
  ];
  const resources = [
    ["목재", 35, "#7a4a1f"], ["돌", 25, "#949ea6"], ["당근", 20, "#f26e1f"],
    ["옥수수", 25, "#f5c936"], ["호박", 30, "#f27a19"], ["토마토", 20, "#d1311f"],
    ["순무", 20, "#d4badf"], ["가지", 25, "#6b3ba1"], ["흙", 5, "#614026"],
    ["밀", 20, "#e6b03d"], ["감자", 20, "#915e2e"], ["양배추", 25, "#7dba45"],
    ["딸기", 30, "#e02642"]
  ].map(([name, price, color]) => ({ name, price, color }));
  const chapters = [
    { title: "축제의 첫 손길", npc: "이장 나루", destination: "서쪽 숲", item: 0, amount: 6,
      request: "봄 축제에 쓸 긴 식탁을 만들고 싶어요. 서쪽 숲에서 목재 6개를 모아 주실래요? 도끼로 나무를 베고 떨어진 아이템을 주워 주세요." },
    { title: "광장의 약속", npc: "석공 단", destination: "북쪽 광산", item: 1, amount: 6,
      request: "함께 앉을 광장을 다듬을 돌이 필요해요. 북쪽의 둥근 광산에서 곡괭이로 돌 6개를 캐서 가져다주세요." },
    { title: "함께 나누는 봄", npc: "농부 봄", destination: "동쪽 농장", item: 2, amount: 3,
      request: "이웃들과 나눌 따뜻한 채소 수프를 끓일 거예요. 동쪽 농장에서 괭이로 당근 3개를 수확해서 가져다주세요." }
  ];

  function createState() {
    return {
      money: 0, debt: 0, jobs: 0, day: 1, hour: 10,
      selected: 0, owned: [true, true, true, false, false, false, false, false],
      bag: Array(36).fill(null), step: 0, accepted: false
    };
  }

  function resourceCount(state, item) {
    return state.bag.reduce((total, stack) => total + (stack?.item === item ? stack.count : 0), 0);
  }

  function addResource(state, item, amount) {
    if (!Number.isInteger(item) || !resources[item] || !Number.isInteger(amount) || amount <= 0) return 0;
    let remaining = amount;
    for (const stack of state.bag) {
      if (stack?.item !== item) continue;
      const stored = Math.min(64 - stack.count, remaining);
      stack.count += stored;
      remaining -= stored;
    }
    for (let index = 0; index < state.bag.length && remaining > 0; index++) {
      if (state.bag[index]) continue;
      const stored = Math.min(64, remaining);
      state.bag[index] = { item, count: stored };
      remaining -= stored;
    }
    return amount - remaining;
  }

  function removeResource(state, item, amount) {
    if (!Number.isInteger(amount) || amount <= 0 || resourceCount(state, item) < amount) return false;
    for (let index = 0; index < state.bag.length && amount > 0; index++) {
      const stack = state.bag[index];
      if (stack?.item !== item) continue;
      const taken = Math.min(stack.count, amount);
      stack.count -= taken;
      amount -= taken;
      if (!stack.count) state.bag[index] = null;
    }
    return true;
  }

  function moveStack(state, from, to) {
    if (![from, to].every(index => Number.isInteger(index) && index >= 0 && index < 36)) return false;
    const source = state.bag[from];
    const target = state.bag[to];
    if (!source || from === to) return false;
    if (target?.item === source.item) {
      const moved = Math.min(64 - target.count, source.count);
      target.count += moved;
      source.count -= moved;
      if (!source.count) state.bag[from] = null;
    } else {
      state.bag[from] = target;
      state.bag[to] = source;
    }
    return true;
  }

  function dropOne(state, index) {
    if (!Number.isInteger(index) || !state.bag[index]) return false;
    state.bag[index].count--;
    if (!state.bag[index].count) state.bag[index] = null;
    return true;
  }

  function buyTool(state, slot) {
    if (!Number.isInteger(slot) || slot < 1 || slot > 5 || state.owned[slot] || state.money < tools[slot].price)
      return false;
    state.money -= tools[slot].price;
    state.owned[slot] = true;
    state.selected = slot;
    return true;
  }

  function sell(state, item, amount, percent = 100) {
    if (!Number.isInteger(item) || !resources[item] || !Number.isInteger(amount) || amount <= 0 ||
        !Number.isInteger(percent) || percent < 60 || percent > 160) return 0;
    const quantity = Math.min(amount, resourceCount(state, item));
    if (!quantity || !removeResource(state, item, quantity)) return 0;
    const income = quantity * salePrice(item, percent);
    state.money += income;
    return income;
  }

  function salePrice(item, percent = 100) {
    const value = resources[item].price * percent / 100;
    const floor = Math.floor(value);
    // Unity Mathf.RoundToInt는 정확히 .5인 값에서 가까운 짝수를 선택합니다.
    return Math.max(1, value - floor === 0.5 ? floor + floor % 2 : Math.round(value));
  }

  function repay(state, requested) {
    if (!Number.isInteger(requested) || requested <= 0) return 0;
    const amount = Math.min(state.money, state.debt, requested);
    state.money -= amount;
    state.debt -= amount;
    return amount;
  }

  function actOnQuest(state) {
    const chapter = chapters[state.step];
    if (!chapter) return false;
    if (!state.accepted) {
      state.accepted = true;
      return true;
    }
    if (!removeResource(state, chapter.item, chapter.amount)) return false;
    state.step++;
    state.accepted = false;
    return true;
  }

  function validCheckpoint(value) {
    const integer = (number, min, max) => Number.isInteger(number) && number >= min && number <= max;
    return value !== null && typeof value === "object" &&
      integer(value.money, 0, 1000000000) && integer(value.debt, 0, 1000000000) &&
      integer(value.jobs, 0, 10000000) && integer(value.day, 1, 100000) &&
      Number.isFinite(value.hour) && value.hour >= 0 && value.hour < 24 &&
      integer(value.selected, 0, 7) && Array.isArray(value.owned) && value.owned.length === 8 &&
      value.owned.every(owned => typeof owned === "boolean") &&
      Array.isArray(value.bag) && value.bag.length === 36 && value.bag.every(stack => stack === null ||
        (typeof stack === "object" && integer(stack.item, 0, resources.length - 1) && integer(stack.count, 1, 64))) &&
      integer(value.step, 0, chapters.length) && typeof value.accepted === "boolean" &&
      (!value.accepted || value.step < chapters.length);
  }

  return { tools, resources, chapters, createState, resourceCount, addResource, removeResource,
    moveStack, dropOne, buyTool, sell, salePrice, repay, actOnQuest, validCheckpoint };
})();

if (typeof module !== "undefined") module.exports = ForestPreview;
