import assert from 'node:assert/strict'
import { test } from 'node:test'
import { closeAt, fightsToCap, materialError, snowPhase, tokensPerDay } from './snowEvent.ts'

const DAY = 86_400_000
const recipe = { item: 823, fee: 0, currency: 1, snow_percent: 5, materials: [{ item: 819, qty: 1 }], gifts: [] }

test('giai đoạn như server: mở, thu dọn, kết thúc', () => {
  const r = { enabled: true, event_start: 10 * DAY, event_end: 24 * DAY, cleanup_days: 3, recipes: [recipe] }
  assert.equal(closeAt(r), 27 * DAY)
  assert.equal(snowPhase(r, 9 * DAY), 'upcoming')
  assert.equal(snowPhase(r, 10 * DAY), 'running')
  assert.equal(snowPhase(r, 24 * DAY), 'cleanup')
  assert.equal(snowPhase(r, 27 * DAY), 'ended')
  assert.equal(snowPhase({ ...r, recipes: [] }, 11 * DAY), 'off')
  assert.equal(snowPhase({ ...r, enabled: false }, 11 * DAY), 'off')
  assert.equal(snowPhase({ ...r, event_start: 0, event_end: 0 }, 11 * DAY), 'off')
})

test('số trận để nhặt hết phần của ngày', () => {
  const items = [{ item: 819, weight: 1 }]
  assert.equal(fightsToCap({ percent: 20, per_day: 100, items }), 500)
  assert.equal(fightsToCap({ percent: 15, per_day: 20, items }), 134)
  assert.equal(fightsToCap({ percent: 0, per_day: 20, items }), null)
})

test('Hoa Tuyết mỗi ngày và lỗi nguyên liệu', () => {
  const t = { item: 821, free: 5, per_quest: 1, quests_per_day: 3, price: 1, currency: 2, buy_per_day: 12 }
  assert.deepEqual(tokensPerDay(t), { free: 8, bought: 12 })
  assert.deepEqual(tokensPerDay({ ...t, item: 0 }), { free: 0, bought: 0 })
  assert.equal(materialError(recipe, 0), null)
  assert.equal(materialError({ ...recipe, materials: [{ item: 823, qty: 1 }] }, 0), 'là chính hộp này')
  assert.equal(materialError({ ...recipe, materials: [{ item: 1, qty: 1 }, { item: 1, qty: 1 }] }, 1), 'khai trùng')
  assert.equal(materialError({ ...recipe, materials: [{ item: 1, qty: 0 }] }, 0), 'cần 1–999')
})
