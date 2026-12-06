/**
 * Bảng chọn theo trọng số (ra đúng một dòng: quà Mở hộp, quà Lật hình, phẩm chất đồ rơi, dòng phụ trang bị, Khai Linh,
 * quái `drop_one`) sửa dưới dạng %: tổng luôn 100%, sửa một dòng thì các dòng không ghim co giãn theo tỉ lệ của chúng.
 *
 * Server chỉ cần trọng số nguyên (tỉ lệ = trọng số / tổng), nên mọi hàm ở đây trả trọng số theo **điểm phần vạn**:
 * tổng đúng `SHARE_TOTAL` = 10 000, 1 điểm = 0,01%. Bảng chưa sửa % giữ nguyên trọng số cũ (300, 150…): chỉ khi sửa %
 * mới đổi cả bảng sang điểm phần vạn. Hàm thuần, không đụng React (test: src/lib/rebalance.test.ts).
 */
export const SHARE_TOTAL = 10_000

/** % (0..100) của từng dòng; tổng trọng số 0 thì chia đều. */
export function shares(weights: number[]): number[] {
  const total = weights.reduce((a, w) => a + Math.max(0, w), 0)
  if (!weights.length) return []
  if (total <= 0) return weights.map(() => 100 / weights.length)
  return weights.map((w) => (Math.max(0, w) * 100) / total)
}

/** Trọng số đổi ra điểm phần vạn, chưa làm tròn (tổng = SHARE_TOTAL). */
function points(weights: number[]): number[] {
  return shares(weights).map((p) => p * (SHARE_TOTAL / 100))
}

/**
 * Làm tròn về số nguyên tổng đúng SHARE_TOTAL: lấy phần nguyên, phần dư chia cho các dòng `adjust` có phần lẻ lớn nhất
 * (không có dòng nào thì mọi dòng). Rồi nâng dòng dưới `min` lên `min`, lấy bớt của dòng `adjust` lớn nhất.
 */
function roundPoints(f: number[], adjust: boolean[], min: number): number[] {
  const out = f.map((x) => Math.floor(x + 1e-9))
  const pool = f.map((_, i) => i).filter((i) => adjust[i])
  const take = pool.length ? pool : f.map((_, i) => i)
  let left = SHARE_TOTAL - out.reduce((a, b) => a + b, 0)
  const byFrac = [...take].sort((a, b) => f[b] - Math.floor(f[b] + 1e-9) - (f[a] - Math.floor(f[a] + 1e-9)))
  for (let k = 0; left > 0 && byFrac.length; k = (k + 1) % byFrac.length) {
    out[byFrac[k]] += 1
    left -= 1
  }
  if (min > 0) {
    for (let i = 0; i < out.length; i++) {
      while (out[i] < min) {
        const donor = take.filter((j) => j !== i && out[j] > min).sort((a, b) => out[b] - out[a])[0]
        if (donor == null) break
        out[donor] -= 1
        out[i] += 1
      }
    }
  }
  return out
}

/** Chia `amount` điểm cho các dòng `rows` theo tỉ lệ `f` hiện có của chúng (đều nhau khi tất cả bằng 0). */
function spread(f: number[], rows: number[], amount: number) {
  const base = rows.reduce((a, j) => a + f[j], 0)
  for (const j of rows) f[j] = base > 0 ? (f[j] / base) * amount : amount / rows.length
}

/**
 * Đặt dòng `i` thành `percent` % (2 chữ số lẻ). Dòng ghim giữ nguyên; các dòng còn lại co giãn theo tỉ lệ của chúng để
 * tổng vẫn 100%. Mỗi dòng ít nhất `min` điểm (1 = 0,01%, server đòi weight > 0); % vượt chỗ trống thì bị chặn. Không còn
 * dòng nào để co giãn thì trả lại trọng số cũ.
 */
export function setShare(weights: number[], i: number, percent: number, pinned: boolean[], min = 1): number[] {
  const n = weights.length
  if (i < 0 || i >= n) return weights
  if (n === 1) return [SHARE_TOTAL]
  const f = points(weights)
  const free = f.map((_, j) => j).filter((j) => j !== i && !pinned[j])
  if (!free.length) return weights
  const fixed = f.reduce((a, x, j) => (j !== i && pinned[j] ? a + x : a), 0)
  const hi = SHARE_TOTAL - fixed - min * free.length
  const target = Math.max(min, Math.min(hi, Math.round(percent * 100)))
  f[i] = target
  spread(f, free, SHARE_TOTAL - fixed - target)
  const adjust = f.map((_, j) => free.includes(j))
  return roundPoints(f, adjust, min)
}

/**
 * Thêm một dòng cuối, lấy phần của nó từ các dòng không ghim (theo tỉ lệ). Phần mặc định là 100% / số dòng mới, không quá
 * chỗ các dòng không ghim nhường được; mọi dòng đều ghim thì lấy từ tất cả.
 */
export function addRow(weights: number[], pinned: boolean[], min = 1, percent?: number): number[] {
  if (!weights.length) return [SHARE_TOTAL]
  const f = points(weights)
  let free = f.map((_, j) => j).filter((j) => !pinned[j])
  if (!free.length) free = f.map((_, j) => j)
  const room = free.reduce((a, j) => a + f[j], 0) - min * free.length
  const want = percent != null ? Math.round(percent * 100) : Math.floor(SHARE_TOTAL / (weights.length + 1))
  const share = Math.max(min, Math.min(room, want))
  spread(f, free, free.reduce((a, j) => a + f[j], 0) - share)
  f.push(share)
  const adjust = f.map((_, j) => free.includes(j))
  return roundPoints(f, adjust, min)
}

/**
 * Bỏ dòng `i`: phần của nó chia lại cho các dòng còn lại không ghim (theo tỉ lệ); không còn dòng không ghim thì chia cho
 * mọi dòng còn lại. Trả trọng số các dòng còn lại (đúng thứ tự, đã bỏ `i`).
 */
export function removeRow(weights: number[], i: number, pinned: boolean[], min = 1): number[] {
  if (i < 0 || i >= weights.length) return weights
  if (weights.length === 1) return []
  const f0 = points(weights)
  const gone = f0[i]
  const f = f0.filter((_, j) => j !== i)
  const pins = pinned.filter((_, j) => j !== i)
  let free = f.map((_, j) => j).filter((j) => !pins[j])
  if (!free.length) free = f.map((_, j) => j)
  spread(f, free, free.reduce((a, j) => a + f[j], 0) + gone)
  const adjust = f.map((_, j) => free.includes(j))
  return roundPoints(f, adjust, min)
}

/** Bỏ phần tử `i` của mảng ghim (khi bỏ dòng), thêm `false` khi thêm dòng. */
export const pinsWithout = (pinned: boolean[], i: number) => pinned.filter((_, j) => j !== i)
