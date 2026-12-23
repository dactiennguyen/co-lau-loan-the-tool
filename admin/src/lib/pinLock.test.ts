import assert from 'node:assert/strict'
import { test } from 'node:test'
import { autoLockText, pinLockHoursError, pinLockState, pinLockProblems } from './pinLock.ts'

test('số giờ mở khoá: số nguyên 1–168', () => {
  for (const open_hours of [1, 8, 168]) assert.equal(pinLockHoursError({ open_hours }), undefined)
  for (const open_hours of [0, 169, 1.5]) assert.equal(pinLockProblems({ open_hours }).length, 1)
})

test('trạng thái khoá đồ theo giờ', () => {
  const lock = { autoMinutes: 480, openUntil: 100, fails: 0, blockedUntil: 0 }
  assert.deepEqual(pinLockState(lock, 99), { open: true, blocked: false })
  assert.deepEqual(pinLockState(lock, 100), { open: false, blocked: false })
  const wrong = { ...lock, fails: 5, blockedUntil: 200 }
  assert.deepEqual(pinLockState(wrong, 99), { open: true, blocked: true })
  assert.deepEqual(pinLockState(wrong, 199), { open: false, blocked: true })
  assert.deepEqual(pinLockState(wrong, 200), { open: false, blocked: false })
})

test('lời giờ tự khoá', () => {
  assert.equal(autoLockText(0), 'không tự khoá')
  assert.equal(autoLockText(90), 'tự khoá sau 90 phút')
  assert.equal(autoLockText(480), 'tự khoá sau 8 giờ')
})
