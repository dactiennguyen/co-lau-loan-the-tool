import assert from 'node:assert/strict'
import { test } from 'node:test'
import { lookChanges, PROFILE_DEFAULT, PROFILE_PRICE_MAX, priceText, profileProblems } from './profile.ts'

test('profile: mặc định hợp lệ, 100 và 50 Kim', () => {
  assert.deepEqual(profileProblems(PROFILE_DEFAULT), [])
  assert.equal(priceText(PROFILE_DEFAULT.rename_price, PROFILE_DEFAULT.rename_currency), '100 Kim')
  assert.equal(priceText(0, 0), 'miễn phí')
  assert.equal(priceText(2_000_000, 0), '2.000.000 Xu')
})

test('profile: giá quá trần, số lẻ và loại tiền lạ là lỗi như server', () => {
  const bad = { ...PROFILE_DEFAULT, rename_price: PROFILE_PRICE_MAX + 1, look_price: 1.5, look_currency: 3 as 0 }
  assert.deepEqual(profileProblems(bad), [
    `profile: rename_price tối đa ${PROFILE_PRICE_MAX}`,
    `profile: look_price tối đa ${PROFILE_PRICE_MAX}`,
    'profile: look_currency phải là 0 (Xu), 1 (Xu khóa) hay 2 (Kim)',
  ])
})

test('profile: dòng Nhật ký ngoại hình chỉ kể hàng đã đổi', () => {
  assert.deepEqual(lookChanges([0, 0, 0, 0, 0, 1], [0, 2, 0, 0, 3, 1]), ['Khuôn mặt Kiểu 1 → Kiểu 3', 'Màu tóc Đen → Đỏ'])
  assert.deepEqual(lookChanges([1, 4, 2, 4, 14, 2], [1, 4, 2, 1, 14, 2]), ['Màu da Đỏ → Trắng'])
})
