// Đợt sự kiện và bảng mốc của Lật hình may mắn (khoá `lucky_flip`), Mốc tiêu (khoá `spend_event`) và Mốc nạp (khoá
// `topup_event`): các hàm thuần của các trang. Giới hạn chép theo server (core::lucky::config, core::spend::config); server mới
// là chốt chặn thật (Kiểm tra, Áp dụng đều kiểm lại).
import type { LuckyMilestone, LuckyMilestoneItem, LuckyRules } from '@/types'

export const MILESTONE_LIMITS = {
  milestonesMax: 20,
  itemsMax: 10,
  needMax: 1_000_000,
  qtyMax: 999,
  moneyMax: 1_000_000,
} as const

/**
 * Khác nhau giữa các trang: đơn vị của `need`, `need` lớn nhất, số tiền lớn nhất của một món quà, mốc mới cách mốc lớn nhất
 * bao nhiêu.
 */
export interface MilestoneKind {
  unit: string
  needMax: number
  moneyMax: number
  step: number
}

export const LUCKY_KIND: MilestoneKind = { unit: 'lượt', needMax: MILESTONE_LIMITS.needMax, moneyMax: MILESTONE_LIMITS.moneyMax, step: 10 }
export const SPEND_KIND: MilestoneKind = { unit: 'Kim', needMax: MILESTONE_LIMITS.needMax, moneyMax: 100_000_000, step: 100 }
/** Mốc nạp (khoá `topup_event`): `need` là số tiền nạp (đồng), tới 1 tỉ. */
export const TOPUP_KIND: MilestoneKind = { unit: 'đ', needMax: 1_000_000_000, moneyMax: 100_000_000, step: 100_000 }
/** Hai bảng mốc của Sự kiện Noel (khoá `snow_event`): số hộp đã mở, số Khối Tuyết đã đắp. */
export const SNOW_BOX_KIND: MilestoneKind = { unit: 'hộp', needMax: MILESTONE_LIMITS.needMax, moneyMax: 100_000_000, step: 100 }
export const SNOW_BUILD_KIND: MilestoneKind = { unit: 'khối', needMax: MILESTONE_LIMITS.needMax, moneyMax: 100_000_000, step: 10 }

/** Mã tiền (`wallet::Currency::of_item`): 40 Xu, 42 Kim; bỏ qua khoá. */
export const isMoney = (item: number) => item === 40 || item === 42

const DAY_MS = 86_400_000
const VN_OFFSET_MS = 7 * 3_600_000

/** Số ngày (giờ Việt Nam, UTC+7 không đổi giờ) kể từ 01/01/1970 của ngày chứa `ms`. */
export const vnDay = (ms: number) => Math.floor((ms + VN_OFFSET_MS) / DAY_MS)

export type EventStatus = 'off' | 'upcoming' | 'running' | 'ended'

export const STATUS_LABEL: Record<EventStatus, string> = {
  off: 'Tắt',
  upcoming: 'Chưa bắt đầu',
  running: 'Đang diễn ra',
  ended: 'Đã kết thúc',
}

type EventFields = Pick<LuckyRules, 'event_start' | 'event_end' | 'milestones'>

/** Đợt hợp lệ và có mốc: server đếm lượt và gửi quà mốc. */
export function eventOn(r: EventFields): boolean {
  return r.event_start > 0 && r.event_end > r.event_start && r.milestones.length > 0
}

/** Trạng thái đợt lúc `now` (ms Unix), như server: trong đợt khi `start ≤ now < end`. */
export function eventStatus(r: EventFields, now: number): EventStatus {
  if (!eventOn(r)) return 'off'
  if (now < r.event_start) return 'upcoming'
  return now < r.event_end ? 'running' : 'ended'
}

/** Số ngày lịch (giờ Việt Nam) của đợt, tính cả ngày đầu (của `start`) và ngày cuối (của `end − 1`); đợt sai thì 0. */
export function eventDays(start: number, end: number): number {
  if (!(start > 0) || !(end > start)) return 0
  return vnDay(end - 1) - vnDay(start) + 1
}

/** Lỗi của đợt (như server): chỉ đặt một đầu, hay kết thúc không sau bắt đầu. `null` là hợp lệ (kể cả không đặt). */
export function eventError(start: number, end: number): string | null {
  if (start === 0 && end === 0) return null
  if (start <= 0 || end <= 0) return 'Cần đặt cả giờ bắt đầu và giờ kết thúc (hay xoá cả hai)'
  if (end <= start) return 'Giờ kết thúc phải sau giờ bắt đầu'
  return null
}

/** Lỗi `need` của mốc `i`: ngoài 1–`kind.needMax` hay trùng mốc khác. */
export function needError(list: LuckyMilestone[], i: number, kind = LUCKY_KIND): string | null {
  const need = list[i].need
  if (!Number.isInteger(need) || need < 1 || need > kind.needMax) return `cần 1–${kind.needMax.toLocaleString('vi-VN')} ${kind.unit}`
  if (list.some((m, j) => j !== i && m.need === need)) return 'trùng mốc khác'
  return null
}

/** Số lượng lớn nhất của một món: 999 món; tiền theo trang (Lật hình 1.000.000, Mốc tiêu, Mốc nạp 100.000.000). */
export const qtyMax = (item: number, kind = LUCKY_KIND) => (isMoney(item) ? kind.moneyMax : MILESTONE_LIMITS.qtyMax)

/** Hai món trùng trong một mốc: cùng món và cùng khoá; tiền thì cùng mã là trùng. */
const sameItem = (a: LuckyMilestoneItem, b: LuckyMilestoneItem) =>
  a.item === b.item && (isMoney(a.item) || a.locked === b.locked)

/** Lỗi món `k` của một mốc: số lượng ngoài giới hạn, khai trùng (`known` cho biết món có thật; bỏ qua thì không kiểm). */
export function itemError(items: LuckyMilestoneItem[], k: number, known?: (item: number) => boolean, kind = LUCKY_KIND): string | null {
  const it = items[k]
  if (!isMoney(it.item) && known && !known(it.item)) return `món ${it.item} không có`
  const most = qtyMax(it.item, kind)
  if (!Number.isInteger(it.qty) || it.qty < 1 || it.qty > most) return `cần 1–${most.toLocaleString('vi-VN')}`
  if (items.some((o, j) => j < k && sameItem(o, it))) return 'khai trùng'
  return null
}

/** Mọi lỗi của phần đợt + mốc, mỗi lỗi một dòng (như `problems` của server). */
export function milestoneProblems(r: EventFields, known?: (item: number) => boolean, kind = LUCKY_KIND): string[] {
  const out: string[] = []
  const ev = eventError(r.event_start, r.event_end)
  if (ev) out.push(`Đợt sự kiện: ${ev}`)
  const list = r.milestones
  if (list.length > MILESTONE_LIMITS.milestonesMax) out.push(`Tối đa ${MILESTONE_LIMITS.milestonesMax} mốc`)
  const ids = new Set<number>()
  list.forEach((m, i) => {
    const at = `Mốc ${m.need.toLocaleString('vi-VN')} ${kind.unit}`
    if (ids.has(m.id)) out.push(`${at}: mã ${m.id} trùng`)
    ids.add(m.id)
    const ne = needError(list, i, kind)
    if (ne) out.push(`${at}: ${ne}`)
    if (m.items.length === 0) out.push(`${at}: chưa có quà`)
    if (m.items.length > MILESTONE_LIMITS.itemsMax) out.push(`${at}: tối đa ${MILESTONE_LIMITS.itemsMax} món`)
    m.items.forEach((_, k) => {
      const e = itemError(m.items, k, known, kind)
      if (e) out.push(`${at}, món ${k + 1}: ${e}`)
    })
  })
  return out
}

/** Cảnh báo (không chặn) như server: có giới hạn ngày mà mốc cần nhiều lượt hơn số ngày của đợt × `daily_max`. */
export function unreachable(r: EventFields & Pick<LuckyRules, 'daily_max'>): { most: number; days: number; list: LuckyMilestone[] } | null {
  if (r.daily_max <= 0 || !eventOn(r)) return null
  const days = eventDays(r.event_start, r.event_end)
  const most = days * r.daily_max
  const list = sortByNeed(r.milestones).filter((m) => m.need > most)
  return list.length > 0 ? { most, days, list } : null
}

/** Id mốc lớn nhất từng có: `milestone_seq` (server giữ, cả mốc đã xoá) hay id lớn nhất đang có. */
export function topId(list: LuckyMilestone[], seq = 0): number {
  return list.reduce((a, m) => Math.max(a, m.id), seq)
}

/**
 * Mã cho mốc mới: lớn hơn mọi id từng có (`seq` = `milestone_seq`), không bao giờ dùng lại id của mốc đã xoá: người đã
 * nhận mốc cũ sẽ không nhận mốc mang lại id đó. Mã không đổi khi sửa `need`, để server không gửi lại mốc đã gửi.
 */
export function nextId(list: LuckyMilestone[], seq = 0): number {
  return topId(list, seq) + 1
}

/** Mốc mới: `need` gợi ý = mốc lớn nhất + `kind.step`, một món Xu ×1.000. */
export function newMilestone(list: LuckyMilestone[], seq = 0, kind = LUCKY_KIND): LuckyMilestone {
  const top = list.reduce((a, m) => Math.max(a, m.need), 0)
  return { id: nextId(list, seq), need: Math.min(top + kind.step, kind.needMax), items: [{ item: 40, qty: 1_000, locked: true }] }
}

/** Bản sao xếp tăng theo `need` (cùng `need` thì theo `id`), không đổi mảng gốc. */
export function sortByNeed(list: LuckyMilestone[]): LuckyMilestone[] {
  return [...list].sort((a, b) => a.need - b.need || a.id - b.id)
}

/**
 * Giá trị (Xu) quà của một mốc: Σ số lượng × giá một cái (`value` trả `null` khi chưa có giá: tính 0, `rough` = true).
 */
export function milestoneValue(m: LuckyMilestone, value: (item: number) => number | null): { xu: number; rough: boolean } {
  let xu = 0
  let rough = false
  for (const it of m.items) {
    const v = value(it.item)
    if (v == null) rough = true
    else xu += v * it.qty
  }
  return { xu, rough }
}

/** Tổng giá trị quà các mốc đạt được khi lật đủ `flips` lượt trong đợt. */
export function milestonesValue(list: LuckyMilestone[], flips: number, value: (item: number) => number | null): { xu: number; rough: boolean; count: number } {
  let xu = 0
  let rough = false
  let count = 0
  for (const m of list) {
    if (m.need > flips) continue
    const v = milestoneValue(m, value)
    xu += v.xu
    rough ||= v.rough
    count += 1
  }
  return { xu, rough, count }
}
