// Độ khôn quái (mobAi.ts): khoảng cấp của bậc, bậc của quái, tách/bỏ bậc, kiểm bản nháp như server. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { AiWeights, MobAiRules } from '@/types/rules'
import { LEVEL_TOP, mobAiErrors, mobAiProblems, personalityOf, removeTier, sampleSmartness, sampleWeights, splitTier, tierLabel, tierOf } from './mobAi.ts'

const w = (extra_turn: number): AiWeights => ({ piece: [0.5, 0.4, 0.3, 0.2, 0, 0, 0], cascade: -0.05, extra_turn, first_found: 1 })
const rules = (): MobAiRules => ({
  tiers: [
    { max_level: 9, ai: w(0.7) },
    { max_level: 29, ai: w(1.5) },
    { max_level: LEVEL_TOP, ai: w(3.7) },
  ],
  boss: w(4.2),
})

test('khoảng cấp và bậc của quái như Catalog::mob_ai', () => {
  const r = rules()
  assert.deepEqual([tierLabel(r, 0), tierLabel(r, 1), tierLabel(r, 2)], ['Cấp 1–9', 'Cấp 10–29', 'Cấp 30 trở lên'])
  assert.deepEqual([1, 9, 10, 29, 30, 150].map((l) => tierOf(r, l)), [0, 0, 1, 1, 2, 2])
  r.tiers[2].max_level = 100
  assert.equal(tierOf(r, 120), 2, 'quá bậc cuối vẫn theo bậc cuối')
})

test('tách bậc chia đôi khoảng cấp, bỏ bậc dồn sang bậc sau', () => {
  const r = rules()
  assert.ok(splitTier(r, 1))
  assert.deepEqual(r.tiers.map((t) => t.max_level), [9, 19, 29, LEVEL_TOP])
  assert.ok(splitTier(r, 3))
  assert.deepEqual(r.tiers.map((t) => t.max_level), [9, 19, 29, 90, LEVEL_TOP])
  assert.ok(removeTier(r, 4))
  assert.equal(r.tiers.at(-1)!.max_level, LEVEL_TOP, 'bỏ bậc cuối: bậc trước thành "trở lên"')
  const one: MobAiRules = { tiers: [{ max_level: LEVEL_TOP, ai: w(1) }], boss: w(4) }
  assert.equal(removeTier(one, 0), false, 'còn một bậc thì không bỏ')
  const narrow: MobAiRules = { tiers: [{ max_level: 1, ai: w(1) }, { max_level: LEVEL_TOP, ai: w(2) }], boss: w(4) }
  assert.equal(splitTier(narrow, 0), false, 'bậc một cấp không tách được')
})

test('kiểm bản nháp: max_level tăng dần, có ít nhất một bậc', () => {
  const r = rules()
  assert.deepEqual(mobAiErrors(r), {})
  assert.deepEqual(mobAiProblems(r), [])
  r.tiers[1].max_level = 5
  assert.match(mobAiErrors(r)[1], /lớn hơn bậc trước/)
  assert.equal(mobAiProblems(r).length, 1)
  assert.equal(mobAiProblems({ tiers: [], boss: w(1) }).length, 1)
})

test('dữ liệu mẫu: độ khôn tăng theo trọng số, tìm lại được số xin', () => {
  assert.ok(sampleSmartness(w(0.7)) < sampleSmartness(w(1.5)))
  assert.equal(sampleSmartness({ ...w(0), piece: [0, 0, 0, 0, 0, 0, 0], first_found: 0, cascade: 0 }), 0)
  const r = sampleWeights(w(1.5), 20)
  assert.ok(Math.abs(r.smart - 20) < 1, String(r.smart))
})

test('personalityOf: tính cách cho thanh % lấy từ mặc định, không từ số đang có', () => {
  const def = rules()
  assert.equal(personalityOf(def, 'boss'), def.boss)
  assert.deepEqual([1, 9, 10, 29, 30, 150].map((l) => personalityOf(def, l)), [0, 0, 1, 1, 2, 2].map((i) => def.tiers[i].ai))
  // Bậc tách thêm (cấp 15–29) vẫn nhân từ bậc mặc định chứa cấp đầu của nó.
  const cur = rules()
  splitTier(cur, 1)
  assert.equal(personalityOf(def, cur.tiers[1].max_level + 1), def.tiers[1].ai)
})
