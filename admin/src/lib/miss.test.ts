import { test } from 'node:test'
import assert from 'node:assert/strict'
import { missRate } from './miss.ts'

const near = (a: number, b: number) => assert.ok(Math.abs(a - b) < 1e-9, `${a} ≈ ${b}`)

test('missRate: mặc định như game gốc, không chặn', () => {
  const b = { miss_scale: 130 }
  near(missRate(b, 300, 300), 0.5)
  near(missRate(b, 30, -250), 1 / (1 + Math.exp(280 / 130)))
  assert.ok(missRate(b, 0, 1e9) > 0.999)
})

test('missRate: ratio trong sàn và trần, như battle::miss_rate', () => {
  const b = { miss_mode: 'ratio' as const, miss_scale: 130, miss_k: 3, miss_min: 2, miss_max: 40 }
  near(missRate(b, 1000, 1000), 0.1)
  near(missRate(b, 536, 1803), (0.4 * 1803) / (1803 + 3 * 536))
  near(missRate(b, 0, 1365), 0.4)
  near(missRate(b, 5001, 60), 0.02)
  near(missRate(b, 30, -250), 0.02)
  near(missRate(b, 400, 600), missRate(b, 4000, 6000))
})

test('missRate: sàn và trần chặn cả logistic; sàn quá trần thì theo trần', () => {
  near(missRate({ miss_scale: 130, miss_min: 5, miss_max: 60 }, 0, 1e9), 0.6)
  near(missRate({ miss_scale: 130, miss_min: 5, miss_max: 60 }, 1e9, 0), 0.05)
  near(missRate({ miss_scale: 130, miss_min: 70, miss_max: 60 }, 1e9, 0), 0.6)
})
