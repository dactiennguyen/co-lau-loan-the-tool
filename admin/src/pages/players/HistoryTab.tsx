import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Alert, Button, Segmented, Select, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { ApartmentOutlined, LockFilled, MobileOutlined, ReloadOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { AdminHistoryService, SOURCE_LABELS } from '@/services/adminHistory.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { termText } from '@/lib/term'
import { QUALITY_COLORS, QUALITY_NAMES, itemName } from '@/lib/constants'
import { BRAND } from '@/theme'
import type { BattleLog, ItemLog } from '@/types'
import { ActionsTable, JournalTable, LoginsTable, useHistoryLabels } from '@/pages/stats/historyCells'
import { RestoreCell, RestoreModal, type RestoreTarget } from './RestoreModal'

/** Nguồn có dòng Đập, mở (`core::admin::restore::ACTION_SOURCES`). */
const ACTION_SOURCES = ['smith', 'craft', 'open', 'lucky']

const PAGE = 20

const RESULT: Record<BattleLog['result'], { label: string; color: string }> = {
  won: { label: 'Thắng', color: 'success' },
  lost: { label: 'Thua', color: 'error' },
  fled: { label: 'Bỏ chạy', color: 'default' },
}

const MONEY_FILTER = [
  { value: 40, label: 'Xu' },
  { value: 41, label: 'Xu khóa' },
  { value: 42, label: 'Kim' },
]

function signed(v: number) {
  const color = v > 0 ? BRAND.success : v < 0 ? BRAND.error : BRAND.textMuted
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
              <Tag
                key={i}
                color={d.quality ? QUALITY_COLORS[d.quality] : undefined}
                icon={d.locked ? <LockFilled aria-label="Khóa giao dịch" /> : undefined}
                title={d.locked ? 'Khóa giao dịch' : undefined}
              >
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
  const [restore, setRestore] = useState<RestoreTarget | null>(null)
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
            {r.term ? ` (${termText(r.term, formatTime)})` : ''}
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
    {
      title: 'Hoàn',
      key: 'restore',
      width: 96,
      fixed: 'right',
      render: (_, r) =>
        // Mất do đập, mở, chế, lật thẻ hoàn ở tab Đập, mở (server từ chối ở đây để không hoàn hai lần).
        r.qty < 0 && !ACTION_SOURCES.includes(r.source) ? (
          <RestoreCell
            restored={r.restored}
            onRestore={() =>
              setRestore({
                source: 'item',
                rowId: r.id,
                at: r.at,
                label: `mất ${itemName(r.item, r.name)}${r.plus ? ` +${r.plus}` : ''} ×${formatCount(-r.qty)} (${SOURCE_LABELS[r.source] ?? r.source})`,
              })
            }
          />
        ) : null,
    },
  ]
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <RestoreModal playerId={id} target={restore} onClose={() => setRestore(null)} />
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

/** Đập, mở của người chơi: lọc loại và kết quả. */
function Actions({ id }: { id: number }) {
  const [page, setPage] = useState(1)
  const [kind, setKind] = useState<string | undefined>()
  const [result, setResult] = useState<string | undefined>()
  const [restore, setRestore] = useState<RestoreTarget | null>(null)
  const labels = useHistoryLabels()
  const q = useQuery({
    queryKey: ['history', 'actions', id, page, kind, result],
    queryFn: () => AdminHistoryService.playerActions(id, page, { kind, result }, PAGE),
    placeholderData: keepPreviousData,
  })
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space wrap>
        <Select
          allowClear
          placeholder="Mọi việc"
          style={{ width: 200 }}
          value={kind}
          onChange={(v) => {
            setKind(v)
            setPage(1)
          }}
          options={(labels.data?.actionKinds ?? []).map((l) => ({ value: l.code, label: l.name }))}
        />
        <Segmented
          value={result ?? ''}
          onChange={(v) => {
            setResult(String(v) || undefined)
            setPage(1)
          }}
          options={[
            { value: '', label: 'Mọi kết quả' },
            ...(labels.data?.actionResults ?? []).map((l) => ({ value: l.code, label: l.name })),
          ]}
        />
      </Space>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được lịch sử đập, mở')} />}
      <RestoreModal playerId={id} target={restore} onClose={() => setRestore(null)} />
      <ActionsTable
        rows={q.data?.items}
        loading={q.isFetching}
        restoreCell={(r) =>
          r.result === 'success' ? null : (
            <RestoreCell
              restored={r.restored}
              onRestore={() =>
                setRestore({
                  source: 'action',
                  rowId: r.id,
                  at: r.at,
                  label: `${r.kindName} ${itemName(r.item, r.itemName)}${r.plusBefore !== r.plusAfter ? ` +${r.plusBefore} → +${r.plusAfter}` : ''}: ${r.resultName}`,
                })
              }
            />
          )
        }
        pagination={{
          current: page,
          pageSize: PAGE,
          total: q.data?.total,
          showSizeChanger: false,
          onChange: setPage,
          showTotal: (t) => `${formatCount(t)} việc`,
        }}
      />
    </Space>
  )
}

/** Đăng nhập của tài khoản sở hữu nhân vật, cùng IP / cùng máy với tài khoản khác. */
function Logins({ id }: { id: number }) {
  const [page, setPage] = useState(1)
  const [result, setResult] = useState<string | undefined>()
  const labels = useHistoryLabels()
  const q = useQuery({
    queryKey: ['history', 'logins', id, page, result],
    queryFn: () => AdminHistoryService.playerLogins(id, page, { result }, PAGE),
    placeholderData: keepPreviousData,
  })
  const user = q.data?.items.find((r) => r.username)?.username
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
        <Select
          allowClear
          placeholder="Mọi kết quả"
          style={{ width: 220 }}
          value={result}
          onChange={(v) => {
            setResult(v)
            setPage(1)
          }}
          options={(labels.data?.loginResults ?? []).map((l) => ({ value: l.code, label: l.name }))}
        />
        {user && (
          <Space>
            <Link to={`/history/logins?ipsOf=${encodeURIComponent(user)}`}>
              <Button size="small" icon={<ApartmentOutlined />}>
                Cùng IP với tài khoản khác
              </Button>
            </Link>
            <Link to={`/history/logins?devicesOf=${encodeURIComponent(user)}`}>
              <Button size="small" icon={<MobileOutlined />}>
                Cùng máy với tài khoản khác
              </Button>
            </Link>
          </Space>
        )}
      </Space>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được lịch sử đăng nhập')} />}
      <LoginsTable
        rows={q.data?.items}
        loading={q.isFetching}
        pagination={{
          current: page,
          pageSize: PAGE,
          total: q.data?.total,
          showSizeChanger: false,
          onChange: setPage,
          showTotal: (t) => `${formatCount(t)} lần`,
        }}
      />
    </Space>
  )
}

/** Nhật ký nhân vật: lọc loại. */
function Journal({ id }: { id: number }) {
  const [page, setPage] = useState(1)
  const [kind, setKind] = useState<string | undefined>()
  const labels = useHistoryLabels()
  const q = useQuery({
    queryKey: ['history', 'journal', id, page, kind],
    queryFn: () => AdminHistoryService.journal(id, page, { kind }, PAGE),
    placeholderData: keepPreviousData,
  })
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Select
        allowClear
        placeholder="Mọi việc"
        style={{ width: 220 }}
        value={kind}
        onChange={(v) => {
          setKind(v)
          setPage(1)
        }}
        options={(labels.data?.journalKinds ?? []).map((l) => ({ value: l.code, label: l.name }))}
      />
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được nhật ký')} />}
      <JournalTable
        rows={q.data?.items}
        loading={q.isFetching}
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

type View = 'battles' | 'items' | 'actions' | 'logins' | 'journal'

/** Tab "Lịch sử" của trang người chơi: trận đánh, nhận và mất đồ, đập / mở, đăng nhập, nhật ký (giữ GAME_LOG_DAYS ngày). */
export function HistoryTab({ id }: { id: number }) {
  const [view, setView] = useState<View>('battles')
  const [nonce, setNonce] = useState(0)
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
        <Segmented
          value={view}
          onChange={(v) => setView(v as View)}
          options={[
            { value: 'battles', label: 'Trận đánh' },
            { value: 'items', label: 'Nhận, mất đồ' },
            { value: 'actions', label: 'Đập, mở' },
            { value: 'logins', label: 'Đăng nhập' },
            { value: 'journal', label: 'Nhật ký' },
          ]}
        />
        <Space>
          <Typography.Text type="secondary">Ghi theo lô, dòng mới trễ chừng 1 giây</Typography.Text>
          <Button size="small" icon={<ReloadOutlined />} onClick={() => setNonce((n) => n + 1)}>
            Tải lại
          </Button>
        </Space>
      </Space>
      {view === 'battles' && <Battles key={nonce} id={id} />}
      {view === 'items' && <Items key={nonce} id={id} />}
      {view === 'actions' && <Actions key={nonce} id={id} />}
      {view === 'logins' && <Logins key={nonce} id={id} />}
      {view === 'journal' && <Journal key={nonce} id={id} />}
    </Space>
  )
}
