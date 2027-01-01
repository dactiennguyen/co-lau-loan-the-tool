// Thập Nhị Ải (khoá `trials`): các hàm thuần của trang. Công thức chép theo server (`core::trials::config`).
import type { BossPrizePick, TrialEnd } from '../types/index.ts'
import type { Gem, TrialBlow, TrialGate, TrialGiftBand, TrialGroup, TrialRules, Trick } from '../types/trials.ts'
import { sameValue } from './sameValue.ts'

/** Giới hạn kiểm của server (`core::trials::config`). */
export const TRIAL_LIMITS = { gates: 12, turns: 20, need: 60, replays: 10, short: 200, percent: 1000, handMax: 3, fireBoard: 9, breaker: 5, continues: 100, continueKim: 1_000_000, more: 3, plus: 20, level: 300 }

export const GEMS: { value: Gem; label: string }[] = [
  { value: 'sword', label: 'Kiếm' },
  { value: 'heart', label: 'Tim' },
  { value: 'yin_yang', label: 'Âm dương' },
  { value: 'peach', label: 'Đào' },
  { value: 'drop', label: 'Giọt nước' },
  { value: 'star', label: 'Sao' },
  { value: 'gold', label: 'Vàng' },
]

/** Phần riêng của chiêu: câu cho người đặt số, khoảng của số (`Trick::range` của server); không có `range`: không dùng số. */
export const TRICKS: { value: Trick; label: string; range?: [number, number]; suffix?: string; fresh?: number }[] = [
  { value: 'none', label: 'Không có' },
  { value: 'heal', label: 'Lúc tụ, lượt không ăn viên Phản thì sứ quân hồi', range: [1, 50], suffix: '% máu', fresh: 8 },
  { value: 'ward', label: 'Lúc tụ chiêu giảm sát thương phải chịu', range: [1, 90], suffix: '%', fresh: 50 },
  { value: 'rally', label: 'Mỗi lượt tụ, đánh thường mạnh thêm', range: [1, 100], suffix: '%', fresh: 25 },
  { value: 'sap', label: 'Lúc tụ, mỗi lượt hút nội lực (Phản thì lấy lại)', range: [1, 50], suffix: '%', fresh: 20 },
  { value: 'hurry', label: 'Lần tụ sau nhanh hơn 1 lượt, nhanh nhất còn', range: [1, 20], suffix: 'lượt', fresh: 2 },
  { value: 'backfire', label: 'Bị Phản thì sứ quân mất máu', range: [1, 90], suffix: '% máu', fresh: 12 },
  { value: 'ebb', label: 'Mỗi lượt thanh Đỡ, Phản tụt', range: [1, 5], suffix: 'viên', fresh: 1 },
  { value: 'crush', label: 'Đỡ thiếu là trúng trọn đòn' },
  { value: 'opening', label: 'Sơ hở: Phản cần ít hơn', range: [1, 5], suffix: 'viên', fresh: 2 },
  { value: 'volley', label: 'Mưa tên: lượt không ăn viên Đỡ thì mất', range: [1, 50], suffix: '% máu', fresh: 6 },
  { value: 'decree', label: 'Ăn mỗi viên kiếm thì đòn mạnh thêm', range: [1, 20], suffix: '% máu', fresh: 8 },
  { value: 'steal', label: 'Vuốt hổ mỗi lượt một chỗ: phá trúng lấy lại, để sót bị cướp sức đánh', range: [1, 50], suffix: '%', fresh: 10 },
  { value: 'cannon', label: 'Pháo ngắm vùng: Đỡ bằng viên phá trong', range: [1, 3], suffix: 'cột', fresh: 2 },
  { value: 'tide', label: 'Nước dâng, viên dưới nước vô tác dụng, hai thanh bớt 2 viên; mỗi lượt', range: [1, 2], suffix: 'hàng', fresh: 1 },
  { value: 'shift', label: 'Giằng co hai nửa bàn, nửa này tăng thì nửa kia tụt; Phản cần gấp rưỡi, Đỡ cần', range: [1, 60], suffix: 'viên', fresh: 8 },
  { value: 'wall', label: 'Gạch thành trên bàn, vỡ hết là Phản; còn gạch thì giảm sát thương', range: [1, 90], suffix: '%', fresh: 60 },
]

/** Hình sứ quân có sẵn trong app. */
export const TRIAL_BOSSES = [
  'Ngô Nhật Khánh', 'Kiều Thuận', 'Kiều Công Hãn', 'Nguyễn Thủ Tiệp', 'Nguyễn Khoan', 'Lý Khuê',
  'Phạm Bạch Hổ', 'Nguyễn Siêu', 'Trần Lãm', 'Lữ Đường', 'Đỗ Cảnh Thạc', 'Ngô Xương Xí',
].map((label, i) => ({ value: 103_000 + 10 * i, label }))

/** Kỹ năng app diễn được khi sứ quân ra chiêu (chỉ là hình, không theo luật của kỹ năng). */
export const TRIAL_EFFECTS = [
  { label: 'Lửa', from: 1001, names: ['Hỏa Kiếm Thuật', 'Đại Lực Công', 'Liệt Hỏa Chi Kiếm', 'Phích Lịch Hỏa Sư', 'Hỏa Long Chưởng', 'Thiên Hỏa Kích', 'Dung Nham Địa Ngục', 'Hỏa Phụng Liêu Nguyên'] },
  { label: 'Sét', from: 2001, names: ['Kim Cang Hộ Thể', 'Lôi Thần Nhập Thể', 'Lôi Tiễn Công', 'Chấn Lôi Ma Công', 'Huyết Lôi Loạn Trảm', 'Bách Lôi Uy Vũ', 'Thiên Lôi Oanh Kích', 'Liên Hoàn Lôi Cầu'] },
  { label: 'Nước, băng', from: 4001, names: ['Hàn Lưu Thánh Thủy', 'Độc Thủy Ám Thuật', 'Băng Đao Kích', 'Nghịch Thủy Hàn Kiếm', 'Băng Long Chưởng', 'Tuyết Sơn Áp Đỉnh', 'Bách Băng Chi Kiếm', 'Mưa Sao Băng'] },
].map((g) => ({ label: g.label, options: g.names.map((label, i) => ({ value: g.from + i, label })) }))

/** Các số nhịp: số riêng của tầng, thiếu thì số chung (`TrialRules::pace`). */
export const PACE = [
  { key: 'charge_turns', label: 'Lượt tụ chiêu', max: TRIAL_LIMITS.turns },
  { key: 'rest_turns', label: 'Lượt nghỉ', max: TRIAL_LIMITS.turns },
  { key: 'guard_need', label: 'Viên để Đỡ', max: TRIAL_LIMITS.need },
  { key: 'counter_need', label: 'Viên để Phản', max: TRIAL_LIMITS.need },
] as const

/** Các kiểu tự đặt số viên của hai thanh, không theo hết số của tầng (`BlowDef::guard_need`, `counter_need`). */
export function ownNeeds(blows: Pick<TrialBlow, 'trick'>[]): string[] {
  const has = (t: Trick) => blows.some((b) => b.trick === t)
  return [
    ...(has('shift') ? ['Giằng co hai nửa bàn: số viên theo số của lối chơi'] : []),
    ...(has('wall') ? ['Gạch thành: Phản là phá hết 4 viên gạch'] : []),
    ...(has('tide') ? ['Nước dâng: hai thanh bớt 2 viên'] : []),
    ...(has('opening') ? ['Sơ hở: Phản bớt theo số của lối chơi'] : []),
  ]
}

/** Lượt tụ ngắn nhất của chiêu `b` ở tầng `g` (`trials::problems`): nổi giận nhanh hơn một lượt, tụ nhanh dần thì tới số của nó. */
export function fastestTurns(r: TrialRules, g: TrialGate, b: TrialBlow) {
  const turns = g.charge_turns ?? r.charge_turns
  return (b.trick === 'hurry' ? Math.min(turns, b.trick_value) : turns) - (g.fury > 0 ? 1 : 0)
}

/** Loại viên mà lối chơi không đếm tới (`BlowDef::guard_kind`, `counter_kind`): chọn gì cũng không đổi trận đánh. */
export function idleGems(trick: Trick): string | null {
  if (trick === 'shift') return 'Lối chơi này đếm viên theo nửa bàn, không dùng loại viên Đỡ và Phản'
  if (trick === 'cannon') return 'Lối chơi này đếm viên trong vùng pháo, không dùng loại viên Đỡ'
  if (trick === 'wall') return 'Lối chơi này đếm gạch, không dùng loại viên Phản'
  return null
}

/** Chỗ của tầng mà server sẽ không nhận, để báo ngay trên trang. */
export function gateProblems(r: TrialRules, g: TrialGate): string[] {
  const blows = [g.blow, ...g.more]
  const need = g.counter_need ?? r.counter_need
  return [
    ...(g.fury > 0 && (g.charge_turns ?? r.charge_turns) < 2 ? ['Có Nổi giận thì Lượt tụ chiêu cần từ 2'] : []),
    ...(blows.some((b) => b.swap !== null && b.swap.left >= fastestTurns(r, g, b)) ? ['Đổi loại viên giữa chừng: số lượt còn phải nhỏ hơn số lượt tụ lúc nhanh nhất'] : []),
    ...(blows.some((b) => b.trick === 'opening' && b.trick_value >= need) ? [`Sơ hở phải bớt ít hơn số viên để Phản (${need})`] : []),
  ]
}

/** Thẻ mà số ở bậc II hay bậc III quá mức thì server không nhận (`CardRules::value`). */
export function cardsTooHigh(c: TrialRules['cards']): string[] {
  const at = (v: number, percent: number) => Math.ceil((v * percent) / 100)
  return ([['fire_attack', 'Hỏa Công', 100], ['thrift', 'Tiết Khí', 100], ['riposte', 'Phản Kích', 50]] as const).flatMap(([key, name, max]) =>
    ([['II', c.level2_percent], ['III', c.level3_percent]] as const)
      .filter(([, percent]) => at(c[key], percent) > max)
      .map(([level]) => `${name} ở bậc ${level} đang quá ${max}%`))
}

/** Lên bậc thì thẻ phải mạnh lên, server cũng kiểm. */
export const levelsRise = (c: Pick<TrialRules['cards'], 'level2_percent' | 'level3_percent'>) =>
  c.level2_percent >= 100 && c.level3_percent >= c.level2_percent

/** Các tầng mà qua xong thì được chọn thẻ (`TrialRules::gives_cards`); tầng cuối thì hết lượt. */
export const cardFloors = (r: Pick<TrialRules, 'card_every' | 'gates'>) =>
  r.gates.map((_, i) => i + 1).filter((n) => n < r.gates.length && (n - 1) % Math.max(1, r.card_every) === 0)

/** Bậc cấp thứ `i` của bảng quà ngược hay chồng lên bậc trước. */
export const bandOverlaps = (gifts: Pick<TrialGiftBand, 'from' | 'to'>[], i: number) =>
  gifts[i].to < gifts[i].from || gifts.slice(0, i).some((b) => b.to >= gifts[i].from)

/** Đổi phần riêng của chiêu: số về mức thường dùng của loại đó. */
export function setTrick(b: TrialBlow, trick: Trick) {
  b.trick = trick
  b.trick_value = TRICKS.find((t) => t.value === trick)?.fresh ?? 0
}

/** Mã thẻ (1–12) → tên. */
export const TRIAL_CARDS = ['Hỏa Công', 'Liên Hoàn', 'Dưỡng Quân', 'Tử Chiến', 'Khí Thịnh', 'Phá Trận',
  'Liệt Hỏa', 'Hỏa Trận', 'Huyết Thuẫn', 'Phản Kích', 'Tiết Khí', 'Thừa Thế']

export const TRIAL_ENDS: Record<TrialEnd, string> = {
  won: 'Qua hết tầng',
  lost: 'Thua',
  quit: 'Dừng, nhận quà',
  day: 'Hết ngày',
  dropped: 'Rớt mạng',
}

/** Món mặc định khi thêm quà: một Đá cấp 4. */
export const newGift = (weight = 0): BossPrizePick => ({ item: 414, min: 1, max: 1, weight, locked: true })

/** Thêm quà cho ải `gate`: chép món của ải gần nhất phía trước, không có thì một món mặc định. */
export function addGift(b: TrialGiftBand, gate: number) {
  const before = b.rows.filter((x) => x.gate < gate).at(-1)
  b.rows.push({ gate, picks: before ? structuredClone(before.picks) : [newGift(10_000)] })
  b.rows.sort((x, y) => x.gate - y.gate)
}

/** Thêm ải: chép ải cuối, cả quà của nó. */
export function addGate(r: TrialRules) {
  const n = r.gates.length
  r.gates.push(structuredClone(r.gates[n - 1]))
  for (const b of r.gifts) if (b.rows.some((x) => x.gate === n)) addGift(b, n + 1)
}

/** Bỏ ải thứ `i` (từ 0) và quà của nó; các ải sau dồn lên. */
export function removeGate(r: TrialRules, i: number) {
  r.gates.splice(i, 1)
  r.camps = r.camps.filter((c) => c < r.gates.length)
  for (const b of r.gifts) b.rows = b.rows.filter((x) => x.gate !== i + 1).map((x) => (x.gate > i + 1 ? { ...x, gate: x.gate - 1 } : x))
}

/** Quà của tầng `gate` (từ 1) ở các bậc cấp mà bản gốc cũng có, đúng khoảng cấp. */
const giftsAt = (r: TrialRules, def: TrialRules, gate: number) =>
  r.gifts.flatMap((b) => {
    const from = def.gifts.find((x) => x.from === b.from && x.to === b.to)
    return from ? [{ band: b, now: b.rows.find((x) => x.gate === gate), def: from.rows.find((x) => x.gate === gate) }] : []
  })

/** Tầng thứ `i` (từ 0) còn y như bản gốc `def`, cả quà. */
export function gateIsDefault(r: TrialRules, def: TrialRules, i: number) {
  return sameValue(r.gates[i], def.gates[i]) && giftsAt(r, def, i + 1).every((g) => sameValue(g.now, g.def))
}

/** Đưa riêng tầng thứ `i` về bản gốc `def`: sứ quân, chỉ số, chiêu, số lần đánh tiếp và quà của tầng. Tầng khác giữ nguyên. */
export function resetGate(r: TrialRules, def: TrialRules, i: number) {
  if (!def.gates[i]) return
  r.gates[i] = structuredClone(def.gates[i])
  for (const g of giftsAt(r, def, i + 1)) {
    g.band.rows = [...g.band.rows.filter((x) => x.gate !== i + 1), ...(g.def ? [structuredClone(g.def)] : [])].sort((a, b) => a.gate - b.gate)
  }
}

export interface GateStat {
  /** Từ 1. */
  gate: number
  /** Số lượt đã vào đánh tầng này: không tính lượt dừng hay hết ngày trước khi có kết quả. */
  fought: number
  passed: number
  stops: Partial<Record<TrialEnd, number>>
}

/** Mỗi ải: bao nhiêu lượt đánh có kết quả, qua được, và lượt leo hết ở đó vì sao. Tự dừng hay hết ngày không phải là thua. */
export function gateStats(groups: TrialGroup[], gates: number): GateStat[] {
  const count = Math.max(gates, ...groups.map((g) => g.cleared + (g.end === 'won' ? 0 : 1)))
  return Array.from({ length: count }, (_, i) => {
    const out: GateStat = { gate: i + 1, fought: 0, passed: 0, stops: {} }
    for (const g of groups) {
      if (g.cleared > i) out.passed += g.runs
      if (g.cleared > i || (g.cleared === i && (g.end === 'lost' || g.end === 'dropped'))) out.fought += g.runs
      if (g.cleared === i && g.end !== 'won') out.stops[g.end] = (out.stops[g.end] ?? 0) + g.runs
    }
    return out
  })
}

/** Cộng cả nhóm: số lượt, lượt qua hết, số ải trung bình, cách đối phó với chiêu. */
export function runTotals(groups: TrialGroup[]) {
  const sum = (f: (g: TrialGroup) => number) => groups.reduce((n, g) => n + f(g), 0)
  const runs = sum((g) => g.runs)
  return {
    runs,
    won: sum((g) => (g.end === 'won' ? g.runs : 0)),
    average: runs > 0 ? sum((g) => g.cleared * g.runs) / runs : 0,
    guarded: sum((g) => g.guarded),
    partial: sum((g) => g.partial),
    countered: sum((g) => g.countered),
    hit: sum((g) => g.hit),
    kim: sum((g) => g.kim),
  }
}
