/**
 * Hàm thuần đọc tỉ lệ cho dễ hiểu (test: src/lib/odds.test.ts; không import `@/` để chạy được trong `node --test`):
 * "1 trong N", tỉ lệ khi có sự kiện, xác suất một dòng được bốc khi bốc nhiều lần không lặp, kỳ vọng chi phí khi nâng cấp
 * có tụt cấp, chi phí mỗi món ra khi chế tạo có thất bại.
 */

const vi = (v: number, digits: number) => v.toLocaleString('vi-VN', { maximumFractionDigits: digits })

/**
 * "1 trong 26" cho xác suất `p` (0..1). Chỉ dùng khi hiếm (p < 50%); 0 hay số lạ thì `null` để chỗ gọi tự ghi "không ra".
 * N dưới 10 giữ một chữ số thập phân ("1 trong 2,5"), từ 10 làm tròn.
 */
export function oneIn(p: number): string | null {
  if (!(p > 0) || p >= 0.5 || !Number.isFinite(p)) return null
  const n = 1 / p
  return `1 trong ${n < 10 ? vi(n, 1) : vi(Math.round(n), 0)}`
}

/** Tỉ lệ một dòng rơi khi sự kiện "tỉ lệ rơi" là `dropPercent`%: nhân rồi chặn 100%, dòng chỉ Xu khóa không nhân (`ground::Rates::chance`). */
export function eventChance(base: number, dropPercent: number, xuKhoaOnly: boolean): number {
  if (dropPercent === 100 || xuKhoaOnly) return base
  return Math.min(1, (base * dropPercent) / 100)
}

/**
 * Xác suất mỗi dòng có mặt sau `draws` lần bốc theo trọng số, không lặp (bốc xong bỏ khỏi túi), như dòng phụ trang bị
 * (`gear::stats`). Dòng trọng số 0 không bao giờ ra. `null` khi quá nhiều nhánh để tính đúng.
 */
export function inclusion(weights: number[], draws: number): number[] | null {
  const n = weights.length
  const k = Math.max(0, Math.min(draws, n))
  if (n ** k > 5_000_000) return null
  const out = new Array<number>(n).fill(0)
  const left = weights.map((w) => w > 0)
  const go = (k: number, p: number) => {
    if (k === 0) return
    const total = weights.reduce((a, w, i) => (left[i] ? a + w : a), 0)
    if (total <= 0) return
    for (let i = 0; i < n; i++) {
      if (!left[i]) continue
      const q = (p * weights[i]) / total
      out[i] += q
      left[i] = false
      go(k - 1, q)
      left[i] = true
    }
  }
  go(k, 1)
  return out
}

/** Một lần nâng +p → +p+1: tỉ lệ (0..1), thất bại về +`fail`, và chi phí mỗi lần thử (vector, ví dụ [lần, đá, Xu khóa]). */
export type ClimbStep = { rate: number; fail: number; cost: number[] }

/**
 * Kỳ vọng chi phí để đi từ +p lên +p+1 (`X[p]`), tính cả lần tụt về +fail rồi phải nâng lại:
 * X[p] = (c[p] + (1 − r) × (X[fail] + … + X[p−1])) / r. Mỗi phần tử là vector như `cost`; `null` khi không lên được
 * (tỉ lệ 0, hay phải đi lại một bước không lên được).
 */
export function climbSteps(steps: ClimbStep[]): (number[] | null)[] {
  const out: (number[] | null)[] = []
  steps.forEach((st, p) => {
    if (!(st.rate > 0)) return void out.push(null)
    const back = st.rate >= 1 ? [] : out.slice(Math.min(st.fail, p), p)
    if (back.some((x) => x == null)) return void out.push(null)
    out.push(st.cost.map((c, i) => (c + (1 - st.rate) * back.reduce((a, x) => a + x![i], 0)) / st.rate))
  })
  return out
}

/** Kỳ vọng từ +`from` lên từng +t (t = from+1…): cộng dồn `climbSteps`; `null` từ bước đầu không lên được. */
export function climbFrom(steps: ClimbStep[], from: number): (number[] | null)[] {
  const x = climbSteps(steps)
  const out: (number[] | null)[] = []
  let sum: number[] | null = steps[0] ? steps[0].cost.map(() => 0) : []
  for (let p = from; p < steps.length; p++) {
    sum = sum && x[p] ? sum.map((v, i) => v + x[p]![i]) : null
    out.push(sum)
  }
  return out
}

/**
 * Chế tạo có tỉ lệ `rate`% (1..100): trung bình bao nhiêu lần làm cho một món ra, tốn bao nhiêu phí và nguyên liệu.
 * Mỗi lần trả phí; thành công lấy `inputs`, thất bại mất `failLose` (rỗng: mất cả `inputs`), như `craft::make`.
 */
export function craftPerSuccess(
  rate: number,
  inputs: [number, number][],
  failLose: [number, number][],
  fee: number,
): { tries: number; fee: number; items: [number, number][] } | null {
  if (!(rate > 0)) return null
  const tries = 100 / Math.min(100, rate)
  const lose = failLose.length ? failLose : inputs
  const items = new Map<number, number>()
  for (const [id, q] of inputs) items.set(id, (items.get(id) ?? 0) + q)
  for (const [id, q] of lose) items.set(id, (items.get(id) ?? 0) + q * (tries - 1))
  return { tries, fee: fee * tries, items: [...items] }
}
