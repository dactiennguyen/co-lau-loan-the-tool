// Chạy: npm test (node --test). Không nằm trong bản build.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { charmCost, charmEach, charmFull, charmGroups, charmMax, charmRates, charmResize, commonWords, feeFor, failLevel, fuseFee, fuseRate, fuseTarget, needFor, needForPercent, plusMaxOf, rateFor, splitValue, stoneValue, stonesForCap } from '../pages/smith/smithMath.ts'
import type { SmithRules, SmithStep } from '../types/index.ts'

const step = (need: number, cap: number): SmithStep => ({
  need,
  typed: true,
  need_armor: 0,
  need_weapon: 0,
  cap,
  fee_ring: 1,
  fee_armor: 1,
  fee_weapon: 1,
  kim: 5,
})
const rules = {
  steps: [step(6, 80), step(9, 75), step(50, 70), step(256, 65), step(320, 60), step(512, 55), step(1024, 50), step(5120, 45)],
  typed_weapon: [11, 4],
  typed_armor: [16, 25],
  careful: [3, 2],
  split: { ring: [3, 10, 35, 163, 323, 579, 1091], armor: [2], weapon: [9] },
} as unknown as SmithRules

test('smithMath: % từ R và R từ % (số đo O1: Đá 5 ở +5 ra 50%, ở +6 ra 25%)', () => {
  assert.equal(rateFor(rules, rules.steps[5], 'ring', stoneValue(5)), 50)
  assert.equal(rateFor(rules, rules.steps[6], 'ring', stoneValue(5)), 25)
  assert.equal(needForPercent(stoneValue(5), 25), 1024)
  assert.equal(needForPercent(stoneValue(5), 50), 512)
  // Dưới 1% không bị nâng lên 1%: 1 Đá cấp 1 ra 0,5% thì R = 200.
  assert.equal(needForPercent(1, 0.5), 200)
  // Sửa % rồi đọc lại ra đúng % đó.
  for (const pct of [1, 7, 20, 33, 64]) assert.equal(rateFor(rules, step(needForPercent(256, pct), 100), 'ring', 256), pct)
  // Cẩn thận ×1,5, tối đa 100.
  assert.equal(rateFor(rules, rules.steps[0], 'ring', 1, true), 24)
})

test('smithMath: số viên để chạm trần, theo loại', () => {
  // +6→+7 nhẫn: trần 50% của R 1.024 = 512 = 2 Đá cấp 5.
  assert.equal(stonesForCap(rules, rules.steps[6], 'ring', 5), 2)
  // Vũ khí R × 11/4 = 2.816: 50% = 1.408 → 6 Đá cấp 5.
  assert.equal(stonesForCap(rules, rules.steps[6], 'weapon', 5), 6)
})

test('smithMath: thất bại lùi về +4, +8, +12, +14, +16, +18', () => {
  assert.deepEqual([0, 3, 4, 7, 8, 11, 12, 13, 14, 15, 16, 17, 18, 19].map(failLevel), [0, 3, 4, 4, 8, 8, 12, 12, 14, 14, 16, 16, 18, 18])
  assert.deepEqual([plusMaxOf('weapon'), plusMaxOf('armor'), plusMaxOf('ring'), plusMaxOf('wing'), plusMaxOf('costume')], [20, 20, 20, 16, 16])
})

test('smithMath: Luyện đá (đo J2: 4 Đá 5 ra Đá 6 100%, phí 410)', () => {
  const v = 4 * stoneValue(5)
  assert.equal(fuseTarget(v), 6)
  assert.equal(fuseRate(v, 6), 100)
  assert.equal(fuseFee(6), 410)
  assert.equal(fuseFee(2), 2)
  assert.equal(fuseTarget(stoneValue(12) + 1), null)
})

test('smithMath: Tách đá quá bảng cộng ⌈R ÷ 2⌉', () => {
  assert.equal(splitValue(rules, 'ring', 0), 0)
  assert.equal(splitValue(rules, 'ring', 7), 1091)
  assert.equal(splitValue(rules, 'ring', 8), 1091 + 2560)
  // Áo chỉ có +1 trong bảng: +2 cộng ⌈R áo của +1→+2 ÷ 2⌉ = ⌈9 ÷ 2⌉ (dưới +6 R áo theo nhẫn khi typed nhân 16/25 → 5).
  assert.equal(splitValue(rules, 'armor', 2), 2 + Math.ceil(Math.max(1, Math.floor((9 * 16) / 25)) / 2))
})

test('smithMath: cánh chưa đặt số riêng thì như áo, đặt rồi thì theo số riêng', () => {
  for (const p of [0, 3, 6]) {
    assert.equal(needFor(rules, rules.steps[p], 'wing'), needFor(rules, rules.steps[p], 'armor'))
    assert.equal(feeFor(rules.steps[p], 'wing'), rules.steps[p].fee_armor)
    assert.equal(splitValue(rules, 'wing', p), splitValue(rules, 'armor', p))
  }
  const own = { ...rules.steps[6], need_wing: 2048, fee_wing: 77 }
  assert.equal(needFor(rules, own, 'wing'), 2048)
  assert.equal(needFor(rules, own, 'armor'), needFor(rules, rules.steps[6], 'armor'))
  assert.equal(feeFor(own, 'wing'), 77)
  assert.equal(feeFor({ ...own, fee_wing: 0 }, 'wing'), own.fee_armor)
  const withSplit = { ...rules, split: { ...rules.split, wing: [4, 8] } } as SmithRules
  assert.equal(splitValue(withSplit, 'wing', 2), 8)
  assert.equal(splitValue(withSplit, 'armor', 1), 2)
})

test('cải trang chưa đặt riêng thì như cánh, đặt riêng thì cánh không đổi', () => {
  for (const p of [0, 3, 7]) {
    assert.equal(needFor(rules, rules.steps[p], 'costume'), needFor(rules, rules.steps[p], 'wing'))
    assert.equal(feeFor(rules.steps[p], 'costume'), feeFor(rules.steps[p], 'wing'))
    assert.equal(splitValue(rules, 'costume', p), splitValue(rules, 'wing', p))
  }
  const wing = { ...rules.steps[6], need_wing: 2048, fee_wing: 77 }
  assert.deepEqual([needFor(rules, wing, 'costume'), feeFor(wing, 'costume')], [2048, 77])
  const own = { ...wing, need_costume: 64, fee_costume: 5 }
  assert.deepEqual([needFor(rules, own, 'costume'), feeFor(own, 'costume')], [64, 5])
  assert.deepEqual([needFor(rules, own, 'wing'), feeFor(own, 'wing')], [2048, 77])
  const split = { ...rules, split: { ...rules.split, wing: [4, 8], costume: [1, 2] } } as SmithRules
  assert.equal(splitValue(split, 'costume', 2), 2)
  assert.equal(splitValue({ ...split, split: { ...split.split, costume: [] } }, 'costume', 2), 8)
})

test('smithMath: Ghép bùa trung bình tốn mấy bùa', () => {
  assert.deepEqual([charmCost(2, 50, 1), charmCost(4, 100, 1)], [3, 4])
  assert.deepEqual([charmCost(2, 50, 0), charmCost(3, 75, 0), charmCost(4, 100, 0)], [4, 4, 4])
  // Trả lại nhiều hơn số đã đặt: vẫn mất 1 bùa.
  assert.equal(charmCost(2, 50, 3), 3)
})

test('smithMath: Ghép bùa, % mỗi bùa điền ra tỉ lệ tới 100% và đọc ngược lại', () => {
  assert.deepEqual(charmRates(20), [40, 60, 80, 100])
  assert.deepEqual(charmRates(20, 3), [40, 60])
  assert.deepEqual(charmRates(30), [60, 90, 100])
  assert.deepEqual(charmRates(50), [100])
  assert.deepEqual([charmRates(5).length, charmRates(5).at(-1), charmRates(1).length, charmRates(1).at(-1)], [19, 100, 19, 20])
  assert.deepEqual([charmFull(20), charmFull(50), charmFull(33), charmFull(3)], [5, 2, 4, 20])
  for (let each = 1; each <= 50; each++) assert.equal(charmEach(charmRates(each)), each)
  assert.equal(charmEach([50, 75, 100]), 25)
  assert.equal(charmEach([40, 60, 90]), null)
  assert.equal(charmEach([45, 60, 90]), null)
})

test('smithMath: Ghép bùa, số bùa tối đa dừng ở 100% và đổi được', () => {
  assert.deepEqual([charmMax([50, 75, 100]), charmMax([100, 100, 100]), charmMax([30]), charmMax([40, 60])], [4, 2, 2, 3])
  // Theo % mỗi bùa: bớt rồi thêm lại vẫn đúng 20% mỗi bùa.
  assert.deepEqual(charmResize([40, 60, 80, 100], 3), [40, 60])
  assert.deepEqual(charmResize([40, 60], 5), [40, 60, 80, 100])
  // Chỉnh riêng: thêm thì lặp tỉ lệ cuối, đã đủ 100% thì thôi.
  assert.deepEqual(charmResize([10, 25], 5), [10, 25, 25, 25])
  assert.deepEqual(charmResize([10, 25, 100], 6), [10, 25, 100])
  assert.deepEqual(charmResize([10, 25, 100], 2), [10])
})

test('smithMath: Ghép bùa chia theo chuỗi bậc và phần tên chung', () => {
  const steps = [[35, 36], [36, 37], [616, 617], [37, 38], [617, 618]].map(([from, to]) => ({ from, to }))
  assert.deepEqual(charmGroups(steps), [[0, 1, 3], [2, 4]])
  assert.deepEqual(charmGroups([]), [])
  assert.equal(commonWords(['Bùa bảo vệ sơ cấp', 'Bùa bảo vệ trung cấp']), 'Bùa bảo vệ')
  assert.equal(commonWords(['Đá', 'Đá']), '')
  assert.equal(commonWords([]), '')
})
