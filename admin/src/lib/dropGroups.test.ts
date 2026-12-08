// Chạy: npm test (node --test). Không nằm trong bản build.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { convertibleLevel, expand, gearGroup, noneChance, gearLevels, gearOfLevel, perHundred, rollPool, shares, withItems, type GearInfo } from './dropGroups.ts'

test('dropGroups: mã lặp ↔ số phần, giữ thứ tự', () => {
  assert.deepEqual(shares([411, 411, 412]), [
    { id: 411, parts: 2 },
    { id: 412, parts: 1 },
  ])
  assert.deepEqual(expand(shares([413, 414, 413, 414, 413])), [413, 413, 413, 414, 414])
  assert.deepEqual(expand([{ id: 5, parts: 0 }]), [5])
  // Bỏ một món, thêm một món: món còn lại giữ số phần, món mới 1 phần.
  assert.deepEqual(withItems([411, 411, 412], [411, 413]), [411, 411, 413])
})

const g = (id: number, level: number, slot = 'hat', rollable = true): GearInfo => ({ id, kind: 'Trang bị', level, slot, rollable })
const all: GearInfo[] = [
  g(50, 21),
  g(59, 21, 'armor'),
  g(61, 21, 'shoes'),
  g(375, 21, 'ring', false), // Luyện Ngục: chỉ số cố định
  g(393, 51, 'wing'),
  g(60, 51, 'weapon'),
  g(423, 1, 'pet'),
  { id: 411, kind: 'Đá', level: 0, rollable: false },
]
const defs = new Map(all.map((d) => [d.id, d]))

test('dropGroups: trang bị thường theo cấp (không Luyện Ngục, cánh, thú)', () => {
  assert.deepEqual(gearOfLevel(all, 21), [50, 59, 61])
  assert.deepEqual(gearLevels(all), [21, 51])
})

test('dropGroups: nhận dòng "trang bị cấp L" và món còn thiếu', () => {
  assert.deepEqual(gearGroup([59, 50, 61], defs, all), { level: 21, count: 3, missing: [] })
  assert.deepEqual(gearGroup([50, 59], defs, all), { level: 21, count: 2, missing: [61] })
  assert.equal(gearGroup([50, 375], defs, all), null, 'Luyện Ngục không phải trang bị thường')
  assert.equal(gearGroup([60, 393], defs, all), null, 'cánh không tính')
  assert.equal(gearGroup([50], defs, all), null, 'một món thì không gom')
  assert.equal(gearGroup([50, 60], defs, all), null, 'khác cấp')
  assert.equal(gearGroup([50, 50, 59], defs, all), null, 'có lặp (chỉnh phần)')
  assert.equal(gearGroup([50, 411], defs, all), null, 'lẫn món khác')
  assert.equal(gearGroup([50, 999], defs, all), null, 'chưa tải tên')
})

test('dropGroups: trung bình mỗi 100 trận', () => {
  assert.deepEqual(perHundred(0.44, 121, 148), { times: 44, qty: 44 * 134.5 })
  assert.equal(perHundred(0.039, 1, 1).times.toFixed(1), '3.9')
})

test('dropGroups: tỉ lệ không rơi gì = tích (1 − tỉ lệ)', () => {
  assert.equal(noneChance([]), 1)
  assert.ok(Math.abs(noneChance([{ chance: 0.5 }, { chance: 0.2 }]) - 0.4) < 1e-12)
  assert.equal(noneChance([{ chance: 1 }, { chance: 0.3 }]), 0)
  // Bỏ dòng tiền: chỉ tính dòng món.
  assert.ok(Math.abs(noneChance([{ chance: 0.44, m: 1 }, { chance: 0.2, m: 0 }], (r) => r.m === 1) - 0.8) < 1e-12)
})

test('dropGroups: dòng gear_level bốc mọi trang bị thường của cấp, như server', () => {
  assert.deepEqual(rollPool({ items: [], gear_level: 21 }, all), [50, 59, 61])
  assert.deepEqual(rollPool({ items: [411, 411] }, all), [411, 411])
  // Thêm trang bị cấp 21 vào bảng món: dòng tự có món đó.
  assert.deepEqual(rollPool({ items: [], gear_level: 21 }, [...all, g(70, 21, 'ring')]), [50, 59, 61, 70])
  assert.deepEqual(rollPool({ items: [], gear_level: 7 }, all), [])
})

test('dropGroups: chỉ dòng đủ món mới đổi được sang tự cập nhật', () => {
  assert.equal(convertibleLevel([61, 50, 59], defs, all), 21)
  assert.equal(convertibleLevel([50, 59], defs, all), null, 'thiếu món')
  assert.equal(convertibleLevel([411, 412], defs, all), null, 'không phải trang bị')
})

test('dropGroups: dòng gear_level (items rỗng) vẫn tính vào "không ra món"', () => {
  assert.ok(Math.abs(noneChance([{ chance: 0.5, items: [], gear_level: 21 }, { chance: 0.2, items: [] }]) - 0.5) < 1e-12)
})
