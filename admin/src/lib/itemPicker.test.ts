import { test } from 'node:test'
import assert from 'node:assert/strict'
import { addedIds, genderMatches, inBand, isSampleItem, levelBands, parseFilters, parseRecent, pushRecent, RECENT_MAX } from './itemPicker.ts'

test('khoảng cấp chỉ giữ khoảng có món, khoảng cuối gộp', () => {
  const b = levelBands([1, 10, 51, 101, 130, 150, 250])
  assert.deepEqual(
    b.map((x) => x.label),
    ['1–30', '31–60', '91–120', '121+'],
  )
  assert.equal(b.at(-1)!.max, null)
  assert.ok(inBand(250, b.at(-1)!))
  assert.ok(inBand(0, b[0]), 'cấp 0 tính như cấp 1')
  assert.ok(!inBand(61, b[1]))
  assert.deepEqual(levelBands([]), [])
})

test('giới tính: nam, nữ, cả hai', () => {
  assert.ok(genderMatches(0, 'male') && !genderMatches(1, 'male') && !genderMatches(null, 'male'))
  assert.ok(genderMatches(1, 'female') && !genderMatches(0, 'female'))
  assert.ok(genderMatches(null, 'both') && genderMatches(undefined, 'both') && !genderMatches(0, 'both'))
  assert.ok(genderMatches(1, 'all') && genderMatches(null, 'all'))
})

test('bộ lọc đã lưu hỏng thì về mặc định từng trường', () => {
  assert.deepEqual(parseFilters(null), { kind: 'all', slot: 'all', band: 'all', gender: 'all' })
  assert.deepEqual(parseFilters('{oops'), { kind: 'all', slot: 'all', band: 'all', gender: 'all' })
  assert.deepEqual(parseFilters('{"kind":"Trang bị","slot":"hat","band":"31-60","gender":"female"}'), {
    kind: 'Trang bị',
    slot: 'hat',
    band: '31-60',
    gender: 'female',
  })
  assert.equal(parseFilters('{"gender":"x","kind":5}').gender, 'all')
  assert.equal(parseFilters('{"gender":"x","kind":5}').kind, 'all')
})

test('vừa dùng: mới nhất đầu, bỏ trùng, tối đa 8', () => {
  assert.deepEqual(pushRecent([3, 2, 1], [2]), [2, 3, 1])
  assert.deepEqual(pushRecent([1], [5, 6]), [6, 5, 1])
  const many = pushRecent([], Array.from({ length: 12 }, (_, i) => i))
  assert.equal(many.length, RECENT_MAX)
  assert.equal(many[0], 11)
  assert.deepEqual(parseRecent('[1,"a",-2,3.5,4]'), [1, 4])
  assert.deepEqual(parseRecent('nope'), [])
  assert.deepEqual(addedIds([1, 2], [2, 3, 1, 4]), [3, 4])
})

test('đồ mẫu 1–4 của server không cho chọn, bình thật vẫn chọn được', () => {
  assert.deepEqual([0, 1, 2, 3, 4, 5, 10001, 10004].filter((id) => !isSampleItem(id)), [0, 5, 10001, 10004])
})
