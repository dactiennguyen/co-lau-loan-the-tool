import assert from 'node:assert/strict'
import { test } from 'node:test'
import { isOff, isShown, menuRows, npcsWithMenu, setOff, staleOff, type NpcMenuRules } from './npcMenu.ts'

const smith = {
  id: 161,
  name: 'Thợ Rèn',
  map: 1,
  x: 0,
  y: 0,
  shop: [],
  menu: [{ label: 'Luyện đá' }, { label: 'Bảo thạch', menu: [{ label: 'Đục lỗ' }, { label: 'Khảm bảo thạch' }] }],
}
const tailor = { id: 103, name: 'Thợ May', map: 1, x: 0, y: 0, shop: [], menu: [{ label: 'Nón Nam\n[Xu]' }, { label: 'Đóng' }] }
const rules = (...off: NpcMenuRules['off']): NpcMenuRules => ({ off })

test('npc_menu: tắt rồi bật lại một nút, nhãn hai dòng khớp nhãn một dòng', () => {
  const off = setOff(rules(), 103, 'Nón Nam\n[Xu]', true)
  assert.deepEqual(off, [{ npc: 103, label: 'Nón Nam [Xu]' }])
  assert.ok(isOff({ off }, 103, 'Nón Nam\n[Xu]'))
  assert.ok(!isOff({ off }, 161, 'Nón Nam\n[Xu]'), 'chỉ NPC đó')
  assert.deepEqual(setOff({ off }, 103, 'Nón Nam\n[Xu]', true), off, 'tắt hai lần vẫn một dòng')
  assert.deepEqual(setOff({ off }, 103, 'Nón Nam\n[Xu]', false), [])
})

test('npc_menu: nhóm tắt hết nút con thì cả nhóm ẩn', () => {
  const gem = smith.menu[1]
  assert.ok(isShown(rules({ npc: 161, label: 'Đục lỗ' }), 161, gem))
  assert.ok(!isShown(rules({ npc: 161, label: 'Đục lỗ' }, { npc: 161, label: 'Khảm bảo thạch' }), 161, gem))
  assert.ok(!isShown(rules({ npc: 161, label: 'Bảo thạch' }), 161, gem))
})

test('npc_menu: NPC nhiều nút trước, bỏ NPC không có menu và dòng Đóng', () => {
  const ok = { ...tailor, id: 5, menu: undefined }
  assert.deepEqual(npcsWithMenu([tailor, ok, smith]).map((n) => n.id), [161, 103])
  assert.deepEqual(menuRows(tailor.menu).map((r) => r.label), ['Nón Nam\n[Xu]'])
  assert.deepEqual(npcsWithMenu(undefined), [])
})

test('npc_menu: dòng tắt không còn nút nào khớp', () => {
  const r = rules({ npc: 161, label: 'Đục lỗ' }, { npc: 161, label: 'Tách đá' }, { npc: 9, label: 'X' })
  assert.deepEqual(staleOff(r, [smith]), [{ npc: 161, label: 'Tách đá' }, { npc: 9, label: 'X' }])
  assert.deepEqual(staleOff(r, undefined), [], 'chưa đọc được NPC thì không báo')
})
