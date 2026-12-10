import { Tag } from 'antd'
import type { Pins } from '@/components/config/ShareInput'
import { ShareWheel } from '@/components/config/ShareDonut'
import { shares } from '@/lib/rebalance'
import { QUALITY_COLORS, QUALITY_NAMES } from '@/lib/constants'
import { BRAND, GAME } from '@/theme'
import type { CraftDef } from '@/types'

/** Số phẩm chất (Thường, Hiếm, Quý, Sử Thi), độ dài `quality_weights` (game-server `craft::QUALITIES`). */
export const QUALITIES = 4

/** Công thức ra trang bị bốc phẩm chất: trang bị ngẫu nhiên theo ô, hay món cố định có `roll` (Băng Kiếm). */
export const rollsQuality = (c: CraftDef) => c.output.slot != null || !!c.output.roll

/**
 * Trọng số ra từng phẩm chất như server (`CraftDef::quality_odds`): `quality_weights` nếu có, không thì suy từ bản cũ trên
 * thang 100 (`quality`, cộng `epic_rate`% Sử Thi khi `quality` dưới Sử Thi).
 */
export function qualityOdds(c: CraftDef): number[] {
  const w = c.quality_weights ?? []
  if (w.some((x) => x > 0)) return Array.from({ length: QUALITIES }, (_, i) => w[i] ?? 0)
  const r = Array<number>(QUALITIES).fill(0)
  const q = Math.min(Math.max(c.quality, 0), QUALITIES - 1)
  const e = q < 3 ? Math.min(c.epic_rate, 100) : 0
  r[q] = 100 - e
  r[3] += e
  return r
}

/** % (0..100) ra từng phẩm chất. */
export const qualityShares = (c: CraftDef) => shares(qualityOdds(c))

/** Hai công thức ra phẩm chất cùng tỉ lệ (so theo %, trọng số khác thang vẫn bằng). */
export const sameOdds = (a: CraftDef, b: CraftDef) => {
  const x = qualityShares(a)
  const y = qualityShares(b)
  return x.every((v, i) => Math.abs(v - y[i]) < 0.005)
}

/** Ghi trọng số mới; bản cũ (`quality`, `epic_rate`) chỉnh theo cho khớp phẩm chất nhiều nhất để đọc lại không lệch. */
export function setOdds(c: CraftDef, weights: number[]) {
  c.quality_weights = weights
  c.quality = weights.indexOf(Math.max(...weights))
  c.epic_rate = 0
}

const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`

/** Thẻ ngắn "Quý 90%", "Sử Thi 10%" của các phẩm chất có tỉ lệ. */
export function QualityTags({ craft }: { craft: CraftDef }) {
  const s = qualityShares(craft)
  return (
    <>
      {s.map((v, i) =>
        v > 0 ? (
          <Tag key={i} color={QUALITY_COLORS[i]} style={{ marginInlineEnd: 4 }}>
            {QUALITY_NAMES[i]} {pct(v)}
          </Tag>
        ) : null,
      )}
    </>
  )
}

/**
 * Sửa tỉ lệ 4 phẩm chất: vòng tròn + mỗi phẩm một thanh kéo %, luôn cộng đủ 100% (`ShareWheel`, như rương rơi của quái).
 * Giữa vòng là % Sử Thi. `pinKey` tách ghim của từng chỗ sửa.
 */
export function QualityOddsEditor({ craft, onChange, pins, pinKey }: { craft: CraftDef; onChange: (weights: number[]) => void; pins: Pins; pinKey: string }) {
  const s = qualityShares(craft)
  return (
    <ShareWheel
      names={QUALITY_NAMES.slice(0, QUALITIES)}
      colors={GAME.quality}
      weights={qualityOdds(craft)}
      onChange={onChange}
      pins={pins}
      pinKey={pinKey}
      label="Tỉ lệ ra"
      center={pct(s[3])}
      caption="Sử Thi"
      nameWidth={52}
    />
  )
}

/** Thang của `lock_rate` (game-server `craft::LOCK_SCALE`): phần vạn. */
export const LOCK_SCALE = 10_000

/** Phần vạn món ra khoá như server (`CraftDef::lock_odds`): `lock_rate` nếu có, không thì theo `locked`. */
export const lockOdds = (c: CraftDef) => (c.lock_rate != null ? Math.min(c.lock_rate, LOCK_SCALE) : c.locked ? LOCK_SCALE : 0)

/** Ghi tỉ lệ khoá (phần vạn); `locked` theo cho khớp (luôn khoá khi 100%) để bản cũ đọc lại không lệch. */
export function setLock(c: CraftDef, rate: number) {
  const r = Math.max(0, Math.min(LOCK_SCALE, Math.round(rate)))
  c.lock_rate = r
  c.locked = r >= LOCK_SCALE
}

/** % (0..100) món ra khoá. */
export const lockShare = (c: CraftDef) => lockOdds(c) / 100

/** Thẻ ngắn "Khóa 100%" / "Khóa 30%" / "Không khóa"; công thức được trả Xu khóa thì ghi thêm (trả Xu khóa luôn khóa). */
export function LockTag({ craft }: { craft: CraftDef }) {
  const v = lockShare(craft)
  const viaXu = craft.xu_khoa && craft.xu > 0 && v < 100
  if (v <= 0) return <Tag style={{ marginInlineEnd: 0 }}>{viaXu ? 'Khóa khi trả Xu khóa' : 'Không khóa'}</Tag>
  return (
    <Tag color="gold" style={{ marginInlineEnd: 0 }}>
      Khóa {pct(v)}
      {viaXu ? ' (Xu khóa: 100%)' : ''}
    </Tag>
  )
}

/** Màu hai miếng của vòng khoá: khoá vàng kim, không khoá ngọc bích (như trạng thái tốt). */
const LOCK_COLORS = [BRAND.primary, BRAND.success]

/**
 * Sửa tỉ lệ món ra Khóa / Không khóa: vòng tròn + hai thanh kéo cộng đủ 100%. Trả Xu khóa hay dùng nguyên liệu khoá vẫn
 * luôn khoá (server), tỉ lệ này chỉ cho lần trả Xu và nguyên liệu không khoá.
 */
export function LockOddsEditor({ craft, onChange, pins, pinKey }: { craft: CraftDef; onChange: (rate: number) => void; pins: Pins; pinKey: string }) {
  const r = lockOdds(craft)
  return (
    <ShareWheel
      names={['Khóa', 'Không khóa']}
      colors={LOCK_COLORS}
      weights={[r, LOCK_SCALE - r]}
      onChange={(w) => {
        const t = w[0] + w[1]
        onChange(t ? (w[0] * LOCK_SCALE) / t : 0)
      }}
      pins={pins}
      pinKey={pinKey}
      label="Tỉ lệ món ra"
      center={pct(r / 100)}
      caption="khóa"
      nameWidth={80}
    />
  )
}
