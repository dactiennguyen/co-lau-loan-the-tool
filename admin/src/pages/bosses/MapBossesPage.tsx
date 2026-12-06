import { useEffect, useMemo } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  Alert,
  App,
  Button,
  Card,
  InputNumber,
  Select,
  Space,
  Switch,
  Table,
  Tag,
  Tooltip,
  Typography,
  type TableColumnsType,
} from 'antd'
import { ThunderboltOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminEventsService } from '@/services/adminEvents.service'
import { LIVE_MS } from '@/hooks/useStatusQueries'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatDuration, formatTime } from '@/lib/format'
import { BRAND } from '@/theme'
import type { MapBossDef, MapBossLive, MapBossRow } from '@/types'
import { needTip } from '@/components/Guarded'
import { useCan } from '@/hooks/usePerms'

const STATUS_KEY = ['admin-map-bosses']
/** Số khu mỗi bản đồ (`zones::ZONES` của server). */
const ZONES = 100
const ZONE_OPTIONS = Array.from({ length: ZONES }, (_, z) => ({ value: z, label: `Khu ${z}` }))

/** `0, 1, 2, 5, 7, 8` → `0–2, 5, 7–8`. */
function zoneRanges(zones: number[]): string {
  const s = [...zones].sort((a, b) => a - b)
  const out: string[] = []
  for (let i = 0; i < s.length; ) {
    let j = i
    while (j + 1 < s.length && s[j + 1] === s[j] + 1) j++
    out.push(j > i ? `${s[i]}–${s[j]}` : `${s[i]}`)
    i = j + 1
  }
  return out.join(', ')
}

const same = (a?: MapBossDef, b?: MapBossDef) => JSON.stringify(a) === JSON.stringify(b)

/** Quá số khu này thì mỗi khu chỉ là một vạch mảnh không số (số khu xem khi rê chuột), để dòng bảng không cao. */
const COMPACT_ZONES = 6
/** Quá số khu này thì chỉ vẽ khu đang có con. */
const MAX_DRAWN_ZONES = 12

/** Một khu trong cột trạng thái: tô theo máu còn; viền cam khi có người đang đánh; nét đứt khi chưa có con. */
function ZoneCell({ zone, live, compact }: { zone: number; live?: MapBossLive; compact?: boolean }) {
  const pct = live ? Math.round((live.hp / Math.max(1, live.maxHp)) * 100) : 0
  const color = live && pct < 100 ? BRAND.warning : BRAND.success
  const tip = live
    ? `Khu ${zone}: ${formatCount(live.hp)} / ${formatCount(live.maxHp)} máu (${pct}%)${live.fighters ? `, ${live.fighters} người đang đánh` : ''}`
    : `Khu ${zone}: chưa có con`
  return (
    <Tooltip title={tip}>
      <span
        role="img"
        aria-label={tip}
        className="num"
        style={{
          display: 'inline-flex',
          alignItems: 'center',
          justifyContent: 'center',
          width: compact ? 10 : 28,
          height: compact ? 18 : 22,
          borderRadius: compact ? 2 : 4,
          fontSize: 11,
          color: live ? BRAND.text : BRAND.textMuted,
          border: live ? `1px solid ${live.fighters ? '#FB923C' : 'transparent'}` : `1px dashed ${BRAND.borderStrong}`,
          background: live
            ? compact
              ? `linear-gradient(to top, ${color}cc ${pct}%, ${BRAND.surfaceAlt} ${pct}%)`
              : `linear-gradient(to right, ${color}88 ${pct}%, ${BRAND.surfaceAlt} ${pct}%)`
            : 'transparent',
          boxShadow: live?.fighters ? '0 0 0 1px #FB923C inset' : undefined,
        }}
      >
        {compact ? null : zone}
      </span>
    </Tooltip>
  )
}

/** Cột trạng thái sống: mỗi khu một ô, số con đang đứng, lượt chờ ra. */
function LiveCell({ row }: { row?: MapBossRow }) {
  if (!row) return <Typography.Text type="secondary">—</Typography.Text>
  if (!row.enabled) return <Tag>Đang tắt</Tag>
  const wait = row.nextSpawn != null ? Math.max(0, (row.nextSpawn - Date.now()) / 1000) : null
  const byZone = new Map(row.live.map((l) => [l.zone, l]))
  // Khu có con nhưng không còn trong danh sách (vừa đổi khu, chờ nhịp đồng bộ) vẫn hiện.
  const zones = [...new Set([...row.zones, ...row.live.map((l) => l.zone)])].sort((a, b) => a - b)
  const fighters = row.live.reduce((n, l) => n + l.fighters, 0)
  // Nhiều khu (vd. 100 khu cho 1 con): chỉ vẽ khu đang có con, còn lại gói trong dòng "khu 0–99".
  const many = zones.length > MAX_DRAWN_ZONES
  const drawn = many ? zones.filter((z) => byZone.has(z)) : zones
  const compact = !many && zones.length > COMPACT_ZONES
  return (
    <Space orientation="vertical" size={4} style={{ width: 176 }}>
      <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: compact ? 2 : 3 }}>
        {drawn.map((z) => (
          <ZoneCell key={z} zone={z} live={byZone.get(z)} compact={compact} />
        ))}
        {(compact || many) && (
          <span className="num" style={{ marginLeft: drawn.length ? 4 : 0, fontSize: 11, color: BRAND.textMuted }}>
            {many ? `${drawn.length ? 'trong ' : ''}${zones.length} khu (${zoneRanges(zones)})` : `khu ${zoneRanges(zones)}`}
          </span>
        )}
      </div>
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        <span className="num">
          {row.live.length}/{row.wanted}
        </span>{' '}
        con{fighters ? ` · ${fighters} người đang đánh` : ''}
        {row.pending > 0 &&
          ` · ${row.pending} con chờ ra${wait != null ? ` sau ${formatDuration(wait)} (${formatTime(row.nextSpawn)})` : ''}`}
      </Typography.Text>
    </Space>
  )
}

export function MapBossesPage() {
  const canEdit = useCan('events.edit')
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const cfg = useConfigDraft<MapBossDef[]>('map_bosses')
  useLeaveGuard(cfg.dirty)
  const status = useQuery({ queryKey: STATUS_KEY, queryFn: AdminEventsService.mapBosses, refetchInterval: LIVE_MS })
  const byspawn = useMemo(() => new Map((status.data?.bosses ?? []).map((b) => [b.spawn, b])), [status.data])
  const defaults = useMemo(() => new Map((cfg.info?.default ?? []).map((b) => [b.spawn, b])), [cfg.info])
  const running = useMemo(() => new Map((cfg.info?.value ?? []).map((b) => [b.spawn, b])), [cfg.info])
  // Áp dụng (hay về mặc định, quay lại bản cũ) xong thì server đã đồng bộ boss: tải lại trạng thái ngay.
  const version = cfg.info?.version
  useEffect(() => {
    if (version != null) void queryClient.invalidateQueries({ queryKey: STATUS_KEY })
  }, [version, queryClient])
  const respawn = useMutation({
    mutationFn: AdminEventsService.respawnMapBoss,
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: STATUS_KEY })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })

  const set = (spawn: number, fn: (b: MapBossDef) => void) =>
    mutate(cfg, (d) => {
      const b = d.find((x) => x.spawn === spawn)
      if (b) fn(b)
    })

  function confirmRespawn(row: MapBossRow) {
    modal.confirm({
      title: `Cho ${row.name} ra ngay?`,
      content: `${row.pending} con đang chờ ở ${row.mapName} sẽ ra ngay ở khu còn trống; cả server nhận thông báo "BOSS ${row.name} đang ở …" như lúc tới giờ.`,
      okText: 'Ra ngay',
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          const r = await respawn.mutateAsync(row.spawn)
          message.success(r.zones.length ? `${row.name} đã ra ở khu ${r.zones.join(', ')}` : 'Không còn khu trống để ra')
        } catch (err) {
          message.error(errorMessage(err, 'Không cho ra được'))
        }
      },
    })
  }

  const columns: TableColumnsType<MapBossDef> = [
    {
      title: 'Boss',
      key: 'boss',
      fixed: 'left',
      render: (_, b) => {
        const row = byspawn.get(b.spawn)
        const changed = !same(b, running.get(b.spawn))
        const custom = !same(b, defaults.get(b.spawn))
        return (
          <div style={{ lineHeight: 1.3, minWidth: 170 }}>
            <div style={{ fontWeight: 600 }}>
              {row?.name ?? `Spawn ${b.spawn}`}{' '}
              {row && <Typography.Text type="secondary">cấp {row.level}</Typography.Text>}
            </div>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {row?.mapName ?? '—'} · spawn #{b.spawn}
            </Typography.Text>
            <div>
              {changed ? <Tag color="blue">nháp</Tag> : custom ? <Tag color="gold">đã sửa</Tag> : null}
            </div>
          </div>
        )
      },
    },
    {
      title: 'Bật',
      key: 'enabled',
      width: 70,
      render: (_, b) => (
        <Switch
          aria-label="Bật boss"
          checked={b.enabled}
          onChange={(v) => set(b.spawn, (x) => void (x.enabled = v))}
        />
      ),
    },
    {
      title: 'Khu xuất hiện',
      key: 'zones',
      width: 220,
      render: (_, b) => (
        <Space orientation="vertical" size={2} style={{ width: '100%' }}>
          <Select
            aria-label="Khu xuất hiện"
            mode="multiple"
            size="small"
            style={{ width: 210 }}
            maxTagCount={0}
            maxTagPlaceholder={() => (b.zones.length ? `khu ${zoneRanges(b.zones)} (${b.zones.length})` : '')}
            placeholder="Chọn khu"
            value={b.zones}
            options={ZONE_OPTIONS}
            status={b.zones.length ? undefined : 'error'}
            onChange={(v: number[]) =>
              set(b.spawn, (x) => {
                x.zones = [...v].sort((p, q) => p - q)
                if (x.count > x.zones.length) x.count = x.zones.length
              })
            }
          />
          {!b.zones.length ? (
            <Typography.Text type="danger" style={{ fontSize: 12 }}>
              Chọn ít nhất một khu
            </Typography.Text>
          ) : zoneRanges(b.zones) !== '0–9' ? (
            <Button
              type="link"
              size="small"
              style={{ padding: 0, height: 'auto', fontSize: 12 }}
              onClick={() => set(b.spawn, (x) => void (x.zones = Array.from({ length: 10 }, (_, z) => z)))}
            >
              Đặt lại khu 0–9
            </Button>
          ) : null}
        </Space>
      ),
    },
    {
      title: 'Số con',
      key: 'count',
      width: 96,
      render: (_, b) => (
        <Space orientation="vertical" size={2}>
          <InputNumber
            aria-label="Số con cùng lúc"
            size="small"
            min={0}
            max={b.zones.length}
            value={b.count}
            onChange={(v) => set(b.spawn, (x) => void (x.count = v ?? 0))}
            style={{ width: 72 }}
          />
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {b.count === 0 ? `mọi khu (${b.zones.length})` : `${b.count} cùng lúc`}
          </Typography.Text>
        </Space>
      ),
    },
    {
      title: 'Máu mỗi con',
      key: 'hp',
      width: 128,
      render: (_, b) => {
        const def = byspawn.get(b.spawn)?.defaultHp
        return (
          <Space orientation="vertical" size={2}>
            <InputNumber
              aria-label="Máu mỗi con"
              size="small"
              min={1}
              value={b.hp}
              placeholder={def != null ? formatCount(def) : 'của quái'}
              onChange={(v) => set(b.spawn, (x) => void (x.hp = v ?? null))}
              style={{ width: 112 }}
            />
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {b.hp == null ? 'theo quái' : def != null ? `quái: ${formatCount(def)}` : ''}
            </Typography.Text>
          </Space>
        )
      },
    },
    {
      title: 'Ra lại sau (giây)',
      key: 'respawn',
      width: 128,
      render: (_, b) => {
        const def = byspawn.get(b.spawn)?.defaultRespawnSecs
        const secs = b.respawn_secs ?? def
        return (
          <Space orientation="vertical" size={2}>
            <InputNumber
              aria-label="Giây từ lúc chết tới lúc ra lại"
              size="small"
              min={1}
              max={604_800}
              value={b.respawn_secs}
              placeholder={def != null ? `${def}` : 'của spawn'}
              onChange={(v) => set(b.spawn, (x) => void (x.respawn_secs = v ?? null))}
              style={{ width: 112 }}
            />
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {secs != null ? `${formatDuration(secs)}${b.respawn_secs == null ? ' (spawn)' : ''}` : ''}
            </Typography.Text>
          </Space>
        )
      },
    },
    {
      title: 'Đang đứng (theo khu)',
      key: 'live',
      render: (_, b) => <LiveCell row={byspawn.get(b.spawn)} />,
    },
    {
      title: '',
      key: 'act',
      width: 100,
      render: (_, b) => {
        const row = byspawn.get(b.spawn)
        const why = !canEdit
          ? needTip(false, 'events.edit')
          : !row
            ? ''
            : !row.enabled
              ? 'Boss đang tắt'
              : row.pending === 0
                ? 'Đủ con rồi, không con nào chờ'
                : ''
        return (
          <Tooltip title={why}>
            <Button
              size="small"
              icon={<ThunderboltOutlined />}
              disabled={!row || !!why}
              onClick={() => row && confirmRespawn(row)}
            >
              Ra ngay
            </Button>
          </Tooltip>
        )
      },
    },
  ]

  const rows = cfg.draft ?? []
  const alive = (status.data?.bosses ?? []).reduce((s, b) => s + b.live.length, 0)
  const fighting = (status.data?.bosses ?? []).reduce((s, b) => s + b.live.reduce((t, l) => t + l.fighters, 0), 0)

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Mỗi con đứng ở một khu, ai ở khu đó cũng đánh vào cùng một thanh máu; người kết liễu nhận thưởng. Sửa trong
          bảng rồi bấm Áp dụng: có hiệu lực ngay, không cần khởi động lại. Tắt thì các con đang đứng biến mất (người
          đang đánh thắng không thưởng).
        </Typography.Paragraph>
        <ConfigBar
          cfg={cfg}
          extra={
            <Typography.Text type="secondary" className="num">
              {rows.length} boss · {alive} con đang đứng · {fighting} người đang đánh
            </Typography.Text>
          }
        />
        {status.error && <Alert type="error" showIcon title={errorMessage(status.error, 'Không đọc được trạng thái boss bản đồ')} />}
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        <Table
          rowKey="spawn"
          size="small"
          columns={columns}
          dataSource={rows}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          rowClassName={(b) => (b.enabled ? '' : 'row-off')}
          locale={{ emptyText: 'world.toml chưa khai [[map_boss]] nào' }}
        />
      </Space>
    </Card>
  )
}
