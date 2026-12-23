// Sổ danh hiệu ở form Sửa người chơi và tab Sổ danh hiệu (titleBook.ts): `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { timeLeft, titleChanges, wornAfterRemove } from './titleBook.ts'

const DAY = 86_400_000
const book = [
  { title: 723, until: 7 * DAY },
  { title: 726, until: 30 * DAY },
]

test('không đổi gì thì không gửi trường nào', () => {
  assert.deepEqual(titleChanges(book, 726, [...book], 726), {})
})

test('đổi hạn một dòng: chỉ dòng đó vào grantTitles', () => {
  const after = [book[0], { title: 726, until: 31 * DAY }]
  assert.deepEqual(titleChanges(book, 726, after, 726), { grantTitles: [{ title: 726, until: 31 * DAY }] })
})

test('thêm một danh hiệu rồi đeo luôn', () => {
  const after = [...book, { title: 724, until: 3 * DAY }]
  assert.deepEqual(titleChanges(book, 726, after, 724), { grantTitles: [{ title: 724, until: 3 * DAY }], title: 724 })
})

test('bỏ danh hiệu đang đeo: removeTitles và title 0', () => {
  assert.deepEqual(titleChanges(book, 726, [book[0]], 0), { removeTitles: [726], title: 0 })
})

test('tháo: sổ giữ nguyên, chỉ gửi title 0', () => {
  assert.deepEqual(titleChanges(book, 726, [...book], 0), { title: 0 })
})

test('đổi danh hiệu đang đeo sang dòng khác của sổ: chỉ gửi title', () => {
  assert.deepEqual(titleChanges(book, 726, [...book], 723), { title: 723 })
})

test('sổ rỗng thêm một dòng không đeo', () => {
  assert.deepEqual(titleChanges([], 0, [{ title: 725, until: DAY }], 0), { grantTitles: [{ title: 725, until: DAY }] })
})

test('còn lại: hai đơn vị lớn nhất theo giờ máy chủ', () => {
  const now = 1_000 * DAY
  assert.equal(timeLeft(now + 12 * DAY + 3 * 3_600_000 + 5, now), '12 ngày 3 giờ')
  assert.equal(timeLeft(now + 2 * DAY, now), '2 ngày')
  assert.equal(timeLeft(now + 5 * 3_600_000 + 20 * 60_000, now), '5 giờ 20 phút')
  assert.equal(timeLeft(now + 3 * 3_600_000, now), '3 giờ')
  assert.equal(timeLeft(now + 8 * 60_000 + 59_000, now), '8 phút')
  assert.equal(timeLeft(now + 30_000, now), 'Dưới 1 phút')
  assert.equal(timeLeft(now, now), 'Hết hạn')
  assert.equal(timeLeft(now - 1, now), 'Hết hạn')
})

test('bỏ dòng đang đeo thì tháo, bỏ dòng khác thì giữ', () => {
  assert.equal(wornAfterRemove(book, 1, 726), 0)
  assert.equal(wornAfterRemove(book, 0, 726), 726)
  assert.equal(wornAfterRemove(book, 0, 0), 0)
})

test('thêm nhầm một dòng trùng danh hiệu đang đeo rồi bỏ: vẫn đeo', () => {
  const twice = [...book, { title: 726 }]
  assert.equal(wornAfterRemove(twice, 2, 726), 726)
  assert.equal(wornAfterRemove(twice, 1, 726), 726)
  // Dòng mới chưa chọn danh hiệu.
  assert.equal(wornAfterRemove([...book, {}], 2, 726), 726)
})

test('đổi danh hiệu của một dòng tại chỗ: bỏ danh hiệu cũ, cấp danh hiệu mới', () => {
  assert.deepEqual(titleChanges(book, 726, [{ title: 725, until: 7 * DAY }, book[1]], 726), {
    removeTitles: [723],
    grantTitles: [{ title: 725, until: 7 * DAY }],
  })
})
