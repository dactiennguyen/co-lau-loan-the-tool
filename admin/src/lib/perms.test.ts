// Chạy: npm test. Bảng quyền chép theo server (docs/rules/admin.md#vai-trò-và-quyền).
import { test } from 'node:test'
import assert from 'node:assert/strict'
import {
  ALL_PERMS,
  CONFIG_KEY_GROUP,
  GROUPS,
  ROLES,
  hasAll,
  keyEditNeed,
  keyViewNeed,
  mailNeed,
  needName,
  normalize,
  effective,
  GRANTABLE,
  permName,
  roleOf,
} from './perms.ts'

test('16 quyền: 8 nhóm (6 có Sửa) + Tặng đồ/tiền + Quản lý tài khoản', () => {
  assert.equal(ALL_PERMS.length, 16)
  assert.equal(new Set(ALL_PERMS).size, 16)
  assert.deepEqual(
    GROUPS.filter((g) => !g.edit).map((g) => g.id),
    ['config', 'logs'],
  )
})

test('hai loại: Super admin mọi quyền, Admin thường mới tạo chỉ Xem, chỉ Super admin có accounts', () => {
  assert.deepEqual(ROLES.map((r) => r.id), ['super', 'admin'])
  assert.deepEqual(roleOf('super')!.perms, ALL_PERMS)
  assert.ok(roleOf('admin')!.perms.every((p) => p.endsWith('.view')))
  assert.equal(roleOf('admin')!.perms.length, GROUPS.length)
  assert.deepEqual(GRANTABLE, ALL_PERMS.filter((p) => p !== 'accounts'))
})

test('effective: như server', () => {
  assert.deepEqual(effective('super', []), ALL_PERMS)
  assert.deepEqual(effective('admin', []), [])
  assert.deepEqual(effective('admin', ['commands.edit', 'gift', 'accounts']), ['commands.view', 'commands.edit', 'gift'])
})

test('normalize: Sửa kéo theo Xem; bỏ Xem thì bỏ cả Sửa', () => {
  assert.deepEqual(normalize(['world.edit']), ['world.view', 'world.edit'])
  assert.deepEqual(normalize(['world.edit', 'world.view'], ['world.view']), [])
  assert.deepEqual(normalize(['gift', 'logs.view']), ['logs.view', 'gift'])
  assert.deepEqual(normalize(['la.view', 'watch.view']), ['watch.view'])
})

test('hasAll: cần đủ, chưa tải quyền là không', () => {
  assert.ok(hasAll(['a.view'] as never, undefined))
  assert.ok(hasAll(new Set(['watch.view', 'gift']), ['watch.view', 'gift']))
  assert.ok(!hasAll(new Set(['watch.view']), ['watch.view', 'gift']))
  assert.ok(!hasAll(undefined, 'watch.view'))
  assert.ok(hasAll(undefined, []))
})

test('khoá cấu hình: đủ 56 khoá, gift_codes cần thêm Tặng đồ/tiền', () => {
  assert.equal(Object.keys(CONFIG_KEY_GROUP).length, 56)
  assert.deepEqual(keyViewNeed('site'), ['commands.view'])
  assert.deepEqual(keyEditNeed('site'), ['commands.edit'])
  assert.deepEqual(keyEditNeed('login_notice'), ['commands.edit'])
  assert.deepEqual(keyEditNeed('elements'), ['world.edit'])
  assert.deepEqual(keyEditNeed('item_groups'), ['world.edit'])
  assert.deepEqual(keyEditNeed('mob_ai'), ['world.edit'])
  assert.deepEqual(keyEditNeed('npc_menu'), ['world.edit'])
  assert.deepEqual(keyEditNeed('battle'), ['world.edit'])
  assert.deepEqual(keyEditNeed('ground'), ['world.edit'])
  assert.deepEqual(keyEditNeed('activity'), ['rewards.edit'])
  assert.deepEqual(keyViewNeed('gold_bar'), ['rewards.view'])
  assert.deepEqual(keyEditNeed('gold_bar'), ['rewards.edit'])
  assert.deepEqual(keyViewNeed('clan_raid'), ['events.view'])
  assert.deepEqual(keyViewNeed('clan_rules'), ['events.view'])
  assert.deepEqual(keyEditNeed('clan_war'), ['events.edit'])
  assert.deepEqual(keyEditNeed('trials'), ['events.edit'])
  assert.deepEqual(keyEditNeed('clan_core'), ['events.edit'])
  assert.deepEqual(keyEditNeed('pets'), ['economy.edit'])
  assert.deepEqual(keyEditNeed('exp_potions'), ['rewards.edit'])
  assert.deepEqual(keyEditNeed('spend_event'), ['rewards.edit'])
  assert.deepEqual(keyViewNeed('topup_event'), ['rewards.view'])
  assert.deepEqual(keyEditNeed('topup_event'), ['rewards.edit'])
  assert.deepEqual(keyEditNeed('snow_event'), ['rewards.edit'])
  assert.deepEqual(keyEditNeed('clan_siege'), ['events.edit'])
  assert.deepEqual(keyViewNeed('shops'), ['economy.view'])
  assert.deepEqual(keyEditNeed('market'), ['economy.edit'])
  assert.deepEqual(keyViewNeed('donate'), ['economy.view'])
  assert.deepEqual(keyEditNeed('donate'), ['economy.edit'])
  assert.deepEqual(keyEditNeed('referral'), ['economy.edit'])
  assert.deepEqual(keyEditNeed('profile'), ['economy.edit'])
  assert.deepEqual(keyEditNeed('alerts'), ['watch.edit'])
  assert.deepEqual(keyViewNeed('package_guard'), ['watch.view'])
  assert.deepEqual(keyEditNeed('package_guard'), ['watch.edit'])
  assert.deepEqual(keyViewNeed('gift_codes'), ['rewards.view', 'gift'])
  assert.deepEqual(keyEditNeed('gift_codes'), ['rewards.edit', 'gift'])
})

test('thư: có đồ hay tiền thì cần Tặng đồ/tiền', () => {
  assert.deepEqual(mailNeed({ xu: 0, items: [] }), ['commands.edit'])
  assert.deepEqual(mailNeed({ kim: 1 }), ['commands.edit', 'gift'])
  assert.deepEqual(mailNeed({ items: [{}] }), ['commands.edit', 'gift'])
})

test('tên quyền', () => {
  assert.equal(permName('world.edit'), 'Thế giới (Sửa)')
  assert.equal(permName('logs.view'), 'Nhật ký (Xem)')
  assert.equal(needName(['rewards.edit', 'gift']), 'Phần thưởng (Sửa), Tặng đồ/tiền')
})
