import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import {
  Alert,
  Button,
  Card,
  Empty,
  InputNumber,
  Popover,
  Segmented,
  Space,
  Table,
  Tag,
  Tooltip,
  Typography,
  type TableColumnsType,
} from 'antd'
import { CloseCircleOutlined, ReloadOutlined, SettingOutlined } from '@ant-design/icons'
import {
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
import { AdminStatsService } from '@/services/adminStats.service'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { QUALITY_COLORS, QUALITY_NAMES } from '@/lib/constants'
import { BRAND, CHART, chartProps } from '@/theme'
import { MONEY } from '@/components/GameCells'
import type { ItemPrices, MarketCurrency, MarketSale, SuspiciousSale, TradePair } from '@/types/stats'

const RANGES = [7, 30, 90] as const
const DEFAULTS = { low: 20, high: 500, minSales: 3, pairMin: 3 }

const dayLabel = (day: string) => dayjs(day).format('DD/MM')

/** Giá mỗi cái: số nguyên thì không có phần lẻ. */
function price(v?: number | null): string {
  if (v == null) return '—'
  return v.toLocaleString('vi-VN', { maximumFractionDigits: v >= 100 ? 0 : 2 })
}

function Player({ id, name }: { id: number | null; name: string | null }) {
  if (id == null) return <Typography.Text type="secondary">(đã xoá)</Typography.Text>
  return <Link to={`/players/${id}`}>{name || `#${id}`}</Link>
}

/** Tên món kèm +cường hoá và phẩm chất. */
function ItemCell({ s }: { s: MarketSale }) {
  return (
    <Space size={4} wrap>
      <span>{s.name}</span>
      {s.plus > 0 && <Tag color="gold">+{s.plus}</Tag>}
      {s.quality > 0 && <Tag color={QUALITY_COLORS[s.quality]}>{QUALITY_NAMES[s.quality]}</Tag>}
    </Space>
  )
}

function Kpi({ label, value, tone }: { label: string; value: string; tone?: string }) {
  return (
    <Card size="small" style={{ height: '100%' }}>
      <div className="kpi">
        <span className="kpi-label">{label}</span>
        <span className="kpi-value" style={tone ? { color: tone } : undefined}>
          {value}
        </span>
      </div>
    </Card>
  )
}

export function MarketPricesPage() {
  const [days, setDays] = useState<number>(30)
  // Giá Xu và giá Ken (bán bằng Ken: chủ game chọn 13/12) không trộn: mỗi lần xem một loại tiền.
  const [currency, setCurrency] = useState<MarketCurrency>('xu')
  const cur = MONEY[currency].label
  const [item, setItem] = useState<number | null>(null)
  const [limits, setLimits] = useState(DEFAULTS)
  const names = useItemNames(item ? [item] : [])
  const q = useQuery({
    queryKey: ['admin-market-stats', days, currency, item, limits],
    queryFn: () => AdminStatsService.market({ days, currency, item, ...limits }),
    placeholderData: (prev) => prev,
  })
  const m = q.data
  const detail = m?.detail ?? null
  const chart = useMemo(() => (detail?.daily ?? []).map((d) => ({ ...d, label: dayLabel(d.day) })), [detail])

  const saleCols: TableColumnsType<MarketSale> = [
    { title: 'Lúc bán', dataIndex: 'at', width: 150, render: (v: number) => <span className="num">{formatTime(v)}</span> },
    { title: 'Món', key: 'item', render: (_, s) => <ItemCell s={s} /> },
    { title: 'Người bán', key: 'seller', render: (_, s) => <Player id={s.sellerId} name={s.seller} /> },
    { title: 'Người mua', key: 'buyer', render: (_, s) => <Player id={s.buyerId} name={s.buyer} /> },
    { title: 'SL', dataIndex: 'qty', align: 'right', width: 60, render: (v: number) => <span className="num">{v}</span> },
    { title: `Giá (${cur})`, dataIndex: 'price', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Mỗi cái', dataIndex: 'unit', align: 'right', render: (v: number) => <span className="num">{price(v)}</span> },
  ]

  const suspiciousCols: TableColumnsType<SuspiciousSale> = [
    ...(saleCols as TableColumnsType<SuspiciousSale>),
    { title: 'Trung vị', dataIndex: 'median', align: 'right', render: (v: number) => <span className="num">{price(v)}</span> },
    {
      title: 'So trung vị',
      dataIndex: 'ratio',
      align: 'right',
      render: (r: number, s) => (
        <Tooltip title={`Nhóm cùng món, cường hoá, phẩm chất: ${s.groupSales} lần bán`}>
          <Tag color={r < 1 ? 'red' : 'orange'}>
            {r < 1 ? `rẻ ${Math.round(r * 100)}%` : `×${r.toLocaleString('vi-VN', { maximumFractionDigits: 1 })}`}
          </Tag>
        </Tooltip>
      ),
    },
  ]

  const itemCols: TableColumnsType<ItemPrices> = [
    {
      title: 'Món',
      dataIndex: 'name',
      render: (v: string, r) => (
        <Button type="link" size="small" style={{ padding: 0 }} onClick={() => setItem(r.item)}>
          {v}
        </Button>
      ),
    },
    { title: 'Lần bán', dataIndex: 'sales', align: 'right', sorter: (a, b) => a.sales - b.sales, render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Số cái', dataIndex: 'qty', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Lần đăng', dataIndex: 'listings', align: 'right', sorter: (a, b) => a.listings - b.listings, render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Trung vị', dataIndex: 'median', align: 'right', render: (v: number | null) => <span className="num">{price(v)}</span> },
    { title: 'Trung bình', dataIndex: 'avg', align: 'right', render: (v: number | null) => <span className="num">{price(v)}</span> },
    { title: 'Thấp nhất', dataIndex: 'min', align: 'right', render: (v: number | null) => <span className="num">{price(v)}</span> },
    { title: 'Cao nhất', dataIndex: 'max', align: 'right', render: (v: number | null) => <span className="num">{price(v)}</span> },
    { title: `Tổng ${cur}`, dataIndex: 'volume', align: 'right', sorter: (a, b) => a.volume - b.volume, render: (v: number) => <span className="num">{formatCount(v)}</span> },
  ]

  const pairCols: TableColumnsType<TradePair> = [
    { title: 'Người bán', key: 'seller', render: (_, p) => <Player id={p.sellerId} name={p.seller} /> },
    { title: 'Người mua', key: 'buyer', render: (_, p) => <Player id={p.buyerId} name={p.buyer} /> },
    { title: 'Số lần', dataIndex: 'trades', align: 'right', render: (v: number) => <span className="num" style={{ fontWeight: 600 }}>{v}</span> },
    { title: `Tổng ${cur}`, dataIndex: 'total', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Món', dataIndex: 'items', render: (v: string[]) => v.join(', ') },
    { title: 'Lần cuối', dataIndex: 'lastAt', render: (v: number) => <span className="num">{formatTime(v)}</span> },
  ]

  const thresholds = (
    <Space orientation="vertical" size={8} style={{ width: 260 }}>
      {(
        [
          ['low', 'Rẻ hơn (% trung vị)', 1, 99],
          ['high', 'Đắt hơn (% trung vị)', 101, 100000],
          ['minSales', 'Nhóm cần ít nhất (lần bán)', 1, 1000],
          ['pairMin', 'Cặp mua bán từ (lần)', 2, 1000],
        ] as const
      ).map(([key, label, min, max]) => (
        <div key={key} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8 }}>
          <span>{label}</span>
          <InputNumber
            size="small"
            min={min}
            max={max}
            value={limits[key]}
            onChange={(v) => v != null && setLimits((l) => ({ ...l, [key]: Number(v) }))}
            style={{ width: 90 }}
          />
        </div>
      ))}
      <Button size="small" onClick={() => setLimits(DEFAULTS)}>
        Về mặc định
      </Button>
    </Space>
  )

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap size={12} style={{ width: '100%', justifyContent: 'space-between' }}>
          <Space wrap size={12}>
            <Segmented value={days} onChange={(v) => setDays(Number(v))} options={RANGES.map((d) => ({ value: d, label: `${d} ngày` }))} />
            <Segmented
              value={currency}
              onChange={(v) => setCurrency(v as MarketCurrency)}
              options={[
                { value: 'xu', label: 'Giá Xu' },
                { value: 'luong', label: 'Giá Ken' },
              ]}
            />
            <ItemSelect names={names} value={item} onChange={setItem} placeholder="Tìm món để xem giá…" style={{ width: 260 }} />
            {item != null && (
              <Button icon={<CloseCircleOutlined />} onClick={() => setItem(null)}>
                Mọi món
              </Button>
            )}
          </Space>
          <Space wrap size={12}>
            <Popover trigger="click" title="Ngưỡng đáng ngờ" content={thresholds} placement="bottomRight">
              <Button icon={<SettingOutlined />}>Ngưỡng</Button>
            </Popover>
            <Button icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching}>
              Tải lại
            </Button>
          </Space>
        </Space>
      </Card>

      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được giá Chợ trời')} />}
      {m?.truncated && <Alert type="warning" showIcon title="Quá nhiều lần bán: chỉ tính 20.000 lần mới nhất. Chọn ít ngày hơn hay một món." />}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(170px, 1fr))', gap: 12 }}>
        <Kpi label="Lần bán" value={formatCount(m?.sales)} />
        <Kpi label="Món khác nhau" value={formatCount(m?.items.length)} />
        <Kpi label="Bán lệch giá" value={formatCount(m?.suspicious.length)} tone={m?.suspicious.length ? BRAND.warning : undefined} />
        <Kpi label="Cặp mua bán lặp lại" value={formatCount(m?.pairs.length)} tone={m?.pairs.length ? BRAND.warning : undefined} />
      </div>

      {detail && (
        <Card
          size="small"
          title={`Giá ${detail.name} mỗi ngày`}
          extra={<Typography.Text type="secondary">trung vị cả khoảng: {price(detail.median)} {cur}/cái</Typography.Text>}
        >
          {chart.some((d) => d.sold || d.listings) ? (
            <ResponsiveContainer width="100%" height={300}>
              <ComposedChart data={chart} margin={{ top: 8, right: 8, bottom: 0, left: 8 }}>
                <CartesianGrid {...chartProps.grid} />
                <XAxis dataKey="label" {...chartProps.axis} minTickGap={12} />
                <YAxis yAxisId="price" {...chartProps.axis} tickFormatter={(v: number) => formatCount(v)} width={80} />
                <YAxis yAxisId="count" orientation="right" allowDecimals={false} {...chartProps.axis} width={40} />
                <RTooltip
                  {...chartProps.tooltip}
                  labelFormatter={(_, payload) => {
                    const day = (payload?.[0]?.payload as { day?: string } | undefined)?.day
                    return day ? dayjs(day).format('dddd DD/MM/YYYY') : ''
                  }}
                  formatter={(v, n) => [v == null ? '—' : price(Number(v)), n]}
                />
                <Legend wrapperStyle={{ fontSize: 12 }} />
                <Bar yAxisId="count" dataKey="sold" name="Lần bán" fill={CHART.series[1]} fillOpacity={0.5} isAnimationActive={false} radius={[3, 3, 0, 0]} />
                <Bar yAxisId="count" dataKey="listings" name="Lần đăng" fill={CHART.series[3]} fillOpacity={0.35} isAnimationActive={false} radius={[3, 3, 0, 0]} />
                <Line yAxisId="price" type="monotone" dataKey="avg" name="Giá TB / cái" stroke={CHART.series[0]} strokeWidth={2} connectNulls dot={{ r: 2.5 }} isAnimationActive={false} />
                <Line yAxisId="price" type="monotone" dataKey="min" name="Thấp nhất" stroke={CHART.series[2]} strokeDasharray="4 3" connectNulls dot={false} isAnimationActive={false} />
                <Line yAxisId="price" type="monotone" dataKey="max" name="Cao nhất" stroke={CHART.series[4]} strokeDasharray="4 3" connectNulls dot={false} isAnimationActive={false} />
              </ComposedChart>
            </ResponsiveContainer>
          ) : (
            <Empty description={`Chưa ai bán ${detail.name} trong ${days} ngày`} />
          )}
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            Giá mỗi cái = giá đăng ÷ số lượng. Trung bình tính theo tổng {cur} ÷ tổng số cái. Ngày giờ Việt Nam.
          </Typography.Text>
          <Table
            style={{ marginTop: 12 }}
            rowKey="id"
            size="small"
            columns={saleCols}
            dataSource={detail.recent}
            pagination={false}
            scroll={{ x: 'max-content' }}
            title={() => <b>Lần bán gần nhất</b>}
            locale={{ emptyText: <Empty description="Chưa có lần bán nào" /> }}
          />
        </Card>
      )}

      <Card
        size="small"
        title="Bán lệch giá"
        loading={q.isLoading}
        extra={
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            rẻ hơn {m?.low ?? DEFAULTS.low}% hay đắt hơn {m?.high ?? DEFAULTS.high}% trung vị
          </Typography.Text>
        }
      >
        <Typography.Paragraph type="secondary" style={{ marginTop: 0, fontSize: 12 }}>
          So với trung vị của cùng món, cùng cường hoá, cùng phẩm chất trong khoảng (nhóm có ít nhất {m?.minSales ?? DEFAULTS.minSales} lần
          bán). Bán rất rẻ cho một người quen là cách hay gặp để chuyển đồ giữa các nick.
        </Typography.Paragraph>
        <Table
          rowKey="id"
          size="small"
          columns={suspiciousCols}
          dataSource={m?.suspicious ?? []}
          pagination={{ pageSize: 10, hideOnSinglePage: true, showSizeChanger: false }}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: <Empty description="Không có lần bán nào lệch giá" /> }}
        />
      </Card>

      <Card size="small" title="Cặp mua bán lặp lại" loading={q.isLoading}>
        <Typography.Paragraph type="secondary" style={{ marginTop: 0, fontSize: 12 }}>
          Một người bán cho cùng một người mua từ {m?.pairMin ?? DEFAULTS.pairMin} lần trở lên trong khoảng.
        </Typography.Paragraph>
        <Table
          rowKey={(p) => `${p.sellerId}-${p.buyerId}`}
          size="small"
          columns={pairCols}
          dataSource={m?.pairs ?? []}
          pagination={{ pageSize: 10, hideOnSinglePage: true, showSizeChanger: false }}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: <Empty description="Không có cặp nào" /> }}
        />
      </Card>

      <Card size="small" title={item ? 'Món đang xem' : 'Theo món'} loading={q.isLoading}>
        <Table
          rowKey="item"
          size="small"
          columns={itemCols}
          dataSource={m?.items ?? []}
          pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: <Empty description="Chưa có món nào được đăng bán" /> }}
        />
      </Card>
    </Space>
  )
}
