// Cánh đặt riêng từng món (wings.ts): bảng riêng hay chung, câu lỗi như server. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { WingRules } from '@/types'
import { STAT_LABELS } from './constants.ts'
import { addOwnWing, changeStat, dropOwnWing, freeWingStats, isFixed, isFlat, newLine, ownWing, plusTotal, wingItemProblems, wingTable, withoutFormerTables } from './wings.ts'

const rules = (): WingRules => ({
  lines: 1,
  step: [1, 3],
  plus_cap: [],
  pool: [
    { stat: 'hp_pct', min: 5, max: 10, cap: 25, weight: 1 },
    { stat: 'block', min: 1, max: 5, cap: 20, weight: 1 },
  ],
})

test('đặt riêng chép bảng chung, sửa riêng không đụng bảng chung', () => {
  const w = rules()
  assert.equal(wingTable(w, 736), w)
  addOwnWing(w, 736)
  addOwnWing(w, 393)
  addOwnWing(w, 736)
  assert.deepEqual(
    w.items?.map((i) => i.item),
    [393, 736],
  )
  const own = ownWing(w, 736)!
  assert.deepEqual([own.lines, own.pool], [w.lines, w.pool])
  own.lines = 2
  own.pool[0].min = 7
  assert.equal(w.pool[0].min, 5)
  assert.equal(wingTable(w, 736).lines, 2)
  assert.equal(wingTable(w, 394).lines, 1)
})

test('về bảng chung: hết cánh riêng thì bỏ cả trường', () => {
  const w = rules()
  addOwnWing(w, 736)
  addOwnWing(w, 393)
  dropOwnWing(w, 736)
  assert.equal(w.items?.length, 1)
  dropOwnWing(w, 393)
  assert.ok(!('items' in w))
})

test('câu lỗi như server', () => {
  const w = rules()
  assert.deepEqual(wingItemProblems(w), [])
  w.items = [
    { item: 736, lines: 1, pool: [{ stat: 'hp', min: 1, max: 2, cap: 3, weight: 1 }] },
    { item: 736, lines: 0, pool: [] },
    { item: 393, lines: 2, pool: [{ stat: 'crit', min: 5, max: 2, cap: 3, weight: 1 }] },
  ]
  assert.deepEqual(wingItemProblems(w), [
    'gear.wing cánh 736 hp: cánh chỉ nhận chỉ số %',
    'gear.wing cánh 736: khai hai lần',
    'gear.wing cánh 736: cần ít nhất một dòng trong pool',
    'gear.wing cánh 393: lines 2 nhiều hơn pool 1',
    'gear.wing cánh 393 crit: cần min ≤ max ≤ cap ≤ 1000, weight > 0',
  ])
})

test('dòng cố định, chỉ số còn trống', () => {
  const w = rules()
  assert.ok(!isFixed(w))
  assert.ok(isFixed({ lines: 1, pool: [{ stat: 'crit', min: 3, max: 3, cap: 9, weight: 1 }] }))
  assert.ok(!freeWingStats(w.pool).includes('hp_pct'))
  assert.equal(freeWingStats(w.pool).length, 9)
})

test('câu lỗi của cải trang nói đúng mục và tên', () => {
  const w = { lines: 1, pool: [], step: [1, 2], plus_cap: [], items: [{ item: 799, lines: 1, pool: [] }] } as unknown as WingRules
  assert.deepEqual(wingItemProblems(w, 'costume', 'cải trang'), [
    'gear.costume cải trang 799: cần ít nhất một dòng trong pool',
    'gear.costume cải trang 799: lines 1 nhiều hơn pool 0',
  ])
})

test('cải trang chỉ số thẳng: nhận chỉ số thẳng, không cần trần, câu lỗi như server', () => {
  const w: WingRules = {
    lines: 1,
    step: [1, 3],
    plus_percent: 10,
    plus_cap: [],
    pool: [{ stat: 'power', min: 10, max: 20, cap: 0, weight: 1 }],
    items: [{ item: 799, lines: 2, pool: [newLine('hp', true), newLine('revive', true)].map((r) => ({ ...r, weight: 1 })) }],
  }
  assert.ok(isFlat(w) && !isFlat(rules()))
  assert.deepEqual(wingItemProblems(w, 'costume', 'cải trang'), [])
  w.items![0].pool[0].max = 2_000_000
  w.items![0].pool[1].max = 1_001
  assert.deepEqual(wingItemProblems(w, 'costume', 'cải trang'), [
    'gear.costume cải trang 799 hp: cần min ≤ max ≤ 1000000, weight > 0',
    'gear.costume cải trang 799 revive: cần min ≤ max ≤ 1000, weight > 0',
  ])
  // Mọi chỉ số của server trừ dòng đang có.
  assert.equal(freeWingStats(w.pool, true).length, Object.keys(STAT_LABELS).length - 1)
  assert.ok(!freeWingStats([]).includes('power'))
})

test('số ở +N làm tròn như server', () => {
  assert.deepEqual([plusTotal(20, 10, 8), plusTotal(14, 10, 1), plusTotal(15, 10, 1), plusTotal(15, 0, 8)], [36, 15, 17, 15])
})

test('đổi chỉ số của dòng: khác cỡ số thì lấy khoảng mới, cùng cỡ thì giữ', () => {
  const r = { stat: 'power' as const, min: 12, max: 15, cap: 0, weight: 7 }
  const after = (stat: Parameters<typeof changeStat>[1], flat = true) => {
    const x = { ...r }
    changeStat(x, stat, flat)
    return [x.stat, x.min, x.max, x.weight]
  }
  assert.deepEqual(after('defense'), ['defense', 12, 15, 7])
  assert.deepEqual(after('hp'), ['hp', 100, 200, 7])
  assert.deepEqual(after('revive'), ['revive', 1, 3, 7])
  // Cánh: mọi dòng đều %, giữ khoảng như trước.
  assert.deepEqual(after('crit', false), ['crit', 12, 15, 7])
})

test('gửi gear lên thì bỏ các bảng dòng cũ server tự giữ, giữ mọi ô khác', () => {
  const gear = { shop_quality: 1, wing: { ...rules(), version: 2, former: [{ version: 1 }] }, costume: { ...rules(), former: [] } }
  const sent = withoutFormerTables(gear) as typeof gear
  assert.equal('former' in sent.wing, false)
  assert.equal('former' in sent.costume, false)
  assert.equal(sent.wing.version, 2)
  assert.equal(sent.shop_quality, 1)
  assert.equal(gear.wing.former.length, 1, 'không sửa bản nháp')
  assert.equal(withoutFormerTables(null), null)
})
