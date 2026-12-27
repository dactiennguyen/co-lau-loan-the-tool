// Bảo thạch (gems.ts): mặc định khớp server, lỗi như server, đổi số cấp, chữ hiện trên món. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { GEM_DEFAULT, GEM_LIMITS, gemDefault, gemKindOf, gemOf, gemProblems, gemShortName, holeList, holesText, isGemItem, setMaxLevel, starPercent, starsText } from './gems.ts'

test('mặc định hợp lệ, đúng số của world.toml', () => {
  assert.deepEqual(gemProblems(GEM_DEFAULT), [])
  assert.equal(GEM_DEFAULT.max_level, 6)
  assert.equal(GEM_DEFAULT.stats.length, 10)
  assert.deepEqual(GEM_DEFAULT.stats[6], [20, 40, 70, 110, 160, 220])
  assert.deepEqual(GEM_DEFAULT.craft.map((c) => c.blood), [1, 4, 16, 64, 256, 1024])
  assert.deepEqual(GEM_DEFAULT.holes.map((h) => h.item), [910, 910, 910, 910, 910, 911])
  assert.equal(starPercent(GEM_DEFAULT, 10), 10)
  assert.deepEqual(GEM_DEFAULT.fuse_rates, [50, 75, 100])
})

test('không có gem thì theo mặc định; bản sao không dính mặc định', () => {
  assert.equal(gemOf({}), GEM_DEFAULT)
  const g = gemDefault()
  g.stats[0][0] = 99
  assert.equal(GEM_DEFAULT.stats[0][0], 1)
  // Các dòng stats của mặc định là mảng riêng (sửa một loại không đổi loại khác).
  assert.notEqual(GEM_DEFAULT.stats[0], GEM_DEFAULT.stats[1])
})

test('đổi số cấp: thêm cột chép cột cuối, bớt thì cắt, vẫn hợp lệ', () => {
  const up = setMaxLevel(GEM_DEFAULT, 7)
  assert.equal(up.max_level, 7)
  assert.deepEqual(up.stats[6], [20, 40, 70, 110, 160, 220, 220])
  assert.deepEqual(up.craft[6], { blood: 1024, gold: 1024, fee: 1_500_000 })
  assert.equal(up.inlay_fee.length, 7)
  assert.equal(up.unsocket_kim[6], 6)
  assert.deepEqual(gemProblems(up), [])
  const down = setMaxLevel(GEM_DEFAULT, 3)
  assert.deepEqual(down.stats[4], [2, 4, 6])
  assert.deepEqual(gemProblems(down), [])
  assert.equal(setMaxLevel(GEM_DEFAULT, 99).max_level, 15)
  assert.equal(GEM_DEFAULT.max_level, 6)
})

test('lỗi như server, cùng câu, cùng thứ tự', () => {
  const g = gemDefault()
  g.stats[0].pop()
  g.stats[1][0] = 100_001
  g.inlay_fee.push(1)
  g.craft[0].gold = 0
  g.craft_weights = Array(10).fill(0)
  g.holes = []
  g.stars[0].pct = 101
  g.fuse_rates = [0, 75, 100]
  g.unsocket_kim[0] = 1_000_000_001
  assert.deepEqual(gemProblems(g), [
    'smith: gem.stats cần 10 dòng (loại 1..10), mỗi dòng 6 số (cấp 1..6)',
    'smith: gem.stats mỗi số tối đa 100000',
    'smith: gem.inlay_fee cần đúng 6 dòng (cấp 1..6)',
    'smith: gem.craft cần blood, gold từ 1',
    'smith: gem.craft_weights cần 10 số, không được toàn 0',
    'smith: gem.holes cần 1–6 dòng',
    'smith: gem.stars cần count 1–12 (ô đá của client), pct 0–100',
    'smith: gem.fuse_rates cần 1–100',
    'smith: gem phí, Kim tối đa 1000000000',
  ])
})

test('số búa / Đá Tăng Sao một bước tối đa bằng số ô của app (12)', () => {
  const g = gemDefault()
  g.holes[0].count = GEM_LIMITS.stepCountMax
  g.stars[0].count = GEM_LIMITS.stepCountMax
  assert.deepEqual(gemProblems(g), [])
  g.holes[0].count = 13
  g.stars[0].count = 13
  assert.deepEqual(gemProblems(g), ['smith: gem.holes cần count 1–12 (ô búa của client)', 'smith: gem.stars cần count 1–12 (ô đá của client), pct 0–100'])
})

test('bảo thạch rời 900–909', () => {
  assert.equal(gemKindOf(900), 1)
  assert.equal(gemKindOf(909), 10)
  assert.equal(gemKindOf(910), null)
  assert.equal(gemKindOf(899), null)
  assert.ok(isGemItem(904))
  assert.ok(!isGemItem(912))
  assert.ok(isGemItem(1000, 1000))
})

test('chữ lỗ, sao, đá trên món', () => {
  const gems = [
    { hole: 0, kind: 5, kindName: 'Bảo Thạch Tấn Công', level: 3, stat: 'Tấn công', value: 6 },
    { hole: 2, kind: 7, kindName: 'Bảo Thạch Sinh Lực', level: 1, stat: 'Sinh lực', value: 20 },
  ]
  assert.equal(holesText({ holes: 4, gems }), 'Lỗ 2/4')
  assert.equal(holesText({ holes: 0, gems: [] }), null)
  assert.equal(holesText({}), null)
  assert.equal(starsText({ stars: 3 }), '★3')
  assert.equal(starsText({ stars: 0 }), null)
  assert.equal(gemShortName(gems[0]), 'Tấn Công 3')
  assert.equal(gemShortName({ kind: 8, kindName: '', level: 2 }), 'Chí Mạng 2')
  assert.deepEqual(
    holeList({ holes: 4, gems }).map((g) => g?.kind ?? 0),
    [5, 0, 7, 0],
  )
})
