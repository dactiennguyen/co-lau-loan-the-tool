import { useEffect, useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  Alert,
  App,
  Button,
  Card,
  Drawer,
  InputNumber,
  Segmented,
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
import { useItemNames } from '@/components/config/ItemSelect'
import { PercentSlider } from '@/components/config/PercentSlider'
import { RoamPrizes, prizeParts } from './RoamPrizes'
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
/** Tên admin thấy của nhóm boss lang thang (`roam`), chủ game đặt 19/12. */
const ROAM_NAME = 'Yêu Ma Loạn Thế'
/** Số mặc định của nhóm này khi ô để trống (các hằng `ROAM_*` của crates/core/src/boss/map.rs). */
const ROAM_LOOT_MIN = 10_000
const ROAM_REMIND_SECS = 600
const ROAM_REMIND_MIN = 60
/** Đòn của từng cách đánh: khoá cấu hình riêng, nên đổi cách đánh không mang số của cách kia sang. */
const ROAM_FIGHTS = {
  turns: { blowKey: 'turn_blow_pct', killKey: 'turn_kill_pct', blow: [10, 15], kill: 3, note: 'mỗi lần boss ăn kiếm hay ra chưởng' },
  timed: { blowKey: 'blow_pct', killKey: 'kill_pct', blow: [30, 50], kill: 10, note: 'theo đồng hồ, số giây ở Luật trận' },
} as const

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
  // Boss lang thang đang mở bảng Phần quà (tên `roam`).
  const [prizesOf, setPrizesOf] = useState<string | null>(null)
  const prizeIds = (cfg.draft ?? []).flatMap((b) => [...(b.prizes ?? []).flatMap((p) => p.picks), ...(b.last_hit ?? [])].map((x) => x.item))
  const names = useItemNames(prizeIds)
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

  function confirmRespawn(row: MapBossRow, roam?: boolean) {
    modal.confirm({
      title: `Cho ${row.name} ra ngay?`,
      content: roam
        ? `${row.name} sẽ ra ngay ở một khu ngẫu nhiên của một bản đồ đang bật trong nhóm; cả server nhận thông báo "Yêu Ma loạn thế! ${row.name} đang tác oai tác quái tại …".`
        : `${row.pending} con đang chờ ở ${row.mapName} sẽ ra ngay ở khu còn trống; cả server nhận thông báo "BOSS ${row.name} đang ở …" như lúc tới giờ.`,
      okText: 'Ra ngay',
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          const r = await respawn.mutateAsync(row.spawn)
          // Boss lang thang có thể ra ở bản đồ khác của nhóm: server trả spawn nơi nó ra.
          const where = roam ? ` ${byspawn.get(r.spawn)?.mapName ?? ''}` : ''
          message.success(r.zones.length ? `${row.name} đã ra ở${where} khu ${r.zones.join(', ')}` : 'Không còn khu trống để ra')
        } catch (err) {
          message.error(errorMessage(err, 'Không cho ra được'))
        }
      },
    })
  }

  /** Tên, bản đồ và nhãn nháp / đã sửa của một dòng. */
  const draftTag = (b: MapBossDef) => {
    const changed = !same(b, running.get(b.spawn))
    const custom = !same(b, defaults.get(b.spawn))
    return changed ? <Tag color="blue">nháp</Tag> : custom ? <Tag color="gold">đã sửa</Tag> : null
  }

  const enabledColumn = (tip?: string): TableColumnsType<MapBossDef>[number] => ({
    title: tip ? <Tooltip title={tip}>Bật</Tooltip> : 'Bật',
    key: 'enabled',
    width: 70,
    render: (_, b) => (
      <Switch aria-label="Bật boss" checked={b.enabled} onChange={(v) => set(b.spawn, (x) => void (x.enabled = v))} />
    ),
  })

  /** `reset`: số khu của nút "Đặt lại khu 0–N" (boss thường 10, boss lang thang 100). */
  const zonesColumn = (reset: number): TableColumnsType<MapBossDef>[number] => ({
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
        ) : zoneRanges(b.zones) !== `0–${reset - 1}` ? (
          <Button
            type="link"
            size="small"
            style={{ padding: 0, height: 'auto', fontSize: 12 }}
            onClick={() => set(b.spawn, (x) => void (x.zones = Array.from({ length: reset }, (_, z) => z)))}
          >
            Đặt lại khu 0–{reset - 1}
          </Button>
        ) : null}
      </Space>
    ),
  })

  /** Ô máu; `apply` ghi số mới (boss lang thang: mọi bản đồ của con đó). */
  const hpCell = (b: MapBossDef, apply: (v: number | null) => void, note?: string) => {
    const def = byspawn.get(b.spawn)?.defaultHp
    return (
      <Space orientation="vertical" size={2}>
        <InputNumber
          aria-label="Máu mỗi con"
          size="small"
          min={1}
          value={b.hp}
          placeholder={def != null ? formatCount(def) : 'của quái'}
          onChange={(v) => apply(v ?? null)}
          style={{ width: 112 }}
        />
        <Typography.Text type={note ? 'warning' : 'secondary'} style={{ fontSize: 12 }}>
          {note ?? (b.hp == null ? 'theo quái' : def != null ? `quái: ${formatCount(def)}` : '')}
        </Typography.Text>
      </Space>
    )
  }

  const respawnCell = (b: MapBossDef, apply: (v: number | null) => void, note?: string) => {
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
          onChange={(v) => apply(v ?? null)}
          style={{ width: 112 }}
        />
        <Typography.Text type={note ? 'warning' : 'secondary'} style={{ fontSize: 12 }}>
          {note ?? (secs != null ? `${formatDuration(secs)}${b.respawn_secs == null ? ' (spawn)' : ''}` : '')}
        </Typography.Text>
      </Space>
    )
  }

  /** Nút Ra ngay; `row` là dòng trạng thái gửi lên server (boss lang thang: một bản đồ đang bật của con đó). */
  const respawnButton = (row?: MapBossRow, roam?: boolean) => {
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
        <Button size="small" icon={<ThunderboltOutlined />} disabled={!row || !!why} onClick={() => row && confirmRespawn(row, roam)}>
          Ra ngay
        </Button>
      </Tooltip>
    )
  }

  const columns: TableColumnsType<MapBossDef> = [
    {
      title: 'Boss',
      key: 'boss',
      fixed: 'left',
      render: (_, b) => {
        const row = byspawn.get(b.spawn)
        return (
          <div style={{ lineHeight: 1.3, minWidth: 170 }}>
            <div style={{ fontWeight: 600 }}>
              {row?.name ?? `Spawn ${b.spawn}`}{' '}
              {row && <Typography.Text type="secondary">cấp {row.level}</Typography.Text>}
            </div>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {row?.mapName ?? '—'} · spawn #{b.spawn}
            </Typography.Text>
            <div>{draftTag(b)}</div>
          </div>
        )
      },
    },
    enabledColumn(),
    zonesColumn(10),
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
      render: (_, b) => hpCell(b, (v) => set(b.spawn, (x) => void (x.hp = v))),
    },
    {
      title: 'Ra lại sau (giây)',
      key: 'respawn',
      width: 128,
      render: (_, b) => respawnCell(b, (v) => set(b.spawn, (x) => void (x.respawn_secs = v))),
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
      render: (_, b) => respawnButton(byspawn.get(b.spawn)),
    },
  ]

  // Boss lang thang: mỗi con một nhóm dòng (một dòng mỗi bản đồ), xếp liền nhau; máu, thời gian ra lại, trạng thái
  // và Ra ngay là của cả con nên gộp ô (rowSpan) trên dòng đầu nhóm.
  const rows = cfg.draft ?? []
  const plain = rows.filter((b) => !b.roam)
  const roamNames = [...new Set(rows.flatMap((b) => (b.roam ? [b.roam] : [])))]
  const groupOf = (name: string) => rows.filter((b) => b.roam === name)
  const roamRows = roamNames.flatMap(groupOf)
  const span = (b: MapBossDef) => {
    const g = groupOf(b.roam ?? '')
    return { rowSpan: g[0]?.spawn === b.spawn ? g.length : 0 }
  }
  const setGroup = (b: MapBossDef, fn: (x: MapBossDef) => void) =>
    mutate(cfg, (d) => d.filter((x) => x.roam === b.roam).forEach(fn))
  /** Ghi một ô riêng của boss lang thang; về mặc định thì bỏ hẳn khoá như server gửi (không thì nháp không bao giờ hết). */
  const setOpt = <K extends 'fight' | 'blow_pct' | 'kill_pct' | 'turn_blow_pct' | 'turn_kill_pct' | 'remind_secs' | 'loot_min'>(b: MapBossDef, key: K, v: MapBossDef[K] | null, def?: MapBossDef[K]) =>
    setGroup(b, (x) => {
      // Nhập đúng số mặc định cũng là để trống, không thành "đã sửa".
      if (v == null || v === def) delete x[key]
      else x[key] = v
    })
  /** Sửa phần quà trên bản đồ đầu nhóm rồi chép cho cả nhóm (các bản đồ luôn chung một bộ quà). */
  const setPrizes = (roam: string, fn: (p: NonNullable<MapBossDef['prizes']>) => void) =>
    mutate(cfg, (d) => {
      const g = d.filter((x) => x.roam === roam)
      if (!g.length) return
      const next = structuredClone(g[0].prizes ?? [])
      fn(next)
      g.forEach((x) => {
        if (next.length) x.prizes = structuredClone(next)
        else delete x.prizes
      })
    })
  /** Quà kết liễu, chép cho cả nhóm như phần quà; bỏ hết món thì bỏ khoá. */
  const setLastHit = (roam: string, fn: (p: NonNullable<MapBossDef['last_hit']>) => void) =>
    mutate(cfg, (d) => {
      const g = d.filter((x) => x.roam === roam)
      if (!g.length) return
      const next = structuredClone(g[0].last_hit ?? [])
      fn(next)
      g.forEach((x) => {
        if (next.length) x.last_hit = structuredClone(next)
        else delete x.last_hit
      })
    })
  const prizeBoss = prizesOf == null ? undefined : groupOf(prizesOf)[0]
  /** Câu cảnh báo khi các bản đồ của một con đang để số khác nhau (sửa ô gộp là đặt chung cho cả nhóm). */
  const mixed = (b: MapBossDef, pick: (x: MapBossDef) => unknown) =>
    new Set(groupOf(b.roam ?? '').map((x) => JSON.stringify(pick(x) ?? null))).size > 1
      ? 'các bản đồ đang khác nhau'
      : undefined

  /** Ô số của cả con boss lang thang; để trống là số mặc định (`placeholder`). */
  const numInput = (
    label: string,
    value: number | null | undefined,
    placeholder: number,
    min: number,
    max: number,
    apply: (v: number | null) => void,
    width = 72,
  ) => (
    <InputNumber
      aria-label={label}
      size="small"
      min={min}
      max={max}
      value={value ?? null}
      placeholder={formatCount(placeholder)}
      onChange={(v) => apply(v ?? null)}
      style={{ width }}
    />
  )
  const note = (text?: string, warn?: boolean) => (
    <Typography.Text type={warn ? 'warning' : 'secondary'} style={{ fontSize: 12 }}>
      {text}
    </Typography.Text>
  )

  const roamColumns: TableColumnsType<MapBossDef> = [
    {
      title: 'Boss',
      key: 'boss',
      fixed: 'left',
      onCell: span,
      render: (_, b) => {
        const g = groupOf(b.roam ?? '')
        const row = byspawn.get(b.spawn)
        const live = g.flatMap((x) => (byspawn.get(x.spawn)?.live ?? []).map((l) => ({ l, row: byspawn.get(x.spawn) })))
        const next = g.map((x) => byspawn.get(x.spawn)?.nextSpawn).find((t) => t != null)
        const wait = next != null ? Math.max(0, (next - Date.now()) / 1000) : null
        const on = g.some((x) => x.enabled)
        return (
          <div style={{ lineHeight: 1.4, minWidth: 190 }}>
            <div style={{ fontWeight: 600 }}>
              {row?.name ?? b.roam}{' '}
              {row && <Typography.Text type="secondary">cấp {row.level}</Typography.Text>}
            </div>
            <Tag color="purple" style={{ marginTop: 2 }}>
              {ROAM_NAME} · {g.length} bản đồ
            </Tag>
            <div style={{ fontSize: 12, marginTop: 2 }}>
              {!on ? (
                <Tag>Đang tắt</Tag>
              ) : live.length ? (
                live.map(({ l, row: r }) => (
                  <Typography.Text key={`${r?.spawn}-${l.zone}`} style={{ fontSize: 12 }}>
                    Đang ở {r?.mapName} khu {l.zone}:{' '}
                    <span className="num">
                      {formatCount(l.hp)} / {formatCount(l.maxHp)}
                    </span>{' '}
                    máu{l.fighters ? ` · ${l.fighters} người đang đánh` : ''}
                  </Typography.Text>
                ))
              ) : (
                <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                  Chưa ra{wait != null ? ` · ra sau ${formatDuration(wait)} (${formatTime(next)})` : ''}
                </Typography.Text>
              )}
            </div>
          </div>
        )
      },
    },
    {
      title: 'Bản đồ',
      key: 'map',
      render: (_, b) => {
        const row = byspawn.get(b.spawn)
        return (
          <div style={{ lineHeight: 1.3, minWidth: 120 }}>
            <div>{row?.mapName ?? '—'}</div>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              spawn #{b.spawn} {draftTag(b)}
            </Typography.Text>
          </div>
        )
      },
    },
    enabledColumn('Tắt: con boss không ra ở bản đồ này nữa'),
    zonesColumn(ZONES),
    {
      title: 'Máu',
      key: 'hp',
      width: 128,
      onCell: span,
      render: (_, b) =>
        hpCell(b, (v) => setGroup(b, (x) => void (x.hp = v)), mixed(b, (x) => x.hp)),
    },
    {
      title: 'Ra lại sau (giây)',
      key: 'respawn',
      width: 128,
      onCell: span,
      render: (_, b) =>
        respawnCell(b, (v) => setGroup(b, (x) => void (x.respawn_secs = v)), mixed(b, (x) => x.respawn_secs)),
    },
    {
      title: <Tooltip title="Boss còn sống thì cứ chừng này báo lại cả server một lần; 0 là không nhắc">Nhắc lại mỗi (giây)</Tooltip>,
      key: 'remind',
      width: 128,
      onCell: span,
      render: (_, b) => {
        const secs = b.remind_secs ?? ROAM_REMIND_SECS
        // Server từ chối 1–59 giây (`ROAM_REMIND_RANGE`): báo ngay ở đây.
        const warn = secs > 0 && secs < ROAM_REMIND_MIN ? `ít nhất ${ROAM_REMIND_MIN} giây, hay 0` : mixed(b, (x) => x.remind_secs)
        return (
          <Space orientation="vertical" size={2}>
            {numInput('Giây giữa hai lần nhắc', b.remind_secs, ROAM_REMIND_SECS, 0, 86_400, (v) =>
              setOpt(b, 'remind_secs', v, ROAM_REMIND_SECS),
            112)}
            {note(warn ?? (secs ? formatDuration(secs) : 'không nhắc'), !!warn)}
          </Space>
        )
      },
    },
    {
      title: 'Cách đánh, đòn (% máu người chơi)',
      key: 'blow',
      width: 300,
      onCell: span,
      render: (_, b) => {
        const fight = b.fight ?? 'turns'
        const f = ROAM_FIGHTS[fight]
        const blow = b[f.blowKey]
        const [lo, hi] = blow ?? [null, null]
        const [a, z] = blow ?? f.blow
        const setBlow = (i: 0 | 1, v: number | null) => {
          const next: [number, number] = [a, z]
          next[i] = v ?? f.blow[i]
          setOpt(b, f.blowKey, next[0] === f.blow[0] && next[1] === f.blow[1] ? null : next)
        }
        // Server từ chối ít > nhiều (`map_problems`): báo ngay ở đây.
        const warn = a > z ? 'đòn ít nhất lớn hơn nhiều nhất' : mixed(b, (x) => [x.fight ?? 'turns', x[f.blowKey], x[f.killKey]])
        return (
          <Space orientation="vertical" size={2}>
            <Segmented
              aria-label="Cách đánh"
              size="small"
              value={fight}
              options={[
                { value: 'turns', label: 'Theo lượt' },
                { value: 'timed', label: 'Tính giờ' },
              ]}
              onChange={(v) => setOpt(b, 'fight', v as 'turns' | 'timed', 'turns')}
            />
            <Space size={4}>
              {numInput('Đòn ít nhất, % máu tối đa', lo, f.blow[0], 1, 100, (v) => setBlow(0, v), 64)}–
              {numInput('Đòn nhiều nhất, % máu tối đa', hi, f.blow[1], 1, 100, (v) => setBlow(1, v), 64)}%
            </Space>
            <Space size={4}>
              Đấm chết
              <PercentSlider
                label="% đòn đấm chết luôn"
                value={(b[f.killKey] ?? f.kill) / 100}
                digits={0}
                width={90}
                onChange={(v) => setOpt(b, f.killKey, Math.round(v * 100), f.kill)}
              />
            </Space>
            {note(warn ?? f.note, !!warn)}
          </Space>
        )
      },
    },
    {
      title: 'Chia quà khi chết',
      key: 'loot',
      width: 210,
      onCell: span,
      render: (_, b) => {
        const warn = mixed(b, (x) => [x.loot_min, x.prizes ?? [], x.last_hit ?? []])
        const prizes = b.prizes ?? []
        return (
          <Space orientation="vertical" size={2}>
            <Space size={4}>
              Từ
              {numInput('Sát thương tối thiểu', b.loot_min, 10_000, 1, 1e12, (v) =>
                setOpt(b, 'loot_min', v, ROAM_LOOT_MIN),
              104)}
              sát thương
            </Space>
            <Button size="small" onClick={() => setPrizesOf(b.roam ?? null)}>
              {prizes.length ? `Phần quà: ${prizes.length} loại · ${formatCount(prizeParts(prizes))} phần` : 'Đặt phần quà'}
            </Button>
            {note(warn ?? (prizes.length ? 'mỗi người tối đa một phần' : 'chưa có quà: không ai được gì'), !!warn || !prizes.length)}
            {!!b.last_hit?.length && note(`kết liễu: ${b.last_hit.length} món bốc một`, false)}
          </Space>
        )
      },
    },
    {
      title: '',
      key: 'act',
      width: 100,
      onCell: span,
      render: (_, b) => {
        const g = groupOf(b.roam ?? '')
        const row = g.map((x) => byspawn.get(x.spawn)).find((r) => r?.enabled) ?? byspawn.get(b.spawn)
        return respawnButton(row, true)
      },
    },
  ]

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
              {plain.length} boss bản đồ · {roamNames.length} {ROAM_NAME} · {alive} con đang đứng · {fighting} người đang đánh
            </Typography.Text>
          }
        />
        {status.error && <Alert type="error" showIcon title={errorMessage(status.error, 'Không đọc được trạng thái boss bản đồ')} />}
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        <Table
          rowKey="spawn"
          size="small"
          columns={columns}
          dataSource={plain}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          rowClassName={(b) => (b.enabled ? '' : 'row-off')}
          locale={{ emptyText: 'world.toml chưa khai [[map_boss]] nào' }}
        />
        {roamRows.length > 0 && (
          <>
            <Typography.Title level={5} style={{ margin: '8px 0 0' }}>
              {ROAM_NAME}
            </Typography.Title>
            <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
              Cả server chỉ có một con mỗi loại, ra ở một khu ngẫu nhiên của một bản đồ trong nhóm; bị hạ thì sau thời gian
              ra lại con mới ra ở bản đồ khác. Chọn đánh Theo lượt (như boss bản đồ) hay Tính giờ (như Bạch Hổ); mỗi cách có
              số đòn riêng, đổi thì áp dụng từ trận kế tiếp. Cách nào boss cũng đánh theo % máu của người chơi, thua thì hồi
              đầy máu và vào lại ngay, trận không cho EXP, Xu, đồ rơi. Boss chết thì mỗi người gây đủ sát thương
              được một phần quà đặt ở đây (đông hơn số phần thì bốc người, ai đánh nhiều dễ trúng hơn), trong phần quà bốc
              một món theo %; quà gửi qua thư. Máu, ra lại, nhắc lại, cách đánh và phần quà đặt chung cho cả con; khu và bật/tắt theo từng
              bản đồ. Chỉ số ở Quái &amp; đồ rơi.
            </Typography.Paragraph>
            <Table
              rowKey="spawn"
              size="small"
              bordered
              columns={roamColumns}
              dataSource={roamRows}
              loading={cfg.query.isLoading}
              pagination={false}
              scroll={{ x: 'max-content' }}
              rowClassName={(b) => (b.enabled ? '' : 'row-off')}
            />
          </>
        )}
      </Space>
      <Drawer
        open={prizeBoss != null}
        onClose={() => setPrizesOf(null)}
        title={`Phần quà: ${prizesOf ?? ''}`}
        size={860}
        destroyOnHidden
      >
        {prizeBoss && prizesOf != null && (
          <RoamPrizes
            prizes={prizeBoss.prizes ?? []}
            lastHit={prizeBoss.last_hit ?? []}
            names={names}
            set={(fn) => setPrizes(prizesOf, fn)}
            setLastHit={(fn) => setLastHit(prizesOf, fn)}
          />
        )}
      </Drawer>
    </Card>
  )
}
