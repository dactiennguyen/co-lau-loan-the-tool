import { useState } from 'react'
import { Alert, Button, Card, Space, Table, Tag, Typography } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { useItemNames } from '@/components/config/ItemSelect'
import { useDonateMilestones } from '@/hooks/useDonateQueries'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { vnd } from '@/lib/donate'
import type { RewardItem } from '@/types'
import type { MilestoneOut } from '@/types/donate'
import { Kim } from './common'

const PAGE = 20

/** Kỳ đã ghi (`all`, `w2026-12-07`, `m2026-12`) ra chữ. */
function periodLabel(p: string): string {
  if (p === 'all') return 'Cộng dồn'
  const w = /^w(\d{4})-(\d{2})-(\d{2})$/.exec(p)
  if (w) return `Tuần từ ${w[3]}/${w[2]}/${w[1]}`
  const m = /^m(\d{4})-(\d{2})$/.exec(p)
  if (m) return `Tháng ${m[2]}/${m[1]}`
  return p
}

/** Kim + vật phẩm của một quà mốc, một dòng. */
function Gift({ kim, items, names }: { kim: number; items: RewardItem[]; names: Map<number, { name: string }> }) {
  return (
    <Space wrap size={[4, 4]}>
      {kim > 0 && <Kim v={kim} />}
      {kim > 0 && <Typography.Text type="secondary">Kim</Typography.Text>}
      {items.map(([id, qty], i) => (
        <Tag key={i} style={{ marginInlineEnd: 0 }}>
          {names.get(id)?.name ?? `#${id}`} ×{formatCount(qty)}
        </Tag>
      ))}
    </Space>
  )
}

/**
 * Quà mốc tích luỹ đã gửi (`GET /donations/milestones`), mới trước: chỉ còn để xem lại. Mốc tích luỹ của Nạp Kim đã thay bằng
 * Mốc nạp (Phần thưởng › Mốc nạp), server không gửi thêm quà mốc này.
 */
export function DonateMilestoneHistory() {
  const [page, setPage] = useState(1)
  const q = useDonateMilestones(PAGE, (page - 1) * PAGE)
  const items = q.data?.items ?? []
  const names = useItemNames(items.flatMap((m) => m.items.map(([id]) => id)))
  return (
    <Card
      size="small"
      title="Quà mốc tích luỹ đã gửi (cũ)"
      extra={<Button size="small" icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching} />}
    >
      <Typography.Paragraph type="secondary" style={{ marginBottom: 8 }}>
        Mốc tích luỹ đã được thay bằng <Link to="/topup-event">Mốc nạp</Link>; danh sách này chỉ giữ các quà đã gửi trước đó.
      </Typography.Paragraph>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không tải được quà mốc')} style={{ marginBottom: 8 }} />}
      <Table<MilestoneOut>
        size="small"
        rowKey="id"
        loading={q.isLoading}
        dataSource={items}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Chưa gửi quà mốc nào' }}
        pagination={{
          current: page,
          pageSize: PAGE,
          total: q.data?.total ?? 0,
          showSizeChanger: false,
          onChange: setPage,
          hideOnSinglePage: true,
        }}
        columns={[
          { title: 'Lúc', key: 'at', render: (_, m) => <span className="num">{formatTime(m.at)}</span> },
          {
            title: 'Tài khoản',
            key: 'who',
            render: (_, m) => (
              <Space orientation="vertical" size={0}>
                <Typography.Text strong>{m.username}</Typography.Text>
                <Link to={`/players/${m.characterId}`} style={{ fontSize: 12 }}>
                  nhân vật #{m.characterId}
                </Link>
              </Space>
            ),
          },
          { title: 'Kỳ', key: 'period', render: (_, m) => periodLabel(m.period) },
          { title: 'Mốc', key: 'amount', align: 'right', render: (_, m) => <span className="num">{vnd(m.amount)}</span> },
          { title: 'Quà', key: 'gift', render: (_, m) => <Gift kim={m.kim} items={m.items} names={names} /> },
          {
            title: 'Giao dịch',
            key: 'tx',
            render: (_, m) => (
              <Typography.Text code copyable={{ text: m.txId }}>
                {m.txId}
              </Typography.Text>
            ),
          },
        ]}
      />
    </Card>
  )
}
