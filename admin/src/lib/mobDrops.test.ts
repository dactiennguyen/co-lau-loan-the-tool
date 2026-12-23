// Chạy: npm test (node --test). Không nằm trong bản build.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { dropsOf, entryOf, isMoney, noneOf, onlyMoney } from './mobDrops.ts'

const row = { item: 5, qty: 1, chance: 0.5 }

test('mobDrops: đọc cả danh sách (dạng cũ) và {drops, none}', () => {
  assert.equal(dropsOf(undefined), undefined)
  assert.deepEqual(dropsOf([row]), [row])
  assert.deepEqual(dropsOf({ drops: [row], none: 0.2 }), [row])
  assert.equal(noneOf([row]), 0)
  assert.equal(noneOf({ drops: [], none: 0.2 }), 0.2)
  assert.equal(noneOf(undefined), 0)
})

test('mobDrops: none = 0 ghi thành danh sách như server, khác 0 thành {drops, none}', () => {
  assert.deepEqual(entryOf([row], 0), [row])
  assert.deepEqual(entryOf([row], 0.25), { drops: [row], none: 0.25 })
})

test('mobDrops: tiền không có % không khóa', () => {
  assert.ok(isMoney(40) && isMoney(42))
  assert.ok(!isMoney(41) && !isMoney(43) && !isMoney(1))
  assert.ok(onlyMoney([42, 40]))
  assert.ok(!onlyMoney([40, 5]))
  assert.ok(!onlyMoney([]))
})
