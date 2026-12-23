// Lúc bắt đầu, kết thúc của mã quà tặng (giftTime.ts): khớp luật server (core::giftcode). Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { endMs, endText, giftTimeBad, giftTimeState, startMs, startText } from './giftTime.ts'

const vn = (iso: string) => Date.parse(`${iso}+07:00`)

test('có giờ: từ đúng phút bắt đầu tới ngay trước phút kết thúc', () => {
  const t = { from: '2026-12-14 20:00', until: '2026-12-14 22:30' }
  assert.equal(startMs(t), vn('2026-12-14T20:00:00'))
  assert.equal(giftTimeState(t, vn('2026-12-14T19:59:59')), 'upcoming')
  assert.equal(giftTimeState(t, vn('2026-12-14T20:00:00')), 'running')
  assert.equal(giftTimeState(t, vn('2026-12-14T22:29:59')), 'running')
  assert.equal(giftTimeState(t, vn('2026-12-14T22:30:00')), 'ended')
})

test('mã cũ chỉ có ngày: từ 00:00 ngày đầu tới hết ngày cuối', () => {
  const t = { from: '2026-12-14', until: '2026-12-14' }
  assert.equal(endMs(t), vn('2026-12-15T00:00:00'))
  assert.equal(giftTimeState(t, vn('2026-12-14T00:00:00')), 'running')
  assert.equal(giftTimeState(t, vn('2026-12-14T23:59:59')), 'running')
  assert.equal(giftTimeState(t, vn('2026-12-15T00:00:00')), 'ended')
  assert.ok(!giftTimeBad(t))
})

test('không có kết thúc là vĩnh viễn, không có bắt đầu là dùng được ngay', () => {
  assert.equal(giftTimeState({}, vn('2099-01-01T00:00:00')), 'running')
  assert.equal(giftTimeState({ from: null, until: null }, 0), 'running')
  assert.equal(giftTimeState({ from: '2026-12-14 20:00' }, vn('2099-01-01T00:00:00')), 'running')
  assert.equal(endMs({ from: '2026-12-14 20:00' }), null)
})

test('kết thúc phải sau bắt đầu', () => {
  assert.ok(giftTimeBad({ from: '2026-12-14 20:00', until: '2026-12-14 20:00' }))
  assert.ok(giftTimeBad({ from: '2026-12-15', until: '2026-12-14' }))
  assert.ok(!giftTimeBad({ from: '2026-12-14 20:00', until: '2026-12-14' }))
  assert.ok(!giftTimeBad({ from: '2026-12-14 20:00' }))
})

test('chữ hiện trong bảng', () => {
  assert.equal(startText('2026-12-14 20:00'), '20:00 14/12/2026')
  assert.equal(startText('2026-12-14'), '00:00 14/12/2026')
  assert.equal(endText('2026-12-14 22:30'), '22:30 14/12/2026')
  assert.equal(endText('2026-12-14'), 'hết ngày 14/12/2026')
})
