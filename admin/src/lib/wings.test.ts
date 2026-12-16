// Cánh đặt riêng từng món (wings.ts): bảng riêng hay chung, câu lỗi như server. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { WingRules } from '@/types'
import { addOwnWing, dropOwnWing, freeWingStats, isFixed, ownWing, wingItemProblems, wingTable } from './wings.ts'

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
