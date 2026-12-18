import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Progress, Space, Statistic, Table, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { Hint } from '@/components/config/fields'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { characterLink } from '@/pages/stats/historyCells'
import { AdminSnowService } from '@/services/adminSnow.service'
import type { ItemDef, SnowStats } from '@/types'

type Row = SnowStats['boxMilestones'][number]
type Player = SnowStats['top'][number]

const num = (v: number) => <span className="num">{formatCount(v)}</span>

/** Thống kê đợt (`GET /snow/stats`): số người đạt, nhận từng mốc của các bảng (mỗi hộp một bảng, bảng đắp) và người mở nhiều hộp nhất. */
export function SnowStatsCard({ names }: { names: Map<number, ItemDef> }) {
  const { data, isFetching, refetch, error } = useQuery({ queryKey: ['admin-snow-stats'], queryFn: AdminSnowService.stats })
  const players = data?.players ?? 0

  const columns = (unit: string): TableColumnsType<Row> => [
    { title: `Mốc (${unit})`, dataIndex: 'need', align: 'right', width: 110, render: num },
    {
      title: 'Đạt mốc',
      dataIndex: 'reached',
      render: (v: number) => (
        <Space size={8}>
          <Progress percent={players > 0 ? Math.round((v / players) * 100) : 0} size="small" style={{ width: 110 }} />
          {num(v)}
        </Space>
      ),
    },
    { title: 'Đã nhận', dataIndex: 'claimed', align: 'right', render: num },
  ]
  const top: TableColumnsType<Player> = [
    { title: 'Nhân vật', key: 'who', render: (_, r) => characterLink(r.characterId, r.name) },
    { title: 'Hộp đã mở', dataIndex: 'boxes', align: 'right', render: num },
    { title: 'Khối đã đắp', dataIndex: 'built', align: 'right', render: num },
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
              <Statistic title="Người tham gia" value={formatCount(data.players)} />
              <Statistic title="Hộp đã mở" value={formatCount(data.boxes)} />
              <Statistic title="Khối Tuyết đã đắp" value={formatCount(data.built)} />
              <Hint>Đợt đặt từ {formatTime(data.eventId)}</Hint>
            </Space>
            <div style={{ display: 'grid', gap: 16, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 360px), 1fr))' }}>
              {[...new Set(data.boxMilestones.map((m) => m.item))].map((item) => (
                <Table<Row>
                  key={item}
                  rowKey="id"
                  size="small"
                  title={() => (item === 0 ? 'Mốc mở hộp (mọi hộp)' : `Mốc sử dụng ${names.get(item)?.name ?? `hộp ${item}`}`)}
                  columns={columns('hộp')}
                  dataSource={data.boxMilestones.filter((m) => m.item === item)}
                  pagination={false}
                  scroll={{ x: 'max-content' }}
                />
              ))}
              <Table<Row> rowKey="id" size="small" title={() => 'Mốc đắp Người Tuyết'} columns={columns('khối')} dataSource={data.buildMilestones} pagination={false} scroll={{ x: 'max-content' }} />
              <Table<Player>
                rowKey="characterId"
                size="small"
                title={() => 'Mở nhiều hộp nhất'}
                columns={top}
                dataSource={data.top}
                pagination={false}
                scroll={{ x: 'max-content', y: 360 }}
                locale={{ emptyText: 'Chưa ai mở hộp trong đợt' }}
              />
            </div>
          </>
        )}
      </Space>
    </Card>
  )
}
