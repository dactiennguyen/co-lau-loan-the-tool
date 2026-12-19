import type { MapBossDef } from '@/types'

/** Tên admin thấy của nhóm boss lang thang (`roam`), chủ game đặt 19/12. */
export const ROAM_NAME = 'Yêu Ma Loạn Thế'

/** Boss thuộc nhóm Yêu Ma Loạn Thế; còn lại là boss bản đồ thường. Hai tab sửa chung khoá `map_bosses`. */
export const isRoam = (b: MapBossDef) => !!b.roam
export const isPlain = (b: MapBossDef) => !b.roam

/** `0, 1, 2, 5, 7, 8` → `0–2, 5, 7–8`. */
export function zoneRanges(zones: number[]): string {
  const s = [...zones].sort((a, b) => a - b)
  const out: string[] = []
  for (let i = 0; i < s.length; ) {
    let j = i
    while (j + 1 < s.length && s[j + 1] === s[j] + 1) j++
    out.push(j > i ? `${s[i]}–${s[j]}` : `${s[i]}`)
    i = j + 1
  }
  return out.join(', ')
}

/**
 * Phần quà của Yêu Ma Loạn Thế, Về mặc định không đụng tới: world.toml không khai quà nào, trả về mặc định là mất hết quà
 * đã đặt và không ai được gì. Muốn bỏ quà thì xoá ở khung Phần thưởng.
 */
export const ROAM_KEEP = ['prizes', 'last_hit'] as const

/**
 * Trả phần của một tab (`mine`) về mặc định, giữ nguyên dòng của tab kia; thứ tự theo bảng mặc định. `keep`: các ô giữ số
 * đang có; bản đồ mà bản nháp chưa có thì lấy của bản đồ cùng nhóm `roam`.
 */
export function resetPart(
  draft: MapBossDef[],
  defaults: MapBossDef[],
  mine: (b: MapBossDef) => boolean,
  keep: readonly (typeof ROAM_KEEP)[number][] = [],
): MapBossDef[] {
  const kept = draft.filter((b) => !mine(b))
  const taken = new Set(kept.map((b) => b.spawn))
  const order = new Map(defaults.map((b, i) => [b.spawn, i]))
  const at = (b: MapBossDef) => order.get(b.spawn) ?? defaults.length
  const fresh = structuredClone(defaults.filter((b) => mine(b) && !taken.has(b.spawn)))
  if (keep.length) {
    const bySpawn = new Map(draft.map((b) => [b.spawn, b]))
    for (const b of fresh) {
      const mate = defaults.find((d) => b.roam && d.roam === b.roam && bySpawn.has(d.spawn))
      const old = bySpawn.get(b.spawn) ?? (mate && bySpawn.get(mate.spawn))
      if (old) for (const key of keep) if (old[key]?.length) Object.assign(b, { [key]: structuredClone(old[key]) })
    }
  }
  return [...kept, ...fresh].sort((a, b) => at(a) - at(b))
}
