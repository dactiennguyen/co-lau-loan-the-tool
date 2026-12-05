import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import {
  Alert,
  Button,
  Card,
  Col,
  Empty,
  Row,
  Segmented,
  Select,
  Space,
  Table,
  Tabs,
  Tag,
  Tooltip,
  Typography,
  type TableColumnsType,
} from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { AdminHistoryService } from '@/services/adminHistory.service'
import { AdminConfigService } from '@/services/adminConfig.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { itemName } from '@/lib/constants'
import { BRAND } from '@/theme'
import type { GroupStats, ItemCompare } from '@/types'

const DAYS = [1, 7, 14, 30] as const

function fmt(v: number): string {
  if (v === 0) return '0'
  if (v >= 100) return v.toLocaleString('vi-VN', { maximumFractionDigits: 0 })
  if (v >= 1) return v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })
  return v.toLocaleString('vi-VN', { maximumSignificantDigits: 3 })
}

/** Thanh ngang: vùng mờ là khoảng tin cậy 95%, thanh đặc là trung bình thật, vạch là kỳ vọng. */
function CompareBar({ it }: { it: ItemCompare }) {
  const max = Math.max(it.high, it.expected, it.actual) * 1.1 || 1
  const pct = (v: number) => `${Math.min(100, (v / max) * 100)}%`
  const color = it.ok ? BRAND.success : BRAND.warning
  return (
    <Tooltip
      title={`Thật ${fmt(it.actual)} (95%: ${fmt(it.low)}–${fmt(it.high)}) · kỳ vọng ${fmt(it.expected)}`}
    >
      <div
        role="img"
        aria-label={`Thật ${fmt(it.actual)}, kỳ vọng ${fmt(it.expected)}`}
        style={{ position: 'relative', height: 14, background: BRAND.surfaceAlt, borderRadius: 3, minWidth: 120 }}
      >
        <div
          style={{
            position: 'absolute',
            left: pct(it.low),
            width: `calc(${pct(it.high)} - ${pct(it.low)})`,
            top: 0,
            bottom: 0,
            background: color,
            opacity: 0.22,
            borderRadius: 3,
          }}
        />
        <div
          style={{ position: 'absolute', left: 0, width: pct(it.actual), top: 4, bottom: 4, background: color, borderRadius: 2 }}
        />
        <div
          style={{ position: 'absolute', left: pct(it.expected), top: -2, bottom: -2, width: 2, background: BRAND.text }}
        />
      </div>
    </Tooltip>
  )
}

function ItemsTable({ items }: { items: ItemCompare[] }) {
  const cols: TableColumnsType<ItemCompare> = [
    {
      title: 'Món',
      key: 'name',
      render: (_, it) => (
        <span>
          {itemName(it.item, it.name)} <Typography.Text type="secondary">#{it.item}</Typography.Text>
        </span>
      ),
    },
    {
      title: 'Thật / trận',
      key: 'actual',
      align: 'right',
      width: 120,
      render: (_, it) => <span className="num">{fmt(it.actual)}</span>,
    },
    {
      title: 'Kỳ vọng / trận',
      key: 'expected',
      align: 'right',
      width: 130,
      render: (_, it) => <span className="num">{fmt(it.expected)}</span>,
    },
    {
      title: 'Lệch',
      key: 'diff',
      align: 'right',
      width: 90,
      sorter: (a, b) => Math.abs(rel(a)) - Math.abs(rel(b)),
      render: (_, it) => {
        const r = rel(it)
        return (
          <span className="num" style={{ color: it.ok ? BRAND.textMuted : BRAND.warning }}>
            {Number.isFinite(r) ? `${r > 0 ? '+' : ''}${Math.round(r * 100)}%` : '—'}
          </span>
        )
      },
    },
    { title: 'So sánh', key: 'bar', width: 220, render: (_, it) => <CompareBar it={it} /> },
    {
      title: 'Trận có',
      dataIndex: 'hits',
      align: 'right',
      width: 90,
      render: (v: number) => <span className="num">{formatCount(v)}</span>,
    },
    {
      title: '',
      key: 'ok',
      width: 90,
      render: (_, it) => (it.ok ? <Tag color="success">Khớp</Tag> : <Tag color="warning">Lệch</Tag>),
    },
  ]
  return <Table rowKey="item" size="small" columns={cols} dataSource={items} pagination={false} scroll={{ x: 'max-content' }} />
}

function rel(it: ItemCompare): number {
  return it.expected > 0 ? it.actual / it.expected - 1 : it.actual > 0 ? Infinity : 0
}

function GroupsTable({ groups, byMob }: { groups: GroupStats[]; byMob: boolean }) {
  const cols: TableColumnsType<GroupStats> = [
    {
      title: byMob ? 'Quái' : 'Nhóm cấp quái',
      key: 'name',
      render: (_, g) =>
        byMob ? (
          <span>
            {g.name} <Typography.Text type="secondary">#{g.mob} · cấp {g.levels[0]}</Typography.Text>
          </span>
        ) : (
          g.name
        ),
    },
    {
      title: 'Trận thắng',
      dataIndex: 'battles',
      align: 'right',
      width: 120,
      sorter: (a, b) => a.battles - b.battles,
      render: (v: number) => <span className="num">{formatCount(v)}</span>,
    },
    {
      title: 'Món',
      key: 'items',
      align: 'right',
      width: 80,
      render: (_, g) => <span className="num">{g.items.length}</span>,
    },
    {
      title: 'Món lệch',
      key: 'off',
      width: 120,
      sorter: (a, b) => off(a) - off(b),
      render: (_, g) => {
        const n = off(g)
        return n ? <Tag color="warning">{n} món lệch</Tag> : <Tag color="success">Khớp</Tag>
      },
    },
  ]
  return (
    <Table
      rowKey={(g) => (byMob ? `m${g.mob}` : `b${g.levels[0]}-${g.levels[1]}`)}
      size="small"
      columns={cols}
      dataSource={groups}
      scroll={{ x: 'max-content' }}
      pagination={groups.length > 30 ? { pageSize: 30, showSizeChanger: false } : false}
      expandable={{ expandedRowRender: (g) => <ItemsTable items={g.items} />, expandRowByClick: true }}
      locale={{ emptyText: <Empty description="Chưa có trận nào trong khoảng này" /> }}
    />
  )
}

function off(g: GroupStats): number {
  return g.items.filter((i) => !i.ok).length
}

function Kpi({ label, value, tone }: { label: string; value: string; tone?: string }) {
  return (
    <Card size="small">
      <div className="kpi">
        <span className="kpi-label">{label}</span>
        <span className="kpi-value" style={tone ? { color: tone } : undefined}>
          {value}
        </span>
      </div>
    </Card>
  )
}

export function DropStatsPage() {
  const [days, setDays] = useState<number>(7)
  const [mobs, setMobs] = useState<number[]>([])
  const mobList = useQuery({ queryKey: ['config', 'dropMobs'], queryFn: AdminConfigService.dropMobs })
  const stats = useQuery({
    queryKey: ['stats', 'drops', days, mobs],
    queryFn: () => AdminHistoryService.dropStats(days, mobs),
  })
  const s = stats.data
  const offBands = useMemo(() => s?.byBand.filter((g) => off(g) > 0).length ?? 0, [s])
  const options = useMemo(
    () =>
      (mobList.data ?? [])
        .filter((m) => !m.boss)
        .map((m) => ({ value: m.id, label: `${m.name} (cấp ${m.level}, #${m.id})` })),
    [mobList.data],
  )

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap size={12} style={{ width: '100%', justifyContent: 'space-between' }}>
          <Space wrap size={12}>
            <Segmented
              value={days}
              onChange={(v) => setDays(Number(v))}
              options={DAYS.map((d) => ({ value: d, label: d === 1 ? '24 giờ' : `${d} ngày` }))}
            />
            <Select
              mode="multiple"
              allowClear
              placeholder="Mọi quái"
              style={{ width: 300, maxWidth: '100%' }}
              maxTagCount="responsive"
              options={options}
              value={mobs}
              onChange={setMobs}
              loading={mobList.isLoading}
              showSearch={{ filterOption: (input, o) => String(o?.label ?? '').toLowerCase().includes(input.toLowerCase()) }}
            />
          </Space>
          <Button icon={<ReloadOutlined />} onClick={() => stats.refetch()} loading={stats.isFetching}>
            Tải lại
          </Button>
        </Space>
      </Card>

      {stats.error && <Alert type="error" showIcon title={errorMessage(stats.error, 'Không đọc được thống kê')} />}
      {s && s.recorder.dropped > 0 && (
        <Alert
          type="warning"
          showIcon
          title={`Đã bỏ ${formatCount(s.recorder.dropped)} dòng lịch sử từ lúc server chạy (hàng đợi đầy hay database lỗi): số liệu thiếu một phần.`}
        />
      )}

      <Row gutter={[12, 12]}>
        <Col xs={12} md={6}>
          <Kpi label="Trận thắng đã tính" value={formatCount(s?.battles)} />
        </Col>
        <Col xs={12} md={6}>
          <Kpi
            label="Nhóm cấp có món lệch"
            value={s ? `${offBands}/${s.byBand.length}` : '—'}
            tone={offBands ? BRAND.warning : BRAND.success}
          />
        </Col>
        <Col xs={12} md={6}>
          <Kpi label="Dòng đã ghi / đang chờ" value={s ? `${formatCount(s.recorder.written)} / ${formatCount(s.recorder.queued)}` : '—'} />
        </Col>
        <Col xs={12} md={6}>
          <Kpi label="Giữ lịch sử" value={s ? `${s.recorder.keepDays} ngày` : '—'} />
        </Col>
      </Row>

      <Card
        size="small"
        title="Tỉ lệ rơi thật so với cấu hình"
        extra={s && <Typography.Text type="secondary">từ {formatTime(s.since)}</Typography.Text>}
      >
        <Typography.Paragraph type="secondary" style={{ marginTop: 0 }}>
          Chỉ tính trận thắng có bốc đồ rơi (không kể boss, chênh cấp). Kỳ vọng theo cấu hình đang chạy, với % sự kiện lúc
          từng trận diễn ra. Dưới 30 trận thì chưa kết luận lệch. Bấm một dòng để xem từng món.
        </Typography.Paragraph>
        <Tabs
          items={[
            {
              key: 'band',
              label: `Theo nhóm cấp (${s?.byBand.length ?? 0})`,
              children: <GroupsTable groups={s?.byBand ?? []} byMob={false} />,
            },
            {
              key: 'mob',
              label: `Theo quái (${s?.byMob.length ?? 0})`,
              children: <GroupsTable groups={s?.byMob ?? []} byMob />,
            },
          ]}
        />
      </Card>
    </Space>
  )
}
