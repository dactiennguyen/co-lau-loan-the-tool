import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { CraftOutput } from '@/types'
import { fixedLinesOf, fixedProblems, hasFixedLines, withElementLines, withoutRoll } from './fixedLines.ts'

const ice: CraftOutput = {
  item: 292,
  slot: null,
  level: 0,
  qty: 1,
  roll: true,
  own_element: true,
  lines: [{ stat: 'attack', value: 30 }],
  element_lines: [
    { element: 1, lines: [{ stat: 'power', value: 22 }, { stat: 'vitality', value: 22 }] },
    { element: 4, lines: [{ stat: 'inner', value: 22 }, { stat: 'vitality', value: 22 }] },
  ],
}

test('dòng của một hệ là dòng chung rồi dòng riêng; hệ không khai chỉ có dòng chung', () => {
  assert.deepEqual(fixedLinesOf(ice, 4), [
    { stat: 'attack', value: 30 },
    { stat: 'inner', value: 22 },
    { stat: 'vitality', value: 22 },
  ])
  assert.deepEqual(fixedLinesOf(ice, 2), [{ stat: 'attack', value: 30 }])
  assert.equal(hasFixedLines(ice), true)
  assert.equal(hasFixedLines({ ...ice, lines: [], element_lines: [{ element: 1, lines: [] }] }), false)
})

test('kiểm trùng chỉ số với dòng chung và số ngoài khoảng như server', () => {
  assert.deepEqual(fixedProblems(ice, 1), [])
  const bad = withElementLines(ice, 2, [
    { stat: 'attack', value: 5 },
    { stat: 'agility', value: 0 },
  ])
  assert.deepEqual(fixedProblems(bad, 2), [
    { stat: 'attack', kind: 'duplicate' },
    { stat: 'agility', kind: 'range' },
  ])
})

test('sửa dòng một hệ giữ thứ tự hệ; danh sách trống bỏ hệ; tắt roll bỏ cả cấu hình cố định', () => {
  const two = withElementLines(ice, 2, [{ stat: 'agility', value: 22 }])
  assert.deepEqual(two.element_lines?.map((e) => e.element), [1, 2, 4])
  assert.deepEqual(withElementLines(two, 1, []).element_lines?.map((e) => e.element), [2, 4])
  const off = withoutRoll(ice)
  assert.equal(off.roll, false)
  assert.equal('own_element' in off || 'lines' in off || 'element_lines' in off, false)
})
