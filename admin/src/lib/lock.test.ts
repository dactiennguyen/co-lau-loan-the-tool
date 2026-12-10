// Tỉ lệ khoá dùng chung (Cửa hàng, Mở hộp, Lật hình): bốn kiểu, câu ngắn, lỗi như server.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { LOCK_SCALE, lockMode, lockOf, lockProblem, lockText, luckyLock, luckyLockMode, setLockMode, setLockRate, setLuckyLockMode, rewardLocked, withLock } from './lock.ts'
import type { RewardItem } from '@/types'

test('bốn kiểu khoá đổi qua lại và giữ tỉ lệ ngẫu nhiên đang có', () => {
  const r: { lock_rate?: number } = {}
  assert.equal(lockMode(r), 'auto')
  assert.equal(lockOf(r, LOCK_SCALE), LOCK_SCALE, 'không đặt: theo mặc định truyền vào')
  setLockMode(r, 'free')
  assert.deepEqual([lockMode(r), r.lock_rate], ['free', 0])
  setLockMode(r, 'random')
  assert.deepEqual([lockMode(r), r.lock_rate], ['random', 5000])
  setLockRate(r, 2999.6)
  setLockMode(r, 'random')
  assert.equal(r.lock_rate, 3000, 'đã ngẫu nhiên thì giữ tỉ lệ')
  setLockMode(r, 'locked')
  assert.equal(r.lock_rate, LOCK_SCALE)
  setLockMode(r, 'auto')
  assert.equal('lock_rate' in r, false)
  setLockRate(r, 12_000)
  assert.equal(r.lock_rate, LOCK_SCALE, 'cắt ở 10 000')
})

test('câu ngắn và lỗi của tỉ lệ khoá', () => {
  assert.deepEqual([lockText(LOCK_SCALE), lockText(0), lockText(3000), lockText(1234)], ['Khóa', 'Không khóa', 'Khóa 30%', 'Khóa 12,34%'])
  assert.equal(lockProblem({}), null)
  assert.equal(lockProblem({ lock_rate: 10_001 }), 'lock_rate 0–10000')
  assert.equal(lockProblem({ lock_rate: 1.5 }), 'lock_rate 0–10000')
})

test('quà Lật hình: locked cũ, lock_rate thay locked, ba kiểu', () => {
  const p: { locked: boolean; lock_rate?: number } = { locked: true }
  assert.deepEqual([luckyLockMode(p), luckyLock(p)], ['locked', LOCK_SCALE])
  setLuckyLockMode(p, 'free')
  assert.deepEqual(p, { locked: false }, 'không khoá ghi vào locked, không thêm lock_rate')
  setLuckyLockMode(p, 'random')
  assert.deepEqual([luckyLockMode(p), luckyLock(p)], ['random', 5000])
  setLockRate(p, 3000)
  setLuckyLockMode(p, 'random')
  assert.equal(p.lock_rate, 3000, 'đã ngẫu nhiên thì giữ tỉ lệ')
  setLuckyLockMode(p, 'locked')
  assert.deepEqual(p, { locked: true })
  assert.equal(luckyLockMode({ locked: false, lock_rate: LOCK_SCALE }), 'locked', 'lock_rate thắng locked')
})

test('quà cấu hình: thiếu cờ là khoá, khoá ghi dạng ngắn như server', () => {
  const old: RewardItem = [6, 1]
  assert.equal(rewardLocked(old), true)
  const free = withLock(old, false)
  assert.deepEqual(free, [6, 1, false])
  assert.equal(rewardLocked(free), false)
  assert.deepEqual(withLock(free, true), [6, 1], 'về lại dạng ngắn')
  assert.equal(rewardLocked([6, 1, true]), true)
})
