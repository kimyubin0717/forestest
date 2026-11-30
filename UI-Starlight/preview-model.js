"use strict";

const ForestPreview = (() => {
  const tools = [
    { name: "도끼" }, { name: "곡괭이" },
    { name: "괭이" }, { name: "망치" },
    { name: "삽" }, { name: "개량 도끼" },
    { name: "빈 칸" }, { name: "빈 칸" }
  ];
  const resources = [
    ["목재", "#7a4a1f"], ["돌", "#949ea6"], ["당근", "#f26e1f"],
    ["옥수수", "#f5c936"], ["호박", "#f27a19"], ["토마토", "#d1311f"],
    ["순무", "#d4badf"], ["가지", "#6b3ba1"], ["흙", "#614026"],
    ["밀", "#e6b03d"], ["감자", "#915e2e"], ["양배추", "#7dba45"],
    ["딸기", "#e02642"],
    ["석탄", "#303747"], ["철광석", "#8b9dac"], ["구리광석", "#cc8157"],
    ["은광석", "#d2dce8"], ["금광석", "#e6b446"], ["수정", "#8fa9e8"],
    ["다이아몬드", "#76d7ed"]
  ].map(([name, color]) => ({ name, color }));
  const crops = [2, 3, 4, 5, 6, 7, 9, 10, 11, 12];
  const mining = [
    { item: 1, price: 300, chance: 40 }, { item: 13, price: 500, chance: 25 },
    { item: 14, price: 1000, chance: 13 }, { item: 15, price: 1000, chance: 13 },
    { item: 16, price: 2000, chance: 5 }, { item: 17, price: 3000, chance: 2.5 },
    { item: 18, price: 5000, chance: 1.2 }, { item: 19, price: 10000, chance: .3 }
  ];
  const requiredHits = [10, 20, 6];

  function cropPrice(random = Math.random) {
    return 100 + Math.floor(random() ** 3 * 50) * 100;
  }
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
      money: 0, debt: 10000000, jobs: 0, day: 1, hour: 10,
      cropPrices: resources.map((_, item) => crops.includes(item) ? cropPrice() : 0),
      sold: resources.map(() => 0), hits: [0, 0, 0], pending: null,
      selected: 0, owned: [true, true, true, false, false, false, false, false],
      bag: Array(36).fill(null), step: 0, accepted: false
    };
  }

  function resourceCount(state, item) {
    return state.bag.reduce((total, stack) => total + (stack?.item === item ? stack.count : 0), 0);
  }

  function seasonTheme(day, hour = 0) {
    const palettes = [
      ["봄", [185, 83, 131], [167, 118, 201], [255, 231, 240], [255, 248, 251]],
      ["여름", [45, 132, 182], [91, 162, 207], [218, 242, 255], [244, 252, 255]],
      ["가을", [171, 91, 44], [196, 132, 62], [255, 231, 206], [255, 249, 241]],
      ["겨울", [98, 120, 145], [142, 160, 184], [241, 246, 252], [253, 254, 255]]
    ];
    const phase = ((Math.max(1, day) - 1 + hour / 24) / 7) % 4;
    const index = Math.floor(phase);
    const progress = phase - index;
    const mix = channel => palettes[index][channel].map((value, i) => Math.round(value + (palettes[(index + 1) % 4][channel][i] - value) * progress)).join(", ");
    return { name: palettes[index][0], index, accent: mix(1), secondary: mix(2), wash: mix(3), background: mix(4) };
  }

  function advanceTime(state, seconds) {
    if (!Number.isFinite(seconds) || seconds <= 0) return;
    const total = state.hour + seconds * 24 / 2400;
    if (total >= 24) refreshMarket(state);
    state.day += Math.floor(total / 24);
    state.hour = total % 24;
  }

  function refreshMarket(state, random = Math.random) {
    for (const item of crops) state.cropPrices[item] = cropPrice(random);
  }

  function salePrice(state, item) {
    if (item === 0) return 100;
    if (crops.includes(item)) return Math.max(100, Math.floor(state.cropPrices[item] / (1 + state.sold[item] / 30) / 100) * 100);
    return mining.find(ore => ore.item === item)?.price || 0;
  }

  function sell(state, item, amount) {
    if (!Number.isInteger(item) || !Number.isInteger(amount) || amount < 1 || amount > resourceCount(state, item) || !salePrice(state, item)) return 0;
    let revenue = 0;
    for (let count = 0; count < amount; count++) {
      revenue += salePrice(state, item);
      state.sold[item]++;
    }
    removeResource(state, item, amount);
    state.money += revenue;
    return revenue;
  }

  function repay(state) {
    const amount = Math.min(state.money, state.debt);
    state.money -= amount;
    state.debt -= amount;
    return amount;
  }

  function swing(state, slot, crop = 2, random = Math.random) {
    if (!Number.isInteger(slot) || slot < 0 || slot > 2 || !state.owned[slot] || (slot === 2 && !crops.includes(crop))) return false;
    if (!state.pending) {
      state.hits[slot]++;
      if (state.hits[slot] < requiredHits[slot]) return false;
      state.hits[slot] = 0;
      let item = slot === 0 ? 0 : crop;
      if (slot === 1) {
        let roll = random() * 100;
        item = mining[mining.length - 1].item;
        for (const ore of mining) {
          roll -= ore.chance;
          if (roll < 0) { item = ore.item; break; }
        }
      }
      state.pending = { item, count: [2, 1, 3][slot] };
      state.jobs++;
    }
    state.pending.count -= addResource(state, state.pending.item, state.pending.count);
    if (state.pending.count) return false;
    state.pending = null;
    return true;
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
      Array.isArray(value.cropPrices) && value.cropPrices.length === resources.length &&
      value.cropPrices.every((price, item) => crops.includes(item) ? integer(price, 100, 5000) && price % 100 === 0 : price === 0) &&
      Array.isArray(value.sold) && value.sold.length === resources.length && value.sold.every(count => integer(count, 0, 10000000)) &&
      Array.isArray(value.hits) && value.hits.length === 3 && value.hits.every((hits, slot) => integer(hits, 0, requiredHits[slot] - 1)) &&
      (value.pending === null || (typeof value.pending === "object" && integer(value.pending?.item, 0, resources.length - 1) && integer(value.pending.count, 1, 3))) &&
      Array.isArray(value.bag) && value.bag.length === 36 && value.bag.every(stack => stack === null ||
        (typeof stack === "object" && integer(stack.item, 0, resources.length - 1) && integer(stack.count, 1, 64))) &&
      integer(value.step, 0, chapters.length) && typeof value.accepted === "boolean" &&
      (!value.accepted || value.step < chapters.length);
  }

  return { tools, resources, chapters, crops, mining, requiredHits, cropPrice, refreshMarket, salePrice, sell, repay, swing, createState, seasonTheme, advanceTime, resourceCount, addResource, removeResource,
    moveStack, dropOne, actOnQuest, validCheckpoint };
})();

if (typeof module !== "undefined") module.exports = ForestPreview;
