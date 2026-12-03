import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Card, Col, Empty, Row, Segmented, Space, Statistic, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip as RTooltip, XAxis, YAxis } from 'recharts'
import dayjs from 'dayjs'
import { AdminWorldService } from '@/services/adminWorld.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import { CHART, chartProps } from '@/theme'
import type { GiftMoney, GiftStats } from '@/types'

type CodeRow = GiftStats['codes'][number]
type BatchRow = GiftStats['batches'][number]

const when = (t: number | null) => (t ? dayjs(t).format('HH:mm DD/MM/YYYY') : <Typography.Text type="secondary">—</Typography.Text>)

function Money({ g }: { g: GiftMoney }) {
  const parts = [
    g.xu ? `${formatCount(g.xu)} Xu` : '',
    g.xuKhoa ? `${formatCount(g.xuKhoa)} Xu khóa` : '',
    g.luong ? `${formatCount(g.luong)} Lượng` : '',
    g.items ? `${formatCount(g.items)} món` : '',
  ].filter(Boolean)
  return parts.length ? <span>{parts.join(', ')}</span> : <Typography.Text type="secondary">—</Typography.Text>
}

const codeColumns: TableColumnsType<CodeRow> = [
  {
    title: 'Mã',
    dataIndex: 'code',
    render: (v: string, r) => (
      <Space size={4}>
        <Typography.Text strong copyable style={{ fontFamily: 'monospace' }}>
          {v}
        </Typography.Text>
        {!r.active && <Tag>đã bỏ</Tag>}
      </Space>
    ),
  },
  {
    title: 'Đã nhập',
    dataIndex: 'used',
    align: 'right',
    sorter: (a, b) => a.used - b.used,
    render: (v: number, r) => `${formatCount(v)}${r.maxUses ? ` / ${formatCount(r.maxUses)}` : ''}`,
  },
  { title: 'Chưa bấm nhận', dataIndex: 'unclaimed', align: 'right', sorter: (a, b) => a.unclaimed - b.unclaimed, render: formatCount },
  { title: 'Lần gần nhất', dataIndex: 'lastAt', render: when, sorter: (a, b) => (a.lastAt ?? 0) - (b.lastAt ?? 0) },
  { title: 'Quà đã phát', key: 'given', render: (_, r) => (r.active ? <Money g={r.given} /> : <Typography.Text type="secondary">không tính (mã đã bỏ)</Typography.Text>) },
]

const batchColumns: TableColumnsType<BatchRow> = [
  {
    title: 'Lô',
    dataIndex: 'name',
    render: (v: string, r) => (
      <Space size={4}>
        {v}
        {r.disabled && <Tag color="red">đã ngừng</Tag>}
      </Space>
    ),
  },
  { title: 'Đã dùng', key: 'used', align: 'right', render: (_, r) => `${formatCount(r.used)} / ${formatCount(r.total)}` },
  { title: 'Chưa bấm nhận', dataIndex: 'unclaimed', align: 'right', render: formatCount },
  { title: 'Lần gần nhất', dataIndex: 'lastAt', render: when },
  { title: 'Quà đã phát', key: 'given', render: (_, r) => <Money g={r.given} /> },
]

/** Thống kê mã quà tặng: lượt nhập theo ngày, từng mã, từng lô, thư chưa bấm nhận, quà đã phát. */
export function GiftStatsTab() {
  const [days, setDays] = useState(30)
  const q = useQuery({ queryKey: ['admin-gift-stats', days], queryFn: () => AdminWorldService.giftStats(days), refetchInterval: 60_000 })
  const s = q.data
  const t = s?.totals
  const chart = (s?.days ?? []).map((d) => ({ ...d, label: dayjs(d.day).format('DD/MM') }))
  const any = chart.some((d) => d.shared || d.batch)
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được thống kê')} />}
      <Row gutter={[16, 16]}>
        {[
          ['Lượt nhập hôm nay', t?.today],
          ['7 ngày gần nhất', t?.week],
          ['Tổng lượt mã dùng chung', t?.shared],
          ['Tổng mã lô đã dùng', t?.batch],
          ['Thư quà chưa bấm nhận', t?.unclaimed],
          ['Mã dùng chung đang chạy', t?.activeCodes],
        ].map(([title, v]) => (
          <Col key={title as string} xs={12} md={8} xl={4}>
            <Card size="small" loading={q.isLoading}>
              <Statistic title={title as string} value={(v as number | undefined) ?? 0} groupSeparator="." />
            </Card>
          </Col>
        ))}
      </Row>
      <Card size="small" title="Quà đã phát (tính theo quà hiện tại của mỗi mã, mỗi lô)" loading={q.isLoading}>
        <Row gutter={[16, 16]}>
          {[
            ['Xu', t?.given.xu],
            ['Xu khóa', t?.given.xuKhoa],
            ['Lượng', t?.given.luong],
            ['Vật phẩm', t?.given.items],
          ].map(([title, v]) => (
            <Col key={title as string} xs={12} md={6}>
              <Statistic title={title as string} value={(v as number | undefined) ?? 0} groupSeparator="." />
            </Col>
          ))}
        </Row>
      </Card>
      <Card
        size="small"
        title="Lượt nhập theo ngày (giờ Việt Nam)"
        extra={
          <Segmented
            size="small"
            value={days}
            onChange={(v) => setDays(Number(v))}
            options={[
              { value: 7, label: '7 ngày' },
              { value: 30, label: '30 ngày' },
              { value: 90, label: '90 ngày' },
            ]}
          />
        }
      >
        {any ? (
          <ResponsiveContainer width="100%" height={260}>
            <BarChart data={chart} margin={{ top: 8, right: 8, bottom: 0, left: -16 }}>
              <CartesianGrid {...chartProps.grid} />
              <XAxis dataKey="label" {...chartProps.axis} minTickGap={12} />
              <YAxis allowDecimals={false} {...chartProps.axis} />
              <RTooltip {...chartProps.tooltip} />
              <Legend wrapperStyle={{ fontSize: 12 }} />
              <Bar dataKey="shared" name="Mã dùng chung" stackId="n" fill={CHART.series[0]} isAnimationActive={false} />
              <Bar dataKey="batch" name="Mã của lô" stackId="n" fill={CHART.series[1]} isAnimationActive={false} radius={[4, 4, 0, 0]} />
            </BarChart>
          </ResponsiveContainer>
        ) : (
          <Empty description={q.isLoading ? 'Đang tải' : 'Chưa có lượt nhập nào trong khoảng này'} />
        )}
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Lượt nhận trước bản cập nhật này mà thư quà đã bị xoá thì không có giờ: vẫn đếm trong tổng, không có trong biểu đồ.
        </Typography.Text>
      </Card>
      <Card size="small" title="Mã dùng chung">
        <Table
          rowKey="code"
          size="small"
          loading={q.isLoading}
          dataSource={s?.codes ?? []}
          columns={codeColumns}
          pagination={{ pageSize: 20, hideOnSinglePage: true, size: 'small' }}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Chưa có mã nào' }}
        />
      </Card>
      <Card size="small" title="Lô mã dùng một lần">
        <Table
          rowKey="id"
          size="small"
          loading={q.isLoading}
          dataSource={s?.batches ?? []}
          columns={batchColumns}
          pagination={{ pageSize: 20, hideOnSinglePage: true, size: 'small' }}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Chưa có lô nào' }}
        />
      </Card>
    </Space>
  )
}
