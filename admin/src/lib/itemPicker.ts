/**
 * Luật thuần của ô chọn món (`components/config/ItemSelect.tsx`): lọc trang bị theo ô mặc, khoảng cấp, giới tính; nhớ bộ
 * lọc và các món vừa chọn. Test: src/lib/itemPicker.test.ts.
 */

/** Ô mặc của trang bị như server (`EquipSlot`, `GET /items/all` trường `slot`), theo thứ tự hiện trong ô chọn. */
export const SLOTS = [
  { id: 'hat', label: 'Nón' },
  { id: 'armor', label: 'Áo' },
  { id: 'weapon', label: 'Vũ khí' },
  { id: 'ring', label: 'Nhẫn' },
  { id: 'shoes', label: 'Giày' },
  { id: 'necklace', label: 'Dây chuyền' },
  { id: 'wing', label: 'Cánh' },
  { id: 'pet', label: 'Thú' },
  { id: 'costume', label: 'Cải trang' },
] as const

/** Lọc giới tính: `male` chỉ đồ nam (0), `female` chỉ đồ nữ (1), `both` đồ ai cũng mặc được (null). */
export const GENDER_FILTERS = [
  { id: 'all', label: 'Mọi giới' },
  { id: 'male', label: 'Nam' },
  { id: 'female', label: 'Nữ' },
  { id: 'both', label: 'Cả hai' },
] as const
export type GenderFilter = (typeof GENDER_FILTERS)[number]['id']

export interface LevelBand {
  /** Khoá lưu được: `1-30`, `121+`. */
  key: string
  label: string
  min: number
  /** `null` là không chặn trên (khoảng cuối). */
  max: number | null
}

/**
 * Khoảng cấp từ cấp thật của các món: mỗi khoảng `width` cấp (1–30, 31–60…), từ khoảng thứ `most` trở đi gộp thành một
 * (121+), chỉ giữ khoảng có món. Cấp 0 (món không ghi cấp) tính như cấp 1.
 */
export function levelBands(levels: number[], width = 30, most = 5): LevelBand[] {
  const used = new Set(levels.map((l) => Math.min(Math.floor((Math.max(l, 1) - 1) / width), most - 1)))
  return [...used]
    .sort((a, b) => a - b)
    .map((i) => {
      const min = i * width + 1
      const last = i === most - 1
      return last
        ? { key: `${min}+`, label: `${min}+`, min, max: null }
        : { key: `${min}-${min + width - 1}`, label: `${min}–${min + width - 1}`, min, max: min + width - 1 }
    })
}

export function inBand(level: number, band: LevelBand): boolean {
  const l = Math.max(level, 1)
  return l >= band.min && (band.max == null || l <= band.max)
}

export function genderMatches(gender: number | null | undefined, f: GenderFilter): boolean {
  if (f === 'all') return true
  if (f === 'both') return gender == null
  return gender === (f === 'male' ? 0 : 1)
}

/**
 * Đồ mẫu của server (1 Bình máu nhỏ, 2 Bình nội lực nhỏ, 3 Kiếm gỗ, 4 Áo vải): game gốc không có, người chơi không dùng.
 * Ô chọn món không liệt kê; cấu hình cũ đang có thì vẫn hiện tên.
 */
export function isSampleItem(id: number): boolean {
  return id >= 1 && id <= 4
}

/** Bộ lọc nhớ giữa các lần mở (localStorage của trình duyệt). */
export interface PickerFilters {
  kind: string
  slot: string
  band: string
  gender: GenderFilter
}

export const DEFAULT_FILTERS: PickerFilters = { kind: 'all', slot: 'all', band: 'all', gender: 'all' }

/** Đọc bộ lọc đã lưu; chuỗi hỏng hay trường sai kiểu thì về mặc định từng trường. */
export function parseFilters(raw: string | null): PickerFilters {
  let v: Partial<Record<keyof PickerFilters, unknown>> = {}
  try {
    const p: unknown = raw ? JSON.parse(raw) : {}
    if (p && typeof p === 'object') v = p as typeof v
  } catch {
    /* về mặc định */
  }
  const str = (x: unknown, d: string) => (typeof x === 'string' && x ? x : d)
  const gender = GENDER_FILTERS.some((g) => g.id === v.gender) ? (v.gender as GenderFilter) : 'all'
  return { kind: str(v.kind, 'all'), slot: str(v.slot, 'all'), band: str(v.band, 'all'), gender }
}

/** Số món nhớ trong hàng "Vừa dùng". */
export const RECENT_MAX = 8

/** Đưa các món vừa chọn lên đầu (bỏ trùng), giữ tối đa `max`. */
export function pushRecent(list: number[], picked: number[], max = RECENT_MAX): number[] {
  const fresh = [...new Set(picked)].reverse()
  return [...fresh, ...list.filter((id) => !fresh.includes(id))].slice(0, max)
}

export function parseRecent(raw: string | null): number[] {
  try {
    const p: unknown = raw ? JSON.parse(raw) : []
    return Array.isArray(p) ? p.filter((x): x is number => Number.isInteger(x) && x >= 0).slice(0, RECENT_MAX) : []
  } catch {
    return []
  }
}

/** Món mới so với giá trị cũ của ô (ô nhiều món: chỉ những món vừa thêm). */
export function addedIds(before: number[], after: number[]): number[] {
  return after.filter((id) => !before.includes(id))
}
