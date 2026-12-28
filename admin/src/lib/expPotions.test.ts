// Bình Kinh Nghiệm (expPotions.ts): lỗi như server, số cấp một bình đủ. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { EXP_POTIONS_DEFAULT, EXP_POTION_MAX, expPotionsProblems, levelsFrom } from './expPotions.ts'

test('mặc định hợp lệ', () => {
  assert.deepEqual(expPotionsProblems(EXP_POTIONS_DEFAULT, EXP_POTIONS_DEFAULT), [])
})

test('lỗi như server', () => {
  assert.deepEqual(expPotionsProblems([{ id: 7, exp: 5 }], EXP_POTIONS_DEFAULT), ['exp_potions: món 7 không phải Bình Kinh Nghiệm (không thêm được bình)'])
  assert.deepEqual(expPotionsProblems([{ id: 919, exp: 0 }], EXP_POTIONS_DEFAULT), [`exp_potions: bình 919 cần 1–${EXP_POTION_MAX} EXP`])
  assert.deepEqual(expPotionsProblems([{ id: 919, exp: EXP_POTION_MAX + 1 }], EXP_POTIONS_DEFAULT), [`exp_potions: bình 919 cần 1–${EXP_POTION_MAX} EXP`])
  assert.deepEqual(
    expPotionsProblems(
      [
        { id: 919, exp: 5 },
        { id: 919, exp: 6 },
      ],
      EXP_POTIONS_DEFAULT,
    ),
    ['exp_potions: bình 919 có hơn một dòng'],
  )
})

test('số cấp một bình đủ', () => {
  const table = [0, 55, 110, 165]
  assert.equal(levelsFrom(table, 1, 54), 0)
  assert.equal(levelsFrom(table, 1, 165), 2, 'cấp 1 → 3')
  assert.equal(levelsFrom(table, 1, 10_000), 2, 'dừng ở cấp tối đa 3')
  assert.equal(levelsFrom(table, 2, 109), 0)
  assert.equal(levelsFrom(table, 3, 10_000), 0, 'cấp tối đa không lên thêm')
})
