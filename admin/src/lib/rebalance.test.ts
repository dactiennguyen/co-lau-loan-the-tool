// Chạy: npm test (node --test, Node tự bỏ kiểu TypeScript). Không nằm trong bản build (tsconfig.app.json loại *.test.ts).
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { SHARE_TOTAL, addRow, removeRow, setShare, shares } from './rebalance.ts'
import { fold, matchesFolded } from './text.ts'

const sum = (a: number[]) => a.reduce((x, y) => x + y, 0)

test('shares: % theo trọng số, tổng 0 thì chia đều', () => {
  assert.deepEqual(shares([1, 3]), [25, 75])
  assert.deepEqual(shares([0, 0]), [50, 50])
  assert.deepEqual(shares([]), [])
})

test('setShare: sửa một dòng, các dòng khác co giãn theo tỉ lệ, tổng 100%', () => {
  const w = setShare([300, 150, 50], 0, 40, [false, false, false])
  assert.equal(sum(w), SHARE_TOTAL)
  assert.equal(w[0], 4000)
  // 150:50 giữ tỉ lệ 3:1 trên 60% còn lại.
  assert.deepEqual(w.slice(1), [4500, 1500])
})

test('setShare: dòng ghim giữ nguyên', () => {
  const w = setShare([2500, 2500, 2500, 2500], 1, 50, [true, false, false, false])
  assert.deepEqual(w, [2500, 5000, 1250, 1250])
})

test('setShare: chặn ở chỗ trống, mỗi dòng ít nhất min', () => {
  const w = setShare([5000, 3000, 2000], 2, 99.99, [true, false, false])
  assert.equal(sum(w), SHARE_TOTAL)
  assert.equal(w[0], 5000)
  assert.equal(w[1], 1)
  assert.equal(w[2], 4999)
  const z = setShare([5000, 5000], 0, 100, [false, false], 0)
  assert.deepEqual(z, [10000, 0])
})

test('setShare: không còn dòng để co giãn thì giữ nguyên', () => {
  assert.deepEqual(setShare([1, 2, 3], 0, 10, [false, true, true]), [1, 2, 3])
  assert.deepEqual(setShare([7], 0, 10, [false]), [SHARE_TOTAL])
})

test('setShare: làm tròn lẻ vẫn tổng đúng 10 000', () => {
  const w = setShare([1, 1, 1, 1, 1, 1, 1], 3, 33.33, [false, false, false, false, false, false, false])
  assert.equal(sum(w), SHARE_TOTAL)
  assert.equal(w[3], 3333)
  assert.ok(w.every((x) => x >= 1))
})

test('addRow: dòng mới lấy phần từ các dòng không ghim', () => {
  const w = addRow([5000, 5000], [true, false])
  assert.equal(sum(w), SHARE_TOTAL)
  assert.equal(w[0], 5000)
  assert.equal(w[2], 3333)
  assert.equal(w[1], 1667)
  assert.deepEqual(addRow([], []), [SHARE_TOTAL])
  assert.deepEqual(addRow([1, 1], [false, false], 1, 10), [4500, 4500, 1000])
})

test('removeRow: phần của dòng bỏ chia lại cho các dòng không ghim', () => {
  const w = removeRow([2000, 3000, 1000, 4000], 1, [false, false, true, false])
  assert.deepEqual(w, [3000, 1000, 6000])
  assert.deepEqual(removeRow([5000, 5000], 0, [false, true]), [SHARE_TOTAL])
  assert.deepEqual(removeRow([9], 0, [false]), [])
})

test('fold: bỏ dấu tiếng Việt, đ, hoa thường', () => {
  assert.equal(fold('Áo Giáp Đồng'), 'ao giap dong')
  assert.ok(matchesFolded('Áo Giáp Đồng', 'giap ao'))
  assert.ok(matchesFolded('Đá Kim Thạch', 'da'))
  assert.ok(!matchesFolded('Nhẫn', 'ao'))
})
