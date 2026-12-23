import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { SnowDropItem, SnowRules } from '../types/index.ts'
import {
  unreachableMilestone,
  boxTables,
  boxTrack,
  closeAt,
  dropChances,
  dropLock,
  dropLockMode,
  dropQtyError,
  fightsToCap,
  materialError,
  setBoxTrack,
  setDropLock,
  setDropLockMode,
  setDropQty,
  snowPhase,
  tabProblems,
  tokensPerDay,
} from './snowEvent.ts'

const DAY = 86_400_000
const recipe = { item: 823, fee: 0, currency: 0, snow_percent: 5, limit: 1000, materials: [{ item: 819, qty: 1 }], gifts: [] }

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
  assert.equal(fightsToCap({ percent: 50, per_day: 300, items: [{ item: 819, weight: 1, min: 1, max: 3 }] }), 300, 'trung bình 2 cái một lần')
})

test('% mỗi trận của từng món, số lượng và khóa của đồ rơi', () => {
  const two = [{ item: 819, weight: 3 }, { item: 818, weight: 1 }]
  assert.deepEqual(dropChances({ percent: 40, per_day: 1, items: two }), [30, 10])
  assert.deepEqual(dropChances({ percent: 40, per_day: 1, items: [{ item: 819, weight: 0 }] }), [0])

  const x: SnowDropItem = { item: 819, weight: 1 }
  setDropQty(x, 'min', 2)
  assert.equal(dropQtyError(x), 'ít nhất lớn hơn nhiều nhất')
  setDropQty(x, 'max', 1000)
  assert.equal(dropQtyError(x), 'cần 1–999')
  setDropQty(x, 'max', 4)
  assert.equal(dropQtyError(x), null)

  assert.deepEqual([dropLockMode(x), dropLock(x)], ['locked', 10_000])
  setDropLockMode(x, 'random')
  assert.deepEqual([dropLockMode(x), x.unlocked], ['random', 0.5])
  setDropLock(x, 7_000)
  setDropLockMode(x, 'random')
  assert.deepEqual([dropLock(x), x.unlocked], [7_000, 0.3], 'đã ngẫu nhiên thì giữ tỉ lệ')
  setDropLockMode(x, 'free')
  assert.deepEqual([dropLockMode(x), x.unlocked], ['free', 1])
  setDropLockMode(x, 'locked')
  setDropQty(x, 'min', 1)
  setDropQty(x, 'max', 1)
  assert.deepEqual(x, { item: 819, weight: 1 }, 'về mặc định thì đúng dạng cũ')
})

test('lỗi xếp theo tab', () => {
  const drops = { percent: 20, per_day: 100, items: [{ item: 819, weight: 1 }] }
  const good: SnowRules = {
    name: 'Noel', enabled: true, event_start: 0, event_end: 0, cleanup_days: 3, box_seq: 1, build_seq: 0, snow_item: 822, mob_gap: 3,
    npc: { id: 900, name: 'Cây Thông', map: 1, x: 1, y: 1, text: 'Chào', shop: [] },
    labels: { craft: 'a', boxes: 'b', build: 'c', guide: 'd', guide_text: '' },
    map_drops: drops, ln_drops: drops,
    token: { item: 821, free: 5, per_quest: 1, quests_per_day: 3, price: 1, currency: 2, buy_per_day: 12 },
    recipes: [recipe], box_milestones: [{ id: 1, need: 50, item: 823, items: [{ item: 744, qty: 1, locked: true }] }], build_milestones: [],
  }
  const broken = (r: SnowRules) =>
    Object.entries(tabProblems(r, (id) => `#${id}`))
      .filter(([, list]) => list.length > 0)
      .map(([tab]) => tab)
  assert.deepEqual(broken(good), [])
  assert.deepEqual(broken({ ...good, event_start: 5 }), ['general'])
  assert.deepEqual(broken({ ...good, npc: { ...good.npc, name: ' ' } }), ['npc'])
  assert.deepEqual(broken({ ...good, ln_drops: { ...drops, items: [{ item: 820, weight: 1, min: 3 }] } }), ['drops'])
  assert.deepEqual(broken({ ...good, map_drops: { ...drops, items: [] } }), ['drops'])
  assert.deepEqual(broken({ ...good, token: { ...good.token, price: 0 } }), ['token'])
  assert.deepEqual(broken({ ...good, recipes: [{ ...recipe, materials: [] }] }), ['recipes'])
  assert.deepEqual(broken({ ...good, recipes: [{ ...recipe, item: 824 }] }), ['milestones'])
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
  const gift = [{ item: 40, qty: 1_000, locked: true }]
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

test('giới hạn chế thấp hơn mốc của chính hộp đó', () => {
  const rows = [{ item: 818, need: 500 }, { item: 818, need: 1500 }, { item: 819, need: 3000 }] as unknown as SnowRules['box_milestones']
  assert.equal(unreachableMilestone({ item: 818, limit: 1000 }, rows), 1500)
  assert.equal(unreachableMilestone({ item: 818, limit: 1500 }, rows), null)
  assert.equal(unreachableMilestone({ item: 818, limit: 0 }, rows), null)
  assert.equal(unreachableMilestone({ item: 820, limit: 1 }, rows), null)
})
