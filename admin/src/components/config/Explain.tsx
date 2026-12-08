import type { CSSProperties, ReactNode } from 'react'
import { Space, Tooltip, Typography } from 'antd'
import { BulbOutlined } from '@ant-design/icons'
import { BAR_COLORS, BRAND, rateTone, tint } from '@/theme'
import { oneIn } from '@/lib/odds'

/**
 * Khung "Cách tính" màu nhạt đầu mỗi tab cấu hình: tiêu đề và vài dòng nói bằng lời của người chơi (không công thức), ví dụ
 * bằng số đang chạy.
 */
export function Explain({ title, children, tone = BRAND.info }: { title: ReactNode; children: ReactNode; tone?: string }) {
  return (
    <div
      style={{
        background: tint(tone, 0.08),
        border: `1px solid ${tint(tone, 0.35)}`,
        borderLeft: `3px solid ${tone}`,
        borderRadius: 8,
        padding: '10px 14px',
      }}
    >
      <Space size={8} align="start">
        <BulbOutlined style={{ color: tone, fontSize: 16, marginTop: 3 }} />
        <div>
          <Typography.Text strong style={{ color: tone }}>
            {title}
          </Typography.Text>
          <div style={{ color: BRAND.textSoft, fontSize: 13, lineHeight: 1.6, marginTop: 2 }}>{children}</div>
        </div>
      </Space>
    </div>
  )
}

/** Số % tô màu theo độ cao (xanh cao, vàng vừa, cam thấp, đỏ rất thấp). */
export function Rate({ pct, text }: { pct: number; text?: ReactNode }) {
  return (
    <span className="num" style={{ color: rateTone(pct), fontWeight: 600 }}>
      {text ?? `${pct.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`}
    </span>
  )
}

/** Chữ nhỏ "≈ 1 trong 26 trận" cho xác suất hiếm (p < 50%); 0 thì "không ra". */
export function OneIn({ p, unit = '' }: { p: number; unit?: string }) {
  if (!(p > 0))
    return (
      <Typography.Text type="danger" style={{ fontSize: 12 }}>
        không ra
      </Typography.Text>
    )
  const t = oneIn(p)
  if (!t) return null
  return (
    <Typography.Text className="num" style={{ fontSize: 12, whiteSpace: 'nowrap', color: rateTone(p * 100), opacity: 0.85 }}>
      ≈ {t}
      {unit ? ` ${unit}` : ''}
    </Typography.Text>
  )
}

export type BarPart = { key: string | number; label: string; value: number; color: string }

/**
 * Thanh màu chia phần của một bảng "ra đúng một món" (mỗi đoạn dài theo phần của nó, rê chuột xem tên và %), kèm chú
 * thích các phần lớn nhất. `sorted`: xếp lớn trước.
 */
export function ShareBar({ parts, legend = 6, sorted = true }: { parts: BarPart[]; legend?: number; sorted?: boolean }) {
  const total = parts.reduce((a, p) => a + Math.max(0, p.value), 0)
  if (total <= 0) return null
  const list = sorted ? [...parts].sort((a, b) => b.value - a.value) : parts
  const pct = (v: number) => `${((v * 100) / total).toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`
  return (
    <div>
      <div style={{ display: 'flex', height: 12, borderRadius: 6, overflow: 'hidden', background: BRAND.surfaceAlt, border: `1px solid ${BRAND.border}` }}>
        {list
          .filter((p) => p.value > 0)
          .map((p) => (
            <Tooltip key={p.key} title={`${p.label}: ${pct(p.value)}`}>
              <div style={{ flex: `${p.value} 0 0`, minWidth: 2, background: p.color, borderRight: `1px solid ${BRAND.bg}` }} />
            </Tooltip>
          ))}
      </div>
      {legend > 0 && (
        <Space size={[12, 2]} wrap style={{ marginTop: 4, fontSize: 12 }}>
          {list.slice(0, legend).map((p) => (
            <span key={p.key} style={{ whiteSpace: 'nowrap' }}>
              <span style={{ display: 'inline-block', width: 8, height: 8, borderRadius: 2, background: p.color, marginRight: 4 }} />
              <span style={{ color: BRAND.textSoft }}>{p.label}</span> <span className="num" style={{ color: BRAND.textMuted }}>{pct(p.value)}</span>
            </span>
          ))}
          {list.length > legend && <span style={{ color: BRAND.textMuted }}>+{list.length - legend} phần nhỏ</span>}
        </Space>
      )}
    </div>
  )
}

/** Màu thứ `i` cho đoạn của thanh chia phần (lặp lại bảng màu biểu đồ). */
export const barColor = (i: number) => BAR_COLORS[i % BAR_COLORS.length]

/** Thuộc tính cho một ô nhập tỉ lệ %: chữ và vạch trái tô màu theo `rateTone` (CSS `.rate-input` ở index.css). */
export function rateInput(pct: number | null | undefined, style?: CSSProperties): { className: string; style: CSSProperties } {
  return { className: 'rate-input', style: { ...style, ['--rate' as string]: rateTone(pct ?? 0) } }
}

/** Chú thích màu của tỉ lệ (dùng chung mọi trang có %). */
export function RateLegend() {
  const steps: [number, string][] = [
    [50, '≥ 50%'],
    [20, '≥ 20%'],
    [5, '≥ 5%'],
    [0, '< 5% (hiếm)'],
  ]
  return (
    <Space size={[12, 2]} wrap style={{ fontSize: 12 }}>
      <span style={{ color: BRAND.textMuted }}>Màu tỉ lệ:</span>
      {steps.map(([p, t]) => (
        <span key={p} style={{ whiteSpace: 'nowrap' }}>
          <span style={{ display: 'inline-block', width: 8, height: 8, borderRadius: 2, background: rateTone(p), marginRight: 4 }} />
          <span style={{ color: rateTone(p) }}>{t}</span>
        </span>
      ))}
    </Space>
  )
}
