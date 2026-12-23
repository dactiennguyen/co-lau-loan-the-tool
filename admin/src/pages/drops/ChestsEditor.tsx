import { useMemo, useState, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Button, Card, Input, InputNumber, Popconfirm, Segmented, Select, Space, Tag, Tooltip, Typography } from 'antd'
import { DeleteOutlined, EditOutlined, PlusOutlined, QuestionCircleOutlined, DownOutlined, RightOutlined, SyncOutlined, UnorderedListOutlined, UpOutlined } from '@ant-design/icons'
import { Cell, Pie, PieChart, ResponsiveContainer, Tooltip as ChartTooltip } from 'recharts'
import { AdminConfigService } from '@/services/adminConfig.service'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import { QUALITY_NAMES, itemName } from '@/lib/constants'
import { setUnlocked } from '@/lib/mobDrops'
import { gearLevels, gearOfLevel } from '@/lib/dropGroups'
import { chestOdds, donut, entriesOf, groupOutcomes, groupPool, groupShares, moneyOnly, setEntries, setShare, setUnlockedAll, sharedUnlocked, startQualities, stopQualities } from '@/lib/dropChests'
import { BAR_COLORS, BRAND, GAME, chartProps, gearTierTone, tint } from '@/theme'
import type { ChestEntry, ChestGroup, DropBand, DropChest, ItemDef, ItemGroup } from '@/types'
import { ItemSelect } from '@/components/config/ItemSelect'
import { ItemIcon } from '@/components/ItemIcon'
import { ShareWheel } from '@/components/config/ShareDonut'
import { usePins, type Pins } from '@/components/config/ShareInput'
import { UnlockedInput } from './BandsEditor'
import { PercentSlider } from '@/components/config/PercentSlider'
import { RollItems, autoLabel, useItemDefs } from './RollItems'

const QUALITY_OPTIONS = QUALITY_NAMES.map((label, value) => ({ value, label }))
/** Màu "Tạch" trên biểu đồ. */
const MISS = '#5B6785'
/** % từ 0..1: 1 số lẻ; gần 0 hay gần 100 thêm số lẻ để 0,01% không hiện thành 0% và 99,99% không thành 100%. */
const pct = (p: number) => {
  const v = p * 100
  if (v > 0 && v < 0.001) return '<0,001%'
  const digits = v < 0.1 ? 3 : v < 1 || (v > 99 && v < 100) ? 2 : 1
  return `${v.toLocaleString('vi-VN', { maximumFractionDigits: digits })}%`
}

export const newGroup = (): ChestGroup => ({
  weight: 10,
  items: [],
  min: 1,
  max: 1,
  quality: 1,
})
export const newChest = (name = 'Rương mới'): DropChest => ({
  name,
  chance: 0.5,
  groups: [newGroup()],
})

/** Nhóm vật phẩm đặt tên (`GET /items/groups`), tải một lần; khoá query nằm dưới `CONFIG_KEY` nên lưu một khoá cấu hình
 *  (trong đó có `item_groups`) là tải lại. */
export function useItemGroups() {
  return useQuery({
    queryKey: [CONFIG_KEY, 'item-groups-list'],
    queryFn: AdminConfigService.itemGroups,
    staleTime: 10 * 60_000,
  })
}

type Ctx = {
  defs: ReturnType<typeof useItemDefs>
  groups: ItemGroup[]
  names: Map<number, ItemDef>
}

const gearOf = (ctx: Ctx) => (level: number) => gearOfLevel(ctx.defs.list, level)
const poolOf = (g: ChestGroup, ctx: Ctx) => groupPool(g, ctx.groups, gearOf(ctx))
const nameOfItem = (ctx: Ctx) => (id: number) => itemName(id, ctx.names.get(id)?.name ?? ctx.defs.map.get(id)?.name)

/** Tên hiện của nhóm: tên đặt, không có thì theo món ("Nguyên liệu Bậc 1", "Trang bị cấp 21", "Đá cấp 1 / Đá cấp 2"). */
export function groupLabel(g: ChestGroup, ctx: Ctx): string {
  if (g.name) return g.name
  if (g.item_group) return ctx.groups.find((x) => x.key === g.item_group)?.name ?? g.item_group
  if (g.gear_level != null) return `Trang bị cấp ${g.gear_level}`
  const s = entriesOf(g)
  if (!s.length) return 'Nhóm chưa có món'
  return (
    s
      .slice(0, 2)
      .map((x) => nameOfItem(ctx)(x.item))
      .join(' / ') + (s.length > 2 ? ` / … (${s.length} món)` : '')
  )
}

/** Tóm tắt một rương cho cột Tóm tắt: "Rương đồ 80%: Đá 42% · Thuốc 42% · Trang bị 17%". */
export function chestText(c: DropChest, ctx: Ctx): string {
  const s = groupShares(c)
  return `${c.name || 'Rương'} ${pct(c.chance)}: ${c.groups.map((g, i) => `${groupLabel(g, ctx)} ${pct(s[i] ?? 0)}`).join(' · ')}`
}

/** Nhóm danh sách món (không phải nhóm vật phẩm hay trang bị theo cấp): món có phần, số lượng, % không khóa riêng. */
const isList = (g: ChestGroup) => g.item_group == null && g.gear_level == null
/** Nhóm nhiều món hơn thế thì thu gọn, bấm "Sửa từng món" mới hiện từng dòng. */
const ENTRIES_OPEN_MAX = 8

/** Thang của vòng Khóa / Không khóa: phần vạn, như các vòng tròn % khác. */
const LOCK_SCALE = 10_000
/** Màu hai miếng của vòng khóa (như Chế tạo): khóa vàng kim, không khóa ngọc bích. */
const LOCK_COLORS = [BRAND.primary, BRAND.success]
/** Cỡ vòng tròn trong một nhóm (nhỏ hơn vòng của rương). */
const WHEEL = { size: 112, sliderWidth: 110 }

/** Nhóm có thể ra trang bị (món có ô mặc): chỉ trang bị có phẩm chất. */
const hasGear = (pool: readonly number[], ctx: Ctx) => pool.some((id) => ctx.defs.map.get(id)?.slot != null)

type GroupEdit = (fn: (g: ChestGroup) => void) => void

/**
 * Phẩm chất trang bị nhóm ra. "Một phẩm chất": ô `quality` (bảng Phẩm chất đồ rơi theo cấp quái, nếu có, thay ô này).
 * "Theo %": vòng tròn 4 phần (`qualities`), thay cả bảng theo cấp (game-server `ChestGroup::qualities`).
 */
function GroupQuality({ g, pins, pinKey, onChange }: { g: ChestGroup; pins: Pins; pinKey: string; onChange: GroupEdit }) {
  const own = g.qualities
  const total = own?.reduce((a, w) => a + w, 0) ?? 0
  return (
    <Space orientation="vertical" size={8}>
      <Segmented
        size="small"
        value={own ? 'odds' : 'one'}
        options={[
          { value: 'one', label: 'Một phẩm chất' },
          { value: 'odds', label: 'Theo %' },
        ]}
        onChange={(v) => onChange((d) => (v === 'odds' ? startQualities(d) : stopQualities(d)))}
      />
      {own ? (
        <ShareWheel
          names={QUALITY_NAMES}
          colors={GAME.quality}
          weights={own}
          onChange={(w) => onChange((d) => void (d.qualities = [...w]))}
          pins={pins}
          pinKey={pinKey}
          label="Tỉ lệ ra"
          center={pct(total ? own[3] / total : 0)}
          caption="Sử Thi"
          nameWidth={52}
          {...WHEEL}
        />
      ) : (
        <Space size={8} align="center">
          <Select size="small" value={g.quality} options={QUALITY_OPTIONS} aria-label="Phẩm chất" onChange={(v) => onChange((d) => void (d.quality = v))} style={{ width: 100 }} />
          <Tooltip title='Bảng "Phẩm chất đồ rơi" theo cấp quái, nếu có cấp này, thay ô này. Chọn "Theo %" để nhóm có tỉ lệ riêng.'>
            <QuestionCircleOutlined style={{ opacity: 0.6 }} />
          </Tooltip>
        </Space>
      )}
    </Space>
  )
}

/**
 * Món ra Khóa / Không khóa: vòng tròn hai phần. Nhóm danh sách: đặt cùng một tỉ lệ cho mọi món (`setUnlockedAll`); các
 * món đang khác nhau thì hiện chữ và nút đặt chung. Tiền không có khóa.
 */
function GroupLock({ g, money, pins, pinKey, onChange }: { g: ChestGroup; money: boolean; pins: Pins; pinKey: string; onChange: GroupEdit }) {
  if (money) return <Typography.Text type="secondary">Tiền không có khóa hay không khóa</Typography.Text>
  const list = isList(g) ? entriesOf(g) : null
  if (list && !list.length) return <Typography.Text type="secondary">—</Typography.Text>
  const shared = list ? sharedUnlocked(list) : (g.unlocked ?? 0)
  const set = (v: number) =>
    onChange((d) => {
      if (!isList(d)) return setUnlocked(d, v)
      const next = entriesOf(d).map((e) => ({ ...e }))
      setUnlockedAll(next, v)
      setEntries(d, next)
    })
  if (shared == null)
    return (
      <Space orientation="vertical" size={6}>
        <Typography.Text type="secondary">Mỗi món một tỉ lệ (xem ở "Sửa từng món")</Typography.Text>
        <Button size="small" onClick={() => set(0)}>
          Đặt chung cho cả nhóm
        </Button>
      </Space>
    )
  const free = Math.round(shared * LOCK_SCALE)
  return (
    <ShareWheel
      names={['Khóa', 'Không khóa']}
      colors={LOCK_COLORS}
      weights={[LOCK_SCALE - free, free]}
      onChange={(w) => {
        const t = w[0] + w[1]
        set(t ? w[1] / t : 0)
      }}
      pins={pins}
      pinKey={pinKey}
      label="Tỉ lệ món ra"
      center={pct(shared)}
      caption="bán được"
      nameWidth={80}
      {...WHEEL}
    />
  )
}

/**
 * Ô "Món" của một nhóm. Nhóm vật phẩm và trang bị theo cấp (tự cập nhật) hiện gọn, server bốc đều. Nhóm danh sách: mỗi món
 * một dòng có thanh kéo % trong nhóm (kéo lên lấy từ món lớn nhất, kéo xuống trả cho món lớn nhất: `setShare`), số lượng
 * và % không khóa riêng; sửa một món thì nhóm lưu thành `entries`.
 */
function GroupItems({
  g,
  ctx,
  total,
  onChange,
  editing,
  setEditing,
}: {
  g: ChestGroup
  ctx: Ctx
  /** Phần trận thắng ra nhóm này (tỉ lệ rương thực tế × % trong rương), cho tag "% tổng" của từng món. */
  total: number
  onChange: (fn: (g: ChestGroup) => void) => void
  editing: boolean
  setEditing: (v: boolean) => void
}) {
  const [pickKey, setPickKey] = useState(0)
  const [addKey, setAddKey] = useState(0)
  const name = nameOfItem(ctx)
  const named = g.item_group != null ? ctx.groups.find((x) => x.key === g.item_group) : undefined
  const toEntries = (items: number[]) => (d: ChestGroup) => setEntries(d, entriesOf({ ...d, items, entries: undefined }))
  const pickGroup = (
    <Select<string>
      key={`g${pickKey}`}
      size="small"
      placeholder="Nhóm vật phẩm…"
      aria-label="Đặt nhóm thành nhóm vật phẩm"
      style={{ width: 190 }}
      options={ctx.groups.map((x) => ({
        value: x.key,
        label: `${x.name} (${new Set(x.items).size} món)`,
      }))}
      onChange={(key) => {
        onChange((d) => {
          d.items = []
          delete d.gear_level
          delete d.entries
          d.item_group = key
          if (!d.name) d.name = ctx.groups.find((x) => x.key === key)?.name
        })
        setPickKey((k) => k + 1)
      }}
    />
  )
  const pickGear = (
    <Select<number>
      key={`l${pickKey}`}
      size="small"
      placeholder="Trang bị theo cấp…"
      aria-label="Đặt nhóm thành trang bị theo cấp"
      style={{ width: 210 }}
      options={gearLevels(ctx.defs.list).map((l) => ({
        value: l,
        label: `Trang bị cấp ${l} (tự cập nhật)`,
      }))}
      onChange={(l) => {
        onChange((d) => {
          d.items = []
          delete d.entries
          delete d.item_group
          d.gear_level = l
        })
        setPickKey((k) => k + 1)
      }}
    />
  )

  if (g.item_group != null) {
    const items = named?.items ?? []
    return (
      <Space size={6} wrap>
        <Tooltip
          title={
            named
              ? `Server bốc đều trong nhóm "${named.name}" lúc rơi; sửa nhóm trong world.toml ([[item_group]]) là rương đổi theo. Đang có: ${[...new Set(items)].map(name).join(', ')}`
              : `Không có nhóm ${g.item_group}: server sẽ từ chối khi lưu`
          }
        >
          <Tag
            color={named ? BRAND.info : 'red'}
            style={{
              marginInlineEnd: 0,
              fontSize: 13,
              padding: '2px 8px',
              color: BRAND.bg,
              fontWeight: 600,
            }}
          >
            <SyncOutlined /> {named ? `${named.name} (${new Set(items).size} món)` : g.item_group}
          </Tag>
        </Tooltip>
        <Tooltip title="Đổi thành danh sách món đang có để chỉnh % và số lượng từng món. Món thêm vào nhóm trong world.toml sau này sẽ không tự vào nữa.">
          <Button
            size="small"
            type="link"
            icon={<UnorderedListOutlined />}
            disabled={!named}
            onClick={() => {
              onChange(toEntries([...items]))
              setEditing(true)
            }}
          >
            Sửa từng món
          </Button>
        </Tooltip>
        {pickGroup}
      </Space>
    )
  }
  if (g.gear_level != null)
    return (
      <Space size={6} wrap align="start">
        <RollItems
          items={[]}
          gearLevel={g.gear_level}
          onGearLevel={(level) => {
            if (level == null) {
              onChange((d) => toEntries(gearOfLevel(ctx.defs.list, d.gear_level ?? 0))(d))
              setEditing(true)
            } else onChange((d) => void (d.gear_level = level))
          }}
          editing={editing}
          setEditing={setEditing}
          names={ctx.names}
          defs={ctx.defs}
          presets={new Map()}
          onChange={() => {}}
          width={300}
        />
      </Space>
    )

  const list = entriesOf(g)
  const weights = list.map((e) => Math.max(0, e.weight))
  const sum = weights.reduce((a, w) => a + w, 0)
  const share = (i: number) => (sum > 0 ? weights[i] / sum : 0)
  const edit = (fn: (list: ChestEntry[]) => void) =>
    onChange((d) => {
      const next = entriesOf(d).map((e) => ({ ...e }))
      fn(next)
      setEntries(d, next)
    })
  const addMany = (ids: number[]) =>
    edit((l) => {
      const avg = l.length ? l.reduce((a, e) => a + Math.max(0, e.weight), 0) / l.length : 100
      for (const id of new Set(ids)) if (!l.some((e) => e.item === id)) l.push({ item: id, weight: avg, min: 1, max: 1 })
    })
  const addGroup = (
    <Select<string>
      key={`ag${addKey}`}
      size="small"
      placeholder="Thêm cả nhóm vật phẩm…"
      aria-label="Thêm mọi món của một nhóm vật phẩm"
      style={{ width: 230 }}
      options={ctx.groups.map((x) => ({ value: x.key, label: `${x.name} (${new Set(x.items).size} món)` }))}
      onChange={(key) => {
        addMany(ctx.groups.find((x) => x.key === key)?.items ?? [])
        setAddKey((k) => k + 1)
      }}
    />
  )
  const addGear = (
    <Select<number>
      key={`al${addKey}`}
      size="small"
      placeholder="Thêm trang bị cấp…"
      aria-label="Thêm mọi trang bị thường của một cấp"
      style={{ width: 190 }}
      options={gearLevels(ctx.defs.list).map((l) => ({ value: l, label: `Trang bị cấp ${l} (${gearOfLevel(ctx.defs.list, l).length} món)` }))}
      onChange={(l) => {
        addMany(gearOfLevel(ctx.defs.list, l))
        setAddKey((k) => k + 1)
      }}
    />
  )
  const add = (
    <ItemSelect
      key={`a${addKey}`}
      money
      names={ctx.names}
      value={null}
      placeholder="Thêm món…"
      aria-label="Thêm món vào nhóm"
      onChange={(id) => {
        if (!list.some((e) => e.item === id))
          edit(
            (l) =>
              void l.push({
                item: id,
                weight: l.length ? l.reduce((a, e) => a + Math.max(0, e.weight), 0) / l.length : 100,
                min: 1,
                max: 1,
              }),
          )
        setAddKey((k) => k + 1)
      }}
      style={{ width: 240 }}
    />
  )
  const tools = (
    <Space size={6} wrap>
      {add}
      {list.length === 0 ? pickGroup : addGroup}
      {list.length === 0 ? pickGear : addGear}
    </Space>
  )
  if (list.length > ENTRIES_OPEN_MAX && !editing)
    return (
      <Space size={6} wrap>
        <Tooltip title={list.map((e) => name(e.item)).join(', ')}>
          <Tag style={{ marginInlineEnd: 0, fontSize: 13, padding: '2px 8px' }}>
            {list.length} món
            {weights.every((w) => w === weights[0]) ? ', chia đều' : ''}
          </Tag>
        </Tooltip>
        <Button size="small" type="link" icon={<EditOutlined />} onClick={() => setEditing(true)}>
          Sửa từng món
        </Button>
        {add}
        {addGroup}
        {addGear}
      </Space>
    )
  const collapse = list.length > ENTRIES_OPEN_MAX && (
    <Button size="small" type="link" icon={<UpOutlined />} onClick={() => setEditing(false)}>
      Thu gọn
    </Button>
  )
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      {collapse && (
        <Space size={6}>
          <Tag style={{ marginInlineEnd: 0, fontSize: 13, padding: '2px 8px' }}>{list.length} món</Tag>
          {collapse}
        </Space>
      )}
      {list.map((e, i) => {
        const money = moneyOnly([e.item])
        const single = !money && (ctx.defs.map.get(e.item)?.stack ?? 2) <= 1
        return (
          <div
            key={e.item}
            style={{
              display: 'flex',
              alignItems: 'center',
              gap: 10,
              flexWrap: 'wrap',
              padding: '6px 8px',
              borderRadius: 6,
              background: BRAND.surfaceNested,
            }}
          >
            <Space size={6} style={{ width: 190 }}>
              <ItemIcon id={e.item} name={name(e.item)} size={20} />
              <Typography.Text ellipsis style={{ maxWidth: 160 }} title={name(e.item)}>
                {name(e.item)}
              </Typography.Text>
            </Space>
            <PercentSlider
              value={share(i)}
              disabled={list.length < 2}
              label={`% trong nhóm của ${name(e.item)}`}
              onChange={(v) =>
                edit((l) => {
                  const w = setShare(
                    l.map((x) => x.weight),
                    i,
                    v,
                  )
                  l.forEach((x, j) => (x.weight = w[j]))
                })
              }
            />
            <Tag color="success" style={{ marginInlineEnd: 0 }}>
              <span className="num">{pct(share(i))}</span> trong nhóm
            </Tag>
            <Tooltip title="Phần trận thắng ra món này (tỉ lệ rương thực tế × % trong rương × % trong nhóm)">
              <Tag color="warning" style={{ marginInlineEnd: 0 }}>
                <span className="num">{pct(total * share(i))}</span> tổng
              </Tag>
            </Tooltip>
            {/* Mặc định 1 cái. Món không xếp chồng (trang bị) server gộp số lượng vào một món chung hệ và phẩm chất, nên luôn 1 cái; bảng cũ đã khác 1 vẫn hiện ô để sửa. */}
            {single && e.min === 1 && e.max === 1 ? (
              <Tooltip title="Món không xếp chồng (trang bị): mỗi lần ra 1 cái">
                <Typography.Text type="secondary" className="num" style={{ fontSize: 12.5, width: 190 }}>
                  × 1 cái
                </Typography.Text>
              </Tooltip>
            ) : (
              <Space size={4} title={money ? 'Số tiền mỗi lần ra: bốc ngẫu nhiên trong khoảng' : 'Số lượng mỗi lần ra (bốc đều trong khoảng)'}>
                <InputNumber
                  size="small"
                  min={1}
                  value={e.min}
                  status={e.min > e.max ? 'error' : undefined}
                  aria-label={`Số lượng ít nhất ${name(e.item)}`}
                  onChange={(v) => edit((l) => void (l[i].min = Number(v ?? 1)))}
                  style={{ width: 76 }}
                />
                –
                <InputNumber
                  size="small"
                  min={1}
                  value={e.max}
                  status={e.min > e.max ? 'error' : undefined}
                  aria-label={`Số lượng nhiều nhất ${name(e.item)}`}
                  onChange={(v) => edit((l) => void (l[i].max = Number(v ?? 1)))}
                  style={{ width: 76 }}
                />
                <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                  {money ? name(e.item) : 'cái'}
                </Typography.Text>
              </Space>
            )}
            <UnlockedInput
              value={e.unlocked ?? 0}
              money={money}
              onChange={(v) =>
                edit((l) => {
                  if (v > 0) l[i].unlocked = v
                  else delete l[i].unlocked
                })
              }
            />
            <span style={{ flex: 1 }} />
            <Button type="text" danger size="small" icon={<DeleteOutlined />} title={`Bỏ ${name(e.item)} khỏi nhóm`} onClick={() => edit((l) => void l.splice(i, 1))} />
          </div>
        )
      })}
      <Space size={6} wrap>
        {tools}
        {collapse}
      </Space>
    </Space>
  )
}

/** Biểu đồ tròn hai vòng của một rương: trong là Tạch và các nhóm, ngoài là từng món; rê chuột xem % mỗi trận. */
function ChestDonut({ chance, shares: s, c, ctx }: { chance: number; shares: number[]; c: DropChest; ctx: Ctx }) {
  const outs = c.groups.map((g) => groupOutcomes(g, ctx.groups, gearOf(ctx)))
  const d = donut(chance, s, outs, (i) => groupLabel(c.groups[i], ctx), nameOfItem(ctx))
  const color = (group: number) => (group < 0 ? MISS : BAR_COLORS[group % BAR_COLORS.length])
  return (
    <div style={{ width: 230, height: 230, position: 'relative' }}>
      <ResponsiveContainer>
        <PieChart>
          <Pie data={d.inner} dataKey="value" nameKey="name" innerRadius={42} outerRadius={72} startAngle={90} endAngle={-270} stroke={BRAND.surface} strokeWidth={2} isAnimationActive={false}>
            {d.inner.map((x) => (
              <Cell key={x.key} fill={color(x.group)} />
            ))}
          </Pie>
          <Pie data={d.outer} dataKey="value" nameKey="name" innerRadius={76} outerRadius={108} startAngle={90} endAngle={-270} stroke={BRAND.surface} strokeWidth={1} isAnimationActive={false}>
            {d.outer.map((x) => (
              <Cell key={x.key} fill={x.group < 0 ? tint(MISS, 0.55) : tint(color(x.group), 0.7)} />
            ))}
          </Pie>
          <ChartTooltip {...chartProps.tooltip} formatter={(v) => `${pct(Number(v))} trận`} />
        </PieChart>
      </ResponsiveContainer>
      <div
        style={{
          position: 'absolute',
          inset: 0,
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          justifyContent: 'center',
          pointerEvents: 'none',
        }}
      >
        <span className="num" style={{ fontWeight: 700, fontSize: 18, color: BRAND.text }}>
          {pct(chance)}
        </span>
        <span style={{ fontSize: 11, color: BRAND.textMuted }}>ra rương</span>
      </div>
    </div>
  )
}

/** Một dòng chú thích của biểu đồ: ô màu, tên, % số trận. */
function Legend({ color, name, value }: { color: string; name: string; value: number }) {
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
      <span
        style={{
          width: 12,
          height: 12,
          borderRadius: 3,
          background: color,
          flex: 'none',
        }}
      />
      <span style={{ flex: 1, color: BRAND.textSoft }}>{name}</span>
      <span className="num" style={{ fontWeight: 600, color: BRAND.text }}>
        {pct(value)}
      </span>
    </div>
  )
}


/** Một ô có nhãn nhỏ phía trên (dòng dưới của thẻ nhóm). */
function Field({ label, children, grow }: { label: ReactNode; children: ReactNode; grow?: boolean }) {
  return (
    <div
      style={{
        display: 'flex',
        flexDirection: 'column',
        gap: 4,
        flex: grow ? '1 1 320px' : 'none',
        minWidth: 0,
      }}
    >
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        {label}
      </Typography.Text>
      {children}
    </div>
  )
}

/** Một rương: tên, Ra %, biểu đồ, bảng nhóm. */
function ChestCard({
  c,
  ci,
  ctx,
  pctEvent,
  floorPct,
  set,
  onDelete,
}: {
  c: DropChest
  ci: number
  ctx: Ctx
  pctEvent: number
  floorPct: number
  set: (fn: (c: DropChest) => void) => void
  onDelete: () => void
}) {
  const [open, setOpen] = useState<Set<number>>(() => new Set())
  const [shut, setShut] = useState(false)
  const pins = usePins()
  const s = groupShares(c)
  const pools = c.groups.map((g) => poolOf(g, ctx))
  const odds = chestOdds(c, pools, pctEvent, floorPct)
  const eff = odds.chance
  /** Phần trận thắng ra nhóm `gi` (tỉ lệ rương thực tế × phần thực tế của nhóm). */
  const won = (gi: number) => eff * (odds.shares[gi] ?? 0)
  const color = (i: number) => BAR_COLORS[i % BAR_COLORS.length]
  return (
    <Card
      size="small"
      style={{ background: BRAND.surfaceNested }}
      title={
        <Space wrap size={12}>
          <Button type="text" size="small" icon={shut ? <RightOutlined /> : <DownOutlined />} title={shut ? 'Mở rương' : 'Thu gọn rương'} aria-expanded={!shut} onClick={() => setShut((v) => !v)} />
          <Input value={c.name ?? ''} placeholder={`Rương ${ci + 1}`} aria-label="Tên rương" onChange={(e) => set((d) => void (d.name = e.target.value || undefined))} style={{ width: 160 }} />
          <Space size={6}>
            <Typography.Text>Ra</Typography.Text>
            <PercentSlider value={c.chance} label="% ra rương" onChange={(v) => set((d) => void (d.chance = v))} />
          </Space>
          <Typography.Text type="secondary">
            Tạch <span className="num">{pct(1 - c.chance)}</span>
          </Typography.Text>
          {Math.abs(eff - c.chance) > 1e-9 && (
            <Tooltip title="Tỉ lệ ra sau % tỉ lệ rơi của sự kiện đang chọn (chưa tính % Luyện Ngục của từng tầng); nhóm chỉ có Xu khóa không nhân % sự kiện">
              <Tag color="gold">thực tế {pct(eff)}</Tag>
            </Tooltip>
          )}
        </Space>
      }
      extra={
        <Popconfirm title="Xoá rương này?" onConfirm={onDelete}>
          <Button type="text" danger icon={<DeleteOutlined />} title="Xoá rương" />
        </Popconfirm>
      }
      styles={shut ? { body: { padding: '6px 12px' } } : undefined}
    >
      {shut ? (
        <Space wrap size={[12, 4]} style={{ cursor: 'pointer' }} onClick={() => setShut(false)} title="Bấm để mở rương">
          <Typography.Text type="secondary">{c.groups.length} nhóm:</Typography.Text>
          {c.groups.map((g, gi) => (
            <Space key={gi} size={4}>
              <span style={{ display: 'inline-block', width: 10, height: 10, borderRadius: 2, background: color(gi) }} />
              <Typography.Text>{groupLabel(g, ctx)}</Typography.Text>
              <span className="num" style={{ color: BRAND.textSoft }}>
                {pct(won(gi))}
              </span>
            </Space>
          ))}
        </Space>
      ) : (
        <>
          <div
            style={{
              display: 'flex',
              gap: 24,
              alignItems: 'center',
              flexWrap: 'wrap',
              marginBottom: 12,
            }}
          >
            <ChestDonut chance={eff} shares={odds.shares} c={c} ctx={ctx} />
            <Space orientation="vertical" size={4} style={{ minWidth: 260 }}>
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                Mỗi 100 trận thắng
              </Typography.Text>
              <Legend color={MISS} name="Tạch" value={1 - eff} />
              {c.groups.map((g, gi) => (
                <Legend key={gi} color={color(gi)} name={groupLabel(g, ctx)} value={won(gi)} />
              ))}
            </Space>
          </div>
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'space-between',
              marginBottom: 8,
            }}
          >
            <Tooltip title="Rương ra thì bốc đúng một nhóm theo % trong rương (các nhóm cộng thành 100%), rồi một món trong nhóm theo % trong nhóm. Kéo một nhóm hay một món lên thì phần thêm lấy từ cái đang lớn nhất, kéo xuống thì phần bớt trả cho cái lớn nhất; cái nhỏ (hiếm) giữ nguyên. % tổng = % ra rương × % trong rương = phần trận thắng ra nhóm đó.">
              <Typography.Text type="secondary">
                Nhóm trong rương <QuestionCircleOutlined style={{ opacity: 0.6 }} />
              </Typography.Text>
            </Tooltip>
            <Button size="small" icon={<PlusOutlined />} onClick={() => set((d) => void d.groups.push(newGroup()))}>
              Thêm nhóm
            </Button>
          </div>
          <Space orientation="vertical" size={8} style={{ width: '100%' }}>
            {c.groups.map((g, gi) => (
              <div
                key={gi}
                style={{
                  background: BRAND.surface,
                  border: `1px solid ${BRAND.border}`,
                  borderRadius: 8,
                  padding: '10px 12px',
                }}
              >
                <div
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    gap: 10,
                    flexWrap: 'wrap',
                  }}
                >
                  <span
                    style={{
                      display: 'inline-block',
                      width: 12,
                      height: 12,
                      borderRadius: 3,
                      background: color(gi),
                      flex: 'none',
                    }}
                  />
                  <Input
                    size="small"
                    value={g.name ?? ''}
                    placeholder={groupLabel({ ...g, name: undefined }, ctx)}
                    aria-label="Tên nhóm"
                    onChange={(e) => set((d) => void (d.groups[gi].name = e.target.value || undefined))}
                    style={{ width: 180 }}
                  />
                  <PercentSlider
                    value={s[gi] ?? 0}
                    disabled={c.groups.length < 2}
                    label="% trong rương của nhóm"
                    onChange={(v) =>
                      set((d) => {
                        const w = setShare(
                          d.groups.map((x) => x.weight),
                          gi,
                          v,
                        )
                        d.groups.forEach((x, j) => (x.weight = w[j]))
                      })
                    }
                  />
                  <Tag color="success" style={{ marginInlineEnd: 0 }}>
                    <span className="num">{pct(s[gi] ?? 0)}</span> trong rương
                  </Tag>
                  <Tooltip title="Phần trận thắng ra nhóm này (đã tính % ra rương thực tế)">
                    <Tag color="warning" style={{ marginInlineEnd: 0 }}>
                      <span className="num">{pct(won(gi))}</span> tổng
                    </Tag>
                  </Tooltip>
                  <span style={{ flex: 1 }} />
                  <Button
                    type="text"
                    danger
                    size="small"
                    icon={<DeleteOutlined />}
                    title="Xoá nhóm"
                    onClick={() => {
                      set((d) => void d.groups.splice(gi, 1))
                      setOpen(new Set())
                    }}
                  />
                </div>
                <div
                  style={{
                    display: 'flex',
                    gap: 16,
                    flexWrap: 'wrap',
                    alignItems: 'flex-start',
                    marginTop: 10,
                    paddingLeft: 22,
                  }}
                >
                  <Field
                    label={
                      isList(g)
                        ? 'Món (ra một món theo % trong nhóm; số lượng mặc định 1, ra ngẫu nhiên trong khoảng; khóa / không khóa đặt cho cả nhóm ở vòng bên dưới, hay riêng từng món)'
                        : 'Món (ra đều một trong số này)'
                    }
                    grow
                  >
                    <GroupItems
                      g={g}
                      ctx={ctx}
                      total={won(gi)}
                      onChange={(fn) => set((d) => fn(d.groups[gi]))}
                      editing={open.has(gi)}
                      setEditing={(v) =>
                        setOpen((o) => {
                          const next = new Set(o)
                          if (v) next.add(gi)
                          else next.delete(gi)
                          return next
                        })
                      }
                    />
                  </Field>
                  {!isList(g) && (
                    <Field label="Số lượng">
                      <Space size={4}>
                        <InputNumber
                          size="small"
                          min={1}
                          value={g.min}
                          status={g.min > g.max ? 'error' : undefined}
                          aria-label="Số lượng ít nhất"
                          onChange={(v) => set((d) => void (d.groups[gi].min = Number(v ?? 1)))}
                          style={{ width: 72 }}
                        />
                        –
                        <InputNumber
                          size="small"
                          min={1}
                          value={g.max}
                          status={g.min > g.max ? 'error' : undefined}
                          aria-label="Số lượng nhiều nhất"
                          onChange={(v) => set((d) => void (d.groups[gi].max = Number(v ?? 1)))}
                          style={{ width: 72 }}
                        />
                      </Space>
                    </Field>
                  )}
                </div>
                <div style={{ display: 'flex', gap: 40, flexWrap: 'wrap', alignItems: 'flex-start', marginTop: 12, paddingLeft: 22 }}>
                  {hasGear(pools[gi], ctx) && (
                    <Field label="Phẩm chất trang bị ra">
                      <GroupQuality g={g} pins={pins} pinKey={`q-${ci}-${gi}`} onChange={(fn) => set((d) => fn(d.groups[gi]))} />
                    </Field>
                  )}
                  <Field label={isList(g) ? 'Khóa / Không khóa (cả nhóm)' : 'Khóa / Không khóa'}>
                    <GroupLock g={g} money={moneyOnly(pools[gi])} pins={pins} pinKey={`l-${ci}-${gi}`} onChange={(fn) => set((d) => fn(d.groups[gi]))} />
                  </Field>
                </div>
              </div>
            ))}
          </Space>
        </>
      )}
    </Card>
  )
}

/** Các rương của một nhóm cấp (`DropBand::chests`). */
export function ChestsEditor({ band, pctEvent, floorPct = 100, set }: { band: DropBand; pctEvent: number; floorPct?: number; set: (fn: (b: DropBand) => void) => void }) {
  const bands = useMemo(() => [band], [band])
  const ctx = useChestCtx(bands)
  const chests = band.chests ?? []
  return (
    <Space orientation="vertical" style={{ width: 0, minWidth: '100%' }} size={10}>
      {chests.map((c, ci) => (
        <ChestCard
          // Khoá theo cả số rương: xoá một rương thì các thẻ dựng lại, không mang trạng thái "Sửa từng món" của thẻ đã xoá.
          key={`${ci}/${chests.length}`}
          c={c}
          ci={ci}
          ctx={ctx}
          pctEvent={pctEvent}
          floorPct={floorPct}
          set={(fn) => set((b) => fn(b.chests![ci]))}
          onDelete={() =>
            set((b) => {
              b.chests!.splice(ci, 1)
              // Hết rương: về kiểu dòng rỗng (server không cho nhóm có cả hai, nhóm rỗng thì không bốc gì).
              if (!b.chests!.length) delete b.chests
            })
          }
        />
      ))}
      <Button size="small" icon={<PlusOutlined />} disabled={chests.length >= 5} onClick={() => set((b) => void (b.chests = [...(b.chests ?? []), newChest(`Rương ${(b.chests?.length ?? 0) + 1}`)]))}>
        Thêm rương
      </Button>
    </Space>
  )
}

/** Bảng vật phẩm, nhóm vật phẩm và tên món của các rương trong `bands`. */
export function useChestCtx(bands: DropBand[]): Ctx {
  const defs = useItemDefs()
  const groups = useItemGroups().data ?? []
  const ids = useMemo(() => bands.flatMap((b) => (b.chests ?? []).flatMap((c) => c.groups.flatMap((g) => [...g.items, ...(g.entries ?? []).map((e) => e.item)]))), [bands])
  const names = useMemo(() => {
    const m = new Map<number, ItemDef>()
    for (const id of ids) {
      const d = defs.map.get(id)
      if (d) m.set(id, d)
    }
    return m
  }, [ids, defs.map])
  return { defs, groups, names }
}

/** Màu tag "Trang bị cấp L" dùng lại ở tóm tắt. */
export const gearTag = (level: number, count: number | null) => ({
  color: gearTierTone(level),
  label: autoLabel(level, count),
})
