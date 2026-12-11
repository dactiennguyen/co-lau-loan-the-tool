import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Col, DatePicker, Empty, Row, Segmented, Space, Table, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { AdminHistoryService, SOURCE_LABELS } from '@/services/adminHistory.service'
import { errorMessage } from '@/lib/apiError'
import { VN_TZ, formatCount, formatTime } from '@/lib/format'
import { QUICK_RANGES, bucketLabel, quickRange, rangeProblem, type QuickRange } from '@/lib/earnings'
import { MONEY } from '@/components/GameCells'
import { BRAND } from '@/theme'
import type { EarningsRow, FlowTotals, SourceEarnings } from '@/types/stats'

type MoneyKey = 'xu' | 'xuKhoa' | 'luong'
const MONEY_KEYS: MoneyKey[] = ['xu', 'xuKhoa', 'luong']
/** Lịch sử giữ mặc định (`GAME_LOG_DAYS`) trước khi server trả `keepDays`. */
const KEEP_DEFAULT = 60
const PICK_FORMAT = 'HH:mm DD/MM/YYYY'

const sourceName = (s: string) => SOURCE_LABELS[s] ?? s

function netColor(v: number): string | undefined {
  return v > 0 ? BRAND.success : v < 0 ? BRAND.error : undefined
}

/** Số có dấu: +1.200 / −300 / 0. */
function signed(v: number): string {
  return `${v > 0 ? '+' : v < 0 ? '−' : ''}${formatCount(Math.abs(v))}`
}

/** Số đếm, 0 hiện gạch cho bảng dễ nhìn. */
function count(v: number) {
  return <span className="num">{v ? formatCount(v) : '—'}</span>
}

/** Ròng tô màu, dưới là được / mất. */
function FlowCell({ t }: { t: FlowTotals }) {
  if (!t.created && !t.destroyed) return <span className="num">—</span>
  return (
    <span style={{ display: 'inline-flex', flexDirection: 'column', alignItems: 'flex-end' }}>
      <span className="num" style={{ color: netColor(t.net), fontWeight: 600 }}>
        {signed(t.net)}
      </span>
      <Typography.Text type="secondary" className="num" style={{ fontSize: 11 }}>
        +{formatCount(t.created)} / −{formatCount(t.destroyed)}
      </Typography.Text>
    </span>
  )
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

/** Mốc ms ↔ giá trị của ô chọn giờ, hiện theo giờ Việt Nam dù máy đặt múi giờ nào. */
const toPicker = (ms: number) => dayjs(dayjs(ms).tz(VN_TZ).format('YYYY-MM-DD HH:mm'))
const fromPicker = (d: Dayjs) => dayjs.tz(d.format('YYYY-MM-DD HH:mm'), VN_TZ).valueOf()

/** Tab Thu nhập: Xu, Xu khóa, Ken và đồ được mất của một người chơi theo ngày (hay giờ), theo nguồn; trận và EXP. */
export function EarningsTab({ id }: { id: number }) {
  const [mode, setMode] = useState<QuickRange | 'custom'>('today')
  // `at`: lúc chọn khoảng, để kiểm khoảng tự chọn như server mà không đọc đồng hồ lúc vẽ.
  const [range, setRange] = useState(() => {
    const at = Date.now()
    return { ...quickRange('today', at), at }
  })
  const [keep, setKeep] = useState(KEEP_DEFAULT)
  const problem = mode === 'custom' ? rangeProblem(range.from, range.to, range.at, keep) : null
  const q = useQuery({
    queryKey: ['history', 'earnings', id, range.from, range.to],
    queryFn: async () => {
      const e = await AdminHistoryService.earnings(id, range.from, range.to)
      setKeep(e.keepDays)
      return e
    },
    enabled: !problem,
    placeholderData: keepPreviousData,
  })
  const e = q.data
  const hourly = e?.bucket === 'hour'

  function pickQuick(v: QuickRange | 'custom') {
    setMode(v)
    if (v === 'custom') return
    const at = Date.now()
    setRange({ ...quickRange(v, at), at })
  }

  const moneyCols = MONEY_KEYS.map((k) => ({
    title: MONEY[k].label,
    key: k,
    align: 'right' as const,
    render: (_: unknown, r: EarningsRow | SourceEarnings) => <FlowCell t={r[k]} />,
  }))
  const rowCols: TableColumnsType<EarningsRow> = [
    {
      title: hourly ? 'Giờ' : 'Ngày',
      dataIndex: 'label',
      width: 120,
      fixed: 'left',
      render: (v: string) => <span className="num">{bucketLabel(v)}</span>,
    },
    ...moneyCols,
    { title: 'Món nhận', dataIndex: 'itemsIn', align: 'right', render: count },
    { title: 'Món mất', dataIndex: 'itemsOut', align: 'right', render: count },
    { title: 'Trận', dataIndex: 'battles', align: 'right', render: count },
    { title: 'Thắng', dataIndex: 'won', align: 'right', render: count },
    {
      title: 'EXP được',
      dataIndex: 'expGained',
      align: 'right',
      render: (v: number) => <span className="num" style={{ color: v ? BRAND.success : undefined }}>{v ? `+${formatCount(v)}` : '—'}</span>,
    },
    {
      title: 'EXP mất',
      dataIndex: 'expLost',
      align: 'right',
      render: (v: number) => <span className="num" style={{ color: v ? BRAND.error : undefined }}>{v ? `−${formatCount(v)}` : '—'}</span>,
    },
  ]
  const sourceCols: TableColumnsType<SourceEarnings> = [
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
    ...moneyCols,
    { title: 'Món nhận', dataIndex: 'itemsIn', align: 'right', render: count },
    { title: 'Món mất', dataIndex: 'itemsOut', align: 'right', render: count },
  ]

  const t = e?.totals
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap size={12} style={{ width: '100%', justifyContent: 'space-between' }}>
        <Space wrap size={12}>
          <Segmented
            value={mode}
            onChange={(v) => pickQuick(v as QuickRange | 'custom')}
            options={[...QUICK_RANGES, { value: 'custom', label: 'Tự chọn' }]}
          />
          <DatePicker.RangePicker
            showTime={{ format: 'HH:mm' }}
            format={PICK_FORMAT}
            allowClear={false}
            value={[toPicker(range.from), toPicker(range.to)]}
            onChange={(r) => {
              if (!r?.[0] || !r[1]) return
              setMode('custom')
              setRange({ from: fromPicker(r[0]), to: fromPicker(r[1]), at: Date.now() })
            }}
          />
        </Space>
        <Space wrap size={12}>
          {e && (
            <Typography.Text type="secondary">
              {hourly ? 'theo giờ' : 'theo ngày'} · giờ Việt Nam · lịch sử giữ {e.keepDays} ngày
            </Typography.Text>
          )}
          <Button icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching} disabled={!!problem}>
            Tải lại
          </Button>
        </Space>
      </Space>

      {problem && <Alert type="warning" showIcon title={problem} />}
      {q.error && !problem && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được thu nhập')} />}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(170px, 1fr))', gap: 12 }}>
        {MONEY_KEYS.map((k) => (
          <Kpi
            key={k}
            label={`${MONEY[k].label} ròng`}
            value={t ? signed(t[k].net) : '—'}
            tone={t ? (netColor(t[k].net) ?? MONEY[k].tone) : undefined}
            hint={t ? `được ${formatCount(t[k].created)} · mất ${formatCount(t[k].destroyed)}` : undefined}
          />
        ))}
        <Kpi label="Món nhận / mất" value={t ? `${formatCount(t.itemsIn)} / ${formatCount(t.itemsOut)}` : '—'} hint="cộng số lượng, không tính tiền" />
        <Kpi label="Trận (thắng)" value={t ? `${formatCount(t.battles)} (${formatCount(t.won)})` : '—'} />
        <Kpi
          label="EXP được / mất"
          value={t ? `+${formatCount(t.expGained)}` : '—'}
          tone={BRAND.success}
          hint={t ? `mất ${formatCount(t.expLost)} khi thua` : undefined}
        />
      </div>

      <Card
        size="small"
        title={e ? `Từ ${formatTime(e.from)} tới ${formatTime(e.to)}` : 'Theo thời gian'}
        loading={q.isLoading && !problem}
      >
        <Table
          rowKey="start"
          size="small"
          columns={rowCols}
          dataSource={e?.rows ?? []}
          pagination={false}
          scroll={{ x: 'max-content', y: 520 }}
          locale={{ emptyText: <Empty description="Chưa có số liệu" /> }}
          summary={() =>
            t ? (
              <Table.Summary fixed>
                <Table.Summary.Row>
                  <Table.Summary.Cell index={0}>
                    <b>Tổng</b>
                  </Table.Summary.Cell>
                  {MONEY_KEYS.map((k, i) => (
                    <Table.Summary.Cell key={k} index={i + 1} align="right">
                      <FlowCell t={t[k]} />
                    </Table.Summary.Cell>
                  ))}
                  {[t.itemsIn, t.itemsOut, t.battles, t.won].map((v, i) => (
                    <Table.Summary.Cell key={i} index={i + 4} align="right">
                      {count(v)}
                    </Table.Summary.Cell>
                  ))}
                  <Table.Summary.Cell index={8} align="right">
                    <span className="num">{t.expGained ? `+${formatCount(t.expGained)}` : '—'}</span>
                  </Table.Summary.Cell>
                  <Table.Summary.Cell index={9} align="right">
                    <span className="num">{t.expLost ? `−${formatCount(t.expLost)}` : '—'}</span>
                  </Table.Summary.Cell>
                </Table.Summary.Row>
              </Table.Summary>
            ) : null
          }
        />
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Theo lịch sử đồ và lịch sử trận. Mỗi ô: ròng, dưới là được / mất. Món là đồ không phải tiền, cộng số lượng (nâng cấp
          một món ra một dòng mất món cũ và một dòng được món mới).
        </Typography.Text>
      </Card>

      <Row gutter={[12, 12]}>
        <Col xs={24} xl={16}>
          <Card size="small" title="Theo nguồn" loading={q.isLoading && !problem}>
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
        </Col>
        <Col xs={24} xl={8}>
          <Card size="small" title="Món nhận nhiều nhất" loading={q.isLoading && !problem}>
            <Table
              rowKey="item"
              size="small"
              dataSource={e?.topItems ?? []}
              pagination={false}
              locale={{ emptyText: <Empty description="Không nhận món nào" /> }}
              columns={[
                {
                  title: 'Món',
                  dataIndex: 'name',
                  render: (v: string, r) => (
                    <span>
                      {v}{' '}
                      <Typography.Text type="secondary" style={{ fontSize: 11 }}>
                        #{r.item}
                      </Typography.Text>
                    </span>
                  ),
                },
                { title: 'Số lượng', dataIndex: 'qty', align: 'right', render: (v: number) => <span className="num">× {formatCount(v)}</span> },
              ]}
            />
          </Card>
        </Col>
      </Row>
    </Space>
  )
}
