import { test } from 'node:test'
import assert from 'node:assert/strict'
import { climbFrom, climbSteps, craftPerSuccess, eventChance, inclusion, oneIn } from './odds.ts'

const near = (a: number, b: number) => assert.ok(Math.abs(a - b) < 1e-9, `${a} ≈ ${b}`)

test('oneIn: chỉ khi hiếm, làm tròn theo cỡ', () => {
  assert.equal(oneIn(0.039), '1 trong 26')
  assert.equal(oneIn(0.4), '1 trong 2,5')
  assert.equal(oneIn(0.5), null)
  assert.equal(oneIn(0), null)
})

test('eventChance: nhân, chặn 100%, bỏ qua dòng Xu khóa', () => {
  near(eventChance(0.039, 200, false), 0.078)
  assert.equal(eventChance(0.6, 200, false), 1)
  assert.equal(eventChance(0.6, 200, true), 0.6)
  assert.equal(eventChance(0.6, 100, false), 0.6)
})

test('inclusion: bốc 1 lần = phần trọng số; bốc hết = 100%; trọng số 0 không ra', () => {
  const one = inclusion([1, 3], 1)!
  near(one[0], 0.25)
  near(one[1], 0.75)
  inclusion([5, 2, 9], 3)!.forEach((p) => near(p, 1))
  const two = inclusion([1, 1, 2], 2)!
  // Dòng 3 (nặng 2): ra ở lần 1 với 1/2, hay lần 2 sau dòng 1 hoặc 2 (1/4 × 2/3 mỗi nhánh).
  near(two[2], 0.5 + 2 * (0.25 * (2 / 3)))
  near(two[0] + two[1] + two[2], 2)
  assert.equal(inclusion([0, 1], 2)![0], 0)
})

test('climbSteps: không tụt cấp = 1/r; tụt về bước trước thì cộng thêm', () => {
  // +0→+1 50%, giữ nguyên khi hỏng: 2 lần.
  const x = climbSteps([
    { rate: 0.5, fail: 0, cost: [1] },
    { rate: 0.5, fail: 0, cost: [1] },
  ])
  near(x[0]![0], 2)
  // +1→+2 hỏng về +0: X1 = (1 + 0,5 × X0) / 0,5 = 4.
  near(x[1]![0], 4)
  assert.deepEqual(climbFrom([{ rate: 0.5, fail: 0, cost: [1] }, { rate: 0.5, fail: 0, cost: [1] }], 0).map((v) => v![0]), [2, 6])
  assert.equal(climbSteps([{ rate: 0, fail: 0, cost: [1] }])[0], null)
  assert.equal(climbFrom([{ rate: 0, fail: 0, cost: [1] }, { rate: 1, fail: 1, cost: [1] }], 0)[1], null)
})

test('craftPerSuccess: 50% mất cả nguyên liệu thì gấp đôi; fail_lose chỉ mất phần đó', () => {
  const a = craftPerSuccess(50, [[9, 2]], [], 100)!
  near(a.tries, 2)
  near(a.fee, 200)
  assert.deepEqual(a.items, [[9, 4]])
  const b = craftPerSuccess(50, [[9, 2], [10, 1]], [[10, 1]], 0)!
  assert.deepEqual(b.items, [[9, 2], [10, 2]])
  assert.equal(craftPerSuccess(0, [], [], 0), null)
})
