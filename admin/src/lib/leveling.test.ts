// Xem trước ô Cộng EXP của form Sửa người chơi (leveling.ts): `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { previewLevel } from './leveling.ts'

// Cấp tối đa 5: thanh EXP cấp 1–5 là 100, 200, 300, 400, 500.
const lv = { expToNext: [100, 200, 300, 400, 500], pointsPerLevel: 4, skillPointsPerLevel: 1 }

test('cộng EXP: lên nhiều cấp, dư ở lại, cộng điểm mỗi cấp', () => {
  const p = previewLevel(lv, { level: 1, exp: 50 }, undefined, 50 + 200 + 7)
  assert.deepEqual(p, { level: 3, exp: 7, expToNext: 300, points: 8, skillPoints: 2, capped: false })
})

test('chưa đủ thanh thì giữ cấp', () => {
  const p = previewLevel(lv, { level: 2, exp: 10 }, undefined, 20)
  assert.equal(p.level, 2)
  assert.equal(p.exp, 30)
  assert.equal(p.points, 0)
})

test('đổi cấp trước (EXP về 0) rồi mới cộng EXP', () => {
  const p = previewLevel(lv, { level: 1, exp: 90 }, 2, 250)
  assert.deepEqual(p, { level: 3, exp: 50, expToNext: 300, points: 8, skillPoints: 2, capped: false })
})

test('hạ cấp không cộng điểm', () => {
  const p = previewLevel(lv, { level: 4, exp: 10 }, 2, undefined)
  assert.deepEqual(p, { level: 2, exp: 0, expToNext: 200, points: 0, skillPoints: 0, capped: false })
})

test('chạm cấp tối đa: dừng, EXP không vượt thanh', () => {
  const p = previewLevel(lv, { level: 4, exp: 0 }, undefined, 10_000)
  assert.deepEqual(p, { level: 5, exp: 500, expToNext: 500, points: 4, skillPoints: 1, capped: true })
})
