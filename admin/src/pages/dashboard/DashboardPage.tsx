import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Button, Card, Col, Empty, Row, Space, Spin, Statistic, Table, Typography, type TableColumnsType } from 'antd'
import { ArrowRightOutlined } from '@ant-design/icons'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip as RTooltip, XAxis, YAxis } from 'recharts'
import { useMaps, useOpsMetrics, useStatus } from '@/hooks/useStatusQueries'
import { formatUptime } from '@/lib/format'
import { errorMessage } from '@/lib/apiError'
import { BRAND, chartProps } from '@/theme'
import { OnlineTag } from '@/components/GameCells'
import type { MapPlayer, MapRow } from '@/types'

const mapColumns: TableColumnsType<MapRow> = [
  { title: 'Mã', dataIndex: 'id', width: 70, align: 'right', sorter: (a, b) => a.id - b.id },
  { title: 'Bản đồ', dataIndex: 'name', sorter: (a, b) => a.name.localeCompare(b.name) },
  {
    title: 'Số người',
    key: 'n',
    width: 110,
    align: 'right',
    defaultSortOrder: 'descend',
    sorter: (a, b) => a.players.length - b.players.length,
    render: (_, m) => (m.players.length ? <b>{m.players.length}</b> : <Typography.Text type="secondary">0</Typography.Text>),
  },
  {
    title: 'Đang đánh',
    key: 'f',
    width: 110,
    align: 'right',
    render: (_, m) => m.players.filter((p) => p.battle).length || '',
  },
]

export function DashboardPage() {
  const navigate = useNavigate()
  const status = useStatus()
  const maps = useMaps()
  // Cùng khoá với trang Số liệu vận hành (30 ngày) nên mở trang đó không phải tải lại.
  const ops = useOpsMetrics(30)
  const today = ops.data?.daily[ops.data.daily.length - 1]
  const [picked, setPicked] = useState<number | null>(null)
  const s = status.data
  const map = maps.data?.find((m) => m.id === picked)
  const chart = (maps.data ?? []).filter((m) => m.players.length > 0).map((m) => ({ name: m.name, n: m.players.length }))

  const playerColumns: TableColumnsType<MapPlayer> = [
    { title: 'Nhân vật', dataIndex: 'name', render: (v: string) => <b>{v}</b> },
    { title: 'Cấp', dataIndex: 'level', width: 70, align: 'right', sorter: (a, b) => a.level - b.level },
    { title: 'Toạ độ', key: 'pos', width: 110, render: (_, p) => `${p.x}, ${p.y}` },
    { title: 'Trạng thái', key: 'st', width: 120, render: (_, p) => <OnlineTag online battle={p.battle} /> },
  ]

  // Các thẻ một hàng cao bằng nhau (thẻ đầu có thêm nút nên cao hơn): thẻ kéo hết chiều cao cột.
  const stat = (title: string, value: number | string | undefined, color?: string) => (
    <Card style={{ height: '100%' }}>
      <Statistic groupSeparator="." title={title} value={value ?? '—'} styles={{ content: color ? { color } : undefined }} />
    </Card>
  )

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Row gutter={[16, 16]}>
        <Col xs={12} md={8} xxl={4}>
          <Card style={{ height: '100%' }}>
            <Statistic groupSeparator="." title="Đang online" value={s?.online ?? 0} styles={{ content: { color: BRAND.primary } }} />
            <Button type="link" style={{ paddingLeft: 0 }} onClick={() => navigate('/players')}>
              Người chơi <ArrowRightOutlined />
            </Button>
          </Card>
        </Col>
        <Col xs={12} md={8} xxl={4}>
          {stat('Thời gian chạy', s ? formatUptime(s.uptimeSecs) : undefined)}
        </Col>
        <Col xs={12} md={8} xxl={4}>
          {stat('Kiểu lưu', s?.store, BRAND.primaryDark)}
        </Col>
        <Col xs={12} md={8} xxl={4}>
          {stat('Bản đồ / NPC', s ? `${s.maps} / ${s.npcs}` : undefined)}
        </Col>
        <Col xs={12} md={8} xxl={4}>
          {stat('Nhiệm vụ', s?.quests)}
        </Col>
        <Col xs={12} md={8} xxl={4}>
          {stat('Vật phẩm / Quái', s ? `${s.items} / ${s.mobs}` : undefined)}
        </Col>
      </Row>

      <Card
        size="small"
        title="Số liệu vận hành hôm nay"
        extra={
          <Button type="link" style={{ paddingRight: 0 }} onClick={() => navigate('/stats/ops')}>
            Xem chi tiết <ArrowRightOutlined />
          </Button>
        }
      >
        {ops.error ? (
          <Typography.Text type="secondary">{errorMessage(ops.error, 'Không đọc được số liệu vận hành')}</Typography.Text>
        ) : (
          <Row gutter={[16, 16]}>
            {(
              [
                ['Hoạt động hôm nay', today?.active],
                ['Đăng ký hôm nay', today?.signups],
                ['Đang online', ops.data?.online],
                ['Đỉnh online hôm nay', today?.peakOnline],
              ] as const
            ).map(([title, v]) => (
              <Col key={title} xs={12} md={6}>
                <Statistic groupSeparator="." title={title} value={v ?? '—'} loading={ops.isLoading} />
              </Col>
            ))}
          </Row>
        )}
      </Card>

      <Row gutter={[16, 16]}>
        <Col xs={24} xl={12}>
          <Card
            title="Bản đồ"
            extra={
              <Space>
                {maps.isFetching && <Spin size="small" />}
                <Typography.Text type="secondary">tự làm mới mỗi 5 giây</Typography.Text>
              </Space>
            }
          >
            <Table
              rowKey="id"
              size="middle"
              columns={mapColumns}
              dataSource={maps.data}
              loading={maps.isLoading}
              pagination={false}
              scroll={{ x: 'max-content' }}
              onRow={(m) => ({ onClick: () => setPicked(m.id), style: { cursor: 'pointer' } })}
              rowClassName={(m) => (m.id === picked ? 'ant-table-row-selected' : '')}
            />
          </Card>
        </Col>
        <Col xs={24} xl={12}>
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Card title="Người online theo bản đồ">
              {chart.length ? (
                <ResponsiveContainer width="100%" height={220}>
                  <BarChart data={chart} margin={{ top: 8, right: 8, bottom: 0, left: -16 }}>
                    <CartesianGrid {...chartProps.grid} />
                    <XAxis dataKey="name" {...chartProps.axis} interval={0} />
                    <YAxis allowDecimals={false} {...chartProps.axis} />
                    <RTooltip {...chartProps.tooltip} formatter={(v) => [v, 'Người']} />
                    <Bar dataKey="n" fill={BRAND.primary} isAnimationActive={false} radius={[4, 4, 0, 0]} />
                  </BarChart>
                </ResponsiveContainer>
              ) : (
                <Empty description="Chưa ai online" />
              )}
            </Card>
            <Card title={map ? `Người chơi ở ${map.name}` : 'Chọn một bản đồ'}>
              {map ? (
                <Table
                  rowKey="id"
                  size="small"
                  columns={playerColumns}
                  dataSource={map.players}
                  pagination={false}
                  scroll={{ x: 'max-content' }}
                  locale={{ emptyText: 'Không có ai trên bản đồ này' }}
                  onRow={(p) => ({ onClick: () => navigate(`/players/${p.id}`), style: { cursor: 'pointer' } })}
                />
              ) : (
                <Typography.Text type="secondary">Bấm một dòng ở bảng Bản đồ để xem ai đang ở đó.</Typography.Text>
              )}
            </Card>
          </Space>
        </Col>
      </Row>
    </Space>
  )
}
