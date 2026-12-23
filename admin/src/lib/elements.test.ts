// Hệ số theo hệ (elements.ts): lỗi từng ô cùng câu với server, thêm/bỏ/đổi tên hệ, chỉ số không đồ. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { ElementDef } from '@/types/rules'
import { elementErrors, elementStats, elementsProblems, potentialsAt } from './elements.ts'

const fire: ElementDef = {
  id: 1,
  name: 'Hỏa',
  start: [20, 10, 10, 10],
  attack_stat: 'power',
  attack_mul: 1,
  attack_power_mul: 0,
  attack_add: 0,
  hp_per_vitality: 6,
  accuracy_per_agility: 3,
  evasion_per_agility: 2,
  crit_agility_divisor: 8,
}
const thunder: ElementDef = { ...fire, id: 2, name: 'Lôi', start: [10, 10, 20, 10], attack_stat: 'agility', attack_mul: 0.8, attack_power_mul: 0.15625, hp_per_vitality: 4, evasion_per_agility: 1.5 }
const base = [fire, thunder]

test('elementErrors: world.toml không lỗi, ngoài khoảng có câu như server', () => {
  assert.deepEqual(elementErrors(fire), {})
  assert.deepEqual(elementErrors(thunder), {})
  const bad: ElementDef = { ...fire, start: [1001, 0, 0, 0], attack_stat: 'vitality', attack_mul: 101, hp_per_vitality: 0, crit_agility_divisor: 0.05, evasion_per_agility: -1 }
  assert.deepEqual(elementErrors(bad), {
    start: 'start mỗi tiềm năng cần 0–1000',
    attack_stat: 'attack_stat chỉ là power, agility hay inner',
    attack_mul: 'attack_mul cần 0–100',
    evasion_per_agility: 'evasion_per_agility cần 0–100',
    hp_per_vitality: 'hp_per_vitality cần 1–1000',
    crit_agility_divisor: 'crit_agility_divisor cần 0.1–1000',
  })
  // Biên vẫn đúng.
  assert.deepEqual(elementErrors({ ...fire, start: [1000, 0, 0, 0], attack_add: 10_000, hp_per_vitality: 1000, crit_agility_divisor: 0.1 }), {})
})

test('elementsProblems: không thêm, bỏ, trùng, đổi tên hệ', () => {
  assert.deepEqual(elementsProblems(base, base), [])
  assert.deepEqual(elementsProblems([fire], base), ['elements: thiếu hệ 2 Lôi (không bỏ được hệ)'])
  assert.deepEqual(elementsProblems([...base, { ...fire, id: 3, name: 'Mộc' }], base), ['elements: hệ 3 không có (không thêm được hệ)'])
  assert.deepEqual(elementsProblems([fire, { ...thunder, id: 1, name: 'Hỏa' }], base), ['elements: hệ 1 có hơn một dòng', 'elements: thiếu hệ 2 Lôi (không bỏ được hệ)'])
  assert.deepEqual(
    elementsProblems(
      [
        { ...fire, name: 'Lửa' },
        { ...thunder, hp_per_vitality: 0 },
      ],
      base,
    ),
    ['elements: [id=1].name chỉ sửa được trong world.toml (world.toml: "Hỏa")', 'hệ 2: hp_per_vitality cần 1–1000'],
  )
})

test('elementStats: như core::stats::of không đồ', () => {
  const c = { crit_base: 5, crit_base_max: 30, points_per_level: 4, vitality_per_level: 1 }
  assert.deepEqual(elementStats(fire, c, [20, 10, 10, 10]), { attack: 20, maxHp: 60, accuracy: 30, evasion: 20, crit: 6 })
  // Lôi: ⌊0,8 × Thân Pháp + 0,15625 × Cường Lực⌋.
  assert.equal(elementStats(thunder, c, [64, 100, 20, 10]).attack, 90)
  // Chí mạng chặn ở trần.
  assert.equal(elementStats(fire, c, [0, 1000, 0, 0]).crit, 30)
  // Cấp 60 dồn hết điểm vào Cường Lực: 20 + 59 × 4; Thể Lực 10 + 59.
  assert.deepEqual(potentialsAt(fire, c, 60, 0), [256, 10, 10, 69])
  assert.deepEqual(potentialsAt(fire, c, 1), [20, 10, 10, 10])
})
