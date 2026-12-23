// Chạy: npm test (node --test). Không nằm trong bản build.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { ShopDef } from '@/types'
import {
  LOCK_SCALE,
  gameOrder,
  lockEffect,
  lockMode,
  moveRow,
  nextSlot,
  priceEffect,
  rowLock,
  rowPay,
  setLockMode,
  setLockRate,
  setPayItem,
  setWeek,
  shopLockEffect,
  shopProblems,
  shortShopName,
  sortRows,
  weekEffect,
} from './shops.ts'

const sells: Record<number, number> = { 415: 0, 301: 500 }
const lookup = (id: number) => (id in sells ? { sell: sells[id] } : undefined)
const exists = (id: number) => id in sells || id === 716

const arena = (): ShopDef => ({
  id: 14,
  npc: 169,
  name: 'Cửa hàng Lôi Đài',
  currency: 0,
  pay_item: 716,
  rows: [{ slot: 1, item: 415, price: 3, week: 3 }],
})

test('shops: cửa hàng Lôi Đài hợp lệ, câu hiệu lực', () => {
  const s = arena()
  assert.deepEqual(shopProblems(s, lookup, exists), [])
  assert.equal(priceEffect(s, s.rows[0], 'Lệnh bài Lôi Đài', 'Xu'), 'trả bằng 3 × Lệnh bài Lôi Đài')
  assert.equal(weekEffect(s.rows[0]), 'tối đa 3/tuần')
  assert.equal(weekEffect({ slot: 2, item: 1, price: 1 }), 'không giới hạn')
})

test('shops: trả bằng vật phẩm giá tối đa 999, không so giá mua lại', () => {
  const s = arena()
  s.rows = [{ slot: 1, item: 301, price: 1000 }]
  assert.deepEqual(shopProblems(s, lookup, exists), ['ô 1: giá bằng vật phẩm tối đa 999'])
  s.rows[0].price = 10 // thấp hơn giá mua lại 500 Xu: vẫn được vì không trả bằng Xu
  assert.deepEqual(shopProblems(s, lookup, exists), [])
})

test('shops: bỏ pay_item thì dòng Xu rẻ hơn giá mua lại là lỗi', () => {
  const s = arena()
  s.rows = [{ slot: 1, item: 301, price: 10 }]
  setPayItem(s, 0)
  assert.equal('pay_item' in s, false)
  assert.deepEqual(shopProblems(s, lookup, exists), ['ô 1: giá 10 thấp hơn giá cửa hàng mua lại (500)'])
  assert.equal(priceEffect(s, s.rows[0], '', 'Xu'), 'trả 10 Xu')
})

test('shops: pay_item không có, giới hạn tuần quá u16, ô trùng', () => {
  const s = arena()
  setPayItem(s, 9999)
  s.rows.push({ slot: 1, item: 415, price: 2, week: 70_000 })
  assert.deepEqual(shopProblems(s, lookup, exists), [
    'pay_item 9999 không có',
    'ô 1: ô trùng',
    'ô 1: giới hạn tuần phải trong 0..=65535',
  ])
})

test('shops: tuần 0 bỏ hẳn trường như server ghi', () => {
  const r: { slot: number; item: number; price: number; week?: number } = { slot: 1, item: 1, price: 1, week: 5 }
  setWeek(r, 0)
  assert.equal('week' in r, false)
  setWeek(r, 4)
  assert.equal(r.week, 4)
})

const drugs = (): ShopDef => ({
  id: 6,
  npc: 106,
  name: 'Dược phẩm',
  currency: 0,
  rows: [
    { slot: 0, item: 0, price: 109 },
    { slot: 1, item: 1, price: 109 },
    { slot: 2, item: 2, price: 73 },
    { slot: 4, item: 0, price: 1000, currency: 2 },
    { slot: 6, item: 2, price: 500, currency: 2 },
  ],
})

test('shops: khoá theo tiền trả (vật phẩm thì khoá, Xu và Kim thì không), bốn kiểu', () => {
  const s = drugs()
  assert.deepEqual(
    s.rows.map((r) => rowLock(s, r)),
    [0, 0, 0, 0, 0],
  )
  const a = arena()
  assert.equal(rowLock(a, a.rows[0]), LOCK_SCALE)
  const [xu, , , kim] = s.rows
  setLockMode(xu, 'locked')
  assert.equal(lockEffect(s, xu), 'Khóa')
  setLockMode(kim, 'random')
  assert.equal(kim.lock_rate, 5000)
  setLockRate(kim, 3000.4)
  assert.deepEqual([lockMode(kim), lockEffect(s, kim)], ['random', 'Khóa 30%'])
  setLockMode(kim, 'auto')
  assert.equal('lock_rate' in kim, false)
  assert.equal(lockEffect(s, kim), 'Không khóa')
  assert.equal(shopLockEffect(s), 'Khóa tùy dòng')
  kim.lock_rate = 10_001
  assert.deepEqual(shopProblems(s, lookup), ['ô 4: lock_rate 0–10000'])
})

test('shops: dòng của cửa hàng vật phẩm trả Kim riêng: không giới hạn 999, không khoá', () => {
  const s = arena()
  s.rows = [
    { slot: 1, item: 415, price: 5000, currency: 2 },
    { slot: 2, item: 415, price: 3 },
  ]
  assert.deepEqual(rowPay(s, s.rows[0]), { kind: 'wallet', currency: 2 })
  assert.deepEqual(shopProblems(s, lookup, exists), [])
  assert.deepEqual(
    s.rows.map((r) => lockEffect(s, r)),
    ['Không khóa', 'Khóa'],
  )
  assert.equal(priceEffect(s, s.rows[0], 'Lệnh bài Lôi Đài', 'Kim'), 'trả 5.000 Kim')
})

test('shops: sắp xếp gom theo tiền rồi giá; sort_price như server; thứ tự mặc định', () => {
  const s = drugs()
  const item = (id: number) => ({
    name: ['Bình máu', 'Bình nội', 'An thần'][id],
    level: [5, 1, 3][id],
  })
  const slots = (rows: { slot: number }[]) => rows.map((r) => r.slot)
  assert.deepEqual(slots(sortRows(s, 'price-asc', item)), [2, 0, 1, 6, 4])
  assert.deepEqual(slots(sortRows(s, 'price-desc', item)), [0, 1, 2, 4, 6])
  assert.deepEqual(slots(sortRows(s, 'name', item)), [2, 6, 0, 4, 1])
  assert.deepEqual(slots(sortRows(s, 'level', item)), [1, 2, 6, 0, 4])
  const defaults = drugs().rows
  s.rows = sortRows(s, 'price-asc', item)
  s.rows.push({ slot: 9, item: 1, price: 1 })
  assert.deepEqual(slots(sortRows(s, 'default', item, defaults)), [0, 1, 2, 4, 6, 9])
  s.rows = drugs().rows
  s.sort_price = true
  assert.deepEqual(slots(gameOrder(s)), [2, 0, 1, 6, 4])
  moveRow(s, 0, 2)
  assert.deepEqual(slots(s.rows), [1, 2, 0, 4, 6])
  assert.equal(nextSlot(s), 7)
  assert.equal(shortShopName('Nón Nam [Xu]', 'Xu'), 'Nón Nam')
  assert.equal(shortShopName('Cửa hàng [Kim]', 'Xu'), 'Cửa hàng [Kim]')
})
