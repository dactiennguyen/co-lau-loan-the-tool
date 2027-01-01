import assert from 'node:assert/strict'
import { test } from 'node:test'
import { TRIALS_DEFAULT } from '../api/sampleTrials.ts'
import type { TrialGroup, TrialRules } from '../types/trials.ts'
import { PACE, TRIAL_BOSSES, TRIAL_EFFECTS, addGate, addGift, bandOverlaps, cardFloors, cardsTooHigh, fastestTurns, gateIsDefault, gateProblems, gateStats, levelsRise, newGift, ownNeeds, removeGate, resetGate, runTotals, setTrick } from './trials.ts'

const group = (cleared: number, end: TrialGroup['end'], runs: number): TrialGroup => ({ level: 60, cleared, end, runs, guarded: runs, partial: 0, countered: 2 * runs, hit: 1, kim: 10 * runs })

test('mỗi ải đếm lượt tới, qua, dừng', () => {
  const rows = gateStats([group(0, 'lost', 4), group(1, 'quit', 5), group(1, 'day', 1), group(1, 'dropped', 1), group(1, 'lost', 2), group(2, 'won', 3)], 2)
  // Tự dừng, hết ngày ở tầng 2: không tính là đã đánh tầng 2.
  assert.deepEqual(rows, [
    { gate: 1, fought: 16, passed: 12, stops: { lost: 4 } },
    { gate: 2, fought: 6, passed: 3, stops: { quit: 5, day: 1, dropped: 1, lost: 2 } },
  ])
  // Trước đó có nhiều ải hơn: vẫn hiện đủ.
  assert.equal(gateStats([group(4, 'lost', 1)], 2).length, 5)
  assert.equal(gateStats([], 2).length, 2)
})

test('tổng cả nhóm', () => {
  const t = runTotals([group(0, 'lost', 1), group(2, 'won', 3)])
  assert.deepEqual([t.runs, t.won, t.average, t.guarded, t.countered, t.hit, t.kim], [4, 3, 1.5, 4, 8, 2, 40])
  assert.equal(runTotals([]).average, 0)
})

test('thêm, bỏ ải thì quà đi theo ải', () => {
  const row = (gate: number, item: number) => ({ gate, picks: [{ ...newGift(1), item }] })
  const r = { gates: [{ name: 'a' }, { name: 'b' }, { name: 'c' }], camps: [1, 2], gifts: [{ from: 1, to: 9, rows: [row(1, 11), row(2, 12), row(3, 13)] }] } as unknown as TrialRules
  const items = () => r.gifts[0].rows.map((x) => [x.gate, x.picks[0].item])
  addGate(r)
  assert.deepEqual([r.gates.length, items()], [4, [[1, 11], [2, 12], [3, 13], [4, 13]]])
  removeGate(r, 1)
  assert.deepEqual([r.gates.map((g) => g.name), r.camps, items()], [['a', 'c', 'c'], [1, 2], [[1, 11], [2, 13], [3, 13]]])
  r.gifts[0].rows = [row(3, 13)]
  addGift(r.gifts[0], 2)
  assert.deepEqual(items(), [[2, 414], [3, 13]])
})

test('đổi phần riêng của chiêu thì số về mức thường dùng', () => {
  const b = structuredClone(TRIALS_DEFAULT.gates[0].blow)
  setTrick(b, 'heal')
  assert.deepEqual([b.trick, b.trick_value], ['heal', 8])
  setTrick(b, 'crush')
  assert.deepEqual([b.trick, b.trick_value], ['crush', 0])
})

test('hình và hiệu ứng đang dùng đều có trong ô chọn; số riêng thì theo tầng', () => {
  const { gates } = TRIALS_DEFAULT
  assert.deepEqual(gates.map((g) => TRIAL_BOSSES.find((b) => b.value === g.sprite)?.label), gates.map((g) => g.name))
  const skills = TRIAL_EFFECTS.flatMap((g) => g.options.map((o) => o.value))
  assert.ok(gates.flatMap((g) => [g.blow, ...g.more]).every((b) => skills.includes(b.skill)))
  const own = gates.flatMap((g, i) => PACE.filter(({ key }) => g[key] !== null).map(({ key }) => [i + 1, key, g[key]]))
  assert.deepEqual(own, [[12, 'counter_need', 10]])
  assert.deepEqual([ownNeeds([gates[2].blow]).length, ownNeeds([gates[9].blow]).length, ownNeeds([gates[11].blow, ...gates[11].more]).length], [0, 1, 1])
})

test('chỗ server sẽ không nhận thì báo ngay trên trang', () => {
  const r = structuredClone(TRIALS_DEFAULT)
  assert.deepEqual(r.gates.flatMap((g) => gateProblems(r, g)), [])
  const g = r.gates[1]
  g.blow.swap = { left: 2, guard: 'sword', counter: 'heart' }
  assert.equal(gateProblems(r, g).length, 0)
  setTrick(g.blow, 'hurry')
  assert.equal(fastestTurns(r, g, g.blow), 2)
  assert.equal(gateProblems(r, g).length, 1)
  g.blow.swap = null
  g.charge_turns = 1
  g.fury = 30
  assert.equal(gateProblems(r, g).length, 1)
  r.gates[0].counter_need = r.gates[0].blow.trick_value
  assert.equal(gateProblems(r, r.gates[0]).length, 1)
  assert.deepEqual(cardsTooHigh(r.cards), [])
  assert.deepEqual([[150, 200], [100, 100], [90, 200], [150, 120]].map(([a, b]) => levelsRise({ level2_percent: a, level3_percent: b })), [true, true, false, false])
  assert.deepEqual(cardsTooHigh({ ...r.cards, fire_attack: 60, thrift: 70 }), ['Hỏa Công ở bậc III đang quá 100%', 'Tiết Khí ở bậc II đang quá 100%', 'Tiết Khí ở bậc III đang quá 100%'])
  assert.deepEqual(cardsTooHigh({ ...r.cards, riposte: 30 }), ['Phản Kích ở bậc III đang quá 50%'])
  assert.deepEqual(cardFloors(r), [1, 3, 5, 7, 9, 11])
  assert.deepEqual(cardFloors({ ...r, card_every: 1 }).length, 11)
  const band = (from: number, to: number) => ({ from, to })
  assert.deepEqual([[band(1, 9), band(10, 20)], [band(1, 9), band(9, 20)], [band(1, 9), band(20, 10)]].map((b) => bandOverlaps(b, 1)), [false, true, true])
})

test('đặt lại một tầng thì tầng khác và quà tầng khác giữ nguyên', () => {
  const r = structuredClone(TRIALS_DEFAULT)
  const change = (i: number) => {
    r.gates[i].name = 'Khác'
    r.gates[i].charge_turns = 2
    r.gates[i].blow.percent = 1
    r.gifts[0].rows = r.gifts[0].rows.filter((x) => x.gate !== i + 1)
  }
  assert.ok(r.gates.every((_, i) => gateIsDefault(r, TRIALS_DEFAULT, i)))
  change(0)
  change(1)
  const own = { from: 60_000, to: 60_001, rows: [{ gate: 2, picks: [newGift(1)] }] }
  r.gifts.push(own)
  assert.equal(gateIsDefault(r, TRIALS_DEFAULT, 1), false)
  resetGate(r, TRIALS_DEFAULT, 1)
  assert.ok(gateIsDefault(r, TRIALS_DEFAULT, 1))
  assert.deepEqual(r.gates[1], TRIALS_DEFAULT.gates[1])
  assert.equal(gateIsDefault(r, TRIALS_DEFAULT, 0), false)
  assert.deepEqual(r.gifts.at(-1), own)
  // Chỉ quà bị đổi cũng tính là đã sửa; tầng thêm sau (bản gốc không có) thì không đặt lại được.
  resetGate(r, TRIALS_DEFAULT, 0)
  r.gifts[0].rows[0].picks[0].max += 1
  assert.equal(gateIsDefault(r, TRIALS_DEFAULT, r.gifts[0].rows[0].gate - 1), false)
  addGate(r)
  resetGate(r, TRIALS_DEFAULT, 12)
  assert.equal(r.gates.length, 13)
})
