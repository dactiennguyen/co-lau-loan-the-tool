import { Alert, Card, InputNumber, Space, Switch, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { Link } from 'react-router-dom'
import { ConfigBar } from '@/components/config/ConfigBar'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatDuration, formatTime } from '@/lib/format'
import { ROAM_NAME, isPlain, zoneRanges } from '@/lib/mapBoss'
import { BRAND } from '@/theme'
import type { MapBossDef, MapBossLive, MapBossRow } from '@/types'
import { OptionalInt, PartReset, RESPAWN_MAX_SECS, RespawnButton, StateTag, ZoneSelect } from './MapBossParts'
import { useMapBosses } from './useMapBosses'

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

/** Tab "Boss bản đồ": các `[[map_boss]]` thường của khoá `map_bosses`; Yêu Ma Loạn Thế (`roam`) ở `RoamBossesPage`. */
export function MapBossesPage() {
  const { cfg, status, bySpawn, set, stateOf } = useMapBosses()
  const rows = (cfg.draft ?? []).filter(isPlain)

  const columns: TableColumnsType<MapBossDef> = [
    {
      title: 'Boss',
      key: 'boss',
      fixed: 'left',
      render: (_, b) => {
        const row = bySpawn.get(b.spawn)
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
              <StateTag state={stateOf(b)} />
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
        <Switch aria-label="Bật boss" checked={b.enabled} onChange={(v) => set(b.spawn, (x) => void (x.enabled = v))} />
      ),
    },
    {
      title: 'Khu xuất hiện',
      key: 'zones',
      width: 220,
      render: (_, b) => (
        <ZoneSelect
          boss={b}
          reset={10}
          onChange={(zones) =>
            set(b.spawn, (x) => {
              x.zones = zones
              if (x.count > zones.length) x.count = zones.length
            })
          }
        />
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
        const def = bySpawn.get(b.spawn)?.defaultHp
        return (
          <Space orientation="vertical" size={2}>
            <OptionalInt
              label="Máu mỗi con"
              min={1}
              value={b.hp}
              placeholder={def ?? 'của quái'}
              onChange={(v) => set(b.spawn, (x) => void (x.hp = v))}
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
        const def = bySpawn.get(b.spawn)?.defaultRespawnSecs
        const secs = b.respawn_secs ?? def
        return (
          <Space orientation="vertical" size={2}>
            <OptionalInt
              label="Giây từ lúc chết tới lúc ra lại"
              min={1}
              max={RESPAWN_MAX_SECS}
              value={b.respawn_secs}
              placeholder={def ?? 'của spawn'}
              onChange={(v) => set(b.spawn, (x) => void (x.respawn_secs = v))}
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
      render: (_, b) => <LiveCell row={bySpawn.get(b.spawn)} />,
    },
    {
      title: '',
      key: 'act',
      width: 100,
      render: (_, b) => <RespawnButton row={bySpawn.get(b.spawn)} bySpawn={bySpawn} />,
    },
  ]

  const live = rows.flatMap((b) => bySpawn.get(b.spawn)?.live ?? [])
  const fighting = live.reduce((t, l) => t + l.fighters, 0)

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Mỗi con đứng ở một khu, ai ở khu đó cũng đánh vào cùng một thanh máu; người kết liễu nhận thưởng. Sửa trong
          bảng rồi bấm Áp dụng: có hiệu lực ngay, không cần khởi động lại. Tắt thì các con đang đứng biến mất (người
          đang đánh thắng không thưởng). Chằn Tinh, Hà Bá Tướng ở tab <Link to="/bosses/roam">{ROAM_NAME}</Link>; hai tab
          lưu chung một mục nên Lịch sử › Quay lại trả cả hai.
        </Typography.Paragraph>
        <ConfigBar
          cfg={cfg}
          partReset={<PartReset cfg={cfg} mine={isPlain} name="boss bản đồ" />}
          extra={
            <Typography.Text type="secondary" className="num">
              {rows.length} boss bản đồ · {live.length} con đang đứng · {fighting} người đang đánh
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
