import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Collapse, Empty, Segmented, Space, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { BarChartOutlined, ReloadOutlined } from '@ant-design/icons'
import { AdminHistoryService } from '@/services/adminHistory.service'
import { useCan } from '@/hooks/usePerms'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { BRAND } from '@/theme'
import type { ActionGroup, ActionKind } from '@/types'

/** Khoảng tính của thống kê việc (ngày). */
export const DAYS = [1, 7, 14, 30] as const
export const DAY_OPTIONS = DAYS.map((d) => ({ value: d, label: d === 1 ? '24 giờ' : `${d} ngày` }))

export function pct(v: number | null | undefined): string {
  return v == null ? '—' : `${v.toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%`
}

/** Thống kê việc người chơi (`GET /stats/actions`); Lịch sử và các màn cấu hình dùng chung một bản đọc. */
export function useActionStats(days: number, enabled = true) {
  return useQuery({ queryKey: ['stats', 'actions', days], queryFn: () => AdminHistoryService.actionStats(days), enabled })
}

/** Thanh: vùng mờ là khoảng 95% quanh tỉ lệ đã dùng, vạch là tỉ lệ đã dùng, thanh đặc là tỉ lệ thật. */
function RateBar({ g }: { g: ActionGroup }) {
  if (g.configured == null || g.ratedActual == null) return <Typography.Text type="secondary">không bốc tỉ lệ</Typography.Text>
  const color = g.ok ? BRAND.success : BRAND.warning
  const at = (v: number) => `${Math.max(0, Math.min(100, v))}%`
  return (
    <Tooltip title={`Thật ${pct(g.ratedActual)} · đã dùng ${pct(g.configured)} (95%: ${pct(g.low)}–${pct(g.high)})`}>
      <div
        role="img"
        aria-label={`Thật ${pct(g.ratedActual)}, đã dùng ${pct(g.configured)}`}
        style={{ position: 'relative', height: 14, minWidth: 160, background: BRAND.surfaceAlt, borderRadius: 3 }}
      >
        <div
          style={{
            position: 'absolute',
            left: at(g.low ?? 0),
            width: `calc(${at(g.high ?? 0)} - ${at(g.low ?? 0)})`,
            top: 0,
            bottom: 0,
            background: color,
            opacity: 0.22,
            borderRadius: 3,
          }}
        />
        <div style={{ position: 'absolute', left: 0, width: at(g.ratedActual), top: 4, bottom: 4, background: color, borderRadius: 2 }} />
        <div style={{ position: 'absolute', left: at(g.configured), top: -2, bottom: -2, width: 2, background: BRAND.text }} />
      </div>
    </Tooltip>
  )
}

/** Nhóm lệch: server đặt `ok` = false khi đủ 30 dòng có tỉ lệ mà % thật ra ngoài khoảng 95%. */
const isOff = (g: ActionGroup) => !g.ok

const COLUMNS: TableColumnsType<ActionGroup> = [
  {
    title: 'Việc',
    key: 'kind',
    render: (_, g) => (
      <span>
        {g.kindName}
        {g.plus != null && <span className="num"> lên +{g.plus}</span>}
      </span>
    ),
  },
  {
    title: 'Số lần',
    dataIndex: 'count',
    align: 'right',
    width: 100,
    sorter: (a, b) => a.count - b.count,
    render: (v: number) => <span className="num">{formatCount(v)}</span>,
  },
  {
    title: 'Thành công',
    key: 'success',
    align: 'right',
    width: 140,
    render: (_, g) => (
      <span className="num">
        {formatCount(g.success)} <Typography.Text type="secondary">({pct(g.actual)})</Typography.Text>
      </span>
    ),
  },
  {
    title: 'Tụt cấp',
    dataIndex: 'downgraded',
    align: 'right',
    width: 90,
    render: (v: number) => (v ? <span className="num" style={{ color: BRAND.error }}>{formatCount(v)}</span> : '—'),
  },
  {
    title: 'Thật / đã dùng',
    key: 'cmp',
    align: 'right',
    width: 150,
    render: (_, g) =>
      g.configured == null ? (
        '—'
      ) : (
        <span className="num">
          {pct(g.ratedActual)} / {pct(g.configured)}
        </span>
      ),
  },
  { title: 'So sánh', key: 'bar', width: 220, render: (_, g) => <RateBar g={g} /> },
  {
    title: '',
    key: 'ok',
    width: 110,
    render: (_, g) =>
      g.configured == null ? null : g.rated < 30 ? (
        <Tag>Chưa đủ dòng</Tag>
      ) : g.ok ? (
        <Tag color="success">Khớp</Tag>
      ) : (
        <Tag color="warning">Lệch</Tag>
      ),
  },
  {
    title: 'Tiền đã trả',
    key: 'cost',
    responsive: ['lg'],
    render: (_, g) => (
      <Typography.Text type="secondary" className="num" style={{ whiteSpace: 'nowrap' }}>
        {[g.xu ? `${formatCount(g.xu)} Xu` : '', g.xuKhoa ? `${formatCount(g.xuKhoa)} Xu khóa` : '', g.luong ? `${formatCount(g.luong)} Ken` : '']
          .filter(Boolean)
          .join(' · ') || '—'}
      </Typography.Text>
    ),
  },
]

/** Bảng tỉ lệ thật từng nhóm việc (Nâng cấp tách theo cấp + đích). */
export function ActionStatsTable({ groups, loading }: { groups: ActionGroup[] | undefined; loading: boolean }) {
  return (
    <Table
      rowKey={(g) => `${g.kind}-${g.plus ?? ''}`}
      size="small"
      columns={COLUMNS}
      dataSource={groups}
      loading={loading}
      pagination={false}
      scroll={{ x: 'max-content' }}
      locale={{ emptyText: <Empty description="Chưa có việc nào trong khoảng này" /> }}
    />
  )
}

/** Số nhóm lệch trên số nhóm. */
export function offCount(groups: ActionGroup[] | undefined): number {
  return groups?.filter(isOff).length ?? 0
}

/**
 * Thống kê thật ngay trên màn cấu hình: người chơi đã làm các việc `kinds` bao nhiêu lần, tỉ lệ thành công thật so với tỉ lệ
 * đang đặt. Gập sẵn; dòng tiêu đề luôn có số lần và số nhóm lệch. Không có quyền `logs.view` thì ẩn.
 */
export function ActionStatsCard({ kinds, title }: { kinds: readonly ActionKind[]; title: string }) {
  const can = useCan('logs.view')
  const [days, setDays] = useState<number>(7)
  const q = useActionStats(days, can)
  if (!can) return null
  const s = q.data
  const groups = s?.groups.filter((g) => kinds.includes(g.kind))
  const total = groups?.reduce((n, g) => n + g.count, 0) ?? 0
  const off = offCount(groups)
  const summary = q.isLoading ? (
    <Typography.Text type="secondary">đang tải…</Typography.Text>
  ) : q.error ? (
    <Typography.Text type="danger">không đọc được</Typography.Text>
  ) : (
    <Space size={8} wrap>
      <Typography.Text type="secondary" className="num">
        {formatCount(total)} lần trong {days === 1 ? '24 giờ' : `${days} ngày`}
      </Typography.Text>
      {groups?.some((g) => g.configured != null) && (off ? <Tag color="warning">{off} nhóm lệch tỉ lệ</Tag> : <Tag color="success">tỉ lệ khớp</Tag>)}
    </Space>
  )
  return (
    <Collapse
      size="small"
      items={[
        {
          key: 'stats',
          label: (
            <Space size={10} wrap>
              <span>
                <BarChartOutlined /> Thống kê thật: {title}
              </span>
              {summary}
            </Space>
          ),
          children: (
            <Space orientation="vertical" size={10} style={{ width: '100%' }}>
              <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
                <Segmented value={days} onChange={(v) => setDays(Number(v))} options={DAY_OPTIONS} />
                <Space wrap>
                  {s && <Typography.Text type="secondary">từ {formatTime(s.since)}</Typography.Text>}
                  <Button size="small" icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching}>
                    Tải lại
                  </Button>
                </Space>
              </Space>
              {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được thống kê')} />}
              {s && s.recorder.dropped > 0 && (
                <Alert type="warning" showIcon title={`Đã bỏ ${formatCount(s.recorder.dropped)} dòng lịch sử từ lúc server chạy: số liệu thiếu một phần.`} />
              )}
              <ActionStatsTable groups={groups} loading={q.isLoading} />
              <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
                Tỉ lệ đã dùng là tỉ lệ lúc người chơi làm (sau Cẩn thận, Bùa…), không phải số đang sửa trong nháp. Khoảng 95% tính từ
                đúng các tỉ lệ đó; dưới 30 lần thì chưa kết luận lệch.
              </Typography.Text>
            </Space>
          ),
        },
      ]}
    />
  )
}
