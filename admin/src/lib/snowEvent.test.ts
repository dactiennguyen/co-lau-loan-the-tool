import assert from 'node:assert/strict'
import { test } from 'node:test'
import { boxTables, boxTrack, closeAt, fightsToCap, materialError, setBoxTrack, snowPhase, tokensPerDay } from './snowEvent.ts'

const DAY = 86_400_000
const recipe = { item: 823, fee: 0, currency: 1, snow_percent: 5, limit: 1000, materials: [{ item: 819, qty: 1 }], gifts: [] }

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

test('mốc hộp: mỗi hộp một bảng, mã mốc chung một dãy', () => {
  const gift = [{ item: 41, qty: 1_000, locked: true }]
  const red = { id: 1, need: 50, item: 823, items: gift }
  const old = { id: 2, need: 10, items: gift }
  const blue = { id: 6, need: 50, item: 824, items: gift }
  const r = { recipes: [recipe, { ...recipe, item: 824 }, { ...recipe, item: 825 }], box_milestones: [red, old, blue], box_seq: 6 }
  assert.deepEqual(boxTables(r), [0, 823, 824, 825], 'mọi hộp trước, hộp chưa có mốc vẫn có bảng')
  assert.deepEqual(boxTables({ ...r, box_milestones: [blue, { ...red, item: 900 }] }), [823, 824, 825, 900])
  assert.deepEqual(boxTrack(r, 824), { milestones: [blue], milestone_seq: 6 })
  assert.equal(boxTrack({ ...r, box_seq: 0 }, 823).milestone_seq, 6, 'seq không nhỏ hơn mã đang có')

  const d = structuredClone(r)
  setBoxTrack(d, 825, (f) => {
    f.milestones.push({ id: 7, need: 50, items: gift })
    f.milestone_seq = 7
  })
  assert.deepEqual(d.box_milestones.at(-1), { id: 7, need: 50, item: 825, items: gift })
  assert.equal(d.box_seq, 7)
  setBoxTrack(d, 823, (f) => {
    f.milestones[0].need = 60
  })
  assert.deepEqual(
    d.box_milestones.map((m) => [m.id, m.need, m.item ?? 0]),
    [
      [2, 10, 0],
      [6, 50, 824],
      [7, 50, 825],
      [1, 60, 823],
    ],
  )
  setBoxTrack(d, 824, (f) => void f.milestones.splice(0, 1))
  assert.deepEqual(boxTrack(d, 824).milestones, [])
  assert.equal(d.box_seq, 7)
})
