import assert from 'node:assert/strict'
import { test } from 'node:test'
import { activityItemErrors, activityItemsProblems, itemButton, itemExchanged, itemHelpLine, newItemRow } from './activityItems.ts'

const stone = { item: 415, qty: 5, locked: true, points: 50, weekly: 1, slots: 500 }
const stackOf = (id: number) => (id === 415 || id === 416 ? 999 : id === 1 ? 1 : undefined)

test('dòng mặc định hợp lệ', () => {
  assert.deepEqual(activityItemErrors([stone], 100, stackOf), [{}])
  assert.deepEqual(activityItemsProblems([stone], 100, stackOf), [])
})

test('lỗi từng ô như server', () => {
  const rows = [
    { ...stone, item: 999_999 },
    { ...stone, qty: 0, points: 0, weekly: 0, slots: 0 },
    { ...stone, qty: 1000, points: 101, xu: 1_000_000_000_001, weekly: 1001, slots: 1_000_001 },
    { ...stone, item: 1, qty: 2 },
  ]
  const e = activityItemErrors(rows, 100, stackOf)
  assert.deepEqual(e[0], { item: 'Món không có' })
  assert.deepEqual(Object.keys(e[1]).sort(), ['points', 'qty', 'slots', 'weekly'])
  assert.equal(e[2].item, 'Trùng món với dòng trên')
  assert.equal(e[2].points, '1–100 (trần điểm tuần)')
  assert.equal(e[2].xu, '0–1.000.000.000.000')
  assert.equal(e[1].xu, undefined, 'thiếu xu là 0, hợp lệ')
  assert.equal(e[3].qty, '1–1', 'món không xếp chồng chỉ 1')
  assert.deepEqual(activityItemsProblems(rows.slice(0, 3), 100, stackOf), [
    'activity: items[0] (món 999999): món không có',
    'activity: items[1] (món 415): qty cần 1–999',
    'activity: items[1] (món 415): points cần 1–100 (need)',
    'activity: items[1] (món 415): weekly cần 1–1000',
    'activity: items[1] (món 415): slots cần 1–1000000',
    'activity: items[2] (món 415): trùng món với dòng trước',
    'activity: items[2] (món 415): qty cần 1–999',
    'activity: items[2] (món 415): points cần 1–100 (need)',
    'activity: items[2] (món 415): xu cần 0–1000000000000',
    'activity: items[2] (món 415): weekly cần 1–1000',
    'activity: items[2] (món 415): slots cần 1–1000000',
  ])
  const many = Array.from({ length: 21 }, (_, i) => ({ ...stone, item: 415 + (i % 2) }))
  assert.equal(activityItemsProblems(many, 100, stackOf)[0], 'activity: items tối đa 20 dòng')
})

test('chữ nút và Cách tính điểm như i18n của server', () => {
  assert.equal(itemButton(stone, 'Đá cấp 5'), 'Đổi 5 Đá cấp 5 (50 điểm)')
  assert.equal(itemHelpLine({ ...stone, slots: 1000 }, 'Đá cấp 5'), '5 Đá cấp 5 giá 50 điểm (mỗi người 1 lần / tuần; cả server 1.000 suất / tuần)')
  const paid = { ...stone, xu: 10_000 }
  assert.equal(itemButton(paid, 'Đá cấp 5'), 'Đổi 5 Đá cấp 5 (50 điểm + 10.000 Xu)')
  assert.equal(itemHelpLine(paid, 'Đá cấp 5'), '5 Đá cấp 5 giá 50 điểm + 10.000 Xu (mỗi người 1 lần / tuần; cả server 500 suất / tuần)')
  assert.equal(itemExchanged(stone, 'Đá cấp 5', 50), 'Bạn vừa đổi 50 điểm lấy 5 Đá cấp 5. Điểm còn để đổi: 50')
  assert.equal(itemExchanged(paid, 'Đá cấp 5', 50), 'Bạn vừa đổi 50 điểm + 10.000 Xu lấy 5 Đá cấp 5. Điểm còn để đổi: 50')
  assert.deepEqual(newItemRow(30), { item: 0, qty: 1, locked: true, points: 30, weekly: 1, slots: 500 })
})
