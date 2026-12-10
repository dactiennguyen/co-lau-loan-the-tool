// Nhóm vật phẩm (itemGroups.ts): mã, chỗ dùng, lỗi như server, phần từng món. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { DropBand, ItemGroup } from '@/types'
import { itemGroupUses, itemGroupsProblems, itemShares, keyError, keyFromName } from './itemGroups.ts'

const band = (min: number, max: number, keys: string[][]): DropBand => ({
  min_level: min,
  max_level: max,
  rolls: [],
  chests: keys.map((ks) => ({ name: 'Rương', chance: 0.5, groups: ks.map((k) => ({ weight: 1, items: [], item_group: k, min: 1, max: 1, quality: 1 })) })),
})

test('keyError, keyFromName', () => {
  assert.equal(keyError('nguyen_lieu_1', []), undefined)
  assert.equal(keyError('', []), 'Mã không được để trống')
  assert.match(keyError('Đá', []) ?? '', /chữ thường không dấu/)
  assert.match(keyError('a'.repeat(41), []) ?? '', /tối đa 40/)
  assert.equal(keyError('tien', ['tien']), 'Mã đã có')
  assert.equal(keyFromName('Nguyên liệu Bậc 1'), 'nguyen_lieu_bac_1')
  assert.equal(keyFromName('Đá quý!'), 'da_quy')
})

test('itemGroupUses: mỗi bảng, mỗi rương một chỗ, không lặp', () => {
  const uses = itemGroupUses([
    { name: 'drop_band', bands: [band(21, 30, [['nl1', 'nl1'], ['tien']])] },
    { name: 'luyen_nguc.drop_bands', bands: [band(1, 999, [['linh_chau', 'nl1']])] },
  ])
  assert.deepEqual(Object.fromEntries(uses), {
    nl1: ['drop_band 21–30 rương 1', 'luyen_nguc.drop_bands 1–999 rương 1'],
    tien: ['drop_band 21–30 rương 2'],
    linh_chau: ['luyen_nguc.drop_bands 1–999 rương 1'],
  })
})

test('itemGroupsProblems: nhóm đang dùng, mã, tên, món', () => {
  const known = (id: number) => id < 1000
  const uses = new Map([['tien', ['drop_band 1–10 rương 2']]])
  const ok: ItemGroup[] = [{ key: 'tien', name: 'Tiền', items: [41, 40] }]
  assert.deepEqual(itemGroupsProblems(ok, known, uses), [])
  assert.deepEqual(itemGroupsProblems([], known, uses), ['item_groups: nhóm tien đang được dùng ở drop_band 1–10 rương 2; không bỏ hay đổi mã được (đổi bảng rơi sang nhóm khác trước)'])
  assert.deepEqual(itemGroupsProblems([...ok, { key: 'Moi', name: ' ', items: [] }, { key: 'tien', name: 'X', items: [5000] }], known, uses), [
    'item_group Moi: mã chỉ gồm chữ thường không dấu, số, dấu _ (tối đa 40 ký tự)',
    'item_group Moi: tên nhóm rỗng',
    'item_group Moi: không có món nào',
    'item_group tien: mã nhóm rỗng hay trùng',
    'item_group tien: vật phẩm 5000 không có',
  ])
})

test('itemShares: mã lặp lại là nhiều phần hơn', () => {
  assert.deepEqual(itemShares([1, 2, 1, 1]), [
    { id: 1, n: 3, share: 0.75 },
    { id: 2, n: 1, share: 0.25 },
  ])
})
