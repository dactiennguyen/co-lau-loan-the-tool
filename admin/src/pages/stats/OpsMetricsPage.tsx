import { useMemo, useState } from 'react'
import { Alert, Button, Card, Empty, Segmented, Space, Table, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import {
  Area,
  Bar,
  CartesianGrid,
  ComposedChart,
  Legend,
  Line,
  ResponsiveContainer,
  Tooltip as RTooltip,
  XAxis,
  YAxis,
} from 'recharts'
import dayjs from 'dayjs'
import { useOpsMetrics } from '@/hooks/useStatusQueries'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatPercent, formatTime, VN_TZ } from '@/lib/format'
import { BRAND, CHART, chartProps } from '@/theme'
import type { OpsMetrics } from '@/types'

const RANGES = [7, 30, 90] as const
const HOUR = 3_600_000

type RetentionRow = OpsMetrics['retention'][number]

/** `yyyy-MM-dd` → `dd/MM`. */
const dayLabel = (day: string) => dayjs(day).format('DD/MM')

function Kpi({ label, value, hint, tone }: { label: string; value: string; hint?: string; tone?: string }) {
  return (
    <Card size="small" style={{ height: '100%' }}>
      <div className="kpi">
        <span className="kpi-label">{label}</span>
        <span className="kpi-value" style={tone ? { color: tone } : undefined}>
          {value}
        </span>
        {hint && <Typography.Text type="secondary" style={{ fontSize: 12 }}>{hint}</Typography.Text>}
      </div>
    </Card>
  )
}

/** 48 ô giờ liền nhau kết thúc ở giờ hiện tại; giờ không có mẫu để trống (đường đứt) thay vì nối thẳng. */
function hourlySeries(m: OpsMetrics) {
  const last = Math.floor(m.now / HOUR) * HOUR
  const byAt = new Map(m.hourly.map((h) => [h.at, h]))
  const ats = new Set<number>(m.hourly.map((h) => h.at))
  for (let i = 0; i < 48; i++) ats.add(last - i * HOUR)
  return [...ats]
    .filter((at) => at > last - 48 * HOUR)
    .sort((a, b) => a - b)
    .map((at) => {
      const h = byAt.get(at)
      return { at, max: h?.max ?? null, avg: h?.avg ?? null }
    })
}

/** Ô giữ chân: số người và phần trăm, nền xanh đậm dần theo tỉ lệ. */
function RetentionCell({ value, size }: { value: number | null; size: number }) {
  if (size === 0) return <Typography.Text type="secondary">—</Typography.Text>
  if (value === null)
    return (
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        chưa tới
      </Typography.Text>
    )
  const rate = value / size
  return (
    <div
      style={{
        background: `rgba(34,197,94,${(0.06 + Math.min(1, rate) * 0.5).toFixed(3)})`,
        borderRadius: 4,
        padding: '2px 8px',
        display: 'flex',
        justifyContent: 'space-between',
        gap: 8,
        minWidth: 96,
      }}
    >
      <span className="num">{formatCount(value)}</span>
      <span className="num" style={{ color: rate >= 0.25 ? BRAND.text : BRAND.textSoft }}>
        {formatPercent(rate)}
      </span>
    </div>
  )
}

/** Tỉ lệ chung của cột (chỉ các ngày đã tới và có người đăng ký). */
function overall(rows: RetentionRow[], key: 'd1' | 'd7' | 'd30') {
  let size = 0
  let kept = 0
  for (const r of rows) {
    const v = r[key]
    if (v === null || r.size === 0) continue
    size += r.size
    kept += v
  }
  return size ? { kept, size } : null
}

export function OpsMetricsPage() {
  const [days, setDays] = useState<number>(30)
  const q = useOpsMetrics(days)
  const m = q.data
  const today = m?.daily[m.daily.length - 1]
  const avgActive = m?.daily.length ? m.daily.reduce((a, d) => a + d.active, 0) / m.daily.length : undefined

  const hourly = useMemo(() => (m ? hourlySeries(m) : []), [m])
  const daily = useMemo(() => (m?.daily ?? []).map((d) => ({ ...d, label: dayLabel(d.day) })), [m])
  const retention = useMemo(() => [...(m?.retention ?? [])].reverse(), [m])

  const retentionCols: TableColumnsType<RetentionRow> = [
    {
      title: 'Ngày đăng ký',
      dataIndex: 'day',
      width: 130,
      render: (v: string) => (
        <span>
          <span className="num">{dayLabel(v)}</span>{' '}
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {dayjs(v).format('dd')}
          </Typography.Text>
        </span>
      ),
    },
    {
      title: 'Số người',
      dataIndex: 'size',
      align: 'right',
      width: 100,
      render: (v: number) => (v ? <span className="num">{formatCount(v)}</span> : <Typography.Text type="secondary">0</Typography.Text>),
    },
    ...(['d1', 'd7', 'd30'] as const).map((key) => ({
      title: `Sau ${key.slice(1)} ngày (D${key.slice(1)})`,
      key,
      width: 150,
      render: (_: unknown, r: RetentionRow) => <RetentionCell value={r[key]} size={r.size} />,
    })),
  ]

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap size={12} style={{ width: '100%', justifyContent: 'space-between' }}>
          <Segmented
            value={days}
            onChange={(v) => setDays(Number(v))}
            options={RANGES.map((d) => ({ value: d, label: `${d} ngày` }))}
          />
          <Space wrap size={12}>
            {m && <Typography.Text type="secondary">cập nhật {formatTime(m.now)} · tự làm mới mỗi phút</Typography.Text>}
            <Button icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching}>
              Tải lại
            </Button>
          </Space>
        </Space>
      </Card>

      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được số liệu vận hành')} />}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: 12 }}>
        <Kpi label="Đang online" value={formatCount(m?.online)} tone={BRAND.success} />
        <Kpi label="Đỉnh online hôm nay" value={formatCount(today?.peakOnline)} />
        <Kpi label="Hoạt động hôm nay" value={formatCount(today?.active)} />
        <Kpi label="Đăng ký hôm nay" value={formatCount(today?.signups)} />
        <Kpi
          label="TB hoạt động / ngày"
          value={avgActive === undefined ? '—' : avgActive.toLocaleString('vi-VN', { maximumFractionDigits: 1 })}
          hint={`${days} ngày, tính cả hôm nay`}
        />
      </div>

      <Card size="small" title="Người online theo giờ (48 giờ)" loading={q.isLoading}>
        {hourly.some((h) => h.max !== null) ? (
          <ResponsiveContainer width="100%" height={260}>
            <ComposedChart data={hourly} margin={{ top: 8, right: 8, bottom: 0, left: -16 }}>
              <CartesianGrid {...chartProps.grid} />
              <XAxis
                dataKey="at"
                {...chartProps.axis}
                minTickGap={24}
                tickFormatter={(at: number) => {
                  const t = dayjs(at).tz(VN_TZ)
                  return t.hour() === 0 ? t.format('DD/MM') : t.format('HH[h]')
                }}
              />
              <YAxis allowDecimals={false} {...chartProps.axis} />
              <RTooltip
                {...chartProps.tooltip}
                cursor={{ stroke: CHART.axis, strokeDasharray: '3 3' }}
                labelFormatter={(at) => `${dayjs(Number(at)).tz(VN_TZ).format('HH:mm DD/MM')}`}
                formatter={(v, name) => [v == null ? 'không có mẫu' : formatCount(Number(v)), name]}
              />
              <Legend wrapperStyle={{ fontSize: 12 }} />
              <Area
                type="monotone"
                dataKey="max"
                name="Cao nhất"
                stroke={CHART.series[0]}
                fill={CHART.series[0]}
                fillOpacity={0.18}
                strokeWidth={2}
                isAnimationActive={false}
              />
              <Line
                type="monotone"
                dataKey="avg"
                name="Trung bình"
                stroke={CHART.series[1]}
                strokeWidth={2}
                dot={false}
                isAnimationActive={false}
              />
            </ComposedChart>
          </ResponsiveContainer>
        ) : (
          <Empty description="Chưa có mẫu online nào trong 48 giờ qua" />
        )}
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Giờ Việt Nam. Chỗ đứt là giờ không có mẫu (server tắt).
        </Typography.Text>
      </Card>

      <Card size="small" title="Người chơi mỗi ngày" loading={q.isLoading}>
        {daily.length ? (
          <ResponsiveContainer width="100%" height={280}>
            <ComposedChart data={daily} margin={{ top: 8, right: 8, bottom: 0, left: -16 }}>
              <CartesianGrid {...chartProps.grid} />
              <XAxis dataKey="label" {...chartProps.axis} minTickGap={12} />
              <YAxis allowDecimals={false} {...chartProps.axis} />
              <RTooltip
                {...chartProps.tooltip}
                labelFormatter={(_, payload) => {
                  const day = (payload?.[0]?.payload as { day?: string } | undefined)?.day
                  return day ? dayjs(day).format('dddd DD/MM/YYYY') : ''
                }}
                formatter={(v, name) => [v == null ? '—' : formatCount(Number(v)), name]}
              />
              <Legend wrapperStyle={{ fontSize: 12 }} />
              <Bar dataKey="active" name="Hoạt động" fill={CHART.series[0]} isAnimationActive={false} radius={[3, 3, 0, 0]} />
              <Bar dataKey="signups" name="Đăng ký" fill={CHART.series[1]} isAnimationActive={false} radius={[3, 3, 0, 0]} />
              <Line
                type="monotone"
                dataKey="peakOnline"
                name="Đỉnh online"
                stroke={CHART.series[2]}
                strokeWidth={2}
                dot={days <= 30 ? { r: 2.5, fill: CHART.series[2] } : false}
                isAnimationActive={false}
              />
            </ComposedChart>
          </ResponsiveContainer>
        ) : (
          <Empty description="Chưa có số liệu" />
        )}
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Hoạt động: số tài khoản vào game trong ngày (giờ Việt Nam). Hôm nay chưa hết ngày nên còn tăng.
        </Typography.Text>
      </Card>

      <Card size="small" title="Giữ chân người chơi" loading={q.isLoading}>
        <Typography.Paragraph type="secondary" style={{ marginTop: 0 }}>
          Mỗi dòng là những người đăng ký trong một ngày; các cột là bao nhiêu người trong số đó còn vào game sau 1, 7, 30
          ngày. Ngày đó chưa hết (kể cả hôm nay) thì để trống.
        </Typography.Paragraph>
        <Table
          rowKey="day"
          size="small"
          columns={retentionCols}
          dataSource={retention}
          scroll={{ x: 'max-content' }}
          pagination={retention.length > 31 ? { pageSize: 30, showSizeChanger: false } : false}
          locale={{ emptyText: <Empty description="Chưa có số liệu" /> }}
          summary={() => {
            const all = m?.retention ?? []
            return (
              <Table.Summary fixed>
                <Table.Summary.Row>
                  <Table.Summary.Cell index={0}>
                    <b>Cả khoảng</b>
                  </Table.Summary.Cell>
                  <Table.Summary.Cell index={1} align="right">
                    <span className="num">{formatCount(all.reduce((a, r) => a + r.size, 0))}</span>
                  </Table.Summary.Cell>
                  {(['d1', 'd7', 'd30'] as const).map((key, i) => {
                    const o = overall(all, key)
                    return (
                      <Table.Summary.Cell key={key} index={2 + i}>
                        {o ? <RetentionCell value={o.kept} size={o.size} /> : <Typography.Text type="secondary" style={{ fontSize: 12 }}>chưa tới</Typography.Text>}
                      </Table.Summary.Cell>
                    )
                  })}
                </Table.Summary.Row>
              </Table.Summary>
            )
          }}
        />
      </Card>
    </Space>
  )
}
