// Thanh vàng (goldBar.ts): kiểm bản nháp, số thỏi để đầy, đổi nhiều lần, ngày đầu kỳ. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { GoldBarRules } from '@/types/rules'
import { goldBarErrors, goldBarProblems, goldToFill, moneyKind, periodStart, settle, tierTag } from './goldBar.ts'

const rules = (patch: Partial<GoldBarRules> = {}): GoldBarRules => ({
  points_per_gold: 2,
  cap: 10_000,
  period: 'week',
  first: { currency: 2, amount: 10 },
  next: { currency: 0, amount: 10_000 },
  via_mail: true,
  ...patch,
})

/** Giờ Việt Nam thành ms Unix. */
const vn = (iso: string) => Date.parse(`${iso}+07:00`)

test('goldBarErrors: mặc định và các số ở biên đều đúng', () => {
  assert.deepEqual(goldBarErrors(rules()), {})
  assert.deepEqual(goldBarErrors(rules({ points_per_gold: 0, cap: 100, first: { currency: 0, amount: 1 } })), {})
  assert.deepEqual(
    goldBarErrors(rules({ points_per_gold: 1_000, cap: 1_000_000_000, period: 'month', next: { currency: 1, amount: 1_000_000_000 } })),
    {},
  )
})

test('goldBarErrors: ngoài giới hạn, số lẻ, loại tiền lạ, kỳ lạ', () => {
  assert.deepEqual(Object.keys(goldBarErrors(rules({ points_per_gold: 1_001 }))), ['points_per_gold'])
  assert.deepEqual(Object.keys(goldBarErrors(rules({ points_per_gold: -1 }))), ['points_per_gold'])
  assert.deepEqual(Object.keys(goldBarErrors(rules({ points_per_gold: 1.5 }))), ['points_per_gold'])
  assert.deepEqual(Object.keys(goldBarErrors(rules({ cap: 99 }))), ['cap'])
  assert.deepEqual(Object.keys(goldBarErrors(rules({ cap: 1_000_000_001 }))), ['cap'])
  assert.deepEqual(Object.keys(goldBarErrors(rules({ period: 'day' as never }))), ['period'])
  assert.deepEqual(Object.keys(goldBarErrors(rules({ first: { currency: 2, amount: 0 } }))), ['first'])
  assert.deepEqual(Object.keys(goldBarErrors(rules({ next: { currency: 3 as never, amount: 5 } }))), ['next'])
  assert.deepEqual(Object.keys(goldBarErrors(rules({ next: { currency: 0, amount: 1_000_000_001 } }))), ['next'])
})

test('goldBarProblems: mỗi lỗi một dòng có tên khoá và tên ô', () => {
  assert.deepEqual(goldBarProblems(rules()), [])
  assert.deepEqual(goldBarProblems(rules({ cap: 50, first: { currency: 2, amount: 0 } })), [
    'gold_bar: cap: Số nguyên 100–1.000.000.000',
    'gold_bar: first: Số nguyên 1–1.000.000.000',
  ])
})

test('goldToFill: làm tròn lên, 0 điểm mỗi thỏi thì không bao giờ đầy', () => {
  assert.equal(goldToFill(rules()), 5_000)
  assert.equal(goldToFill(rules({ points_per_gold: 3, cap: 100 })), 34)
  assert.equal(goldToFill(rules({ points_per_gold: 1_000, cap: 100 })), 1)
  assert.equal(goldToFill(rules({ points_per_gold: 0 })), null)
})

test('settle: đổi tiếp khi còn đủ mức đầy, phần dư giữ lại', () => {
  assert.deepEqual(settle(9_999, 10_000), { times: 0, left: 9_999 })
  assert.deepEqual(settle(10_000, 10_000), { times: 1, left: 0 })
  assert.deepEqual(settle(25_300, 10_000), { times: 2, left: 5_300 })
  assert.deepEqual(settle(0, 10_000), { times: 0, left: 0 })
  assert.deepEqual(settle(500, 0), { times: 0, left: 500 })
})

test('periodStart: tuần bắt đầu thứ Hai, tháng bắt đầu ngày 1, theo giờ Việt Nam', () => {
  // 09/12/2026 là thứ Tư.
  assert.equal(periodStart('week', vn('2026-12-09T15:30:00')), '2026-12-07')
  assert.equal(periodStart('month', vn('2026-12-09T15:30:00')), '2026-12-01')
  // Đúng 00:00 thứ Hai là kỳ mới; một giây trước còn kỳ cũ.
  assert.equal(periodStart('week', vn('2026-12-07T00:00:00')), '2026-12-07')
  assert.equal(periodStart('week', vn('2026-12-06T23:59:59')), '2026-11-30')
  // Chủ nhật thuộc tuần bắt đầu từ thứ Hai trước đó.
  assert.equal(periodStart('week', vn('2026-12-13T12:00:00')), '2026-12-07')
  // 00:30 ngày 1 giờ Việt Nam còn là ngày cuối tháng trước theo UTC.
  assert.equal(periodStart('month', vn('2027-01-01T00:30:00')), '2027-01-01')
  assert.equal(periodStart('month', vn('2026-12-31T23:59:59')), '2026-12-01')
  // Tuần vắt qua năm.
  assert.equal(periodStart('week', vn('2027-01-01T08:00:00')), '2026-12-28')
})

test('tierTag, moneyKind: giá trị lạ không làm vỡ bảng', () => {
  assert.deepEqual(tierTag('first'), { label: 'Lần đầu', color: 'gold' })
  assert.deepEqual(tierTag('next'), { label: 'Lần sau', color: 'default' })
  assert.deepEqual(tierTag('bonus'), { label: 'bonus', color: 'default' })
  assert.deepEqual([0, 1, 2].map(moneyKind), ['xu', 'xuKhoa', 'luong'])
  assert.equal(moneyKind(7), undefined)
})
