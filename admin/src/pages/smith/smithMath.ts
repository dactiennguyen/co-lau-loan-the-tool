import type { Ratio, SmithRules, SmithStep } from '@/types'

/** Số cấp + (game-server `smith::PLUS_MAX`): đúng bấy nhiêu dòng `steps`. */
export const PLUS_MAX = 20
/** Cấp + cao nhất của cánh, cải trang (`smith::GEAR_PLUS_MAX`); trang bị khác tới `PLUS_MAX` theo `plus_cap`, `weapon_plus_cap`. */
export const GEAR_PLUS_MAX = 16
/** Đá cấp cao nhất (`STONE_MAX`). */
export const STONE_MAX = 12
/** Ô đá của cửa sổ Luyện đá trên client (`FUSE_SLOTS`). */
export const FUSE_SLOTS = 24
/** Ô đá của cửa sổ Nâng cấp trên client (`UPGRADE_SLOTS`). */
export const UPGRADE_SLOTS = 18
/** `u16::MAX`: dòng `plus_cap` áp cho mọi cấp cao hơn. */
export const LEVEL_ANY = 65535

export type GearKind = 'ring' | 'armor' | 'weapon' | 'wing' | 'costume'
export const GEAR_KINDS: { kind: GearKind; label: string }[] = [
  { kind: 'ring', label: 'Nhẫn, dây chuyền' },
  { kind: 'armor', label: 'Áo, nón, giày' },
  { kind: 'weapon', label: 'Vũ khí' },
  { kind: 'wing', label: 'Cánh' },
  { kind: 'costume', label: 'Cải trang' },
]

export const plusMaxOf = (kind: GearKind) => (kind === 'wing' || kind === 'costume' ? GEAR_PLUS_MAX : PLUS_MAX)

/** Giá trị Đá cấp k tính bằng Đá cấp 1 (`smith::stone_value`). */
export const stoneValue = (k: number) => 4 ** (Math.max(1, k) - 1)

const scale = (need: number, [num, den]: Ratio) => Math.max(1, Math.floor((need * num) / Math.max(1, den)))

/** R của một lần nâng cho loại món (`smith::need_for`). */
export function needFor(s: SmithRules, st: SmithStep, kind: GearKind): number {
  // Cánh chưa đặt R riêng thì như áo, cải trang thì như cánh.
  if (kind === 'wing') return (st.need_wing ?? 0) > 0 ? st.need_wing! : needFor(s, st, 'armor')
  if (kind === 'costume') return (st.need_costume ?? 0) > 0 ? st.need_costume! : needFor(s, st, 'wing')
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

/** Trường R mà cột "% một viên" sửa cho từng loại: nhẫn sửa R chung, áo và vũ khí đặt R riêng. */
export const NEED_KEY = { ring: 'need', armor: 'need_armor', weapon: 'need_weapon', wing: 'need_wing', costume: 'need_costume' } as const satisfies Record<GearKind, keyof SmithStep>
/** Trường phí của từng loại; cánh 0 hay chưa đặt thì dùng phí áo, cải trang thì phí cánh, đọc bằng `feeFor`. */
export const FEE_KEY = { ring: 'fee_ring', armor: 'fee_armor', weapon: 'fee_weapon', wing: 'fee_wing', costume: 'fee_costume' } as const satisfies Record<GearKind, keyof SmithStep>

/** Phí một lần nâng của loại món (`smith::upgrade_fee`). */
export function feeFor(st: SmithStep, kind: GearKind): number {
  if (kind === 'wing') return (st.fee_wing ?? 0) > 0 ? st.fee_wing! : st.fee_armor
  if (kind === 'costume') return (st.fee_costume ?? 0) > 0 ? st.fee_costume! : feeFor(st, 'wing')
  return st[FEE_KEY[kind]]
}

/** Bảng Tách đá của loại món: cánh trống thì dùng bảng áo, cải trang trống thì bảng cánh (`smith::split_value`). */
export function splitTable(s: SmithRules, kind: GearKind): number[] {
  if (kind === 'wing') return s.split.wing?.length ? s.split.wing : s.split.armor
  if (kind === 'costume') return s.split.costume?.length ? s.split.costume : splitTable(s, 'wing')
  return s.split[kind]
}

/** Số viên Đá cấp `k` ít nhất để chạm tỉ lệ tối đa (trần) của lần nâng. */
export const stonesForCap = (s: SmithRules, st: SmithStep, kind: GearKind, k: number) =>
  Math.ceil(valueForCap(s, st, kind) / stoneValue(k))

/**
 * R để `value` (giá trị đá, Đá cấp 1) ra đúng `pct`% (chưa chặn trần): R lớn nhất còn cho ⌊100 × value / R⌋ ≥ pct. Khi
 * không R nguyên nào ra đúng `pct` (một viên cấp thấp, % lớn) thì kết quả cao hơn một chút; `rateFor` cho số thật.
 */
export const needForPercent = (value: number, pct: number) => Math.max(1, Math.floor((value * 100) / Math.max(0.01, pct)))

/** Cấp + của món khi nâng thất bại không có bùa: về mốc gần nhất bên dưới trong +4, +8, +12, +14, +16, +18 (`smith::fail_level`). */
export const failLevel = (plus: number) => [18, 16, 14, 12, 8, 4].find((m) => plus >= m) ?? plus

/**
 * Ghép bùa: số bùa trung bình mất cho 1 lần thành công khi mỗi lần đặt `count` bùa (`smith::CharmStep`): thành công mất hết,
 * thất bại mất `count − keep`, ít nhất 1.
 */
export const charmCost = (count: number, rate: number, keep: number) => {
  const p = Math.min(100, Math.max(1, rate)) / 100
  return count + ((1 - p) / p) * Math.max(1, count - keep)
}

/** Số bùa ít nhất và nhiều nhất của một lần ghép (`smith::CHARM_MIN`, `CHARM_LIMIT`). */
export const CHARM_MIN = 2
export const CHARM_LIMIT = 20

/** Số bùa nhiều nhất của bậc: tới tỉ lệ 100% đầu tiên, không có thì theo số tỉ lệ (`smith::CharmStep::max`). */
export function charmMax(rates: readonly number[]): number {
  const full = rates.findIndex((r) => r >= 100)
  return CHARM_MIN + (full < 0 ? Math.max(1, rates.length) - 1 : full)
}

/** Số bùa vừa đủ 100% khi mỗi bùa góp `each` %, trong khoảng 2–20. */
export const charmFull = (each: number) => Math.min(CHARM_LIMIT, Math.max(CHARM_MIN, Math.ceil(100 / Math.max(1, each))))

/** % khi đặt 2, 3… bùa nếu mỗi bùa góp `each` %, tới `max` bùa hay tới khi đủ 100%. */
export const charmRates = (each: number, max = CHARM_LIMIT): number[] =>
  Array.from({ length: Math.min(max, charmFull(each)) - CHARM_MIN + 1 }, (_, k) => Math.min(100, each * (k + CHARM_MIN)))

/** Ngược của `charmRates`: % mỗi bùa của các tỉ lệ đang đặt, null khi chúng không theo một số chung. */
export const charmEach = (rates: readonly number[]): number | null => {
  const each = rates[0] / CHARM_MIN
  const same = Number.isInteger(each) && rates.every((r, k) => r === Math.min(100, each * (k + CHARM_MIN)))
  return same ? each : null
}

/**
 * Đổi số bùa nhiều nhất: bớt thì cắt đuôi; thêm thì theo % mỗi bùa, bậc chỉnh riêng thì lặp tỉ lệ cuối (đã đủ 100% thì không thêm:
 * server cũng dừng ở đó).
 */
export function charmResize(rates: readonly number[], max: number): number[] {
  const each = charmEach(rates)
  if (each != null) return charmRates(each, max)
  const out = rates.slice(0, Math.min(charmMax(rates), max) - CHARM_MIN + 1)
  while (out.length < max - CHARM_MIN + 1 && out[out.length - 1] < 100) out.push(out[out.length - 1])
  return out
}

/** Chia các bậc Ghép bùa thành từng chuỗi nối nhau (bùa ra của bậc này là bùa đặt của bậc kế): vị trí trong `steps`. */
export function charmGroups(steps: readonly { from: number; to: number }[]): number[][] {
  const out: number[][] = []
  steps.forEach((s, i) => {
    const chain = out.find((g) => g.some((k) => steps[k].to === s.from))
    if (chain) chain.push(i)
    else out.push([i])
  })
  return out
}

/** Các từ đầu giống nhau của mọi tên ("Bùa bảo vệ sơ cấp", "Bùa bảo vệ trung cấp" → "Bùa bảo vệ"). */
export function commonWords(names: readonly string[]): string {
  const words = names.map((n) => n.split(' '))
  let n = 0
  while (words.length && n < words[0].length - 1 && words.every((w) => w[n] === words[0][n])) n++
  return words[0]?.slice(0, n).join(' ') ?? ''
}

/** Luyện đá: đá ra là cấp T nhỏ nhất có 4^(T−1) ≥ giá trị (`smith::fuse_target`); quá Đá cấp 12 thì null. */
export function fuseTarget(value: number): number | null {
  for (let t = 1; t <= STONE_MAX; t++) if (stoneValue(t) >= value) return t
  return null
}
/** Tỉ lệ Luyện đá ra Đá cấp `t` (`smith::fuse_rate`). */
export const fuseRate = (value: number, t: number) => Math.min(100, Math.floor((value * 100) / stoneValue(t)))
/** Phí Luyện đá ra Đá cấp `t`: ⌈0,4 × 4^(t−1)⌉ (`smith::fuse_fee`, cố định trong code). */
export const fuseFee = (t: number) => Math.ceil((stoneValue(t) * 2) / 5)

/** Giá trị Tách đá (Đá cấp 1) của món +`plus` (`smith::split_value`): theo bảng, quá bảng mỗi cấp cộng ⌈R ÷ 2⌉. */
export function splitValue(s: SmithRules, kind: GearKind, plus: number): number {
  const table = splitTable(s, kind)
  const p = Math.min(plus, PLUS_MAX)
  const to = Math.min(table.length, PLUS_MAX)
  let v = Math.min(p, to) === 0 ? 0 : table[Math.min(p, to) - 1]
  for (let k = to; k < p; k++) v += Math.ceil(needFor(s, s.steps[k], kind) / 2)
  return v
}
