import { Space } from 'antd'
import { ShareDonut } from './ShareDonut'
import { BRAND } from '@/theme'

const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`

/** Vòng tròn % ra của một bảng quà (Mở hộp, Lật hình may mắn): giữa là số quà, bên cạnh là chú thích xếp theo % giảm dần. */
export function GiftWheel({ parts }: { parts: { label: string; value: number; color: string }[] }) {
  const total = parts.reduce((a, p) => a + Math.max(0, p.value), 0)
  if (total <= 0) return null
  const slices = parts.map((p) => ({ name: p.label, value: (Math.max(0, p.value) * 100) / total, color: p.color }))
  const list = [...slices].sort((a, b) => b.value - a.value)
  return (
    <Space size={20} align="center" wrap>
      <ShareDonut slices={slices} center={parts.length} caption="quà" size={156} />
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(230px, 1fr))', gap: '2px 16px', fontSize: 12.5, minWidth: 300, maxWidth: 760 }}>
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
    </Space>
  )
}
