import assert from 'node:assert/strict'
import { test } from 'node:test'
import { termKeepsLock, termOf, termText } from './term.ts'

test('hạn dùng cải trang: một số của server ra bốn trạng thái', () => {
  const time = (ms: number) => `t${ms}`
  assert.deepEqual(termOf(undefined), { kind: 'forever' })
  assert.equal(termText(0, time), null)
  assert.equal(termText(-1, time), 'Hết hạn')
  assert.equal(termText(7, time), '7 ngày')
  assert.equal(termText(65_535, time), '65535 ngày')
  assert.equal(termText(1_800_000_000_000, time), 'tới t1800000000000')
})

test('chỉ cải trang đang đếm hạn hay đã hết hạn là không mở khoá được', () => {
  assert.deepEqual([undefined, 0, 7, 1_800_000_000_000, -1].map(termKeepsLock), [false, false, false, true, true])
})
