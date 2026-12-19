import type { ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Alert, Card, Empty, Progress, Segmented, Space, Spin, Switch, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { useItemNames } from '@/components/config/ItemSelect'
import { PercentSlider } from '@/components/config/PercentSlider'
import { Hint } from '@/components/config/fields'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatDuration, formatTime } from '@/lib/format'
import { ROAM_NAME, isRoam } from '@/lib/mapBoss'
import { mutate } from '@/pages/drops/BandsEditor'
import { BRAND } from '@/theme'
import type { MapBossDef, RoamPick, RoamPrize } from '@/types'
import { OptionalInt, PartReset, RESPAWN_MAX_SECS, RespawnButton, StateTag, ZONES, ZoneSelect } from './MapBossParts'
import { RoamPrizes } from './RoamPrizes'
import { useMapBosses } from './useMapBosses'

/** Số mặc định khi ô để trống (các hằng `ROAM_*` của crates/core/src/boss/map.rs). */
const LOOT_MIN = 10_000
const REMIND_SECS = 600
const REMIND_MIN = 60
const REMIND_MAX = 86_400
/** Đòn của từng cách đánh: khoá cấu hình riêng, nên đổi cách đánh không mang số của cách kia sang. */
const FIGHTS = {
  turns: { blowKey: 'turn_blow_pct', killKey: 'turn_kill_pct', blow: [10, 15], kill: 3, note: 'Hai bên thay nhau đi như boss bản đồ. Boss trừ máu mỗi lần nó ăn kiếm hay ra chưởng.' },
  timed: { blowKey: 'blow_pct', killKey: 'kill_pct', blow: [30, 50], kill: 10, note: 'Như Bạch Hổ: boss đánh theo đồng hồ, số giây đặt ở Luật trận.' },
} as const

type RoamKey = 'fight' | 'blow_pct' | 'kill_pct' | 'turn_blow_pct' | 'turn_kill_pct' | 'remind_secs' | 'loot_min'

/** Một ô cấu hình: nhãn bên trái, ô nhập và chú thích bên phải. */
function Field({ label, hint, warn, children }: { label: string; hint?: ReactNode; warn?: string; children: ReactNode }) {
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '104px minmax(0, 1fr)', gap: 12, alignItems: 'start' }}>
      <span style={{ color: BRAND.textSoft, lineHeight: '24px' }}>{label}</span>
      <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-start', gap: 2, minWidth: 0 }}>
        {children}
        {warn ? (
          <Typography.Text type="warning" style={{ fontSize: 12 }}>
            {warn}
          </Typography.Text>
        ) : (
          hint && <Hint>{hint}</Hint>
        )}
      </div>
    </div>
  )
}

/**
 * Tab "Yêu Ma Loạn Thế": các boss lang thang của khoá `map_bosses`, mỗi lần xem một con (`?boss=`). Các bản đồ cùng
 * `roam` là một con, nên mọi ô trừ bật/tắt và khu đều ghi cho cả nhóm.
 */
export function RoamBossesPage() {
  const bosses = useMapBosses()
  const { cfg, status, bySpawn, stateOf } = bosses
  const [sp, setSp] = useSearchParams()
  const rows = (cfg.draft ?? []).filter(isRoam)
  const roams = [...new Set(rows.flatMap((b) => b.roam ?? []))]
  const picked = sp.get('boss')
  const roam = picked && roams.includes(picked) ? picked : roams[0]
  const groupOf = (name: string) => rows.filter((b) => b.roam === name)

  /** Tên quái đang chạy (đổi được ở Quái); `roam` chỉ là mã nhóm trong world.toml, không đổi theo. */
  const nameOf = (name: string) => groupOf(name).flatMap((b) => bySpawn.get(b.spawn)?.name ?? [])[0] ?? name

  /** Tình trạng một con: đang đứng ở đâu, hay bao giờ ra. */
  const liveOf = (name: string) => {
    const g = groupOf(name).flatMap((b) => bySpawn.get(b.spawn) ?? [])
    const row = g.find((r) => r.live.length)
    return { on: g.some((r) => r.enabled), row, live: row?.live[0], next: g.find((r) => r.nextSpawn != null)?.nextSpawn ?? null }
  }
  const brief = (name: string) => {
    const { on, row, live } = liveOf(name)
    return !on ? 'đang tắt' : live ? `đang ở ${row?.mapName} khu ${live.zone}` : 'chờ ra'
  }

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card>
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
            Mỗi loại cả server chỉ có một con, ra ở một khu ngẫu nhiên của một bản đồ đang bật; bị hạ thì lần sau ra ở bản
            đồ khác. Trận không cho EXP, Xu, đồ rơi: quà chia qua thư khi boss chết. Cấp, hệ của boss ở{' '}
            <Link to="/mobs">Quái &amp; đồ rơi</Link>. Lưu chung một mục với <Link to="/bosses/map">Boss bản đồ</Link> nên
            Lịch sử › Quay lại trả cả hai.
          </Typography.Paragraph>
          <ConfigBar cfg={cfg} partReset={<PartReset cfg={cfg} mine={isRoam} name={ROAM_NAME} keepPrizes />} />
          {status.error && <Alert type="error" showIcon title={errorMessage(status.error, 'Không đọc được trạng thái boss')} />}
          {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
          {cfg.query.isLoading && <Spin />}
          {cfg.draft && !roam && (
            <Empty
              description={
                cfg.info?.default.some(isRoam)
                  ? `Bản sửa đã lưu chưa có boss ${ROAM_NAME} nên chúng không ra. Bấm Về mặc định rồi Áp dụng để thêm vào.`
                  : `world.toml chưa khai boss ${ROAM_NAME} nào`
              }
            />
          )}
          {roam && (
            <Segmented
              aria-label="Chọn boss"
              value={roam}
              onChange={(v) => setSp({ boss: v }, { replace: true })}
              options={roams.map((name) => ({
                value: name,
                label: (
                  <div style={{ padding: '6px 8px', lineHeight: 1.35, textAlign: 'left' }}>
                    <div style={{ fontWeight: 600, fontSize: 15 }}>
                      {nameOf(name)} {groupOf(name).some((b) => stateOf(b) === 'draft') && <Tag color="blue">nháp</Tag>}
                    </div>
                    <div style={{ fontSize: 12, color: BRAND.textMuted, whiteSpace: 'normal' }}>{brief(name)}</div>
                  </div>
                ),
              }))}
            />
          )}
        </Space>
      </Card>
      {roam && <RoamBoss key={roam} roam={roam} group={groupOf(roam)} bosses={bosses} live={liveOf(roam)} />}
    </Space>
  )
}

/** Mọi ô của một con: tình trạng, xuất hiện, cách đánh, bản đồ, phần thưởng. */
function RoamBoss({
  roam,
  group,
  bosses: { cfg, bySpawn, set, stateOf },
  live: { on, row: at, live, next },
}: {
  roam: string
  group: MapBossDef[]
  bosses: ReturnType<typeof useMapBosses>
  live: { on: boolean; row?: { mapName: string }; live?: { zone: number; hp: number; maxHp: number; fighters: number }; next: number | null }
}) {
  const b = group[0]
  const info = bySpawn.get(b.spawn)
  const prizes = b.prizes ?? []
  const lastHit = b.last_hit ?? []
  const names = useItemNames([...prizes.flatMap((p) => p.picks), ...lastHit].map((x) => x.item))

  const setGroup = (fn: (x: MapBossDef) => void) => mutate(cfg, (d) => d.filter((x) => x.roam === roam).forEach(fn))
  /** Về đúng số mặc định (hay để trống) thì bỏ hẳn khoá như server gửi, không thì nháp không bao giờ hết. */
  const setOpt = <K extends RoamKey>(key: K, v: MapBossDef[K] | null, def?: MapBossDef[K]) =>
    setGroup((x) => {
      if (v == null || v === def) delete x[key]
      else x[key] = v
    })
  /** Sửa danh sách quà trên bản đồ đầu nhóm rồi chép cho cả nhóm (các bản đồ luôn chung một bộ quà); rỗng thì bỏ khoá. */
  const setList = <K extends 'prizes' | 'last_hit'>(key: K, fn: (p: NonNullable<MapBossDef[K]>) => void) =>
    mutate(cfg, (d) => {
      const g = d.filter((x) => x.roam === roam)
      const list = structuredClone(g[0]?.[key] ?? []) as NonNullable<MapBossDef[K]>
      fn(list)
      g.forEach((x) => {
        if (list.length) x[key] = structuredClone(list)
        else delete x[key]
      })
    })
  /** Câu cảnh báo khi các bản đồ đang để số khác nhau: sửa ô là đặt chung cho cả nhóm. */
  const mixed = (pick: (x: MapBossDef) => unknown) =>
    new Set(group.map((x) => JSON.stringify(pick(x) ?? null))).size > 1 ? 'Các bản đồ đang khác nhau; sửa là đặt chung' : undefined

  const respawn = b.respawn_secs ?? info?.defaultRespawnSecs
  const remind = b.remind_secs ?? REMIND_SECS
  const fight = b.fight ?? 'turns'
  const f = FIGHTS[fight]
  const blow = b[f.blowKey]
  const [lo, hi] = blow ?? f.blow
  const setBlow = (i: 0 | 1, v: number | null) => {
    const to: [number, number] = [lo, hi]
    to[i] = v ?? f.blow[i]
    setOpt(f.blowKey, to[0] === f.blow[0] && to[1] === f.blow[1] ? null : to)
  }
  const wait = next != null ? Math.max(0, (next - Date.now()) / 1000) : null

  const maps: TableColumnsType<MapBossDef> = [
    {
      title: 'Bản đồ',
      key: 'map',
      render: (_, x) => (
        <div style={{ lineHeight: 1.3 }}>
          {bySpawn.get(x.spawn)?.mapName ?? '—'} <StateTag state={stateOf(x)} />
          <div>
            <Hint>spawn #{x.spawn}</Hint>
          </div>
        </div>
      ),
    },
    {
      title: 'Bật',
      key: 'enabled',
      width: 70,
      render: (_, x) => (
        <Switch
          aria-label={`Ra ở ${bySpawn.get(x.spawn)?.mapName ?? x.spawn}`}
          checked={x.enabled}
          onChange={(v) => set(x.spawn, (d) => void (d.enabled = v))}
        />
      ),
    },
    {
      title: 'Khu ra được',
      key: 'zones',
      width: 220,
      render: (_, x) => <ZoneSelect boss={x} reset={ZONES} onChange={(zones) => set(x.spawn, (d) => void (d.zones = zones))} />,
    },
  ]

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card size="small">
        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: '8px 20px' }}>
          <span style={{ fontSize: 16, fontWeight: 600 }}>
            {info?.name ?? roam} {info && <Typography.Text type="secondary">cấp {info.level}</Typography.Text>}
          </span>
          {!on ? (
            <Tag>Đang tắt ở mọi bản đồ</Tag>
          ) : live ? (
            <div style={{ flex: '1 1 260px' }}>
              <div>
                Đang ở {at?.mapName} khu {live.zone}:{' '}
                <span className="num">
                  {formatCount(live.hp)} / {formatCount(live.maxHp)}
                </span>{' '}
                máu · {live.fighters} người đang đánh
              </div>
              <Progress percent={Math.round((live.hp / Math.max(1, live.maxHp)) * 100)} size="small" strokeColor={BRAND.warning} status="normal" />
            </div>
          ) : (
            <Typography.Text type="secondary" style={{ flex: '1 1 260px' }}>
              Chưa ra{wait != null ? ` · ra sau ${formatDuration(wait)} (${formatTime(next)})` : ''}
            </Typography.Text>
          )}
          <RespawnButton row={group.map((x) => bySpawn.get(x.spawn)).find((r) => r?.enabled) ?? info} roam bySpawn={bySpawn} />
        </div>
      </Card>

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 360px), 1fr))', gap: 12, alignItems: 'start' }}>
        <Card size="small" title="Xuất hiện">
          <Space orientation="vertical" size={12} style={{ width: '100%' }}>
            <Field label="Máu" hint={info && `Để trống: ${formatCount(info.defaultHp)} (máu của quái)`} warn={mixed((x) => x.hp)}>
              <OptionalInt label="Máu" width={150} min={1} value={b.hp} placeholder={info?.defaultHp ?? 'của quái'} onChange={(v) => setGroup((x) => void (x.hp = v))} />
            </Field>
            <Field
              label="Ra lại sau"
              hint={respawn != null && `${formatDuration(respawn)} từ lúc bị hạ`}
              warn={mixed((x) => x.respawn_secs)}
            >
              <OptionalInt
                label="Giây từ lúc chết tới lúc ra lại"
                width={150}
                min={1}
                max={RESPAWN_MAX_SECS}
                suffix="giây"
                value={b.respawn_secs}
                placeholder={info?.defaultRespawnSecs ?? 'của spawn'}
                onChange={(v) => setGroup((x) => void (x.respawn_secs = v))}
              />
            </Field>
            <Field
              label="Nhắc lại mỗi"
              hint={remind ? `${formatDuration(remind)} báo cả server một lần khi còn sống; 0 là không nhắc` : 'Không nhắc'}
              // Server từ chối 1–59 giây (`ROAM_REMIND_RANGE`): báo ngay ở đây.
              warn={remind > 0 && remind < REMIND_MIN ? `Ít nhất ${REMIND_MIN} giây, hay 0 để không nhắc` : mixed((x) => x.remind_secs)}
            >
              <OptionalInt
                label="Giây giữa hai lần nhắc"
                width={150}
                min={0}
                max={REMIND_MAX}
                suffix="giây"
                value={b.remind_secs}
                placeholder={REMIND_SECS}
                onChange={(v) => setOpt('remind_secs', v, REMIND_SECS)}
              />
            </Field>
          </Space>
        </Card>

        <Card size="small" title="Cách đánh">
          <Space orientation="vertical" size={12} style={{ width: '100%' }}>
            <Field label="Kiểu trận" hint={`${f.note} Đổi thì áp dụng từ trận kế tiếp.`} warn={mixed((x) => x.fight ?? 'turns')}>
              <Segmented
                aria-label="Cách đánh"
                size="small"
                value={fight}
                options={[
                  { value: 'turns', label: 'Theo lượt' },
                  { value: 'timed', label: 'Tính giờ' },
                ]}
                onChange={(v) => setOpt('fight', v as 'turns' | 'timed', 'turns')}
              />
            </Field>
            <Field
              label="Mỗi đòn"
              hint="% máu tối đa của người chơi"
              // Server từ chối ít > nhiều (`map_problems`): báo ngay ở đây.
              warn={lo > hi ? 'Đòn ít nhất lớn hơn nhiều nhất' : mixed((x) => x[f.blowKey])}
            >
              <Space size={6}>
                <OptionalInt label="Đòn ít nhất, % máu tối đa" width={72} min={1} max={100} value={blow?.[0]} placeholder={f.blow[0]} onChange={(v) => setBlow(0, v)} />
                –
                <OptionalInt label="Đòn nhiều nhất, % máu tối đa" width={72} min={1} max={100} value={blow?.[1]} placeholder={f.blow[1]} onChange={(v) => setBlow(1, v)} />%
              </Space>
            </Field>
            <Field label="Đấm chết" hint="% số đòn trừ hết máu" warn={mixed((x) => x[f.killKey])}>
              <PercentSlider
                label="% đòn đấm chết luôn"
                value={(b[f.killKey] ?? f.kill) / 100}
                digits={0}
                width={90}
                onChange={(v) => setOpt(f.killKey, Math.round(v * 100), f.kill)}
              />
            </Field>
          </Space>
        </Card>

        <Card size="small" title={`Bản đồ (${group.filter((x) => x.enabled).length}/${group.length} đang bật)`}>
          <Table
            rowKey="spawn"
            size="small"
            columns={maps}
            dataSource={group}
            pagination={false}
            scroll={{ x: 'max-content' }}
            rowClassName={(x) => (x.enabled ? '' : 'row-off')}
          />
        </Card>
      </div>

      <Card size="small" title="Phần thưởng">
        <Space orientation="vertical" size={12} style={{ width: '100%', minWidth: 0 }}>
          <Field label="Được quà từ" hint="Sát thương đã gây vào con boss đó; áp dụng cả cho quà kết liễu" warn={mixed((x) => [x.loot_min, x.prizes ?? [], x.last_hit ?? []])}>
            <OptionalInt
              label="Sát thương tối thiểu"
              width={190}
              min={1}
              max={1e12}
              suffix="sát thương"
              value={b.loot_min}
              placeholder={LOOT_MIN}
              onChange={(v) => setOpt('loot_min', v, LOOT_MIN)}
            />
          </Field>
          <RoamPrizes
            prizes={prizes}
            lastHit={lastHit}
            names={names}
            set={(fn: (p: RoamPrize[]) => void) => setList('prizes', fn)}
            setLastHit={(fn: (p: RoamPick[]) => void) => setList('last_hit', fn)}
          />
        </Space>
      </Card>
    </Space>
  )
}
