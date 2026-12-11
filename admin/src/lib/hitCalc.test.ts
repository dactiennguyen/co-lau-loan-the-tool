import { test } from 'node:test'
import assert from 'node:assert/strict'
import { hitOutcome } from './hitCalc.ts'

const near = (a: number, b: number) => assert.ok(Math.abs(a - b) < 1e-9, `${a} ≈ ${b}`)

test('hitOutcome: game gốc (logistic thang 130, chí mạng bên đánh)', () => {
  const b = { miss_scale: 130, crit_cap: 100, crit_multiplier: 1.5, skill_miss_rate: 0 }
  const r = hitOutcome(b, { acc: 1000, eva: 0, crit: 30 }, { acc: 0, eva: 1000, crit: 120 })
  near(r.miss, 50)
  near(r.skillMiss, 0)
  near(r.crit, 30)
  near(r.skillCrit, 0)
  near(r.avgHit, 0.5 * 1.15 * 100)
})

test('hitOutcome: tỉ lệ k 3, 5–50%, chí mạng chia k 100 trần 95', () => {
  const b = {
    miss_mode: 'ratio' as const, miss_scale: 130, miss_k: 3, miss_min: 5, miss_max: 50,
    crit_mode: 'ratio' as const, crit_k: 100, crit_cap: 95, crit_multiplier: 1.5, skill_miss_rate: 100, skill_crit_rate: 100,
  }
  const r = hitOutcome(b, { acc: 1000, eva: 0, crit: 100 }, { acc: 0, eva: 1000, crit: 100 })
  near(r.miss, 12.5)
  near(r.skillMiss, 12.5)
  near(r.crit, 50)
  near(r.skillCrit, 50)
  near(r.avgHit, 0.875 * 1.25 * 100)
  near(hitOutcome(b, { acc: 5000, eva: 0, crit: 0 }, { acc: 0, eva: 0, crit: 0 }).miss, 5)
})
