import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { MapBossDef } from '@/types'
import { ROAM_KEEP, isPlain, isRoam, resetPart, zoneRanges } from './mapBoss.ts'

const boss = (spawn: number, hp: number | null, roam?: string): MapBossDef => ({
  spawn,
  enabled: true,
  hp,
  zones: [0],
  count: 0,
  respawn_secs: null,
  ...(roam ? { roam } : {}),
})

test('zoneRanges: gộp khu liền nhau', () => {
  assert.equal(zoneRanges([8, 0, 1, 2, 5, 7]), '0–2, 5, 7–8')
  assert.equal(zoneRanges([]), '')
})

test('resetPart: chỉ trả phần của tab về mặc định, phần kia và thứ tự giữ nguyên', () => {
  const defaults = [boss(1, null), boss(2, 10, 'A'), boss(3, null)]
  const draft = [boss(1, 5), boss(2, 99, 'A'), boss(3, 7)]
  assert.deepEqual(resetPart(draft, defaults, isRoam), [boss(1, 5), boss(2, 10, 'A'), boss(3, 7)])
  assert.deepEqual(resetPart(draft, defaults, isPlain), [boss(1, null), boss(2, 99, 'A'), boss(3, null)])
})

test('resetPart: thêm lại dòng thiếu, dòng không có trong mặc định của tab kia vẫn giữ, không dùng chung vùng nhớ', () => {
  const defaults = [boss(1, null), boss(2, 10, 'A')]
  const out = resetPart([boss(9, 1)], defaults, isRoam)
  assert.deepEqual(out, [boss(2, 10, 'A'), boss(9, 1)])
  assert.notEqual(out[0], defaults[1])
})

test('resetPart: Yêu Ma về mặc định vẫn giữ quà đã đặt, bản đồ thêm lại lấy quà của nhóm', () => {
  const prizes = [{ chance: 1, picks: [{ item: 42, qty: 1, weight: 1 }] }] as unknown as MapBossDef['prizes']
  const last_hit = [{ item: 748, qty: 1, weight: 1 }] as unknown as MapBossDef['last_hit']
  const defaults = [boss(1, null), boss(2, 10, 'Mới'), boss(3, 10, 'Mới'), boss(4, 10, 'B')]
  const draft: MapBossDef[] = [boss(1, 5), { ...boss(2, 99, 'Cũ'), fight: 'timed', prizes, last_hit }, boss(4, 7, 'B')]
  const out = resetPart(draft, defaults, isRoam, ROAM_KEEP)
  assert.deepEqual(out, [boss(1, 5), { ...boss(2, 10, 'Mới'), prizes, last_hit }, { ...boss(3, 10, 'Mới'), prizes, last_hit }, boss(4, 10, 'B')])
  assert.notEqual(out[1].prizes, out[2].prizes)
  assert.equal('prizes' in defaults[1], false)
})
