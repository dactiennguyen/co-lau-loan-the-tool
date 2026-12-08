// Chạy: npm test (node --test). Không nằm trong bản build.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { ShopDef } from '@/types'
import { priceEffect, setPayItem, setWeek, shopProblems, weekEffect } from './shops.ts'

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
