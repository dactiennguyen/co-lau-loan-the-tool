// Dòng gốc của thú cưng (pets.ts): lỗi như server, dòng người chơi đọc, so mặc định. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { PETS_DEFAULT, freeStats, lineMax, lineText, petsProblems, sameLines } from './pets.ts'

test('mặc định hợp lệ, mười một thú', () => {
  assert.deepEqual(petsProblems(PETS_DEFAULT, PETS_DEFAULT), [])
  assert.deepEqual(
    PETS_DEFAULT.map((p) => p.id),
    [423, 424, 425, 733, 798, 833, 834, 835, 836, 627, 630],
  )
})

test('lỗi như server, cùng thứ tự câu', () => {
  const bad = [
    { id: 408, lines: [{ stat: 'hp' as const, value: 10 }] },
    { id: 423, lines: [] },
    { id: 423, lines: [{ stat: 'hp_pct' as const, value: 3 }] },
    { id: 424, lines: [{ stat: 'absorb' as const, value: 101 }, { stat: 'absorb' as const, value: 1 }] },
    { id: 425, lines: [{ stat: 'hp' as const, value: 0 }] },
    { id: 627, lines: [{ stat: 'hp' as const, value: 1_000_001 }] },
  ]
  assert.deepEqual(petsProblems(bad, PETS_DEFAULT), [
    'pets: thú 423 có hơn một dòng',
    'pets: món 408 không phải thú cưng (không thêm được thú)',
    'pets: thú 423 cần 1–3 dòng',
    'pets: thú 424 dòng absorb cần 1–100',
    'pets: thú 424 có hai dòng absorb',
    'pets: thú 425 dòng hp cần 1–1000000',
    'pets: thú 627 dòng hp cần 1–1000000',
  ])
})

test('dòng người chơi đọc, giới hạn theo loại chỉ số', () => {
  assert.equal(lineText('hp_pct', 3), '+3% Sinh lực')
  assert.equal(lineText('power', 12), '+12 Cường lực')
  assert.equal(lineMax('crit'), 100)
  assert.equal(lineMax('hp'), 1_000_000)
})

test('so mặc định không kể thứ tự; chỉ số còn trống', () => {
  const slime = PETS_DEFAULT[0]
  assert.ok(sameLines(slime, { id: 423, lines: [...slime.lines].reverse() }))
  assert.ok(!sameLines(slime, { id: 423, lines: [{ stat: 'hp_pct', value: 4 }, { stat: 'absorb', value: 2 }] }))
  assert.ok(!freeStats(slime).includes('absorb'))
  assert.equal(freeStats(slime).length, 18)
})
