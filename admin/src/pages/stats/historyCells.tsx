import type { ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Space, Table, Tag, Tooltip, Typography, type TableColumnsType, type TablePaginationConfig } from 'antd'
import { Link } from 'react-router-dom'
import { AdminHistoryService, SOURCE_LABELS } from '@/services/adminHistory.service'
import { formatCount, formatDuration, formatTime } from '@/lib/format'
import { ELEMENTS, QUALITY_COLORS, QUALITY_NAMES, itemName } from '@/lib/constants'
import { lookChanges, priceText } from '@/lib/profile'
import { TRIAL_ENDS } from '@/lib/trials'
import { BRAND } from '@/theme'
import { ElementTag } from '@/components/GameCells'
import type { ActionItem, ActionLog, ActionResult, JournalLog, LoginLog, LoginResult, TrialEnd } from '@/types'
import { plusText } from '@/lib/gems'

/** Mã và tên tiếng Việt của loại việc, kết quả, lý do (GET /history/labels; đổi theo server, giữ lâu). */
export function useHistoryLabels() {
  return useQuery({ queryKey: ['history', 'labels'], queryFn: AdminHistoryService.labels, staleTime: Infinity })
}

export const ACTION_RESULT_COLOR: Record<ActionResult, string> = {
  success: 'success',
  fail: 'warning',
  downgrade: 'error',
}

/** Pháp sư ghi món đang mặc bằng mã 200 + ô trang bị (game-server/docs/rules/smith.md#đồ-đang-mặc), không phải ô túi. */
const WORN_BASE = 200

const LOGIN_RESULT_COLOR: Record<LoginResult, string> = {
  ok: 'success',
  token: 'green',
  bad_token: 'warning',
  register: 'cyan',
  empty: 'default',
  wrong: 'warning',
  locked: 'error',
  unverified: 'warning',
  captcha: 'warning',
  too_many_fails: 'error',
  server_error: 'error',
  old_client: 'purple',
  bad_protocol: 'purple',
  app_blocked: 'error',
}

const time = (v: number) => <span className="num">{formatTime(v)}</span>

function Plus({ n }: { n: number }) {
  return n ? <span className="num">+{n}</span> : null
}

/** Danh sách món `[{item, name, qty, plus, quality}]` thành các thẻ nhỏ. */
export function ItemTags({ items, empty = '—' }: { items: ActionItem[]; empty?: ReactNode }) {
  if (!items.length) return <Typography.Text type="secondary">{empty}</Typography.Text>
  return (
    <Space size={4} wrap>
      {items.map((it, i) => (
        <Tag key={i} color={it.quality ? QUALITY_COLORS[it.quality] : undefined} style={{ marginInlineEnd: 0 }}>
          {itemName(it.item, it.name)}
          {plusText(it.item, it.plus)} ×{formatCount(it.qty)}
        </Tag>
      ))}
    </Space>
  )
}

/** Tiền đã trả: chỉ các loại khác 0. */
function Cost({ r }: { r: Pick<ActionLog, 'xu' | 'kim'> }) {
  const parts = [
    r.xu ? `${formatCount(r.xu)} Xu` : '',
    r.kim ? `${formatCount(r.kim)} Kim` : '',
  ].filter(Boolean)
  return parts.length ? (
    <span className="num" style={{ color: BRAND.error, whiteSpace: 'nowrap' }}>
      −{parts.join(' · ')}
    </span>
  ) : (
    <Typography.Text type="secondary">—</Typography.Text>
  )
}

function element(code: number) {
  return ELEMENTS[code] ? <ElementTag element={code} /> : null
}

/** Món làm: tên, cấp + trước → sau, hệ đổi, phẩm chất, ô túi. */
function Target({ r }: { r: ActionLog }) {
  const plusChanged = r.plusBefore !== r.plusAfter
  return (
    <Space size={6} wrap>
      <span>
        {r.item ? itemName(r.item, r.itemName) : <Typography.Text type="secondary">(không ra món)</Typography.Text>}
        {r.recipeName && <Typography.Text type="secondary"> · {r.recipeName}</Typography.Text>}
      </span>
      {(r.plusBefore > 0 || plusChanged) && (
        <span className="num" style={{ whiteSpace: 'nowrap' }}>
          <Plus n={r.plusBefore} />
          {plusChanged && (
            <>
              {r.plusBefore === 0 && '+0'} →{' '}
              <span style={{ color: r.plusAfter > r.plusBefore ? BRAND.success : BRAND.error, fontWeight: 600 }}>+{r.plusAfter}</span>
            </>
          )}
        </span>
      )}
      {r.elementBefore !== r.elementAfter && (
        <span>
          {element(r.elementBefore)}→{element(r.elementAfter)}
        </span>
      )}
      {r.quality > 0 && <Tag color={QUALITY_COLORS[r.quality]}>{QUALITY_NAMES[r.quality]}</Tag>}
      {r.slot != null && <Typography.Text type="secondary">{r.slot >= WORN_BASE ? 'đang mặc' : `ô ${r.slot}`}</Typography.Text>}
    </Space>
  )
}

/** Tỉ lệ đã dùng và số đã bốc (thành công khi số bốc nhỏ hơn tỉ lệ). */
function Rate({ r }: { r: ActionLog }) {
  if (r.rate == null) return <Typography.Text type="secondary">không bốc</Typography.Text>
  return (
    <Tooltip title={r.roll != null ? `Bốc ${r.roll}: thành công khi nhỏ hơn ${r.rate}` : 'Chắc chắn, không bốc'}>
      <span className="num" style={{ whiteSpace: 'nowrap' }}>
        {r.rate}%{r.roll != null && <Typography.Text type="secondary"> · bốc {r.roll}</Typography.Text>}
      </span>
    </Tooltip>
  )
}

export function characterLink(id: number, name: string) {
  return <Link to={`/players/${id}`}>{name || `#${id}`}</Link>
}

/** Bảng Lịch sử đập, mở (tab Lịch sử của người chơi và trang cả server). */
export function ActionsTable({
  rows,
  loading,
  pagination,
  showCharacter,
  empty,
  restoreCell,
}: {
  rows?: ActionLog[]
  loading: boolean
  pagination: TablePaginationConfig | false
  showCharacter?: boolean
  empty?: string
  /** Cột Hoàn (tab Lịch sử của người chơi): nút cho dòng không thành công, thẻ Đã hoàn. */
  restoreCell?: (r: ActionLog) => ReactNode
}) {
  const cols: TableColumnsType<ActionLog> = [
    { title: 'Lúc', dataIndex: 'at', width: 150, render: time },
    ...(showCharacter
      ? [{ title: 'Nhân vật', key: 'who', render: (_: unknown, r: ActionLog) => characterLink(r.characterId, r.characterName) }]
      : []),
    { title: 'Việc', dataIndex: 'kindName', width: 130, render: (v: string) => <Tag>{v}</Tag> },
    { title: 'Món', key: 'target', render: (_, r) => <Target r={r} /> },
    {
      title: 'Kết quả',
      dataIndex: 'result',
      width: 140,
      render: (_, r) => <Tag color={ACTION_RESULT_COLOR[r.result]}>{r.resultName}</Tag>,
    },
    { title: 'Tỉ lệ', key: 'rate', width: 120, render: (_, r) => <Rate r={r} /> },
    { title: 'Tiền', key: 'cost', width: 160, render: (_, r) => <Cost r={r} /> },
    { title: 'Đã tốn', key: 'materials', responsive: ['lg'], render: (_, r) => <ItemTags items={r.materials} /> },
    {
      title: 'Nhận được',
      key: 'received',
      render: (_, r) => <ItemTags items={r.received} empty={r.result === 'success' ? '—' : 'Không'} />,
    },
    ...(restoreCell
      ? [{ title: 'Hoàn', key: 'restore', width: 96, fixed: 'right' as const, render: (_: unknown, r: ActionLog) => restoreCell(r) }]
      : []),
  ]
  return (
    <Table
      rowKey="id"
      size="small"
      columns={cols}
      dataSource={rows}
      loading={loading}
      scroll={{ x: 'max-content' }}
      pagination={pagination}
      locale={{ emptyText: empty ?? 'Chưa có việc nào' }}
    />
  )
}

/** Bảng Lịch sử đăng nhập. */
export function LoginsTable({
  rows,
  loading,
  pagination,
  onIp,
  onUser,
  onDevice,
}: {
  rows?: LoginLog[]
  loading: boolean
  pagination: TablePaginationConfig | false
  /** Bấm IP / tên / máy: lọc theo đó (trang cả server). */
  onIp?: (ip: string) => void
  onUser?: (u: string) => void
  onDevice?: (id: string) => void
}) {
  const cols: TableColumnsType<LoginLog> = [
    { title: 'Lúc', dataIndex: 'at', width: 150, render: time },
    {
      title: 'Tài khoản',
      dataIndex: 'username',
      render: (v: string) =>
        !v ? (
          <Typography.Text type="secondary">(chưa đăng nhập)</Typography.Text>
        ) : onUser ? (
          <Typography.Link onClick={() => onUser(v)}>{v}</Typography.Link>
        ) : (
          v
        ),
    },
    {
      title: 'Kết quả',
      key: 'result',
      width: 170,
      render: (_, r) => (
        <Space size={4}>
          <Tag color={LOGIN_RESULT_COLOR[r.result]}>{r.resultName}</Tag>
          {r.channel === 'web' && <Tag>{r.channelName}</Tag>}
        </Space>
      ),
    },
    {
      title: 'IP',
      dataIndex: 'ip',
      width: 140,
      render: (v: string) =>
        onIp ? (
          <Typography.Link className="num" onClick={() => onIp(v)}>
            {v}
          </Typography.Link>
        ) : (
          <span className="num">{v}</span>
        ),
    },
    {
      title: 'Máy',
      key: 'device',
      width: 170,
      render: (_, r) => {
        const d = r.device
        if (!d) return <Typography.Text type="secondary">—</Typography.Text>
        const name = d.model || d.platformName
        return (
          <Tooltip
            title={
              <>
                {d.platformName}
                {d.os && <> · {d.os}</>}
                <br />
                Mã máy: {d.id ? <span className="num">{d.id}</span> : 'không rõ'}
              </>
            }
          >
            {onDevice && d.id ? <Typography.Link onClick={() => onDevice(d.id)}>{name}</Typography.Link> : <span>{name}</span>}
          </Tooltip>
        )
      },
    },
    {
      title: 'Giao thức',
      dataIndex: 'protocol',
      width: 90,
      align: 'right',
      responsive: ['lg'],
      render: (v: number | null) => (v == null ? '—' : <span className="num">{v}</span>),
    },
    {
      title: 'Nhân vật',
      key: 'char',
      render: (_, r) =>
        r.characterId != null ? (
          <Space size={0} orientation="vertical">
            {characterLink(r.characterId, r.characterName ?? '')}
            {r.enteredAt != null && <Typography.Text type="secondary">vào {formatTime(r.enteredAt)}</Typography.Text>}
          </Space>
        ) : (
          <Typography.Text type="secondary">—</Typography.Text>
        ),
    },
    {
      title: 'Thời lượng',
      key: 'dur',
      width: 120,
      render: (_, r) =>
        r.durationMs != null ? (
          <Tooltip title={`Ra lúc ${formatTime(r.endedAt)}`}>
            <span className="num">{formatDuration(r.durationMs / 1000)}</span>
          </Tooltip>
        ) : r.result === 'ok' || r.result === 'register' ? (
          r.channel === 'web' ? <Typography.Text type="secondary">—</Typography.Text> : <Tag color="processing">Đang chơi</Tag>
        ) : (
          <Typography.Text type="secondary">—</Typography.Text>
        ),
    },
    {
      title: 'Lý do ra',
      key: 'end',
      render: (_, r) =>
        r.endReasonName ? (
          <Space size={4} wrap>
            <Tag color={r.endReason === 'kicked' || r.endReason === 'refused' ? 'warning' : undefined}>{r.endReasonName}</Tag>
            {r.endNote && <Typography.Text type="secondary">{r.endNote}</Typography.Text>}
          </Space>
        ) : null,
    },
  ]
  return (
    <Table
      rowKey="id"
      size="small"
      columns={cols}
      dataSource={rows}
      loading={loading}
      scroll={{ x: 'max-content' }}
      pagination={pagination}
      locale={{ emptyText: 'Chưa có lần đăng nhập nào' }}
    />
  )
}

const STATS = ['Cường Lực', 'Thân Pháp', 'Nội Lực', 'Thể Lực']

function nums(v: unknown): number[] {
  return Array.isArray(v) ? v.map(Number) : []
}

/** `detail` của một dòng nhật ký thành câu đọc được. */
function journalText(r: JournalLog): ReactNode {
  const d = r.detail as Record<string, unknown>
  const n = (k: string) => Number(d[k] ?? 0)
  const quest = () => (
    <span>
      {String(d.questName ?? `Nhiệm vụ #${n('quest')}`)} <Typography.Text type="secondary">#{n('quest')}</Typography.Text>
    </span>
  )
  switch (r.kind) {
    case 'level':
      return (
        <span className="num">
          Cấp {n('from')} → <b style={{ color: n('to') > n('from') ? BRAND.success : BRAND.error }}>{n('to')}</b>
        </span>
      )
    case 'exp':
      return (
        <span className="num">
          <span style={{ color: n('exp') >= 0 ? BRAND.success : BRAND.error }}>
            {n('exp') > 0 ? '+' : ''}
            {formatCount(n('exp'))} EXP
          </span>{' '}
          <Typography.Text type="secondary">
            (sau đó cấp {n('level')}, {formatCount(n('expAfter'))} EXP)
          </Typography.Text>
        </span>
      )
    case 'points': {
      const added = nums(d.added)
      return (
        <span className="num">
          {added.map((v, i) => (v ? `${STATS[i]} +${v}` : '')).filter(Boolean).join(', ')}{' '}
          <Typography.Text type="secondary">· còn {n('left')} điểm</Typography.Text>
        </span>
      )
    }
    case 'points_reset': {
      const [b, a] = [nums(d.before), nums(d.after)]
      return (
        <span className="num">
          {b.map((v, i) => (v !== a[i] ? `${STATS[i]} ${v} → ${a[i]}` : '')).filter(Boolean).join(', ')}{' '}
          <Typography.Text type="secondary">· còn {n('left')} điểm</Typography.Text>
        </span>
      )
    }
    case 'skill':
      return (
        <span className="num">
          {String(d.skillName ?? `Kỹ năng #${n('skill')}`)} cấp {n('from')} → {n('to')}{' '}
          <Typography.Text type="secondary">· còn {n('left')} điểm</Typography.Text>
        </span>
      )
    case 'skill_reset': {
      const list = Array.isArray(d.skills) ? (d.skills as Record<string, unknown>[]) : []
      return (
        <span className="num">
          {list.map((s) => `${String(s.skillName ?? `#${s.skill}`)} ${s.from} → ${s.to}`).join(', ')}{' '}
          <Typography.Text type="secondary">· còn {n('left')} điểm</Typography.Text>
        </span>
      )
    }
    case 'move_reject': {
      const parts = (
        [
          ['speed', 'quá tốc'],
          ['physics', 'sai luật đi'],
          ['jump', 'nhảy quá lâu'],
          ['outside', 'ra ngoài bản đồ'],
        ] as const
      )
        .filter(([k]) => n(k) > 0)
        .map(([k, label]) => `${label} ${n(k)}`)
      if (n('lag') > 0) parts.push(`trong đó do lag ${n('lag')}`)
      if (n('clock') > 0) parts.push(`đồng hồ máy nhanh ×${(n('clockPercent') / 100).toFixed(1).replace('.', ',')}`)
      return (
        <span className="num">
          {n('count') > 0 ? `Bị chặn ${n('count')} bước ở` : 'Nghi tăng tốc ở'} {String(d.mapName ?? `M${d.map}`)}{' '}
          <Typography.Text type="secondary">· {parts.join(', ')}</Typography.Text>
        </span>
      )
    }
    case 'clan_war_fight': {
      const won = Boolean(d.won)
      // Lý do trận không tính điểm: [dòng người thắng, dòng người thua].
      const VOID_WHY: Record<string, [string, string]> = {
        same_foe: ['thắng người này quá số trận', 'đối thủ đã thắng mình quá số trận'],
        same_device: ['hai người cùng máy', 'hai người cùng máy'],
        early_exit: ['đối thủ bỏ chạy / treo máy sớm', 'bỏ chạy / treo máy sớm'],
      }
      const why = typeof d.void === 'string' ? (VOID_WHY[d.void]?.[won ? 0 : 1] ?? null) : null
      return (
        <span className="num">
          <b style={{ color: won ? BRAND.success : BRAND.error }}>{won ? 'Thắng' : 'Thua'}</b> {String(d.foeName ?? `#${n('foe')}`)}{' '}
          <Typography.Text type="secondary">
            · {why ? `${won ? 'không điểm' : 'đối thủ không điểm'} (${why})` : won ? `+${n('points')} điểm` : `đối thủ +${n('points')} điểm`} · chuỗi{' '}
            {n('streak')} · tuần {n('week')}
          </Typography.Text>
        </span>
      )
    }
    case 'clan_war_prize':
      return (
        <span className="num">
          Thư quà hạng {n('rank')} bảng {n('board') === 0 ? 'Sát Thương Boss' : 'Chiến PK'}{' '}
          <Typography.Text type="secondary">
            · {String(d.clanName ?? `#${n('clan')}`)} · tuần {n('week')}
          </Typography.Text>
        </span>
      )
    case 'trial': {
      const end = String(d.end) as TrialEnd
      return (
        <span className="num">
          Qua <b>{n('cleared')}</b>/{n('gates')} tầng{' '}
          <Typography.Text type="secondary">
            · {TRIAL_ENDS[end] ?? end} · cấp {n('level')} · Đỡ {n('guarded')}, đỡ một phần {n('partial')}, Phản {n('countered')}, trúng đòn {n('hit')}
            {n('replays') > 0 && ` · đánh lại ${n('replays')} tầng`}
            {n('kim') > 0 && ` · đánh tiếp ${n('kim')} Kim`}
          </Typography.Text>
        </span>
      )
    }
    case 'rename':
      return (
        <span className="num">
          {String(d.from)} → <b>{String(d.to)}</b> <Typography.Text type="secondary">· {priceText(n('price'), n('currency'))}</Typography.Text>
        </span>
      )
    case 'look': {
      const list = (v: unknown) => (Array.isArray(v) ? v.map(Number) : [])
      const changed = lookChanges(list(d.from), list(d.to))
      return (
        <span className="num">
          {changed.join(', ') || 'Ngoại hình'} <Typography.Text type="secondary">· {priceText(n('price'), n('currency'))}</Typography.Text>
        </span>
      )
    }
    default:
      return quest()
  }
}

const JOURNAL_COLOR: Partial<Record<JournalLog['kind'], string>> = {
  level: 'gold',
  exp: 'lime',
  quest_done: 'success',
  daily_done: 'success',
  quest_remove: 'warning',
  daily_cancel: 'warning',
  points_reset: 'orange',
  skill_reset: 'orange',
  move_reject: 'red',
  clan_war_fight: 'volcano',
  clan_war_prize: 'gold',
  rename: 'purple',
  look: 'magenta',
  trial: 'geekblue',
}

/** Bảng Nhật ký nhân vật. */
export function JournalTable({
  rows,
  loading,
  pagination,
}: {
  rows?: JournalLog[]
  loading: boolean
  pagination: TablePaginationConfig | false
}) {
  const cols: TableColumnsType<JournalLog> = [
    { title: 'Lúc', dataIndex: 'at', width: 150, render: time },
    {
      title: 'Việc',
      key: 'kind',
      width: 170,
      render: (_, r) => <Tag color={JOURNAL_COLOR[r.kind]}>{r.kindName}</Tag>,
    },
    { title: 'Chi tiết', key: 'detail', render: (_, r) => journalText(r) },
    {
      title: 'Nguồn',
      dataIndex: 'source',
      width: 130,
      render: (v: string) => <Tag color={v === 'admin' ? 'red' : undefined}>{SOURCE_LABELS[v] ?? v}</Tag>,
    },
  ]
  return (
    <Table
      rowKey="id"
      size="small"
      columns={cols}
      dataSource={rows}
      loading={loading}
      scroll={{ x: 'max-content' }}
      pagination={pagination}
      locale={{ emptyText: 'Chưa có việc nào' }}
    />
  )
}
