import { test } from 'node:test'
import assert from 'node:assert/strict'
import { critRate, skillCritRate } from './crit.ts'

const near = (a: number, b: number) => assert.ok(Math.abs(a - b) < 1e-9, `${a} ≈ ${b}`)

test('critRate: mặc định như game gốc, không nhìn bên bị đánh', () => {
  const b = { crit_cap: 100 }
  near(critRate(b, 100, 120), 100)
  near(critRate(b, 30, 1000), 30)
  near(critRate({ crit_cap: 50 }, 80, 0), 50)
  near(skillCritRate({ crit_cap: 100, skill_crit_rate: 50 }, 40, 999), 20)
})

test('critRate: ratio như battle::crit_rate, không về 0, chặn trần', () => {
  const b = { crit_mode: 'ratio' as const, crit_k: 100, crit_cap: 95 }
  near(critRate(b, 100, 120), 100 * 100 / 220)
  near(critRate(b, 100, 100), 50)
  near(critRate(b, 120, 100), 60)
  near(critRate(b, 50, 0), 50)
  near(critRate(b, 300, 0), 95)
  near(critRate(b, 0, 50), 0)
  assert.ok(critRate(b, 1, 1e6) > 0)
  near(skillCritRate({ ...b, skill_crit_rate: 50 }, 100, 100), 25)
})
