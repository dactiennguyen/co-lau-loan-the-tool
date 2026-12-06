import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Alert, Space, Table, Tabs, Tag, Typography } from 'antd'
import { AdminEventsService } from '@/services/adminEvents.service'
import { LIVE_MS } from '@/hooks/useStatusQueries'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import type { BossBoardTier } from '@/types'

type Row = BossBoardTier['rows'][number]

const levels = (t: BossBoardTier) => (t.maxLevel ? `Cấp ${t.minLevel}–${t.maxLevel}` : `Cấp ${t.minLevel}+`)

/**
 * Sát thương từng bậc của một boss thế giới (`GET /bosses/{spawn}/board`), tự làm mới mỗi 5 giây khi đang mở. Mỗi bậc một thẻ, bảng
 * như cửa sổ Bạch Hổ trong game (tối đa 64 người mỗi bậc); người chưa đủ ngưỡng quà tham gia có nhãn riêng.
 */
export function BossBoardPanel({ spawn }: { spawn: number }) {
  const { data, error, isLoading } = useQuery({
    queryKey: ['admin-boss-board', spawn],
    queryFn: () => AdminEventsService.bossBoard(spawn),
    refetchInterval: LIVE_MS,
  })
  const [picked, setPicked] = useState<string>()

  if (error) return <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được bảng sát thương')} />
  if (!data) return <Table loading={isLoading} columns={[]} dataSource={[]} size="small" />
  if (data.phase === 'waiting') return <Typography.Text type="secondary">Chưa có phiên nào.</Typography.Text>

  // Mặc định mở bậc đông người nhất.
  const busiest = data.tiers.reduce((a, t) => (t.count > a.count ? t : a), data.tiers[0])
  const active = picked ?? String(busiest?.tier ?? 1)

  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Phiên {data.session}
        {data.killer && (
          <>
            {' · '}Kết liễu: <Link to={`/players/${data.killer.id}`}>{data.killer.name}</Link> (bậc {data.killer.tier},{' '}
            {formatCount(data.killer.damage)} sát thương)
          </>
        )}
      </Typography.Text>
      <Tabs
        size="small"
        activeKey={active}
        onChange={setPicked}
        items={data.tiers.map((t) => ({
          key: String(t.tier),
          label: (
            <span>
              Bậc {t.tier} <Tag style={{ marginInlineStart: 4 }}>{formatCount(t.count)}</Tag>
            </span>
          ),
          children: <TierTable tier={t} />,
        }))}
      />
    </Space>
  )
}

function TierTable({ tier }: { tier: BossBoardTier }) {
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        {levels(tier)} · ngưỡng {formatCount(tier.threshold)} · {formatCount(tier.count)} người gây sát thương, {formatCount(tier.reached)}{' '}
        đủ ngưỡng · tổng {formatCount(tier.totalDamage)}
        {tier.count > tier.rows.length && ` (bảng có ${tier.rows.length} người đầu)`}
      </Typography.Text>
      <Table<Row>
        rowKey="id"
        size="small"
        pagination={false}
        scroll={{ y: 360 }}
        dataSource={tier.rows}
        locale={{ emptyText: 'Chưa có ai trong bậc này' }}
        columns={[
          { title: 'Hạng', dataIndex: 'rank', width: 70, align: 'right' },
          { title: 'Nhân vật', dataIndex: 'name', render: (v: string, r) => <Link to={`/players/${r.id}`}>{v}</Link> },
          { title: 'Cấp', dataIndex: 'level', width: 80, align: 'right' },
          {
            title: 'Sát thương',
            dataIndex: 'damage',
            width: 260,
            align: 'right',
            render: (v: number) => (
              <span style={{ whiteSpace: 'nowrap' }}>
                {formatCount(v)} {v < tier.threshold && <Tag style={{ marginInlineStart: 6 }}>chưa đủ ngưỡng</Tag>}
              </span>
            ),
          },
        ]}
      />
    </Space>
  )
}
