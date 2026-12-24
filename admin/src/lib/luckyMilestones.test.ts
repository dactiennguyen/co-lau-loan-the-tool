// Thưởng mốc lượt lật (luckyMilestones.ts): trạng thái đợt, số ngày, kiểm như server, mã mới, giá trị quà. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { LuckyMilestone } from '@/types'
import {
  SPEND_KIND,
  TOPUP_KIND,
  eventDays,
  eventError,
  eventStatus,
  itemError,
  milestoneProblems,
  milestonesValue,
  needError,
  newMilestone,
  nextId,
  sortByNeed,
  unreachable,
} from './luckyMilestones.ts'

/** Giờ Việt Nam thành ms Unix. */
const vn = (iso: string) => Date.parse(`${iso}+07:00`)

const ms = (id: number, need: number, items = [{ item: 40, qty: 1_000, locked: true }]): LuckyMilestone => ({ id, need, items })

const rules = (patch: Partial<{ event_start: number; event_end: number; milestones: LuckyMilestone[]; daily_max: number }> = {}) => ({
  event_start: vn('2026-12-10T00:00:00'),
  event_end: vn('2026-12-17T00:00:00'),
  milestones: [ms(1, 20), ms(2, 50)],
  daily_max: 0,
  ...patch,
})

test('eventStatus: tắt khi không đặt đợt, đợt sai hay không có mốc; còn lại theo [start, end)', () => {
  const r = rules()
  assert.equal(eventStatus(rules({ event_start: 0, event_end: 0 }), r.event_start), 'off')
  assert.equal(eventStatus(rules({ event_end: r.event_start }), r.event_start), 'off')
  assert.equal(eventStatus(rules({ milestones: [] }), r.event_start), 'off')
  assert.equal(eventStatus(r, r.event_start - 1), 'upcoming')
  assert.equal(eventStatus(r, r.event_start), 'running')
  assert.equal(eventStatus(r, r.event_end - 1), 'running')
  assert.equal(eventStatus(r, r.event_end), 'ended')
})

test('eventDays: ngày lịch giờ Việt Nam, tính cả hai đầu, kết thúc đúng 00:00 không tính ngày đó', () => {
  assert.equal(eventDays(vn('2026-12-10T00:00:00'), vn('2026-12-17T00:00:00')), 7)
  assert.equal(eventDays(vn('2026-12-10T23:00:00'), vn('2026-12-11T01:00:00')), 2)
  assert.equal(eventDays(vn('2026-12-10T08:00:00'), vn('2026-12-10T09:00:00')), 1)
  assert.equal(eventDays(0, 0), 0)
  assert.equal(eventDays(5, 5), 0)
})

test('eventError: không đặt là hợp lệ; một đầu hay kết thúc không sau bắt đầu là lỗi', () => {
  assert.equal(eventError(0, 0), null)
  assert.equal(eventError(1_000, 2_000), null)
  assert.ok(eventError(1_000, 0))
  assert.ok(eventError(0, 2_000))
  assert.ok(eventError(2_000, 2_000))
  assert.ok(eventError(2_000, 1_000))
})

test('needError, itemError: biên và trùng', () => {
  const list = [ms(1, 20), ms(2, 20), ms(3, 0), ms(4, 1_000_000), ms(5, 1_000_001)]
  assert.equal(needError(list, 0), 'trùng mốc khác')
  assert.ok(needError(list, 2))
  assert.equal(needError(list, 3), null)
  assert.ok(needError(list, 4))
  const items = [
    { item: 40, qty: 1_000_000, locked: true },
    { item: 40, qty: 5, locked: false },
    { item: 405, qty: 999, locked: true },
    { item: 405, qty: 1, locked: false },
    { item: 405, qty: 2, locked: true },
    { item: 406, qty: 1_000, locked: true },
    { item: 40, qty: 0, locked: true },
    { item: 99_999, qty: 1, locked: true },
  ]
  const known = (id: number) => id !== 99_999
  assert.equal(itemError(items, 0, known), null)
  assert.equal(itemError(items, 1, known), 'khai trùng', 'tiền cùng mã là trùng dù khác khoá')
  assert.equal(itemError(items, 2, known), null)
  assert.equal(itemError(items, 3, known), null, 'món khác khoá không trùng')
  assert.equal(itemError(items, 4, known), 'khai trùng')
  assert.ok(itemError(items, 5, known), 'món tối đa 999')
  assert.ok(itemError(items, 6, known), 'số lượng ≥ 1')
  assert.equal(itemError(items, 7, known), 'món 99999 không có')
  assert.equal(itemError(items, 7), null, 'không truyền known thì không kiểm món có thật')
})

test('milestoneProblems: hợp lệ thì rỗng; mã trùng, mốc rỗng, quá 10 món, quá 20 mốc, đợt sai', () => {
  assert.deepEqual(milestoneProblems(rules()), [])
  assert.deepEqual(milestoneProblems(rules({ event_start: 0, event_end: 0 })), [])
  const bad = milestoneProblems(
    rules({
      event_end: 0,
      milestones: [ms(1, 20), ms(1, 30), ms(2, 40, []), ms(3, 50, Array.from({ length: 11 }, (_, i) => ({ item: 400 + i, qty: 1, locked: true })))],
    }),
  )
  assert.equal(bad.length, 4)
  assert.match(bad[0], /^Đợt sự kiện/)
  assert.match(bad[1], /mã 1 trùng/)
  assert.match(bad[2], /chưa có quà/)
  assert.match(bad[3], /tối đa 10 món/)
  const many = Array.from({ length: 21 }, (_, i) => ms(i + 1, i + 1))
  assert.deepEqual(milestoneProblems(rules({ milestones: many })), ['Tối đa 20 mốc'])
})

test('unreachable: chỉ khi có giới hạn ngày; mốc vượt số ngày × daily_max', () => {
  assert.equal(unreachable(rules()), null)
  const w = unreachable(rules({ daily_max: 5 }))
  assert.deepEqual(w && { most: w.most, days: w.days, ids: w.list.map((m) => m.id) }, { most: 35, days: 7, ids: [2] })
  assert.equal(unreachable(rules({ daily_max: 10 })), null)
  assert.equal(unreachable(rules({ daily_max: 1, event_start: 0, event_end: 0 })), null, 'đợt tắt thì không cảnh báo')
})

test('nextId, newMilestone, sortByNeed', () => {
  assert.equal(nextId([]), 1)
  assert.equal(nextId([ms(7, 5), ms(3, 50)]), 8)
  assert.equal(nextId([ms(1, 5)], 3), 4, 'mốc 2, 3 đã xoá: không lấy lại id 2 hay 3')
  assert.equal(nextId([ms(9, 5)], 3), 10)
  assert.equal(newMilestone([ms(1, 5)], 3).id, 4)
  assert.deepEqual(newMilestone([]), { id: 1, need: 10, items: [{ item: 40, qty: 1_000, locked: true }] })
  assert.deepEqual(newMilestone([ms(2, 40), ms(5, 25)]).need, 50)
  const list = [ms(3, 50), ms(1, 20), ms(2, 20)]
  assert.deepEqual(sortByNeed(list).map((m) => m.id), [1, 2, 3])
  assert.deepEqual(list.map((m) => m.id), [3, 1, 2], 'không đổi mảng gốc')
})

test('milestonesValue: cộng mốc đạt được, món chưa có giá tính 0 và đánh dấu ước', () => {
  const list = [ms(1, 20, [{ item: 40, qty: 1_000, locked: true }, { item: 405, qty: 2, locked: true }]), ms(2, 50, [{ item: 999, qty: 1, locked: true }])]
  const price = (id: number) => (id === 40 ? 1 : id === 405 ? 300 : null)
  assert.deepEqual(milestonesValue(list, 19, price), { xu: 0, rough: false, count: 0 })
  assert.deepEqual(milestonesValue(list, 20, price), { xu: 1_600, rough: false, count: 1 })
  assert.deepEqual(milestonesValue(list, 50, price), { xu: 1_600, rough: true, count: 2 })
})

test('SPEND_KIND: Mốc tiêu Kim báo lỗi theo Kim, tiền tới 100 triệu, mốc mới cách 100 Kim', () => {
  const big = [{ item: 40, qty: 5_000_000, locked: true }]
  assert.ok(itemError(big, 0))
  assert.equal(itemError(big, 0, undefined, SPEND_KIND), null)
  assert.ok(itemError([{ item: 40, qty: 100_000_001, locked: true }], 0, undefined, SPEND_KIND))
  assert.match(needError([ms(1, 0)], 0, SPEND_KIND) ?? '', /Kim$/)
  assert.match(milestoneProblems(rules({ milestones: [ms(1, 40, [])] }), undefined, SPEND_KIND).join(), /Mốc 40 Kim: chưa có quà/)
  assert.deepEqual([newMilestone([ms(3, 400)], 8, SPEND_KIND)].map((m) => [m.id, m.need]), [[9, 500]])
})

test('TOPUP_KIND: Mốc nạp tính theo đồng, mốc tới 1 tỉ, mốc mới cách 100.000 đ', () => {
  assert.equal(needError([ms(1, 1_000_000_000)], 0, TOPUP_KIND), null)
  assert.ok(needError([ms(1, 1_000_000_000)], 0, SPEND_KIND))
  assert.equal(needError([ms(1, 1_000_000_001)], 0, TOPUP_KIND), 'cần 1–1.000.000.000 đ')
  assert.equal(needError([ms(1, 500_000), ms(2, 500_000)], 1, TOPUP_KIND), 'trùng mốc khác')
  assert.ok(itemError([{ item: 40, qty: 100_000_001, locked: true }], 0, undefined, TOPUP_KIND))
  assert.match(milestoneProblems(rules({ milestones: [ms(1, 500_000, [])] }), undefined, TOPUP_KIND).join(), /Mốc 500\.000 đ: chưa có quà/)
  assert.deepEqual([newMilestone([ms(3, 500_000)], 3, TOPUP_KIND)].map((m) => [m.id, m.need]), [[4, 600_000]])
  assert.equal(newMilestone([ms(1, 1_000_000_000)], 1, TOPUP_KIND).need, 1_000_000_000)
})
