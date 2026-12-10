// Luật chung sứ quân (clanCore.ts): kiểm bản nháp như server, bảng theo cấp. Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import type { ClanCore } from '@/types/rules'
import { CLAN_CORE_DEFAULT, clanCoreProblems, fallsAt, levelRows, xuForWeeklyMerit } from './clanCore.ts'

const core = (patch: Partial<ClanCore> = {}): ClanCore => ({ ...structuredClone(CLAN_CORE_DEFAULT), ...patch })

test('clanCoreProblems: mặc định đúng', () => {
  assert.deepEqual(clanCoreProblems(core(), 150), [])
})

test('clanCoreProblems: bảng giảm dần, sai số ô, chia cho 0, cấp lập quá cấp tối đa', () => {
  const p = clanCoreProblems(
    core({
      capacity: [20, 25, 30, 35, 30, 45, 50, 55, 60, 65],
      prestige_need: [0, 4000, 9500, 18000, 29500, 45000, 65000, 90000, 120000],
      upkeep: [0, 10000],
      xu_per_merit: 0,
      create_level: 151,
      invite_seconds: 5,
    }),
    150,
  )
  for (const want of [
    'clan_core: capacity không được giảm dần (ô 4 là 35, ô 5 là 30)',
    'clan_core: prestige_need ô 1 phải từ 1',
    'clan_core: upkeep cần đúng 10 số (đang có 2)',
    'clan_core: xu_per_merit phải từ 1',
    'clan_core: create_level phải từ 1 đến 150 (cấp tối đa)',
    'clan_core: invite_seconds phải từ 10 đến 600',
  ]) {
    assert.ok(
      p.some((x) => x.startsWith(want)),
      `${want}: ${p.join(' | ')}`,
    )
  }
  assert.equal(p.length, 6)
})

test('clanCoreProblems: giá thấp hơn cấp trước vẫn được (chỉ Thanh thế và quân số không được giảm)', () => {
  assert.deepEqual(clanCoreProblems(core({ upgrade_cost: [9, 8, 7, 6, 5, 4, 3, 2, 1], upkeep: [5, 4, 3, 2, 1, 0, 0, 0, 0, 0] }), 150), [])
})

test('levelRows: mười dòng, cấp 10 không có lên cấp', () => {
  const rows = levelRows(core())
  assert.equal(rows.length, 10)
  assert.deepEqual(rows[0], { level: 1, capacity: 20, upkeep: 0, prestige: 1000, cost: 50000 })
  assert.deepEqual(rows[9], { level: 10, capacity: 65, upkeep: 50000, prestige: undefined, cost: undefined })
})

test('fallsAt, xuForWeeklyMerit', () => {
  assert.ok(fallsAt([1, 3, 2], 2))
  assert.ok(!fallsAt([1, 3, 2], 1))
  assert.ok(!fallsAt([1, 3, 2], 0))
  assert.equal(xuForWeeklyMerit(core()), 10_000)
  assert.equal(xuForWeeklyMerit(core({ donate_merit_week: 0 })), 1000)
})
