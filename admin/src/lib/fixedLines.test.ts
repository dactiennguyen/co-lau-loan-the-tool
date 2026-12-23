import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { CraftOutput } from '@/types'
import {
  fixedLinesOf,
  hasFixedLines,
  newRandomSlot,
  poolOf,
  poolRange,
  slotPreview,
  slotProblems,
  slotWarnings,
  slotsOf,
  withSlots,
  withoutRoll,
} from './fixedLines.ts'

/** Băng Kiếm lưu theo cách cũ (bản sửa `crafts` trên production trước khi có `slots`). */
const old: CraftOutput = {
  item: 292,
  slot: null,
  level: 0,
  qty: 1,
  roll: true,
  own_element: true,
  lines: [{ stat: 'attack', value: 30 }],
  element_lines: [
    { element: 1, lines: [{ stat: 'power', value: 22 }, { stat: 'vitality', value: 22 }] },
    { element: 4, lines: [{ stat: 'inner', value: 22 }] },
  ],
}

const ice: CraftOutput = withSlots(old, [
  { kind: 'fixed', stat: 'attack', value: 32 },
  {
    kind: 'element',
    lines: [
      { element: 1, stat: 'power', value: 22 },
      { element: 2, stat: 'agility', value: 22 },
      { element: 4, stat: 'inner', value: 22 },
    ],
  },
  { kind: 'random', pool: [{ stat: 'vitality', min: 22, max: 22 }, { stat: 'defense', min: 10, max: 30 }] },
])

test('cách lưu cũ đọc thành dòng: dòng chung rồi dòng thứ i của mọi hệ gộp một dòng theo hệ', () => {
  assert.deepEqual(slotsOf(old), [
    { kind: 'fixed', stat: 'attack', value: 30 },
    { kind: 'element', lines: [{ element: 1, stat: 'power', value: 22 }, { element: 4, stat: 'inner', value: 22 }] },
    { kind: 'element', lines: [{ element: 1, stat: 'vitality', value: 22 }] },
  ])
  assert.deepEqual(fixedLinesOf(old, 4), [
    { stat: 'attack', value: 30 },
    { stat: 'inner', value: 22 },
  ])
  assert.equal(hasFixedLines(old), true)
})

test('ghi dòng bỏ cách lưu cũ; danh sách trống bỏ hết; tắt roll bỏ cả cấu hình', () => {
  assert.equal('lines' in ice || 'element_lines' in ice, false)
  assert.equal(ice.slots?.length, 3)
  assert.deepEqual(fixedLinesOf(ice, 2), [
    { stat: 'attack', value: 32 },
    { stat: 'agility', value: 22 },
  ])
  const none = withSlots(ice, [])
  assert.equal(hasFixedLines(none), false)
  assert.equal('slots' in none, false)
  const off = withoutRoll(ice)
  assert.equal(off.roll, false)
  assert.equal('own_element' in off || 'slots' in off, false)
})

test('kiểm như server: trùng chỉ số trong một hệ, số ngoài khoảng, bộ bốc trống/trùng/ngược, quá 10 dòng', () => {
  assert.deepEqual(slotProblems(ice, [1, 2, 4]), [])
  const bad = withSlots(ice, [
    { kind: 'fixed', stat: 'attack', value: 0 },
    { kind: 'element', lines: [{ element: 1, stat: 'attack', value: 5 }] },
    { kind: 'random', pool: [] },
    { kind: 'random', pool: [{ stat: 'hp', min: 9, max: 3 }, { stat: 'crit', min: 1, max: 1 }, { stat: 'crit', min: 1, max: 1 }] },
  ])
  assert.deepEqual(slotProblems(bad, [1, 2]), [
    { kind: 'value', slot: 0 },
    { kind: 'empty_pool', slot: 2 },
    { kind: 'pool', slot: 3, stat: 'hp' },
    { kind: 'pool', slot: 3, stat: 'crit' },
    { kind: 'duplicate', element: 1, stat: 'attack' },
  ])
  const many = withSlots(ice, Array.from({ length: 11 }, () => ({ kind: 'random' as const, pool: [{ stat: 'hp' as const, min: 1, max: 1 }] })))
  assert.deepEqual(slotProblems(many, [1])[0], { kind: 'too_many' })
})

test('cảnh báo dòng ngẫu nhiên có thể không bốc được ở một hệ', () => {
  assert.deepEqual(slotWarnings(ice, [1, 2, 4]), [])
  // Bộ chỉ có chỉ số của dòng theo hệ Hỏa: món Hỏa thiếu dòng.
  const only = withSlots(ice, [...slotsOf(ice).slice(0, 2), { kind: 'random', pool: [{ stat: 'power', min: 1, max: 1 }] }])
  assert.deepEqual(slotWarnings(only, [1, 2, 4]), [{ slot: 2, element: 1 }])
  // Hai dòng cùng một chỉ số: dòng sau có thể không còn gì; hai bộ khác hẳn nhau thì không báo.
  const one = { kind: 'random', pool: [{ stat: 'hp', min: 1, max: 1 }] } as const
  assert.deepEqual(slotWarnings(withSlots(ice, [one, one]), [1]), [{ slot: 1, element: 1 }])
  const other = { kind: 'random', pool: [{ stat: 'crit', min: 1, max: 1 }] } as const
  assert.deepEqual(slotWarnings(withSlots(ice, [one, other]), [1]), [])
})

test('bộ bốc: tích thêm giữ chỗ cũ, số chung đặt cho mọi chỉ số, nhận ra bộ có số khác nhau', () => {
  const order = ['attack', 'power', 'agility', 'inner', 'vitality', 'defense'] as const
  const pool = [
    { stat: 'inner' as const, min: 22, max: 22 },
    { stat: 'agility' as const, min: 22, max: 22 },
  ]
  assert.deepEqual(poolRange(pool), { min: 22, max: 22, mixed: false })
  // Tích thêm Cường lực, bỏ Thân pháp: Nội lực giữ chỗ đầu, chỉ số mới lấy số chung, xếp cuối.
  assert.deepEqual(poolOf(pool, ['inner', 'power'], [...order]), [
    { stat: 'inner', min: 22, max: 22 },
    { stat: 'power', min: 22, max: 22 },
  ])
  const mixed = [...pool, { stat: 'attack' as const, min: 1, max: 1 }]
  assert.equal(poolRange(mixed).mixed, true)
  assert.deepEqual(
    poolOf(mixed, ['inner', 'agility', 'attack'], [...order], { min: 20, max: 25 }).map((r) => [r.stat, r.min, r.max]),
    [
      ['inner', 20, 25],
      ['agility', 20, 25],
      ['attack', 20, 25],
    ],
  )
})

test('thêm dòng ngẫu nhiên chép bộ của dòng ngẫu nhiên cuối, chưa có thì năm chỉ số gốc với số của dòng cuối', () => {
  const slots = slotsOf(ice)
  const added = newRandomSlot(slots)
  assert.deepEqual(added, slots[2])
  assert.notEqual(added.kind === 'random' && added.pool, slots[2].kind === 'random' && slots[2].pool, 'bản sao, không dùng chung')
  assert.deepEqual(newRandomSlot(slots.slice(0, 2)), {
    kind: 'random',
    pool: ['power', 'agility', 'inner', 'vitality', 'defense'].map((stat) => ({ stat, min: 22, max: 22 })),
  })
})

test('xem trước dòng ngẫu nhiên từng hệ: bỏ chỉ số dòng cố định và theo hệ, nói dòng ngẫu nhiên phía trên', () => {
  const two = slotsOf(ice).slice(0, 2)
  const three = [...two, newRandomSlot(two)]
  const four = withSlots(ice, [...three, newRandomSlot(three)])
  const fire = slotPreview(four, 3, 1)
  assert.deepEqual(fire.pick, ['agility', 'inner', 'vitality', 'defense'])
  assert.deepEqual(fire.skipped, [{ stat: 'power', line: 2 }])
  assert.deepEqual(fire.randomBefore, [3])
  assert.deepEqual(slotPreview(four, 2, 4).randomBefore, [])
  assert.deepEqual(slotPreview(four, 0, 1), { pick: [], skipped: [], randomBefore: [] }, 'dòng không ngẫu nhiên')
})
