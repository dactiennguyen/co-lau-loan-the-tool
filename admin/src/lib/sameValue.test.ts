import assert from 'node:assert/strict'
import { test } from 'node:test'
import { sameValue } from './sameValue.ts'

test('sameValue: bỏ ô rồi nhập lại đúng số cũ là không đổi', () => {
  const saved = { spawn: 622, loot_min: 5000, zones: [0, 1], roam: 'A' }
  const draft: Partial<typeof saved> = structuredClone(saved)
  delete draft.loot_min
  assert.equal(sameValue(saved, draft), false)
  draft.loot_min = 5000
  assert.notEqual(JSON.stringify(saved), JSON.stringify(draft))
  assert.equal(sameValue(saved, draft), true)
  assert.equal(sameValue([{ a: { x: 1, y: 2 } }], [{ a: { y: 2, x: 1 } }]), true)
})

test('sameValue: khác số, khác thứ tự mảng, thiếu ô vẫn là khác', () => {
  assert.equal(sameValue({ a: 1 }, { a: 2 }), false)
  assert.equal(sameValue([1, 2], [2, 1]), false)
  assert.equal(sameValue({ a: null }, {}), false)
  assert.equal(sameValue({ a: undefined }, {}), true)
  assert.equal(sameValue(undefined, { a: 1 }), false)
})
