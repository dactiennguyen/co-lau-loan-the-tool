// Khoảng thời gian và nhãn của tab Thu nhập (earnings.ts): `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { bucketLabel, isHourly, quickRange, rangeProblem, vnMidnight } from './earnings.ts'

const H = 3_600_000
const DAY = 24 * H
// 15:00 ngày 11/12/2026 giờ Việt Nam = 08:00 UTC.
const NOW = Date.UTC(2026, 11, 11, 8, 0)
const MIDNIGHT = Date.UTC(2026, 11, 10, 17, 0)

test('vnMidnight: nửa đêm giờ Việt Nam là 17:00 UTC hôm trước', () => {
  assert.equal(vnMidnight(NOW), MIDNIGHT)
  assert.equal(vnMidnight(MIDNIGHT), MIDNIGHT)
  assert.equal(vnMidnight(MIDNIGHT - 1), MIDNIGHT - DAY)
  // 23:30 UTC đã là 06:30 sáng hôm sau ở Việt Nam.
  assert.equal(vnMidnight(Date.UTC(2026, 11, 11, 23, 30)), MIDNIGHT + DAY)
})

test('quickRange: hôm nay, hôm qua, 7 và 30 ngày kết thúc hết hôm nay', () => {
  assert.deepEqual(quickRange('today', NOW), { from: MIDNIGHT, to: MIDNIGHT + DAY })
  assert.deepEqual(quickRange('yesterday', NOW), { from: MIDNIGHT - DAY, to: MIDNIGHT })
  assert.deepEqual(quickRange('d7', NOW), { from: MIDNIGHT - 6 * DAY, to: MIDNIGHT + DAY })
  const r = quickRange('d30', NOW)
  assert.equal((r.to - r.from) / DAY, 30)
})

test('isHourly: tới đúng 2 ngày theo giờ, dài hơn theo ngày', () => {
  assert.equal(isHourly(0, DAY), true)
  assert.equal(isHourly(0, 2 * DAY), true)
  assert.equal(isHourly(0, 2 * DAY + 1), false)
})

test('rangeProblem: như server', () => {
  assert.equal(rangeProblem(MIDNIGHT, MIDNIGHT + DAY, NOW, 60), null)
  assert.match(rangeProblem(NOW, NOW, NOW, 60) ?? '', /trước/)
  assert.match(rangeProblem(NOW - DAY, NOW + 60 * DAY, NOW, 60) ?? '', /60 ngày/)
  assert.match(rangeProblem(NOW - 61 * DAY, NOW - 60 * DAY, NOW, 60) ?? '', /giữ 60 ngày/)
  assert.equal(rangeProblem(NOW - 60 * DAY, NOW, NOW, 60), null)
})

test('bucketLabel: ngày và giờ', () => {
  assert.equal(bucketLabel('2026-12-11'), '11/12/2026')
  assert.equal(bucketLabel('2026-12-11 07:00'), '07:00 11/12')
  assert.equal(bucketLabel('khác'), 'khác')
})
