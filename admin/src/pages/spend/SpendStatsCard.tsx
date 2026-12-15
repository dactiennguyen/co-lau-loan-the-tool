import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Progress, Space, Statistic, Table, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { Hint } from '@/components/config/fields'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { characterLink } from '@/pages/stats/historyCells'
import { AdminSpendService } from '@/services/adminSpend.service'
import type { SpendStats } from '@/types'

type Row = SpendStats['milestones'][number]
type Spender = SpendStats['top'][number]

const num = (v: number) => <span className="num">{formatCount(v)}</span>

/** Thống kê đợt (`GET /spend/stats`): số người đạt, nhận từng mốc và người tiêu nhiều nhất. */
export function SpendStatsCard() {
  const { data, isFetching, refetch, error } = useQuery({ queryKey: ['admin-spend-stats'], queryFn: AdminSpendService.stats })
  const players = data?.players ?? 0

  const columns: TableColumnsType<Row> = [
    { title: 'Mốc (Ken)', dataIndex: 'need', align: 'right', width: 110, render: num },
    {
      title: 'Đạt mốc',
      dataIndex: 'reached',
      render: (v: number) => (
        <Space size={8}>
          <Progress percent={players > 0 ? Math.round((v / players) * 100) : 0} size="small" style={{ width: 130 }} />
          {num(v)}
        </Space>
      ),
    },
    { title: 'Đã nhận', dataIndex: 'claimed', align: 'right', render: num },
    { title: 'Chưa nhận', key: 'left', align: 'right', render: (_, r) => num(Math.max(0, r.reached - r.claimed)) },
  ]
  const spenders: TableColumnsType<Spender> = [
    { title: 'Nhân vật', key: 'who', render: (_, r) => characterLink(r.characterId, r.name) },
    { title: 'Ken đã tiêu', dataIndex: 'total', align: 'right', render: num },
    { title: 'Mốc đã nhận', dataIndex: 'claimed', align: 'right', render: num },
  ]

  return (
    <Card
      title="Thống kê đợt"
      extra={
        <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => void refetch()}>
          Tải lại
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được thống kê')} />}
        {data?.eventId === 0 && <Typography.Text type="secondary">Chưa có đợt nào.</Typography.Text>}
        {data && data.eventId > 0 && (
          <>
            <Space size={32} wrap align="end">
              <Statistic title="Người đã tiêu" value={formatCount(data.players)} />
              <Statistic title="Tổng Ken đã tiêu" value={formatCount(data.total)} />
              <Hint>Đợt đặt từ {formatTime(data.eventId)}</Hint>
            </Space>
            <div style={{ display: 'grid', gap: 16, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 380px), 1fr))' }}>
              <Table<Row> rowKey="id" size="small" columns={columns} dataSource={data.milestones} pagination={false} scroll={{ x: 'max-content' }} />
              <Table<Spender>
                rowKey="characterId"
                size="small"
                title={() => 'Tiêu nhiều nhất'}
                columns={spenders}
                dataSource={data.top}
                pagination={false}
                scroll={{ x: 'max-content', y: 360 }}
                locale={{ emptyText: 'Chưa ai tiêu Ken trong đợt' }}
              />
            </div>
          </>
        )}
      </Space>
    </Card>
  )
}
