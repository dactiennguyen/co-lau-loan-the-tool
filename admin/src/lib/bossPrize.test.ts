// Ô ngẫu nhiên của quà Boss thế giới: lỗi như server, đổi món, thêm bớt ô.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { addDraw, drawProblems, newPick, pickLockText, pickShares, prizeDrawProblems, qtyText, removeDraw, setPickItem } from './bossPrize.ts'
import type { BossPrize, BossPrizePick } from '@/types'

const pick = (over: Partial<BossPrizePick> = {}): BossPrizePick => ({ item: 415, min: 1, max: 1, weight: 1, locked: true, ...over })

test('ô hợp lệ không có lỗi; lỗi cùng luật với server', () => {
  assert.deepEqual(drawProblems({ picks: [pick(), pick({ item: 40, min: 10_000, max: 30_000, weight: 0 })] }), [])
  assert.deepEqual(drawProblems({ picks: [] }), ['cần từ 1 tới 20 món'])
  assert.deepEqual(drawProblems({ picks: [pick({ weight: 0 })] }), ['tỉ lệ các món đều bằng 0'])
  assert.deepEqual(drawProblems({ picks: [pick({ item: 42 })] }), ['quà boss thế giới không nhận Kim'])
  assert.deepEqual(drawProblems({ picks: [pick({ min: 5, max: 4 })] }), ['số lượng cần 1 ≤ ít nhất ≤ nhiều nhất ≤ 65.535'])
  assert.deepEqual(drawProblems({ picks: [pick({ max: 65_536 })] }), ['số lượng cần 1 ≤ ít nhất ≤ nhiều nhất ≤ 65.535'])
  assert.deepEqual(drawProblems({ picks: [pick({ item: 41, max: 65_536 })] }), [], 'tiền được quá 65.535')
  assert.deepEqual(drawProblems({ picks: [pick({ lock_rate: 10_001 })] }), ['lock_rate 0–10000'])
  assert.deepEqual(drawProblems({ picks: [pick({ item: 40, lock_rate: 0 })] }), ['tiền không đặt lock_rate'])
})

test('đổi món sang tiền bỏ tỉ lệ khoá; sang vật phẩm kéo số lượng về 65.535', () => {
  const p = pick({ lock_rate: 3000, locked: false })
  setPickItem(p, 40)
  assert.deepEqual(p, { item: 40, min: 1, max: 1, weight: 1, locked: true })
  p.min = 100_000
  p.max = 200_000
  setPickItem(p, 415)
  assert.deepEqual([p.min, p.max], [65_535, 65_535])
})

test('câu ngắn của món và % trong ô', () => {
  assert.equal(qtyText(pick({ min: 2, max: 2 })), '×2')
  assert.equal(qtyText(pick({ item: 40, min: 10_000, max: 30_000 })), '×10.000–30.000')
  assert.deepEqual([pickLockText(pick()), pickLockText(pick({ locked: false })), pickLockText(pick({ lock_rate: 5000 })), pickLockText(pick({ item: 41 }))], ['Khóa', 'Không khóa', 'Khóa 50%', ''])
  assert.deepEqual(pickShares({ picks: [pick({ weight: 6 }), pick({ weight: 3 }), pick({ weight: 1 })] }), [60, 30, 10])
  assert.deepEqual(pickShares({ picks: [pick({ weight: 0 })] }), [0])
})

test('thêm ô, bỏ ô cuối thì quà về dạng cũ; món cố định cộng ô không quá 20', () => {
  const p: BossPrize = { xu: 0, xu_khoa: 0, items: [] }
  addDraw(p)
  assert.deepEqual(p.random, [{ picks: [newPick(10_000)] }])
  assert.deepEqual(prizeDrawProblems(p), [])
  p.random![0].picks = []
  assert.deepEqual(prizeDrawProblems(p), ['Ô ngẫu nhiên 1: cần từ 1 tới 20 món'])
  removeDraw(p, 0)
  assert.equal('random' in p, false)
  const full: BossPrize = { xu: 0, xu_khoa: 0, items: Array.from({ length: 20 }, () => [415, 1] as [number, number]), random: [{ picks: [pick()] }] }
  assert.deepEqual(prizeDrawProblems(full), ['Món cố định cộng số ô ngẫu nhiên không quá 20'])
})
