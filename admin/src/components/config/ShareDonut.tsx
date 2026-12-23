import type { ReactNode } from 'react'
import { Space, Typography } from 'antd'
import { Cell, Pie, PieChart, Tooltip as ChartTooltip } from 'recharts'
import { BRAND, chartProps } from '@/theme'
import { ShareInput, type Pins } from './ShareInput'

export type DonutSlice = { name: string; /** % 0..100 */ value: number; color: string }

const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`

/**
 * Biểu đồ tròn của một bộ tỉ lệ cộng đủ 100% (như rương rơi của quái, `pages/drops/ChestsEditor.tsx`). Giữa vòng là một số
 * nổi bật (`center`, `caption`); rê chuột từng miếng xem %.
 */
export function ShareDonut({ slices, center, caption, size = 132 }: { slices: DonutSlice[]; center?: ReactNode; caption?: ReactNode; size?: number }) {
  const data = slices.filter((s) => s.value > 0)
  const outer = size / 2 - 2
  return (
    <div style={{ width: size, height: size, position: 'relative', flex: 'none' }}>
      <PieChart width={size} height={size}>
        <Pie
          data={data.length ? data : [{ name: '—', value: 1, color: BRAND.muted }]}
          dataKey="value"
          nameKey="name"
          innerRadius={outer * 0.6}
          outerRadius={outer}
          startAngle={90}
          endAngle={-270}
          stroke={BRAND.surface}
          strokeWidth={2}
          isAnimationActive={false}
        >
          {(data.length ? data : [{ color: BRAND.muted }]).map((s, i) => (
            <Cell key={i} fill={s.color} />
          ))}
        </Pie>
        <ChartTooltip {...chartProps.tooltip} formatter={(v) => pct(Number(v))} />
      </PieChart>
      <div style={{ position: 'absolute', inset: 0, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', pointerEvents: 'none' }}>
        {center != null && (
          <span className="num" style={{ fontWeight: 700, fontSize: 15, color: BRAND.text }}>
            {center}
          </span>
        )}
        {caption != null && <span style={{ fontSize: 11, color: BRAND.textMuted }}>{caption}</span>}
      </div>
    </div>
  )
}

/**
 * Sửa một bộ tỉ lệ cộng đủ 100%: vòng tròn bên trái, mỗi phần một thanh kéo % bên phải (`ShareInput`: kéo một phần thì các
 * phần chưa ghim co giãn theo, trọng số phần vạn). Mọi chỗ cấu hình % chia phần dùng cái này (README admin, mục "Tỉ lệ %").
 */
export function ShareWheel({
  names,
  colors,
  weights,
  onChange,
  pins,
  pinKey,
  label,
  center,
  caption,
  size,
  sliderWidth = 130,
  nameWidth = 72,
}: {
  names: readonly string[]
  colors: readonly string[]
  weights: number[]
  onChange: (weights: number[]) => void
  pins: Pins
  pinKey: string
  /** Đầu nhãn đọc màn hình cho từng thanh: "`label` `tên`". */
  label: string
  center?: ReactNode
  caption?: ReactNode
  size?: number
  sliderWidth?: number
  nameWidth?: number
}) {
  const total = weights.reduce((a, b) => a + b, 0)
  const slices = names.map((name, i) => ({ name, value: total ? (weights[i] * 100) / total : 0, color: colors[i] }))
  const pinned = pins.get(pinKey)
  return (
    <Space size={16} align="center">
      <ShareDonut slices={slices} center={center} caption={caption} size={size} />
      <Space orientation="vertical" size={2}>
        {names.map((name, i) => (
          <Space key={i} size={6} align="center">
            <span style={{ display: 'inline-block', width: 10, height: 10, borderRadius: 2, background: colors[i] }} />
            <Typography.Text style={{ display: 'inline-block', width: nameWidth, color: colors[i], fontWeight: 600 }}>{name}</Typography.Text>
            <ShareInput
              label={`${label} ${name}`}
              weights={weights}
              index={i}
              pinned={pinned}
              onPin={() => pins.toggle(pinKey, i)}
              onChange={onChange}
              min={0}
              showRaw={false}
              sliderWidth={sliderWidth}
            />
          </Space>
        ))}
      </Space>
    </Space>
  )
}
