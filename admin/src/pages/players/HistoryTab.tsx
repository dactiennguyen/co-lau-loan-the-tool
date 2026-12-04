import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Alert, Button, Segmented, Select, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { AdminHistoryService, SOURCE_LABELS } from '@/services/adminHistory.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { QUALITY_COLORS, QUALITY_NAMES, itemName } from '@/lib/constants'
import { BRAND } from '@/theme'
import type { BattleLog, ItemLog } from '@/types'

const PAGE = 20

const RESULT: Record<BattleLog['result'], { label: string; color: string }> = {
  won: { label: 'Thắng', color: 'success' },
  lost: { label: 'Thua', color: 'error' },
  fled: { label: 'Bỏ chạy', color: 'default' },
}

const MONEY_FILTER = [
  { value: 40, label: 'Xu' },
  { value: 41, label: 'Xu khóa' },
  { value: 42, label: 'Lượng' },
]

function signed(v: number) {
  const color = v > 0 ? BRAND.primary : v < 0 ? BRAND.error : BRAND.textMuted
  return (
    <span className="num" style={{ color }}>
      {v > 0 ? '+' : ''}
      {formatCount(v)}
    </span>
  )
}

function Battles({ id }: { id: number }) {
  const [page, setPage] = useState(1)
  const q = useQuery({
    queryKey: ['history', 'battles', id, page],
    queryFn: () => AdminHistoryService.battles(id, page, PAGE),
    placeholderData: keepPreviousData,
  })
  const cols: TableColumnsType<BattleLog> = [
    { title: 'Lúc', dataIndex: 'at', width: 150, render: (v: number) => <span className="num">{formatTime(v)}</span> },
    {
      title: 'Quái',
      key: 'mob',
      render: (_, b) => (
        <span>
          {b.mobName} <Typography.Text type="secondary">cấp {b.mobLevel}</Typography.Text>
        </span>
      ),
    },
    { title: 'Bản đồ', dataIndex: 'mapName', responsive: ['lg'] },
    {
      title: 'Kết quả',
      dataIndex: 'result',
      width: 96,
      render: (v: BattleLog['result']) => <Tag color={RESULT[v].color}>{RESULT[v].label}</Tag>,
    },
    {
      title: 'Lượt · thời gian',
      key: 'turns',
      width: 130,
      responsive: ['md'],
      render: (_, b) => <span className="num">{b.turns} · {Math.round(b.ms / 1000)} giây</span>,
    },
    { title: 'EXP', dataIndex: 'exp', align: 'right', width: 90, render: signed },
    { title: 'Xu', dataIndex: 'xu', align: 'right', width: 80, render: signed },
    {
      title: 'Rơi ra đất',
      key: 'drops',
      render: (_, b) =>
        b.drops.length ? (
          <Space size={4} wrap>
            {b.drops.map((d, i) => (
              <Tag key={i} color={d.quality ? QUALITY_COLORS[d.quality] : undefined}>
                {itemName(d.item, d.name)} ×{formatCount(d.qty)}
              </Tag>
            ))}
          </Space>
        ) : (
          <Typography.Text type="secondary">{b.rolled ? 'Không ra gì' : 'Không bốc đồ'}</Typography.Text>
        ),
    },
    {
      title: 'Sự kiện',
      key: 'ev',
      width: 170,
      responsive: ['xl'],
      render: (_, b) =>
        b.dropPercent !== 100 || b.xuKhoaPercent !== 100 ? (
          <Typography.Text type="secondary" className="num" style={{ whiteSpace: 'nowrap' }}>
            rơi {b.dropPercent}% · XK {b.xuKhoaPercent}%
          </Typography.Text>
        ) : null,
    },
  ]
  return (
    <>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được lịch sử trận')} />}
      <Table
        rowKey="id"
        size="small"
        columns={cols}
        dataSource={q.data?.items}
        loading={q.isFetching}
        scroll={{ x: 'max-content' }}
        pagination={{
          current: page,
          pageSize: PAGE,
          total: q.data?.total,
          showSizeChanger: false,
          onChange: setPage,
          showTotal: (t) => `${formatCount(t)} trận`,
        }}
      />
    </>
  )
}

function Items({ id }: { id: number }) {
  const [page, setPage] = useState(1)
  const [source, setSource] = useState<string | undefined>()
  const [item, setItem] = useState<number | undefined>()
  const sources = useQuery({ queryKey: ['history', 'sources'], queryFn: AdminHistoryService.sources })
  const q = useQuery({
    queryKey: ['history', 'items', id, page, source, item],
    queryFn: () => AdminHistoryService.items(id, page, { source, item }, PAGE),
    placeholderData: keepPreviousData,
  })
  const cols: TableColumnsType<ItemLog> = [
    { title: 'Lúc', dataIndex: 'at', width: 150, render: (v: number) => <span className="num">{formatTime(v)}</span> },
    {
      title: 'Nguồn',
      dataIndex: 'source',
      width: 130,
      render: (v: string) => <Tag>{SOURCE_LABELS[v] ?? v}</Tag>,
    },
    {
      title: 'Món',
      key: 'item',
      render: (_, r) => (
        <Space size={6} wrap>
          <span>
            {itemName(r.item, r.name)}
            {r.plus ? ` +${r.plus}` : ''}
          </span>
          {r.quality > 0 && <Tag color={QUALITY_COLORS[r.quality]}>{QUALITY_NAMES[r.quality]}</Tag>}
          <Typography.Text type="secondary">#{r.item}</Typography.Text>
        </Space>
      ),
    },
    { title: 'Được / mất', dataIndex: 'qty', align: 'right', width: 120, render: signed },
    {
      title: 'Còn sau đó',
      dataIndex: 'balanceAfter',
      align: 'right',
      width: 130,
      render: (v: number) => <span className="num">{formatCount(v)}</span>,
    },
  ]
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space wrap>
        <Select
          allowClear
          placeholder="Mọi nguồn"
          style={{ width: 180 }}
          value={source}
          onChange={(v) => {
            setSource(v)
            setPage(1)
          }}
          options={(sources.data?.sources ?? []).map((s) => ({ value: s, label: SOURCE_LABELS[s] ?? s }))}
        />
        <Segmented
          value={item ?? 0}
          onChange={(v) => {
            setItem(Number(v) || undefined)
            setPage(1)
          }}
          options={[{ value: 0, label: 'Mọi món' }, ...MONEY_FILTER]}
        />
      </Space>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được lịch sử đồ')} />}
      <Table
        rowKey="id"
        size="small"
        columns={cols}
        dataSource={q.data?.items}
        loading={q.isFetching}
        scroll={{ x: 'max-content' }}
        pagination={{
          current: page,
          pageSize: PAGE,
          total: q.data?.total,
          showSizeChanger: false,
          onChange: setPage,
          showTotal: (t) => `${formatCount(t)} dòng`,
        }}
      />
    </Space>
  )
}

/** Tab "Lịch sử" của trang người chơi: trận đánh, nhận và mất đồ, tiền (giữ GAME_LOG_DAYS ngày). */
export function HistoryTab({ id }: { id: number }) {
  const [view, setView] = useState<'battles' | 'items'>('battles')
  const [nonce, setNonce] = useState(0)
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
        <Segmented
          value={view}
          onChange={(v) => setView(v as typeof view)}
          options={[
            { value: 'battles', label: 'Trận đánh' },
            { value: 'items', label: 'Nhận, mất đồ' },
          ]}
        />
        <Space>
          <Typography.Text type="secondary">Ghi theo lô, dòng mới trễ chừng 1 giây</Typography.Text>
          <Button size="small" icon={<ReloadOutlined />} onClick={() => setNonce((n) => n + 1)}>
            Tải lại
          </Button>
        </Space>
      </Space>
      {view === 'battles' ? <Battles key={nonce} id={id} /> : <Items key={nonce} id={id} />}
    </Space>
  )
}
