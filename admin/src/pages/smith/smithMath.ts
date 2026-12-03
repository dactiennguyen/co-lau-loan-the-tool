import type { Ratio, SmithRules, SmithStep } from '@/types'

/** Số cấp + (game-server `smith::PLUS_MAX`): đúng bấy nhiêu dòng `steps`. */
export const PLUS_MAX = 16
/** Đá cấp cao nhất (`STONE_MAX`). */
export const STONE_MAX = 12
/** Ô đá của cửa sổ Luyện đá trên client (`FUSE_SLOTS`). */
export const FUSE_SLOTS = 24
/** Ô đá của cửa sổ Nâng cấp trên client (`UPGRADE_SLOTS`). */
export const UPGRADE_SLOTS = 18
/** `u16::MAX`: dòng `plus_cap` áp cho mọi cấp cao hơn. */
export const LEVEL_ANY = 65535

export type GearKind = 'ring' | 'armor' | 'weapon'
export const GEAR_KINDS: { kind: GearKind; label: string }[] = [
  { kind: 'ring', label: 'Nhẫn, dây chuyền' },
  { kind: 'armor', label: 'Áo, nón, giày' },
  { kind: 'weapon', label: 'Vũ khí' },
]

/** Giá trị Đá cấp k tính bằng Đá cấp 1 (`smith::stone_value`). */
export const stoneValue = (k: number) => 4 ** (Math.max(1, k) - 1)

const scale = (need: number, [num, den]: Ratio) => Math.max(1, Math.floor((need * num) / Math.max(1, den)))

/** R của một lần nâng cho loại món (`smith::need_for`). */
export function needFor(s: SmithRules, st: SmithStep, kind: GearKind): number {
  if (kind === 'weapon' && st.need_weapon > 0) return st.need_weapon
  if (kind === 'armor' && st.need_armor > 0) return st.need_armor
  if (!st.typed || kind === 'ring') return st.need
  return scale(st.need, kind === 'weapon' ? s.typed_weapon : s.typed_armor)
}

/** Tỉ lệ % với tổng giá trị đá `value` (`smith::upgrade_rate`). */
export function rateFor(s: SmithRules, st: SmithStep, kind: GearKind, value: number, careful = false): number {
  const need = Math.max(1, needFor(s, st, kind))
  const raw = Math.min(st.cap, Math.floor((value * 100) / need))
  if (!careful) return raw
  const [num, den] = s.careful
  return Math.min(100, Math.floor((raw * num) / Math.max(1, den)))
}

/** Giá trị đá ít nhất (Đá cấp 1) để chạm trần: ⌈trần × R / 100⌉. */
export const valueForCap = (s: SmithRules, st: SmithStep, kind: GearKind) => Math.ceil((st.cap * needFor(s, st, kind)) / 100)

/** Ít viên nhất (đổi từ cấp cao xuống), cấp tăng dần (`smith::stones_for`). */
export function stonesFor(value: number): [number, number][] {
  let left = value
  const out: [number, number][] = []
  for (let k = STONE_MAX; k >= 1; k--) {
    const n = Math.floor(left / stoneValue(k))
    if (n > 0) {
      out.push([k, n])
      left -= n * stoneValue(k)
    }
  }
  return out.reverse()
}

export const stonesText = (value: number) =>
  stonesFor(value)
    .map(([k, n]) => `${n} Đá cấp ${k}`)
    .join(', ')
