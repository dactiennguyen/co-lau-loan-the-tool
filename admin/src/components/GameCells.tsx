import { Badge, Space, Tag, Typography } from 'antd'
import type { Item } from '@/types'
import { ELEMENTS, QUALITY_COLORS } from '@/lib/constants'
import { formatCount } from '@/lib/format'

export function OnlineTag({ online, battle }: { online: boolean; battle?: boolean }) {
  if (online && battle) return <Badge status="processing" text="Đang đánh" />
  return online ? <Badge status="success" text="Online" /> : <Badge status="default" text="Offline" />
}

export function ElementTag({ element }: { element: number }) {
  const e = ELEMENTS[element]
  return e ? <Tag color={e.color}>{e.label}</Tag> : <Typography.Text type="secondary">—</Typography.Text>
}

export function ItemNameCell({ it }: { it: Item }) {
  return (
    <Space size={4} wrap>
      <Typography.Text strong>
        {it.name}
        {it.plus ? ` +${it.plus}` : ''}
      </Typography.Text>
      {it.qty > 1 && <Typography.Text type="secondary">×{formatCount(it.qty)}</Typography.Text>}
      {it.quality > 0 && <Tag color={QUALITY_COLORS[it.quality]}>{it.qualityName}</Tag>}
    </Space>
  )
}

export function ItemLinesCell({ it }: { it: Item }) {
  if (!it.lines.length) return <Typography.Text type="secondary">—</Typography.Text>
  return (
    <Space size={[10, 2]} wrap style={{ fontSize: 12.5 }}>
      {it.lines.map((l, i) => (
        <span key={i}>
          {l.stat} {formatCount(l.base)}
          {l.pct ? '%' : ''}
          {l.plus ? <Typography.Text type="success"> +{formatCount(l.plus)}</Typography.Text> : null}
        </span>
      ))}
    </Space>
  )
}

export function JsonBlock({ value }: { value: unknown }) {
  return <pre className="json-block">{JSON.stringify(value, null, 2)}</pre>
}
