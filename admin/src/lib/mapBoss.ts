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

/** Trả phần của một tab (`mine`) về mặc định, giữ nguyên dòng của tab kia; thứ tự theo bảng mặc định. */
export function resetPart(draft: MapBossDef[], defaults: MapBossDef[], mine: (b: MapBossDef) => boolean): MapBossDef[] {
  const kept = draft.filter((b) => !mine(b))
  const taken = new Set(kept.map((b) => b.spawn))
  const order = new Map(defaults.map((b, i) => [b.spawn, i]))
  const at = (b: MapBossDef) => order.get(b.spawn) ?? defaults.length
  return [...kept, ...structuredClone(defaults.filter((b) => mine(b) && !taken.has(b.spawn)))].sort((a, b) => at(a) - at(b))
}
