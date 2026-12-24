import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { Alert, Button, Card, Empty, Segmented, Space, Table, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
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
import { useDonationStats } from '@/hooks/useDonateQueries'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime, VN_TZ } from '@/lib/format'
import { vnd } from '@/lib/donate'
import { BRAND, CHART, GAME, chartProps } from '@/theme'
import type { DonationSeries, DonationStats, Donor } from '@/types/donate'
import { DayRange, Kim, TotalsCard, lastDays } from './common'
import { DonateMilestoneHistory } from './DonateMilestoneHistory'

const PRESETS = [7, 30, 90, 365] as const

/** Số tiền gọn cho trục: 1,2 tr, 350 N. */
function short(v: number): string {
  if (v >= 1_000_000) return `${(v / 1_000_000).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tr`
  if (v >= 1_000) return `${(v / 1_000).toLocaleString('vi-VN', { maximumFractionDigits: 0 })} N`
  return String(v)
}

/** Thêm các ngày (tháng) không có giao dịch để cột đứng đúng chỗ; server chỉ trả ngày có giao dịch. */
function filled(s: DonationStats): (DonationSeries & { label: string })[] {
  const month = s.bucket === 'month'
  const fmt = month ? 'YYYY-MM' : 'YYYY-MM-DD'
  const unit = month ? 'month' : 'day'
  const have = new Map(s.series.map((x) => [x.date, x]))
  const out: (DonationSeries & { label: string })[] = []
  let d = dayjs.tz(dayjs(s.from).tz(VN_TZ).format('YYYY-MM-DD'), VN_TZ).startOf(unit)
  const end = dayjs(Math.max(s.from, s.to - 1))
    .tz(VN_TZ)
    .format(fmt)
  for (let i = 0; i < 800; i++) {
    const key = d.format(fmt)
    const x = have.get(key) ?? { date: key, count: 0, amount: 0, kim: 0 }
    out.push({ ...x, label: month ? d.format('MM/YYYY') : d.format('DD/MM') })
    if (key >= end) break
    d = d.add(1, unit)
  }
  return out
}

/** Donate › Thống kê: tiền ủng hộ đã gửi quà theo ngày (hay tháng), người ủng hộ nhiều nhất. */
export function DonateStatsPage() {
  const [range, setRange] = useState(() => lastDays(30))
  const [preset, setPreset] = useState<number | null>(30)
  const q = useDonationStats(range.from, range.to)
  const s = q.data
  const data = useMemo(() => (s ? filled(s) : []), [s])

  const cols: TableColumnsType<Donor> = [
    {
      title: '#',
      key: 'rank',
      width: 48,
      render: (_, __, i) => <span className="num">{i + 1}</span>,
    },
    {
      title: 'Tài khoản',
      dataIndex: 'username',
      render: (v: string) => <Link to={`/players?q=${encodeURIComponent(v)}`}>{v}</Link>,
    },
    {
      title: 'Nhân vật',
      dataIndex: 'name',
      render: (v: string) => v || <Typography.Text type="secondary">chưa có</Typography.Text>,
    },
    {
      title: 'Lần',
      dataIndex: 'count',
      align: 'right',
      width: 80,
      render: (v: number) => <span className="num">{formatCount(v)}</span>,
    },
    {
      title: 'Số tiền',
      dataIndex: 'amount',
      align: 'right',
      render: (v: number) => (
        <span className="num" style={{ fontWeight: 600 }}>
          {vnd(v)}
        </span>
      ),
    },
    {
      title: 'Kim đã gửi',
      dataIndex: 'kim',
      align: 'right',
      render: (v: number) => <Kim v={v} />,
    },
  ]

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap size={12} style={{ width: '100%', justifyContent: 'space-between' }}>
          <Space wrap size={12}>
            <Segmented
              value={preset ?? 'custom'}
              onChange={(v) => {
                if (v === 'custom') return
                setPreset(Number(v))
                setRange(lastDays(Number(v)))
              }}
              options={[
                ...PRESETS.map((d) => ({ value: d, label: `${d} ngày` })),
                { value: 'custom', label: 'Tự chọn' },
              ]}
            />
            <DayRange
              from={range.from}
              to={range.to}
              allowClear={false}
              onChange={(from, to) => {
                if (from == null || to == null) return
                setPreset(null)
                setRange({ from, to })
              }}
            />
          </Space>
          <Space wrap size={12}>
            {s && (
              <Typography.Text type="secondary">
                {formatTime(s.from)} – {formatTime(s.to)} · {s.bucket === 'month' ? 'theo tháng' : 'theo ngày'}
              </Typography.Text>
            )}
            <Button
              icon={<ReloadOutlined />}
              onClick={() => {
                // Mở trang qua nửa đêm: tính lại khoảng "N ngày" theo hôm nay.
                if (preset != null) setRange(lastDays(preset))
                void q.refetch()
              }}
              loading={q.isFetching}
            >
              Tải lại
            </Button>
          </Space>
        </Space>
      </Card>

      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được thống kê')} />}

      <div
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))',
          gap: 12,
        }}
      >
        <TotalsCard label="Hôm nay" t={s?.today} tone={BRAND.success} />
        <TotalsCard label="Tháng này" t={s?.thisMonth} tone={BRAND.primary} />
        <TotalsCard label="Khoảng chọn" t={s?.range} tone={BRAND.info} />
        <TotalsCard
          label="Đang chờ"
          t={s?.pending}
          tone={s?.pending.count ? BRAND.warning : undefined}
          hint={s?.pending.count ? 'Chưa gửi quà: xem ở tab Giao dịch (Cần xem)' : 'Không có giao dịch cần xem'}
        />
      </div>

      <Card
        size="small"
        title={`Tiền nạp đã gửi Kim mỗi ${s?.bucket === 'month' ? 'tháng' : 'ngày'}`}
        loading={q.isLoading}
      >
        {data.some((d) => d.count) ? (
          <ResponsiveContainer width="100%" height={320}>
            <ComposedChart data={data} margin={{ top: 8, right: 8, bottom: 0, left: 8 }}>
              <CartesianGrid {...chartProps.grid} />
              <XAxis dataKey="label" {...chartProps.axis} minTickGap={12} />
              <YAxis yAxisId="money" {...chartProps.axis} tickFormatter={short} width={64} />
              <YAxis yAxisId="count" orientation="right" {...chartProps.axis} allowDecimals={false} width={40} />
              <RTooltip
                {...chartProps.tooltip}
                labelFormatter={(_, payload) => {
                  const date = (payload?.[0]?.payload as DonationSeries | undefined)?.date
                  if (!date) return ''
                  return date.length === 7
                    ? `Tháng ${dayjs(`${date}-01`).format('MM/YYYY')}`
                    : dayjs(date).format('dddd DD/MM/YYYY')
                }}
                formatter={(v, n, item) => {
                  if (n === 'Số tiền') {
                    const kim = (item?.payload as DonationSeries | undefined)?.kim ?? 0
                    return [`${vnd(Number(v))} · ${formatCount(kim)} Kim`, n]
                  }
                  return [formatCount(Number(v)), n]
                }}
              />
              <Legend wrapperStyle={{ fontSize: 12 }} />
              <Bar
                yAxisId="money"
                dataKey="amount"
                name="Số tiền"
                fill={CHART.series[0]}
                radius={[3, 3, 0, 0]}
                isAnimationActive={false}
              />
              <Line
                yAxisId="count"
                type="monotone"
                dataKey="count"
                name="Số giao dịch"
                stroke={CHART.series[1]}
                strokeWidth={2}
                dot={data.length <= 40 ? { r: 2.5 } : false}
                isAnimationActive={false}
              />
            </ComposedChart>
          </ResponsiveContainer>
        ) : (
          <Empty description="Chưa có giao dịch nào được gửi quà trong khoảng này" />
        )}
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Chỉ tính giao dịch đã gửi quà (<span style={{ color: GAME.currency.kim }}>Kim</span> đã cộng hay đã gửi thư), ngày
          giờ Việt Nam. Khoảng dài hơn 62 ngày thì gom theo tháng. Đang chờ là mọi giao dịch cần xem, không theo khoảng
          chọn.
        </Typography.Text>
      </Card>

      <Card size="small" title="Người nạp nhiều nhất (khoảng chọn)" loading={q.isLoading}>
        <Table
          rowKey="username"
          size="small"
          columns={cols}
          dataSource={s?.top ?? []}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: <Empty description="Chưa có ai" /> }}
        />
      </Card>

      <DonateMilestoneHistory />
    </Space>
  )
}
