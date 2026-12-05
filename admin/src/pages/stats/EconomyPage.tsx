import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Col, Empty, Row, Segmented, Space, Table, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import {
  Bar,
  CartesianGrid,
  ComposedChart,
  Legend,
  Line,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip as RTooltip,
  XAxis,
  YAxis,
} from 'recharts'
import dayjs from 'dayjs'
import { AdminStatsService } from '@/services/adminStats.service'
import { SOURCE_LABELS } from '@/services/adminHistory.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatPercent, formatTime } from '@/lib/format'
import { BRAND, CHART, chartProps } from '@/theme'
import type { CurrencyKey, EconomyStats, MoneyHolder, SourceFlow } from '@/types/stats'

const RANGES = [7, 14, 30, 60] as const
const CURRENCIES: { value: CurrencyKey; label: string }[] = [
  { value: 'xu', label: 'Xu' },
  { value: 'xuKhoa', label: 'Xu khóa' },
  { value: 'luong', label: 'Lượng' },
]
/** Số nguồn có màu riêng trên biểu đồ theo nguồn; còn lại gộp "Khác". */
const TOP_SOURCES = 5
const OTHER = '__other'

const sourceName = (s: string) => (s === OTHER ? 'Nguồn khác' : (SOURCE_LABELS[s] ?? s))
const dayLabel = (day: string) => dayjs(day).format('DD/MM')

/** Số có dấu: +1.200 / −300. */
function signed(v: number): string {
  return `${v > 0 ? '+' : v < 0 ? '−' : ''}${formatCount(Math.abs(v))}`
}

function netColor(v: number): string | undefined {
  return v > 0 ? BRAND.success : v < 0 ? BRAND.error : undefined
}

function Kpi({ label, value, hint, tone }: { label: string; value: string; hint?: string; tone?: string }) {
  return (
    <Card size="small" style={{ height: '100%' }}>
      <div className="kpi">
        <span className="kpi-label">{label}</span>
        <span className="kpi-value" style={tone ? { color: tone } : undefined}>
          {value}
        </span>
        {hint && (
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {hint}
          </Typography.Text>
        )}
      </div>
    </Card>
  )
}

/** Dòng cho biểu đồ theo nguồn: mỗi nguồn hai cột chồng (`+nguồn` trên trục dương, `-nguồn` dưới trục âm). */
function bySourceSeries(e: EconomyStats, sources: string[]) {
  const rows = new Map<string, Record<string, number | string>>()
  for (const d of e.daily) rows.set(d.day, { day: d.day, label: dayLabel(d.day) })
  for (const f of e.dailyBySource) {
    const row = rows.get(f.day)
    if (!row) continue
    const key = sources.includes(f.source) ? f.source : OTHER
    row[`+${key}`] = Number(row[`+${key}`] ?? 0) + f.created
    row[`-${key}`] = Number(row[`-${key}`] ?? 0) - f.destroyed
  }
  return [...rows.values()]
}

export function EconomyPage() {
  const [days, setDays] = useState<number>(14)
  const [currency, setCurrency] = useState<CurrencyKey>('xu')
  const [view, setView] = useState<'total' | 'source'>('total')
  const q = useQuery({
    queryKey: ['admin-economy', days, currency],
    queryFn: () => AdminStatsService.economy(days, currency),
    placeholderData: (prev) => prev,
  })
  const e = q.data
  const name = e?.name ?? CURRENCIES.find((c) => c.value === currency)?.label ?? ''

  const daily = useMemo(
    () => (e?.daily ?? []).map((d) => ({ ...d, label: dayLabel(d.day), out: -d.destroyed })),
    [e],
  )
  const topSources = useMemo(() => (e?.bySource ?? []).slice(0, TOP_SOURCES).map((s) => s.source), [e])
  const hasOther = (e?.bySource.length ?? 0) > TOP_SOURCES
  const stacked = useMemo(() => (e ? bySourceSeries(e, topSources) : []), [e, topSources])
  const stackKeys = hasOther ? [...topSources, OTHER] : topSources
  const color = (i: number) => (i < CHART.series.length ? CHART.series[i] : BRAND.textMuted)
  const volume = (e?.totals.created ?? 0) + (e?.totals.destroyed ?? 0)
  const topIn = e?.bySource.filter((s) => s.created > 0).sort((a, b) => b.created - a.created)[0]
  const topOut = e?.bySource.filter((s) => s.destroyed > 0).sort((a, b) => b.destroyed - a.destroyed)[0]

  const sourceCols: TableColumnsType<SourceFlow> = [
    {
      title: 'Nguồn',
      dataIndex: 'source',
      render: (s: string) => (
        <span>
          {sourceName(s)}{' '}
          <Typography.Text type="secondary" code style={{ fontSize: 11 }}>
            {s}
          </Typography.Text>
        </span>
      ),
    },
    {
      title: 'Tạo ra',
      dataIndex: 'created',
      align: 'right',
      sorter: (a, b) => a.created - b.created,
      render: (v: number) => <span className="num">{v ? formatCount(v) : '—'}</span>,
    },
    {
      title: 'Mất đi',
      dataIndex: 'destroyed',
      align: 'right',
      sorter: (a, b) => a.destroyed - b.destroyed,
      render: (v: number) => <span className="num">{v ? formatCount(v) : '—'}</span>,
    },
    {
      title: 'Ròng',
      dataIndex: 'net',
      align: 'right',
      sorter: (a, b) => a.net - b.net,
      render: (v: number) => (
        <span className="num" style={{ color: netColor(v) }}>
          {signed(v)}
        </span>
      ),
    },
    {
      title: 'Phần của tổng',
      key: 'share',
      width: 200,
      render: (_, s) => {
        const share = volume ? (s.created + s.destroyed) / volume : 0
        return (
          <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <div
              role="img"
              aria-label={formatPercent(share)}
              style={{ flex: 1, height: 8, background: BRAND.surfaceAlt, borderRadius: 4, overflow: 'hidden' }}
            >
              <div style={{ width: `${share * 100}%`, height: '100%', background: BRAND.info }} />
            </div>
            <span className="num" style={{ width: 48, textAlign: 'right', fontSize: 12 }}>
              {formatPercent(share)}
            </span>
          </div>
        )
      },
    },
  ]

  const holderCols: TableColumnsType<MoneyHolder> = [
    {
      title: 'Nhân vật',
      key: 'name',
      render: (_, h) => (
        <Link to={`/players/${h.characterId}`}>{h.name || `#${h.characterId} (đã xoá)`}</Link>
      ),
    },
    { title: 'Được', dataIndex: 'created', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Mất', dataIndex: 'destroyed', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    {
      title: 'Ròng',
      dataIndex: 'net',
      align: 'right',
      render: (v: number) => (
        <span className="num" style={{ color: netColor(v), fontWeight: 600 }}>
          {signed(v)}
        </span>
      ),
    },
  ]

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap size={12} style={{ width: '100%', justifyContent: 'space-between' }}>
          <Space wrap size={12}>
            <Segmented value={currency} onChange={(v) => setCurrency(v as CurrencyKey)} options={CURRENCIES} />
            <Segmented
              value={days}
              onChange={(v) => setDays(Number(v))}
              options={RANGES.filter((d) => !e || d <= e.keepDays).map((d) => ({ value: d, label: `${d} ngày` }))}
            />
          </Space>
          <Space wrap size={12}>
            {e && (
              <Typography.Text type="secondary">
                từ {formatTime(e.since)} · lịch sử giữ {e.keepDays} ngày
              </Typography.Text>
            )}
            <Button icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching}>
              Tải lại
            </Button>
          </Space>
        </Space>
      </Card>

      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được dòng tiền')} />}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: 12 }}>
        <Kpi label={`${name} tạo ra`} value={formatCount(e?.totals.created)} tone={BRAND.success} />
        <Kpi label={`${name} mất đi`} value={formatCount(e?.totals.destroyed)} tone={BRAND.warning} />
        <Kpi
          label="Ròng (tạo ra − mất đi)"
          value={e ? signed(e.totals.net) : '—'}
          tone={e ? netColor(e.totals.net) : undefined}
          hint={e && e.totals.net > 0 ? 'Tiền trong game đang tăng' : e && e.totals.net < 0 ? 'Tiền trong game đang giảm' : undefined}
        />
        <Kpi label="Nguồn tạo nhiều nhất" value={topIn ? sourceName(topIn.source) : '—'} hint={topIn ? formatCount(topIn.created) : undefined} />
        <Kpi label="Nơi tiêu nhiều nhất" value={topOut ? sourceName(topOut.source) : '—'} hint={topOut ? formatCount(topOut.destroyed) : undefined} />
      </div>

      <Card
        size="small"
        title={`${name} tạo ra và mất đi mỗi ngày`}
        loading={q.isLoading}
        extra={
          <Segmented
            size="small"
            value={view}
            onChange={(v) => setView(v as 'total' | 'source')}
            options={[
              { value: 'total', label: 'Tổng' },
              { value: 'source', label: 'Theo nguồn' },
            ]}
          />
        }
      >
        {daily.some((d) => d.created || d.destroyed) ? (
          <ResponsiveContainer width="100%" height={320}>
            {view === 'total' ? (
              <ComposedChart data={daily} stackOffset="sign" margin={{ top: 8, right: 8, bottom: 0, left: 8 }}>
                <CartesianGrid {...chartProps.grid} />
                <XAxis dataKey="label" {...chartProps.axis} minTickGap={12} />
                <YAxis {...chartProps.axis} tickFormatter={(v: number) => formatCount(v)} width={80} />
                <ReferenceLine y={0} stroke={CHART.axis} />
                <RTooltip
                  {...chartProps.tooltip}
                  labelFormatter={(_, payload) => {
                    const day = (payload?.[0]?.payload as { day?: string } | undefined)?.day
                    return day ? dayjs(day).format('dddd DD/MM/YYYY') : ''
                  }}
                  formatter={(v, n) => [n === 'Mất đi' ? formatCount(Math.abs(Number(v))) : formatCount(Number(v)), n]}
                />
                <Legend wrapperStyle={{ fontSize: 12 }} />
                <Bar dataKey="created" name="Tạo ra" stackId="flow" fill={BRAND.success} isAnimationActive={false} />
                <Bar dataKey="out" name="Mất đi" stackId="flow" fill={BRAND.error} isAnimationActive={false} />
                <Line type="monotone" dataKey="net" name="Ròng" stroke={BRAND.primary} strokeWidth={2} dot={days <= 30 ? { r: 2.5 } : false} isAnimationActive={false} />
                {currency === 'xu' && (
                  <Line
                    type="monotone"
                    dataKey="battleXu"
                    name="Xu thưởng trận (bảng trận)"
                    stroke={CHART.series[3]}
                    strokeDasharray="4 3"
                    strokeWidth={1.5}
                    dot={false}
                    isAnimationActive={false}
                  />
                )}
              </ComposedChart>
            ) : (
              <ComposedChart data={stacked} stackOffset="sign" margin={{ top: 8, right: 8, bottom: 0, left: 8 }}>
                <CartesianGrid {...chartProps.grid} />
                <XAxis dataKey="label" {...chartProps.axis} minTickGap={12} />
                <YAxis {...chartProps.axis} tickFormatter={(v: number) => formatCount(v)} width={80} />
                <ReferenceLine y={0} stroke={CHART.axis} />
                <RTooltip
                  {...chartProps.tooltip}
                  formatter={(v, n) => [formatCount(Math.abs(Number(v))), n]}
                />
                <Legend wrapperStyle={{ fontSize: 12 }} />
                {stackKeys.map((s, i) => (
                  <Bar key={`+${s}`} dataKey={`+${s}`} name={`${sourceName(s)} +`} stackId="flow" fill={color(i)} isAnimationActive={false} />
                ))}
                {stackKeys.map((s, i) => (
                  <Bar
                    key={`-${s}`}
                    dataKey={`-${s}`}
                    name={`${sourceName(s)} −`}
                    stackId="flow"
                    fill={color(i)}
                    fillOpacity={0.45}
                    legendType="none"
                    isAnimationActive={false}
                  />
                ))}
              </ComposedChart>
            )}
          </ResponsiveContainer>
        ) : (
          <Empty description={`Chưa có ${name} được hay mất trong ${days} ngày`} />
        )}
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Theo lịch sử đồ (mỗi lần người chơi được, mất tiền), ngày giờ Việt Nam. Trên trục là tiền tạo ra, dưới trục là tiền
          mất đi. Chợ trời, gửi thư chuyển tiền giữa người chơi nên có cả hai phía; phần ròng âm của chúng là phí.
          {currency === 'xu' && ' Đường đứt: Xu thưởng theo bảng trận, để đối chiếu với nguồn "Trận đánh".'}
        </Typography.Text>
      </Card>

      <Card size="small" title="Theo nguồn" loading={q.isLoading}>
        <Table
          rowKey="source"
          size="small"
          columns={sourceCols}
          dataSource={e?.bySource ?? []}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: <Empty description="Chưa có số liệu" /> }}
        />
      </Card>

      <Row gutter={[12, 12]}>
        <Col xs={24} xl={12}>
          <Card size="small" title={`Lãi ${name} nhiều nhất`} loading={q.isLoading}>
            <Table
              rowKey="characterId"
              size="small"
              columns={holderCols}
              dataSource={e?.gainers ?? []}
              pagination={false}
              locale={{ emptyText: <Empty description="Không ai lãi" /> }}
            />
          </Card>
        </Col>
        <Col xs={24} xl={12}>
          <Card size="small" title={`Lỗ ${name} nhiều nhất`} loading={q.isLoading}>
            <Table
              rowKey="characterId"
              size="small"
              columns={holderCols}
              dataSource={e?.losers ?? []}
              pagination={false}
              locale={{ emptyText: <Empty description="Không ai lỗ" /> }}
            />
          </Card>
        </Col>
      </Row>
    </Space>
  )
}
