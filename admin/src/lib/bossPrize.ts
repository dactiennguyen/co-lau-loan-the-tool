// Ô ngẫu nhiên của quà Boss thế giới (core `boss::PrizeDraw`, docs/rules/boss.md#ô-ngẫu-nhiên): số, câu ngắn và lỗi như server.
import type { BossPrize, BossPrizeDraw, BossPrizePick } from '@/types'
import { LOCK_SCALE, lockText, luckyLock } from './lock.ts'

/** Trần của server: mỗi ô tối đa 20 món; món cố định cộng số ô của một quà tối đa 20 (`REWARD_ITEMS_MAX`). */
export const PRIZE_PICKS_MAX = 20
export const PRIZE_KINDS_MAX = 20
const XU = 40
const XU_KHOA = 41
/** Kim: quà Boss thế giới không nhận. */
export const KIM = 42
const QTY_MAX = 65_535
const MONEY_MAX = 1_000_000_000_000

/** Tiền vào ví của thư (không có khoá): Xu, Xu khóa. */
export const isPrizeMoney = (item: number) => item === XU || item === XU_KHOA

export const pickQtyMax = (item: number) => (isPrizeMoney(item) ? MONEY_MAX : QTY_MAX)

/** Món mặc định khi thêm dòng: 10.000 Xu. */
export const newPick = (weight = 0): BossPrizePick => ({ item: XU, min: 10_000, max: 10_000, weight, locked: true })

/** Đổi món: tiền thì bỏ tỉ lệ khoá (server từ chối), vật phẩm thì kéo số lượng về trần 65.535. */
export function setPickItem(p: BossPrizePick, item: number) {
  p.item = item
  if (isPrizeMoney(item)) {
    p.locked = true
    delete p.lock_rate
  }
  const cap = pickQtyMax(item)
  p.max = Math.min(p.max, cap)
  p.min = Math.min(p.min, p.max)
}

const num = (v: number) => v.toLocaleString('vi-VN')

/** "×3" hay "×1–2". */
export const qtyText = (p: BossPrizePick) => (p.min === p.max ? `×${num(p.min)}` : `×${num(p.min)}–${num(p.max)}`)

/** Câu khoá của một món: tiền thì trống. */
export const pickLockText = (p: BossPrizePick) => (isPrizeMoney(p.item) ? '' : lockText(luckyLock(p)))

/** % ra của từng món trong ô (tổng 100, hay toàn 0 khi mọi trọng số bằng 0). */
export function pickShares(d: BossPrizeDraw): number[] {
  const total = d.picks.reduce((a, p) => a + Math.max(0, p.weight), 0)
  return d.picks.map((p) => (total > 0 ? (Math.max(0, p.weight) * 100) / total : 0))
}

/** Lỗi của một ô, cùng luật với server (`boss::config::draw_problems`). */
export function drawProblems(d: BossPrizeDraw): string[] {
  const out: string[] = []
  if (d.picks.length < 1 || d.picks.length > PRIZE_PICKS_MAX) out.push(`cần từ 1 tới ${PRIZE_PICKS_MAX} món`)
  else if (d.picks.every((p) => p.weight === 0)) out.push('tỉ lệ các món đều bằng 0')
  for (const p of d.picks) {
    const cap = pickQtyMax(p.item)
    if (p.item === KIM) out.push('quà boss thế giới không nhận Kim')
    if (!(Number.isInteger(p.min) && Number.isInteger(p.max)) || p.min < 1 || p.min > p.max || p.max > cap) out.push(`số lượng cần 1 ≤ ít nhất ≤ nhiều nhất ≤ ${num(cap)}`)
    if (p.lock_rate != null && (!Number.isInteger(p.lock_rate) || p.lock_rate < 0 || p.lock_rate > LOCK_SCALE)) out.push(`lock_rate 0–${LOCK_SCALE}`)
    if (isPrizeMoney(p.item) && p.lock_rate != null) out.push('tiền không đặt lock_rate')
  }
  return [...new Set(out)]
}

/** Lỗi của cả quà về ô ngẫu nhiên: từng ô, và món cố định cộng số ô không quá 20. */
export function prizeDrawProblems(p: BossPrize): string[] {
  const draws = p.random ?? []
  const out = draws.flatMap((d, i) => drawProblems(d).map((e) => `Ô ngẫu nhiên ${i + 1}: ${e}`))
  if (p.items.length + draws.length > PRIZE_KINDS_MAX) out.push(`Món cố định cộng số ô ngẫu nhiên không quá ${PRIZE_KINDS_MAX}`)
  return out
}

/** Thêm một ô (một món Xu 100%). */
export function addDraw(p: BossPrize) {
  ;(p.random ??= []).push({ picks: [newPick(10_000)] })
}

/** Bỏ một ô; hết ô thì bỏ cả `random` để quà về đúng dạng cũ. */
export function removeDraw(p: BossPrize, i: number) {
  p.random?.splice(i, 1)
  if (!p.random?.length) delete p.random
}
