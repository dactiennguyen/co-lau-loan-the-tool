import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Empty, InputNumber, Select, Space, Table, Tag, Typography } from 'antd'
import { DeleteOutlined, EditOutlined, PlusOutlined, RollbackOutlined, StopOutlined } from '@ant-design/icons'
import { AdminConfigService } from '@/services/adminConfig.service'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { formatPercent } from '@/lib/format'
import { searchFilter } from '@/lib/text'
import { SHARE_TOTAL, addRow, removeRow } from '@/lib/rebalance'
import { IndependentHint, ShareHint, ShareInput, usePins } from '@/components/config/ShareInput'
import type { MobDrop, MobDropsMap, QualityBand } from '@/types'
import { ChanceInput, UnlockedInput, UnlockedTitle, mutate } from './BandsEditor'
import { dropsOf, entryOf, isMoney, noneOf, plainDrops, setUnlocked } from '@/lib/mobDrops'
import { QUALITY_NAMES, itemName } from '@/lib/constants'
import { noneChance } from '@/lib/dropGroups'
import { eventChance } from '@/lib/odds'
import { OneIn, RateLegend, ShareBar, barColor } from '@/components/config/Explain'
import { GAME } from '@/theme'
import { EventChance, EventDropControl, type EventDrop } from './EventDrop'
import { keyed, type Keyed } from '@/lib/keyed'

export function useDropMobs() {
  return useQuery({ queryKey: ['admin-config', 'drop-mobs'], queryFn: AdminConfigService.dropMobs })
}

/** Số lượng của một dòng `drops` là u16 trên server (`data::Drop::qty`): tiền (Xu 30.000 của boss) được tới đó. */
const QTY_U16 = 65_535

/** Dòng của bảng đồ rơi riêng; `nothing` là dòng "Không rơi gì" của quái `drop_one` (luôn ở cuối, không phải món). */
type DropLine = MobDrop & { nothing?: boolean }

export function MobDropsEditor({
  cfg,
  mob,
  onMob,
  event,
}: {
  cfg: ConfigDraft<MobDropsMap>
  mob: number | null
  onMob: (id: number) => void
  /** Tỉ lệ rơi sự kiện để tính (quái rơi một món không nhân sự kiện). */
  event?: EventDrop
}) {
  const pct = event?.value ?? 100
  const mobs = useDropMobs()
  const map = cfg.draft ?? {}
  const current = mobs.data?.find((m) => m.id === mob)
  const entry = mob != null ? map[String(mob)] : undefined
  const rows = dropsOf(entry)
  const names = useItemNames(Object.values(map).flatMap((d) => (dropsOf(d) ?? []).map((x) => x.item)))
  const edited = useMemo(() => new Set(Object.keys(cfg.draft ?? {}).map(Number)), [cfg.draft])
  const pins = usePins()
  const group = String(mob)
  const noneGroup = `${group}:none`
  const one = !!current?.dropOne
  const none = one ? noneOf(entry) : 0
  /** Ghim của bảng chọn: các dòng món rồi dòng "Không rơi gì". */
  const pinned = [...Array.from({ length: rows?.length ?? 0 }, (_, i) => !!pins.get(group)[i]), !!pins.get(noneGroup)[0]]
  /** Trọng số theo phần vạn của bảng chọn `drop_one`: các dòng món rồi dòng "Không rơi gì". */
  const weightsOf = (list: MobDrop[], n: number) => [...list.map((x) => Math.round(x.chance * SHARE_TOTAL)), Math.round(n * SHARE_TOTAL)]
  /** Sửa đồ rơi của quái đang chọn: `box.none` là trọng số "không rơi gì"; ghi lại dạng danh sách khi nó bằng 0. */
  const edit = (fn: (list: MobDrop[], box: { none: number }) => void) =>
    mutate(cfg, (d: MobDropsMap) => {
      const key = String(current!.id)
      const list = dropsOf(d[key]) ?? []
      const box = { none: noneOf(d[key]) }
      fn(list, box)
      d[key] = entryOf(list, one ? box.none : 0)
    })
  /** `drop_one`: ghi trọng số (phần vạn) của các dòng món và dòng "Không rơi gì". */
  const setWeights = (list: MobDrop[], box: { none: number }, w: number[]) => {
    list.forEach((x, j) => void (x.chance = w[j] / SHARE_TOTAL))
    box.none = w[list.length] / SHARE_TOTAL
  }
  const dataSource: DropLine[] = rows ? [...rows, ...(one ? [{ item: 0, qty: 0, chance: none, nothing: true }] : [])] : []
  /** `drop_one`: phần của dòng `i` trong cả bảng chọn (kể cả "Không rơi gì"). */
  const oneTotal = (rows ?? []).reduce((a, x) => a + x.chance, 0) + none
  const shareOf = (i: number) => (oneTotal > 0 ? (rows?.[i]?.chance ?? 0) / oneTotal : 0)
  const defaultText = (m: NonNullable<typeof current>) => {
    const total = m.dropOne ? m.defaultDrops.reduce((a, d) => a + d.chance, 0) + m.defaultNone : 1
    const share = (w: number) => formatPercent(total > 0 ? w / total : 0)
    const lines = m.defaultDrops.map(
      (d) => `${share(d.chance)} ${itemName(d.item, d.name)} ×${d.qty}${d.unlocked > 0 ? ` (${formatPercent(d.unlocked)} không khóa)` : ''}`,
    )
    if (m.dropOne && m.defaultNone > 0) lines.push(`${share(m.defaultNone)} không rơi gì`)
    return lines.join(' · ')
  }

  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={12}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Rơi thêm của riêng một quái hay boss, bốc trước bảng nhóm cấp. Quái chưa sửa giữ đồ rơi của world.toml. Cột “% không
        khóa”: phần số lần dòng đó ra mà món nhặt lên không khóa giao dịch (bán được ở Chợ trời); 0% là luôn khóa như trước,
        tiền không có khóa hay không khóa.
      </Typography.Paragraph>
      <Select
        showSearch={searchFilter}
        placeholder="Chọn quái…"
        value={mob ?? undefined}
        onChange={onMob}
        loading={mobs.isLoading}
        style={{ width: '100%', maxWidth: 480 }}
        options={(mobs.data ?? []).map((m) => ({
          value: m.id,
          label: `${m.name} · cấp ${m.level} · #${m.id}${m.boss ? ' · boss' : ''}${edited.has(m.id) ? ' · đã sửa' : ''}`,
        }))}
      />
      {edited.size > 0 && (
        <Space wrap size={4}>
          <Typography.Text type="secondary">Đang sửa riêng:</Typography.Text>
          {[...edited].map((id) => (
            <Tag key={id} color="gold" style={{ cursor: 'pointer' }} onClick={() => onMob(id)}>
              {mobs.data?.find((m) => m.id === id)?.name ?? `#${id}`}
            </Tag>
          ))}
        </Space>
      )}
      {current && (one ? (
        <Alert
          type="info"
          showIcon
          title={`${current.name} rớt nhiều nhất một món mỗi trận`}
          description={
            <Space orientation="vertical" size={2}>
              <ShareHint />
              <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
                Dòng “Không rơi gì” là phần trận thắng không ra món nào (mặc định 0%: luôn ra một món); ghim và sửa như các dòng
                khác.
              </Typography.Text>
            </Space>
          }
        />
      ) : (
        <IndependentHint>
          Mỗi dòng bốc riêng theo tỉ lệ của nó (một trận có thể ra nhiều dòng hoặc không dòng nào), rồi bốc tiếp bảng nhóm cấp; các tỉ
          lệ không cần cộng thành 100%.
        </IndependentHint>
      ))}
      {current == null ? (
        <Empty description="Chọn một quái để xem đồ rơi riêng" />
      ) : rows == null ? (
        <Space orientation="vertical" style={{ width: '100%' }}>
          <Alert
            type="info"
            showIcon
            title={`${current.name} đang dùng đồ rơi của world.toml`}
            description={current.defaultDrops.length ? defaultText(current) : 'Không có đồ rơi riêng (chỉ theo bảng nhóm cấp).'}
          />
          <Button
            icon={<EditOutlined />}
            onClick={() =>
              mutate(cfg, (d: MobDropsMap) => void (d[String(current.id)] = entryOf(plainDrops(current.defaultDrops), current.defaultNone)))
            }
          >
            Sửa riêng quái này
          </Button>
        </Space>
      ) : (
        <Space orientation="vertical" style={{ width: '100%' }}>
          {one && rows.length > 0 && (
            <ShareBar
              parts={[
                ...rows.map((x, j) => ({ key: j, label: itemName(x.item, names.get(x.item)?.name), value: x.chance, color: barColor(j) })),
                { key: 'none', label: 'Không rơi gì', value: none, color: GAME.quality[0] },
              ]}
            />
          )}
          {!one && event && <EventDropControl event={event} />}
          <RateLegend />
          <Table<Keyed<DropLine>>
            rowKey="_key"
            size="small"
            pagination={false}
            dataSource={keyed(dataSource)}
            locale={{ emptyText: 'Không rơi gì riêng (vẫn rơi theo bảng nhóm cấp)' }}
            columns={[
              one
                ? {
                    title: '% ra (trong 1 món)',
                    width: 330,
                    render: (_, r, i) => (
                      <Space orientation="vertical" size={0}>
                        <ShareInput
                          label={r.nothing ? 'Không rơi gì' : `Dòng ${i + 1}`}
                          weights={weightsOf(rows, none)}
                          index={i}
                          pinned={pinned}
                          min={0}
                          onPin={() => (r.nothing ? pins.toggle(noneGroup, 0) : pins.toggle(group, i))}
                          onChange={(w) => edit((list, box) => setWeights(list, box, w))}
                          showRaw={false}
                        />
                        {!r.nothing && <OneIn p={shareOf(i)} unit="trận" />}
                      </Space>
                    ),
                  }
                : {
                    title: 'Tỉ lệ',
                    width: 290,
                    render: (_, r, i) => (
                      <Space orientation="vertical" size={2}>
                        <ChanceInput value={r.chance} onChange={(v) => edit((list) => void (list[i].chance = v))} />
                        <EventChance base={r.chance} items={[r.item]} pct={pct} />
                      </Space>
                    ),
                  },
              {
                title: 'Món',
                render: (_, r, i) =>
                  r.nothing ? (
                    <Tag color="red" icon={<StopOutlined />}>Không rơi gì</Tag>
                  ) : (
                    <ItemSelect
                      money
                      names={names}
                      value={r.item}
                      onChange={(v) =>
                        edit((list) => {
                          list[i].item = v
                          if (isMoney(v)) setUnlocked(list[i], 0)
                        })
                      }
                      style={{ width: 300 }}
                    />
                  ),
              },
              {
                title: 'Số lượng',
                width: 110,
                render: (_, r, i) =>
                  r.nothing ? null : (
                    <InputNumber
                      min={1}
                      max={isMoney(r.item) ? QTY_U16 : 999}
                      value={r.qty}
                      onChange={(v) => edit((list) => void (list[i].qty = Number(v ?? 1)))}
                    />
                  ),
              },
              {
                title: <UnlockedTitle />,
                width: 160,
                render: (_, r, i) =>
                  r.nothing ? null : (
                    <UnlockedInput value={r.unlocked ?? 0} money={isMoney(r.item)} onChange={(v) => edit((list) => setUnlocked(list[i], v))} />
                  ),
              },
              {
                title: '',
                width: 50,
                render: (_, r, i) =>
                  r.nothing ? null : (
                    <Button
                      type="text"
                      danger
                      icon={<DeleteOutlined />}
                      aria-label="Bỏ dòng"
                      onClick={() => {
                        edit((list, box) => {
                          const w = one ? removeRow(weightsOf(list, box.none), i, pinned, 0) : null
                          list.splice(i, 1)
                          if (w) setWeights(list, box, w)
                        })
                        pins.remove(group, i)
                      }}
                    />
                  ),
              },
            ]}
          />
          {!one && rows.length > 0 && (
            <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
              Riêng quái này: <b>{formatPercent(noneChance(rows.map((r) => ({ chance: eventChance(r.chance, pct, r.item === 41) }))))}</b>{' '}
              trận thắng không ra dòng nào (tích của 1 − tỉ lệ từng dòng{pct !== 100 ? `, tỉ lệ rơi sự kiện ${pct}%` : ''}), rồi vẫn
              bốc bảng nhóm cấp. Cộng cả hai nguồn xem ở ô Xem trước.
            </Typography.Text>
          )}
          <Space wrap>
            <Button
              size="small"
              icon={<PlusOutlined />}
              onClick={() =>
                edit((list, box) => {
                  const n = list.length
                  // Dòng mới thêm vào cuối mảng trọng số; đổi chỗ với dòng "Không rơi gì" để nó luôn ở cuối.
                  const w = one ? addRow(weightsOf(list, box.none), pinned, 0) : null
                  list.push({ item: current.defaultDrops[0]?.item ?? 1, qty: 1, chance: 0.1 })
                  if (w) setWeights(list, box, [...w.slice(0, n), w[n + 1], w[n]])
                })
              }
            >
              Thêm dòng
            </Button>
            <Button size="small" icon={<RollbackOutlined />} onClick={() => mutate(cfg, (d: MobDropsMap) => void delete d[String(current.id)])}>
              Dùng lại đồ rơi của world.toml
            </Button>
          </Space>
        </Space>
      )}
    </Space>
  )
}

export function QualityEditor({ cfg }: { cfg: ConfigDraft<QualityBand[]> }) {
  const rows = cfg.draft ?? []
  const set = (fn: (d: QualityBand[]) => void) => mutate(cfg, fn)
  const pins = usePins()
  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={12}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Phẩm chất của trang bị rơi theo cấp quái: dùng mốc lớn nhất không quá cấp quái, bốc theo trọng số. Để trống thì
        phẩm chất lấy theo dòng rơi (mặc định Hiếm). “1 trong N món” là trong số trang bị rơi ra, không phải số trận.
      </Typography.Paragraph>
      <ShareHint />
      <RateLegend />
      <Table<Keyed<QualityBand>>
        rowKey="_key"
        size="small"
        pagination={false}
        dataSource={keyed(rows)}
        locale={{ emptyText: 'Trống: phẩm chất theo dòng rơi' }}
        scroll={{ x: 'max-content' }}
        columns={[
          {
            title: 'Cấp quái',
            width: 150,
            render: (_, r, i) => {
              const next = rows.filter((x) => x.level > r.level).reduce((m, x) => Math.min(m, x.level), Infinity)
              return (
                <Space orientation="vertical" size={2}>
                  <InputNumber min={0} prefix="từ" value={r.level} onChange={(v) => set((d) => void (d[i].level = Number(v ?? 0)))} style={{ width: 110 }} />
                  <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                    {Number.isFinite(next) ? `tới cấp ${next - 1}` : 'trở lên'}
                  </Typography.Text>
                </Space>
              )
            },
          },
          ...QUALITY_NAMES.map((label, q) => ({
            title: <span style={{ color: GAME.quality[q], fontWeight: 600 }}>{label}</span>,
            width: 210,
            render: (_: unknown, r: QualityBand, i: number) => {
              const total = r.weights.reduce((a, w) => a + w, 0)
              return (
                <Space orientation="vertical" size={0}>
                  <ShareInput
                    label={`Mốc ${r.level} ${label}`}
                    weights={r.weights}
                    index={q}
                    pinned={pins.get(`q${i}`)}
                    onPin={() => pins.toggle(`q${i}`, q)}
                    min={0}
                    onChange={(w) => set((d) => void (d[i].weights = w as QualityBand['weights']))}
                    showRaw={false}
                    sliderWidth={60}
                  />
                  <OneIn p={total > 0 ? r.weights[q] / total : 0} unit="món" />
                </Space>
              )
            },
          })),
          {
            title: 'Chia phần',
            width: 200,
            render: (_: unknown, r: QualityBand) => {
              const total = r.weights.reduce((a, w) => a + w, 0)
              const high = total > 0 ? (r.weights[2] + r.weights[3]) / total : 0
              return (
                <Space orientation="vertical" size={2} style={{ width: 180 }}>
                  <ShareBar
                    sorted={false}
                    legend={0}
                    parts={QUALITY_NAMES.map((label, q) => ({ key: q, label, value: r.weights[q], color: GAME.quality[q] }))}
                  />
                  <Typography.Text style={{ fontSize: 12 }}>
                    <span style={{ color: GAME.quality[2] }}>Quý trở lên</span>{' '}
                    <span className="num">{formatPercent(high)}</span>
                  </Typography.Text>
                </Space>
              )
            },
          },
          {
            title: '',
            width: 50,
            render: (_: unknown, __: QualityBand, i: number) => (
              <Button
                type="text"
                danger
                icon={<DeleteOutlined />}
                onClick={() => {
                  set((d) => void d.splice(i, 1))
                  pins.reset()
                }}
              />
            ),
          },
        ]}
      />
      <Button
        icon={<PlusOutlined />}
        onClick={() =>
          set((d) => void d.push({ level: d.length ? d[d.length - 1].level + 10 : 1, weights: [6000, 3000, 900, 100] }))
        }
      >
        Thêm mốc
      </Button>
    </Space>
  )
}
