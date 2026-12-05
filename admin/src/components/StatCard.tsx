import type { ReactNode } from 'react'
import { Card, Statistic } from 'antd'
import { tint } from '@/theme'

/** Thẻ một số liệu: ô icon tô màu `tone`, nhãn nhỏ, số to (số cũng màu `tone` khi `colorValue`). */
export function StatCard({
  title,
  value,
  icon,
  tone,
  colorValue,
  loading,
  extra,
}: {
  title: string
  value: number | string | undefined
  icon: ReactNode
  tone: string
  colorValue?: boolean
  loading?: boolean
  extra?: ReactNode
}) {
  return (
    <Card className="stat-card" style={{ height: '100%' }}>
      <span
        className="stat-icon"
        style={{ color: tone, background: tint(tone, 0.14), boxShadow: `inset 0 0 0 1px ${tint(tone, 0.3)}` }}
        aria-hidden
      >
        {icon}
      </span>
      <div style={{ minWidth: 0 }}>
        <Statistic
          groupSeparator="."
          title={title}
          value={value ?? '—'}
          loading={loading}
          styles={{ content: colorValue ? { color: tone } : undefined }}
        />
        {extra}
      </div>
    </Card>
  )
}
