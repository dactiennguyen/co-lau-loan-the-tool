// Đổi điểm năng động lấy vật phẩm (`[[activity.items]]` của khoá `activity`): kiểm bản nháp như `activity::problems` của
// server và chữ người chơi thấy. Giới hạn chép theo server; server mới là chốt chặn thật (Kiểm tra, Áp dụng đều kiểm lại).
import type { ActivityItem } from '@/types/rules'

/** Giới hạn của server (`activity/config.rs`). */
export const ACTIVITY_ITEM_LIMITS = {
  rowsMax: 20,
  weeklyMax: 1_000,
  slotsMax: 1_000_000,
  /** `XU_MAX` của server (`data/check.rs`). */
  xuMax: 1_000_000_000_000,
} as const

export type ActivityItemField = 'item' | 'qty' | 'points' | 'xu' | 'weekly' | 'slots'

const between = (v: unknown, lo: number, hi: number) => typeof v === 'number' && Number.isInteger(v) && v >= lo && v <= hi

/**
 * Lỗi từng ô của từng dòng (cùng thứ tự với `items`). `stackOf(mã)`: chồng tối đa của món, `undefined` khi món không có trong
 * bảng vật phẩm (chưa tải xong thì người gọi cho 999 để khỏi báo nhầm).
 */
export function activityItemErrors(
  items: ActivityItem[],
  need: number,
  stackOf: (item: number) => number | undefined,
): Partial<Record<ActivityItemField, string>>[] {
  const L = ACTIVITY_ITEM_LIMITS
  return items.map((r, i) => {
    const out: Partial<Record<ActivityItemField, string>> = {}
    const stack = stackOf(r.item)
    if (stack == null) {
      out.item = 'Món không có'
      return out
    }
    if (items.slice(0, i).some((x) => x.item === r.item)) out.item = 'Trùng món với dòng trên'
    const max = Math.max(stack, 1)
    if (!between(r.qty, 1, max)) out.qty = `1–${max}`
    if (!between(r.points, 1, need)) out.points = `1–${need} (trần điểm tuần)`
    if (!between(r.xu ?? 0, 0, L.xuMax)) out.xu = `0–${L.xuMax.toLocaleString('vi-VN')}`
    if (!between(r.weekly, 1, L.weeklyMax)) out.weekly = `1–${L.weeklyMax}`
    if (!between(r.slots, 1, L.slotsMax)) out.slots = `1–${L.slotsMax.toLocaleString('vi-VN')}`
    return out
  })
}

/** Danh sách lỗi như `problems` của server (`activity: items[i] (món N): …`), cho dữ liệu mẫu. */
export function activityItemsProblems(items: ActivityItem[], need: number, stackOf: (item: number) => number | undefined): string[] {
  const out: string[] = []
  if (items.length > ACTIVITY_ITEM_LIMITS.rowsMax) out.push(`activity: items tối đa ${ACTIVITY_ITEM_LIMITS.rowsMax} dòng`)
  const L = ACTIVITY_ITEM_LIMITS
  items.forEach((r, i) => {
    const at = `activity: items[${i}] (món ${r.item})`
    const stack = stackOf(r.item)
    if (stack == null) {
      out.push(`${at}: món không có`)
      return
    }
    if (items.slice(0, i).some((x) => x.item === r.item)) out.push(`${at}: trùng món với dòng trước`)
    const max = Math.max(stack, 1)
    if (!between(r.qty, 1, max)) out.push(`${at}: qty cần 1–${max}`)
    if (!between(r.points, 1, need)) out.push(`${at}: points cần 1–${need} (need)`)
    if (!between(r.xu ?? 0, 0, L.xuMax)) out.push(`${at}: xu cần 0–${L.xuMax}`)
    if (!between(r.weekly, 1, L.weeklyMax)) out.push(`${at}: weekly cần 1–${L.weeklyMax}`)
    if (!between(r.slots, 1, L.slotsMax)) out.push(`${at}: slots cần 1–${L.slotsMax}`)
  })
  return out
}

/** Giá một lần đổi (i18n `activity.price`, `activity.price_xu`): điểm, cộng Xu khi có. */
export function itemPrice(r: Pick<ActivityItem, 'points' | 'xu'>): string {
  return r.xu ? `${r.points} điểm + ${r.xu.toLocaleString('vi-VN')} Xu` : `${r.points} điểm`
}

/** Chữ nút của một dòng trong hộp thoại Hương Lão (i18n `activity.row_item`). */
export function itemButton(r: Pick<ActivityItem, 'qty' | 'points' | 'xu'>, name: string): string {
  return `Đổi ${r.qty} ${name} (${itemPrice(r)})`
}

/** Câu khi đổi được (i18n `activity.item_exchanged`); `left`: điểm còn để đổi sau lần này. */
export function itemExchanged(r: Pick<ActivityItem, 'qty' | 'points' | 'xu'>, name: string, left: number): string {
  return `Bạn vừa đổi ${itemPrice(r)} lấy ${r.qty} ${name}. Điểm còn để đổi: ${left}`
}

/** Một dòng trong câu Đổi vật phẩm của Cách tính điểm (i18n `activity.help_item`). */
export function itemHelpLine(r: ActivityItem, name: string): string {
  return `${r.qty} ${name} giá ${itemPrice(r)} (mỗi người ${r.weekly} lần / tuần; cả server ${r.slots.toLocaleString('vi-VN')} suất / tuần)`
}

/** Dòng mới của nút "Thêm món": món chưa chọn (0), các số như dòng mặc định của world.toml. */
export function newItemRow(need: number): ActivityItem {
  return { item: 0, qty: 1, locked: true, points: Math.min(50, Math.max(1, need)), weekly: 1, slots: 500 }
}
