import type { ReactNode } from 'react'
import { ShareDonut } from './ShareDonut'
import { BRAND } from '@/theme'

const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`

/** Vòng tròn % ra của một bảng quà (Mở hộp, Lật hình may mắn): giữa là số quà (hay `center`, `caption`), bên cạnh là chú thích xếp theo % giảm dần. */
export function GiftWheel({ parts, center = parts.length, caption = 'quà' }: { parts: { label: string; value: number; color: string }[]; center?: ReactNode; caption?: ReactNode }) {
  const total = parts.reduce((a, p) => a + Math.max(0, p.value), 0)
  if (total <= 0) return null
  const slices = parts.map((p) => ({ name: p.label, value: (Math.max(0, p.value) * 100) / total, color: p.color }))
  const list = [...slices].sort((a, b) => b.value - a.value)
  return (
    <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 20 }}>
      <ShareDonut slices={slices} center={center} caption={caption} size={156} />
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(230px, 1fr))', gap: '2px 16px', fontSize: 12.5, flex: '1 1 300px', minWidth: 0, maxWidth: 760 }}>
        {list.map((p, i) => (
          <span key={i} style={{ whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
            <span style={{ display: 'inline-block', width: 9, height: 9, borderRadius: 2, background: p.color, marginRight: 6 }} />
            <span style={{ color: BRAND.textSoft }}>{p.name}</span>{' '}
            <span className="num" style={{ color: BRAND.textMuted }}>
              {pct(p.value)}
            </span>
          </span>
        ))}
      </div>
    </div>
  )
}
