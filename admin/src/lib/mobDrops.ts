import type { MobDrop, MobDropRow, MobDropSet, MobDropsMap } from '@/types'

/**
 * Đồ rơi riêng của một quái trong `mob_drops`: server gửi danh sách (dạng cũ) khi trọng số "không rơi gì" là 0, `{drops,
 * none}` khi khác 0 (game-server `tuning::MobDropSet`), nhận cả hai. Hàm thuần (test: src/lib/mobDrops.test.ts).
 */
export type MobDropEntry = MobDropsMap[string]

/** Các dòng món của một quái (`undefined` khi quái chưa sửa riêng). */
export function dropsOf(e: MobDropEntry | undefined): MobDrop[] | undefined {
  if (e == null) return undefined
  return Array.isArray(e) ? e : e.drops
}

/** Trọng số "không rơi gì" (`drop_none`, cùng đơn vị `chance`); dạng danh sách là 0. */
export function noneOf(e: MobDropEntry | undefined): number {
  return e == null || Array.isArray(e) ? 0 : e.none
}

/** Dạng gửi lên: danh sách khi `none` = 0 (y như server ghi lại, bản nháp không bị coi là đã sửa), không thì `{drops, none}`. */
export function entryOf(drops: MobDrop[], none: number): MobDropEntry {
  return none > 0 ? ({ drops, none } satisfies MobDropSet) : drops
}

/** Mã tiền như `MONEY_ITEMS` (lib/constants.ts; chép lại để file này chạy được trong `node --test` không qua alias `@/`). */
const MONEY = new Set([40, 41, 42])

/** Tiền (40 Xu, 41 Xu khóa, 42 Lượng) không có khóa hay không khóa: ô "% không khóa" tắt, server từ chối khác 0. */
export const isMoney = (id: number) => MONEY.has(id)

/** Dòng chỉ ra được tiền: không đặt được "% không khóa". */
export const onlyMoney = (items: number[]) => items.length > 0 && items.every(isMoney)

/** Dòng của `GET /config/drops/mobs` (có tên) về dạng bản nháp: bỏ tên, `unlocked` = 0 thì không ghi (như server). */
export const plainDrops = (rows: MobDropRow[]): MobDrop[] =>
  rows.map(({ item, qty, chance, unlocked }) => (unlocked > 0 ? { item, qty, chance, unlocked } : { item, qty, chance }))

/** Ghi `unlocked` của một dòng: 0 thì bỏ trường (JSON y như server gửi). */
export function setUnlocked(row: { unlocked?: number }, v: number) {
  if (v > 0) row.unlocked = v
  else delete row.unlocked
}
