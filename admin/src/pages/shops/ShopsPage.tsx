import { useEffect, useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import {
  Alert,
  App,
  Button,
  Card,
  Col,
  Dropdown,
  Empty,
  Form,
  Input,
  InputNumber,
  Modal,
  Popover,
  Row,
  Select,
  Space,
  Switch,
  Table,
  Tabs,
  Tag,
  Tree,
  Typography,
} from 'antd'
import { DeleteOutlined, DownOutlined, PlusOutlined, SortAscendingOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { ConfigBar } from '@/components/config/ConfigBar'
import { ShareWheel } from '@/components/config/ShareDonut'
import { usePins, type Pins } from '@/components/config/ShareInput'
import { DragHandle, SortableRow, SortableRows } from '@/components/config/SortableTable'
import { ItemSelect, useAllItems, useItemNames } from '@/components/config/ItemSelect'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { AdminConfigService } from '@/services/adminConfig.service'
import { mutate } from '@/pages/drops/BandsEditor'
import type { Currency, ExchangeRules, GearTuning, ShopDef, ShopNpc, ShopRowDef } from '@/types'
import type { Keyed } from '@/lib/keyed'
import { QUALITY_NAMES } from '@/lib/constants'
import { BRAND } from '@/theme'
import { searchFilter } from '@/lib/text'
import {
  LOCK_SCALE,
  PAY_ITEM_PRICE_MAX,
  PRICE_MAX,
  SHOP_NAME_MAX,
  WEEK_MAX,
  gameOrder,
  lockEffect,
  lockMode,
  moveRow,
  nextSlot,
  rowCurrency,
  rowLock,
  rowPay,
  setLockMode,
  setLockRate,
  setPayItem,
  setWeek,
  shopLockEffect,
  shopProblems,
  shortShopName,
  sortRows,
  weekEffect,
  xuKhoaLeak,
  type LockMode,
  type RowSort,
} from '@/lib/shops'

const CURRENCIES: { value: Currency; label: string; color: string }[] = [
  { value: 0, label: 'Xu', color: 'gold' },
  { value: 1, label: 'Xu khóa', color: 'green' },
  { value: 2, label: 'Ken', color: 'magenta' },
]
const currencyOf = (c: number) => CURRENCIES.find((x) => x.value === c) ?? CURRENCIES[0]
const num = (v: number) => v.toLocaleString('vi-VN')
/** Mã 65535 dành cho danh sách cửa hàng của NPC (core `NPC_LIST_SHOP`). */
const SHOP_ID_MAX = 65534
/** Ô "Trả bằng" chọn vật phẩm (không phải `currency`). */
const PAY_ITEM = -1
/** Vật phẩm gợi ý khi chuyển sang trả bằng vật phẩm: Lệnh bài Lôi Đài (cửa hàng 14 của world.toml). */
const DEFAULT_PAY_ITEM = 716
const dots = (v: number | string | undefined) => `${v}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')
const undots = (v: string | undefined) => Number((v ?? '').replace(/\./g, ''))

/** Tên vật phẩm trả (đã tải) hay "Vật phẩm #id". */
const payName = (names: Map<number, { name: string }>, id: number) => names.get(id)?.name ?? `Vật phẩm #${id}`

function useNpcs() {
  return useQuery({ queryKey: ['admin-config', 'shop-npcs'], queryFn: AdminConfigService.shopNpcs, staleTime: 5 * 60_000 })
}

function npcLabel(npcs: ShopNpc[] | undefined, id: number) {
  const n = npcs?.find((x) => x.id === id)
  return n ? `${n.name} · ${n.mapName}` : `NPC #${id}`
}

/** Thẻ khoá ngắn ở cây cửa hàng: vàng khi có khoá, xám khi không. */
function LockTag({ text }: { text: string }) {
  const free = text === 'Không khóa'
  return (
    <Tag color={free ? undefined : 'gold'} variant="outlined" style={{ marginInlineEnd: 0 }}>
      {text}
    </Tag>
  )
}

/** Cây NPC → cửa hàng; lọc theo món thì chỉ còn cửa hàng bán món đó. */
function ShopTree({
  shops,
  npcs,
  selected,
  onSelect,
  filterItem,
  defaults,
}: {
  shops: ShopDef[]
  npcs?: ShopNpc[]
  selected: number | null
  onSelect: (id: number) => void
  filterItem: number | null
  defaults: ShopDef[]
}) {
  const payNames = useItemNames(shops.flatMap((s) => (s.pay_item ? [s.pay_item] : [])))
  const treeData = useMemo(() => {
    const shown = filterItem == null ? shops : shops.filter((s) => s.rows.some((r) => r.item === filterItem))
    const byNpc = new Map<number, ShopDef[]>()
    for (const s of shown) byNpc.set(s.npc, [...(byNpc.get(s.npc) ?? []), s])
    return [...byNpc.entries()]
      .sort((a, b) => a[0] - b[0])
      .map(([npc, list]) => ({
        key: `npc-${npc}`,
        selectable: false,
        title: (
          <Typography.Text strong>
            {npcLabel(npcs, npc)} <Typography.Text type="secondary">({list.length})</Typography.Text>
          </Typography.Text>
        ),
        children: list.map((s) => {
          const def = defaults.find((d) => d.id === s.id)
          const edited = !def || JSON.stringify(def) !== JSON.stringify(s)
          return {
            key: s.id,
            title: (
              <Space size={4}>
                <span>
                  #{s.id} {s.name ? shortShopName(s.name, s.pay_item ? '' : currencyOf(s.currency).label) : <i>chưa đặt tên</i>}
                </span>
                {s.pay_item ? (
                  <Tag color="purple" style={{ marginInlineEnd: 0 }}>
                    {payName(payNames, s.pay_item)}
                  </Tag>
                ) : (
                  <Tag color={currencyOf(s.currency).color} style={{ marginInlineEnd: 0 }}>
                    {currencyOf(s.currency).label}
                  </Tag>
                )}
                <LockTag text={shopLockEffect(s)} />
                {s.sort_price && <Tag style={{ marginInlineEnd: 0 }}>giá ↑</Tag>}
                {!def ? <Tag color="blue">mới</Tag> : edited ? <Tag color="gold">sửa</Tag> : null}
              </Space>
            ),
          }
        }),
      }))
  }, [shops, npcs, filterItem, defaults, payNames])

  if (!treeData.length) return <Empty description={filterItem == null ? 'Chưa có cửa hàng' : 'Không cửa hàng nào bán món này'} />
  return (
    <Tree
      blockNode
      defaultExpandAll
      key={`${filterItem}-${treeData.length}`}
      selectedKeys={selected != null ? [selected] : []}
      onSelect={(keys) => keys.length && onSelect(Number(keys[0]))}
      treeData={treeData}
    />
  )
}

/** Màu hai miếng của vòng khoá: khoá vàng kim, không khoá ngọc bích (như tab Chế tạo). */
const LOCK_COLORS = [BRAND.primary, BRAND.success]

const LOCK_MODES: { value: LockMode; label: string }[] = [
  { value: 'auto', label: 'Theo tiền trả' },
  { value: 'locked', label: 'Luôn khóa' },
  { value: 'free', label: 'Không khóa' },
  { value: 'random', label: 'Ngẫu nhiên' },
]

const SORTS: { key: RowSort; label: string }[] = [
  { key: 'price-asc', label: 'Giá tăng dần' },
  { key: 'price-desc', label: 'Giá giảm dần' },
  { key: 'level', label: 'Theo cấp món' },
  { key: 'name', label: 'Theo tên (A → Z)' },
  { key: 'default', label: 'Về thứ tự mặc định (game gốc)' },
]

/** Ô "Vị trí": giữ số đang gõ, chỉ dời dòng khi Enter hay rời ô (gõ "12" không dời về 1 trước). */
function PositionInput({
  value,
  max,
  disabled,
  label,
  onMove,
}: {
  value: number
  max: number
  disabled: boolean
  label: string
  onMove: (to: number) => void
}) {
  const [typed, setTyped] = useState<number | null>(null)
  const commit = () => {
    if (typed != null && typed !== value) onMove(Math.max(1, Math.min(max, typed)))
    setTyped(null)
  }
  return (
    <InputNumber
      min={1}
      max={max}
      precision={0}
      value={typed ?? value}
      disabled={disabled}
      aria-label={label}
      onChange={(v) => setTyped(v == null ? null : Number(v))}
      onPressEnter={commit}
      onBlur={commit}
      style={{ width: 62 }}
    />
  )
}

/** Ô "Khóa" của một dòng: bốn kiểu; Ngẫu nhiên mở vòng tròn kéo % (Khóa / Không khóa). */
function LockCell({
  shop,
  row,
  onMode,
  onRate,
  pins,
  pinKey,
}: {
  shop: ShopDef
  row: ShopRowDef
  onMode: (m: LockMode) => void
  onRate: (rate: number) => void
  pins: Pins
  pinKey: string
}) {
  const mode = lockMode(row)
  const rate = rowLock(shop, row)
  const leak = xuKhoaLeak(shop, row)
  return (
    <Space orientation="vertical" size={2}>
      <Select<LockMode>
        value={mode}
        onChange={onMode}
        options={LOCK_MODES}
        style={{ width: 138 }}
        popupMatchSelectWidth={false}
        status={leak ? 'warning' : undefined}
        aria-label={`Khóa giao dịch món mua về, ô ${row.slot}`}
      />
      {mode === 'random' ? (
        <Popover
          trigger="click"
          title="Món mua về: Khóa / Không khóa"
          content={
            <Space orientation="vertical" size={6}>
              <ShareWheel
                names={['Khóa', 'Không khóa']}
                colors={LOCK_COLORS}
                weights={[rate, LOCK_SCALE - rate]}
                onChange={(w) => {
                  const t = w[0] + w[1]
                  onRate(t ? (w[0] * LOCK_SCALE) / t : 0)
                }}
                pins={pins}
                pinKey={pinKey}
                label="Món mua về"
                center={lockEffect(shop, row).replace('Khóa ', '')}
                caption="khóa"
                size={112}
                nameWidth={80}
              />
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                Mua nhiều món một lần thì mỗi món bốc riêng.
              </Typography.Text>
            </Space>
          }
        >
          <Button size="small" style={{ width: 138 }}>
            {lockEffect(shop, row)} · sửa %
          </Button>
        </Popover>
      ) : (
        <Typography.Text type="secondary" style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
          {mode === 'auto' ? `→ ${lockEffect(shop, row).toLowerCase()}` : lockEffect(shop, row)}
        </Typography.Text>
      )}
      {leak && (
        <Typography.Text type="warning" style={{ fontSize: 12, maxWidth: 170, display: 'block' }}>
          Trả Xu khóa mà ra đồ không khóa: người chơi đổi được Xu khóa ra đồ bán được
        </Typography.Text>
      )}
    </Space>
  )
}

function ShopEditor({
  cfg,
  shop,
  index,
  npcs,
  onDeleted,
}: {
  cfg: ConfigDraft<ShopDef[]>
  shop: ShopDef
  index: number
  npcs?: ShopNpc[]
  onDeleted: () => void
}) {
  const { modal } = App.useApp()
  const set = (fn: (s: ShopDef) => void) => mutate(cfg, (d) => fn(d[index]))
  const names = useItemNames([...shop.rows.map((r) => r.item), ...(shop.pay_item ? [shop.pay_item] : [])])
  const all = useAllItems()
  const gear = useQuery({
    queryKey: ['admin-config', 'gear'],
    queryFn: () => AdminConfigService.get<GearTuning>('gear'),
    staleTime: 60_000,
  })
  const pins = usePins()
  const [showSlots, setShowSlots] = useState(false)
  const defaults = cfg.info?.default.find((d) => d.id === shop.id)
  // Kiểm như server (`shops::config::problems`); món có thật chỉ kiểm khi đã tải cả bảng vật phẩm.
  const known = useMemo(() => (all.data ? new Set(all.data.map((d) => d.id)) : null), [all.data])
  const exists = known ? (id: number) => known.has(id) : undefined
  const problems = shopProblems(shop, (id) => names.get(id), exists)
  const pay = shop.pay_item ? payName(names, shop.pay_item) : ''
  const shopPayLabel = shop.pay_item ? pay : currencyOf(shop.currency).label
  const slotW = Math.max(62, 30 + 9 * Math.max(...shop.rows.map((r) => String(r.slot).length), 1))
  const dupSlots = useMemo(() => {
    const seen = new Set<number>()
    const dup = new Set<number>()
    for (const r of shop.rows) (seen.has(r.slot) ? dup : seen).add(r.slot)
    return dup
  }, [shop.rows])
  // Vị trí người chơi thấy (1, 2, …): `sort_price` thì server tự xếp, không theo thứ tự kéo.
  const position = useMemo(() => {
    const m = new Map<ShopRowDef, number>()
    gameOrder(shop).forEach((r, i) => m.set(r, i + 1))
    return m
  }, [shop])
  const ids = shop.rows.map((_, i) => `row-${i}`)
  const move = (from: number, to: number) => set((s) => moveRow(s, from, to))
  const quality = gear.data?.value?.shop_quality
  const npcName = npcLabel(npcs, shop.npc)
  const gearRows = shop.rows.filter((r) => names.get(r.item)?.kind === 'Trang bị').length

  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={12}>
      <Alert
        type="info"
        showIcon
        title={
          <span>
            Người chơi nói chuyện với <b>{npcName}</b> → chọn <b>{shop.name || 'cửa hàng chưa đặt tên'}</b> → thấy{' '}
            <b>{shop.rows.length} món</b> theo thứ tự <b>Vị trí</b> dưới đây.
            {shop.sort_price && ' Server tự xếp theo loại tiền rồi giá tăng dần.'}
          </span>
        }
        description={
          gearRows > 0 && (
            <span>
              Trang bị mua về: phẩm chất <b>{quality != null ? QUALITY_NAMES[quality] : '…'}</b>, mang <b>hệ của người mua</b>, chỉ số phụ
              bốc ngẫu nhiên. Phẩm chất đặt ở trang <Link to="/gear">Trang bị</Link>.
            </span>
          )
        }
      />
      <Space wrap align="end">
        <Form.Item label="Tên" style={{ margin: 0 }} validateStatus={shop.name.trim() ? undefined : 'error'}>
          <Input
            value={shop.name}
            maxLength={SHOP_NAME_MAX}
            onChange={(e) => set((s) => void (s.name = e.target.value))}
            style={{ width: 220 }}
          />
        </Form.Item>
        <Form.Item label="NPC" style={{ margin: 0 }}>
          <Select
            showSearch={searchFilter}
            value={shop.npc}
            onChange={(v) => set((s) => void (s.npc = v))}
            style={{ width: 260 }}
            options={(npcs ?? []).map((n) => ({
              value: n.id,
              label: `${n.name} · ${n.mapName} · #${n.id}`,
            }))}
          />
        </Form.Item>
        <Form.Item label="Trả bằng (mặc định của các dòng)" style={{ margin: 0 }}>
          <Select<number>
            value={shop.pay_item ? PAY_ITEM : shop.currency}
            onChange={(v) =>
              set((s) => {
                if (v === PAY_ITEM) setPayItem(s, s.pay_item || defaults?.pay_item || DEFAULT_PAY_ITEM)
                else {
                  setPayItem(s, 0)
                  s.currency = v as Currency
                }
              })
            }
            style={{ width: 150 }}
            options={[...CURRENCIES.map(({ value, label }) => ({ value, label })), { value: PAY_ITEM, label: 'Vật phẩm' }]}
          />
        </Form.Item>
        {!!shop.pay_item && (
          <Form.Item label="Vật phẩm trả" style={{ margin: 0 }} validateStatus={exists && !exists(shop.pay_item) ? 'error' : undefined}>
            <ItemSelect
              aria-label="Vật phẩm trả"
              names={names}
              value={shop.pay_item}
              onChange={(v) => set((s) => setPayItem(s, v))}
              style={{ width: 240 }}
            />
          </Form.Item>
        )}
        <Button
          danger
          icon={<DeleteOutlined />}
          onClick={() =>
            modal.confirm({
              title: `Xoá cửa hàng #${shop.id} ${shop.name}?`,
              content: 'Chỉ xoá trong bản nháp; bấm Áp dụng mới có hiệu lực.',
              okText: 'Xoá',
              okButtonProps: { danger: true },
              cancelText: 'Thôi',
              onOk: () => {
                mutate(cfg, (d) => void d.splice(index, 1))
                onDeleted()
              },
            })
          }
        >
          Xoá cửa hàng
        </Button>
      </Space>
      <Space wrap size={16} align="center">
        <Dropdown
          disabled={shop.sort_price}
          menu={{
            items: SORTS.map(({ key, label }) => ({
              key,
              label,
              disabled: key === 'default' && !defaults,
            })),
            onClick: ({ key }) => set((s) => void (s.rows = sortRows(s, key as RowSort, (id) => names.get(id), defaults?.rows))),
          }}
        >
          <Button icon={<SortAscendingOutlined />}>
            Sắp xếp <DownOutlined />
          </Button>
        </Dropdown>
        <Space size={6}>
          <Switch
            size="small"
            checked={!!shop.sort_price}
            onChange={(on) =>
              set((s) => {
                if (on) s.sort_price = true
                else delete s.sort_price
              })
            }
            aria-label="Luôn sắp theo giá"
          />
          <Typography.Text>Luôn sắp theo giá</Typography.Text>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            (server tự xếp mỗi lần gửi cửa hàng: Xu, Xu khóa, Ken, vật phẩm; giá tăng dần)
          </Typography.Text>
        </Space>
        <Space size={6}>
          <Switch size="small" checked={showSlots} onChange={setShowSlots} aria-label="Hiện cột Ô" />
          <Typography.Text type="secondary">Hiện cột Ô (nâng cao)</Typography.Text>
        </Space>
      </Space>
      <SortableRows ids={ids} onMove={move} disabled={!!shop.sort_price}>
        <Table<Keyed<ShopRowDef>>
          rowKey="_key"
          size="small"
          pagination={false}
          dataSource={shop.rows.map((r, i) => ({ ...r, _key: ids[i] }))}
          components={{ body: { row: SortableRow } }}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Cửa hàng phải có ít nhất một dòng hàng' }}
          columns={[
            {
              title: '',
              width: 40,
              render: (_, r) => <DragHandle label={`Kéo để đổi vị trí của ${names.get(r.item)?.name ?? `món #${r.item}`}`} />,
            },
            {
              title: 'Vị trí',
              width: 76,
              render: (_, r, i) => (
                <PositionInput
                  value={position.get(shop.rows[i]) ?? i + 1}
                  max={shop.rows.length}
                  disabled={!!shop.sort_price}
                  label={`Vị trí trong cửa hàng của ${names.get(r.item)?.name ?? `món #${r.item}`}`}
                  onMove={(to) => move(i, to - 1)}
                />
              ),
            },
            ...(showSlots
              ? [
                  {
                    title: 'Ô',
                    width: slotW + 14,
                    // Ô của Cửa hàng Lôi Đài là 1000000000 + n (đo DS1): ô số rộng theo số dài nhất.
                    render: (_: unknown, r: ShopRowDef, i: number) => (
                      <InputNumber
                        min={0}
                        value={r.slot}
                        status={dupSlots.has(r.slot) ? 'error' : undefined}
                        onChange={(v) => set((s) => void (s.rows[i].slot = Number(v ?? 0)))}
                        style={{ width: slotW }}
                      />
                    ),
                  },
                ]
              : []),
            {
              title: 'Món',
              render: (_, r, i) => (
                <Space orientation="vertical" size={2}>
                  <ItemSelect names={names} value={r.item} onChange={(v) => set((s) => void (s.rows[i].item = v))} style={{ width: 220 }} />
                  <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                    {[
                      rowPay(shop, r).kind === 'item'
                        ? `${num(r.price)} ${pay}`
                        : `${num(r.price)} ${currencyOf(rowCurrency(shop, r)).label}`,
                      lockEffect(shop, r),
                      weekEffect(r),
                    ].join(' · ')}
                  </Typography.Text>
                </Space>
              ),
            },
            {
              title: 'Tiền',
              width: 170,
              render: (_, r, i) => (
                <Space orientation="vertical" size={2}>
                  <Select
                    value={r.currency ?? -1}
                    onChange={(v) =>
                      set((s) => {
                        if (v === -1) delete s.rows[i].currency
                        else s.rows[i].currency = v as Currency
                      })
                    }
                    style={{ width: 156 }}
                    popupMatchSelectWidth={false}
                    aria-label={`Tiền trả của ${names.get(r.item)?.name ?? `món #${r.item}`}`}
                    options={[
                      { value: -1, label: 'Như cửa hàng' },
                      ...CURRENCIES.map(({ value, label }) => ({
                        value,
                        label,
                      })),
                    ]}
                  />
                  {r.currency == null && (
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      → {shopPayLabel}
                    </Typography.Text>
                  )}
                </Space>
              ),
            },
            {
              title: 'Giá',
              width: 150,
              render: (_, r, i) => {
                const before = defaults?.rows.find((d) => d.slot === r.slot && d.item === r.item)?.price
                const sell = names.get(r.item)?.sell
                const p = rowPay(shop, r)
                const xu = p.kind === 'wallet' && p.currency === 0
                const low = xu && sell != null && r.price < sell
                const bad = r.price < 1 || r.price > (p.kind === 'item' ? PAY_ITEM_PRICE_MAX : PRICE_MAX)
                return (
                  <Space orientation="vertical" size={0}>
                    <InputNumber
                      min={1}
                      value={r.price}
                      status={bad || low ? 'error' : undefined}
                      formatter={dots}
                      parser={undots}
                      aria-label={`Giá của ${names.get(r.item)?.name ?? `món #${r.item}`}`}
                      onChange={(v) => set((s) => void (s.rows[i].price = Number(v ?? 0)))}
                      style={{ width: 136 }}
                    />
                    {before != null && before !== r.price && (
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        mặc định {num(before)}
                      </Typography.Text>
                    )}
                    {xu && sell != null && sell > 0 && (
                      <Typography.Text type={low ? 'danger' : 'secondary'} style={{ fontSize: 12 }}>
                        NPC mua lại {num(sell)} Xu
                      </Typography.Text>
                    )}
                  </Space>
                )
              },
            },
            {
              title: 'Khóa',
              width: 160,
              render: (_, r, i) => (
                <LockCell
                  shop={shop}
                  row={r}
                  pins={pins}
                  pinKey={`shop-${shop.id}-lock-${r.slot}`}
                  onMode={(m) => set((s) => setLockMode(s.rows[i], m))}
                  onRate={(rate) => set((s) => setLockRate(s.rows[i], rate))}
                />
              ),
            },
            {
              title: 'Giới hạn tuần',
              width: 140,
              render: (_, r, i) => {
                const before = defaults?.rows.find((d) => d.slot === r.slot && d.item === r.item)?.week ?? 0
                const week = r.week ?? 0
                return (
                  <Space orientation="vertical" size={0}>
                    <InputNumber
                      min={0}
                      max={WEEK_MAX}
                      precision={0}
                      value={week}
                      aria-label={`Giới hạn tuần của ${names.get(r.item)?.name ?? `món #${r.item}`}`}
                      formatter={dots}
                      parser={undots}
                      onChange={(v) => set((s) => setWeek(s.rows[i], Number(v ?? 0)))}
                      style={{ width: 110 }}
                    />
                    <Typography.Text type={week ? undefined : 'secondary'} style={{ fontSize: 12 }}>
                      {week ? `tối đa ${num(week)}/tuần` : '0 = không giới hạn'}
                    </Typography.Text>
                    {defaults && before !== week && (
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        mặc định {before ? num(before) : 'không giới hạn'}
                      </Typography.Text>
                    )}
                  </Space>
                )
              },
            },
            {
              title: '',
              width: 50,
              render: (_, r, i) => (
                <Button
                  type="text"
                  danger
                  icon={<DeleteOutlined />}
                  aria-label={`Bỏ dòng ${names.get(r.item)?.name ?? `món #${r.item}`}`}
                  onClick={() => set((s) => void s.rows.splice(i, 1))}
                />
              ),
            },
          ]}
        />
      </SortableRows>
      <Button
        icon={<PlusOutlined />}
        onClick={() =>
          set((s) => {
            const last = s.rows[s.rows.length - 1]
            // Cửa hàng trả bằng vật phẩm: giá tối đa 999 (core PAY_ITEM_PRICE_MAX).
            const price = s.pay_item ? Math.min(last?.price ?? 1, PAY_ITEM_PRICE_MAX) : 1000
            s.rows.push({ slot: nextSlot(s), item: last?.item ?? 1, price })
          })
        }
      >
        Thêm dòng hàng
      </Button>
      {problems.length > 0 && (
        <Alert
          type="error"
          showIcon
          title="Server sẽ từ chối bản này"
          description={
            <ul style={{ margin: 0, paddingInlineStart: 18 }}>
              {problems.map((p, k) => (
                <li key={k}>{p}</li>
              ))}
            </ul>
          }
        />
      )}
      <Typography.Paragraph type="secondary" style={{ fontSize: 12.5, margin: 0 }}>
        <b>Tiền</b>: "Như cửa hàng" theo ô Trả bằng ở trên; chọn Xu, Xu khóa hay Ken thì riêng dòng đó trả bằng tiền ấy (cả ở cửa hàng trả
        bằng vật phẩm). <b>Khóa</b>: "Theo tiền trả" như game gốc (Xu khóa hay vật phẩm thì khóa, Xu hay Ken thì không); Ngẫu nhiên thì mỗi
        món bốc riêng theo %. <b>Vị trí</b>: kéo tay nắm hay gõ số; Sắp xếp xếp lại cả cửa hàng trong bản nháp. Giá trả bằng vật phẩm 1–
        {PAY_ITEM_PRICE_MAX}, lấy trong túi (chồng khóa trừ trước). Giới hạn tuần làm mới 0 giờ thứ Hai. Đổi cửa hàng lúc người chơi đang mở
        thì lần mua đó bị từ chối và họ nhận cửa hàng mới, nên không ai mua nhầm.
      </Typography.Paragraph>
    </Space>
  )
}

function AddShopModal({
  open,
  onClose,
  npcs,
  onAdd,
}: {
  open: boolean
  onClose: () => void
  npcs?: ShopNpc[]
  onAdd: (v: { npc: number; name: string; currency: Currency }) => void
}) {
  const [form] = Form.useForm<{ npc: number; name: string; currency: Currency }>()
  return (
    <Modal
      title="Thêm cửa hàng"
      open={open}
      onCancel={onClose}
      okText="Thêm vào nháp"
      cancelText="Thôi"
      destroyOnHidden
      onOk={async () => {
        const v = await form.validateFields().catch(() => null)
        if (!v) return
        onAdd(v)
        form.resetFields()
      }}
    >
      <Form form={form} layout="vertical" initialValues={{ currency: 0 }} preserve={false}>
        <Form.Item name="npc" label="NPC" rules={[{ required: true, message: 'Chọn NPC' }]}>
          <Select
            showSearch={searchFilter}
            options={(npcs ?? []).map((n) => ({
              value: n.id,
              label: `${n.name} · ${n.mapName} · #${n.id}${n.shops ? ` · ${n.shops} cửa hàng` : ''}`,
            }))}
          />
        </Form.Item>
        <Form.Item name="name" label="Tên" rules={[{ required: true, whitespace: true, max: 100, message: 'Tên 1–100 ký tự' }]}>
          <Input placeholder="Ví dụ: Tạp hoá" />
        </Form.Item>
        <Form.Item name="currency" label="Tiền">
          <Select options={CURRENCIES.map(({ value, label }) => ({ value, label }))} />
        </Form.Item>
      </Form>
    </Modal>
  )
}

function ShopsTab({ cfg }: { cfg: ConfigDraft<ShopDef[]> }) {
  const npcs = useNpcs()
  const shops = useMemo(() => cfg.draft ?? [], [cfg.draft])
  const [selected, setSelected] = useState<number | null>(null)
  const [filterItem, setFilterItem] = useState<number | null>(null)
  const [adding, setAdding] = useState(false)
  const filterNames = useItemNames(filterItem != null ? [filterItem] : [])
  const index = shops.findIndex((s) => s.id === selected)

  useEffect(() => {
    if (selected == null && shops.length) setSelected(shops[0].id)
  }, [selected, shops])

  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={16}>
      <ConfigBar cfg={cfg} extra={<Typography.Text type="secondary">{shops.length} cửa hàng</Typography.Text>} />
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={7} xxl={6}>
          <Space orientation="vertical" style={{ width: '100%' }} size={10}>
            <Space.Compact style={{ width: '100%' }}>
              <ItemSelect names={filterNames} value={filterItem} onChange={setFilterItem} placeholder="Lọc theo món" style={{ width: '100%' }} />
              {filterItem != null && <Button onClick={() => setFilterItem(null)}>Bỏ lọc</Button>}
            </Space.Compact>
            <Button block icon={<PlusOutlined />} onClick={() => setAdding(true)}>
              Thêm cửa hàng
            </Button>
            <ShopTree
              shops={shops}
              npcs={npcs.data}
              selected={selected}
              onSelect={setSelected}
              filterItem={filterItem}
              defaults={cfg.info?.default ?? []}
            />
          </Space>
        </Col>
        <Col xs={24} xl={17} xxl={18}>
          {index < 0 ? (
            <Empty description="Chọn một cửa hàng bên trái" />
          ) : (
            <ShopEditor cfg={cfg} shop={shops[index]} index={index} npcs={npcs.data} onDeleted={() => setSelected(null)} />
          )}
        </Col>
      </Row>
      <AddShopModal
        open={adding}
        onClose={() => setAdding(false)}
        npcs={npcs.data}
        onAdd={(v) => {
          const used = new Set(shops.map((s) => s.id))
          let id = 1
          while (used.has(id) && id < SHOP_ID_MAX) id++
          mutate(cfg, (d) => void d.push({ id, npc: v.npc, name: v.name.trim(), currency: v.currency, rows: [{ slot: 1, item: 1, price: 1000 }] }))
          setSelected(id)
          setFilterItem(null)
          setAdding(false)
        }}
      />
    </Space>
  )
}

function ExchangeTab({ cfg }: { cfg: ConfigDraft<ExchangeRules> }) {
  const npcs = useNpcs()
  const e = cfg.draft
  const set = (fn: (d: ExchangeRules) => void) => mutate(cfg, fn)
  if (!e) return null
  const field = (key: 'luong' | 'xu' | 'xu_khoa', label: string, help: string) => (
    <Form.Item label={label} extra={help} style={{ marginBottom: 12 }}>
      <InputNumber
        min={0}
        max={PRICE_MAX}
        value={e[key]}
        formatter={dots}
        parser={undots}
        onChange={(v) => set((d) => void (d[key] = Number(v ?? 0)))}
        style={{ width: 220 }}
      />
    </Form.Item>
  )
  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={16}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Đổi Ken lấy Xu hay Xu khóa ở một NPC. Số 0 là tắt lựa chọn đó; NPC 0 là tắt hẳn.
      </Typography.Paragraph>
      <ConfigBar cfg={cfg} />
      <Form layout="vertical" style={{ maxWidth: 520 }}>
        <Form.Item label="NPC" style={{ marginBottom: 12 }}>
          <Select
            showSearch={searchFilter}
            value={e.npc}
            onChange={(v) => set((d) => void (d.npc = v))}
            options={[{ value: 0, label: 'Không có (tắt)' }, ...(npcs.data ?? []).map((n) => ({ value: n.id, label: `${n.name} · ${n.mapName} · #${n.id}` }))]}
          />
        </Form.Item>
        {field('luong', 'Số Ken mỗi lần đổi', 'Người chơi trả bấy nhiêu Ken')}
        {field('xu', 'Nhận Xu', '0 là không cho đổi ra Xu')}
        {field('xu_khoa', 'Nhận Xu khóa', '0 là không cho đổi ra Xu khóa')}
      </Form>
      {e.luong > 0 && (e.xu > 0 || e.xu_khoa > 0) && (
        <Alert
          type="info"
          showIcon
          title={`1 Ken = ${[e.xu ? `${num(Math.round(e.xu / e.luong))} Xu` : '', e.xu_khoa ? `${num(Math.round(e.xu_khoa / e.luong))} Xu khóa` : '']
            .filter(Boolean)
            .join(' hay ')}`}
        />
      )}
    </Space>
  )
}

export function ShopsPage() {
  const shops = useConfigDraft<ShopDef[]>('shops')
  const exchange = useConfigDraft<ExchangeRules>('luong_exchange')
  useLeaveGuard(shops.dirty || exchange.dirty)
  const dot = (dirty: boolean, overridden?: boolean) =>
    dirty ? <Tag color="blue">nháp</Tag> : overridden ? <Tag color="gold">đã sửa</Tag> : null
  return (
    <Card>
      <Tabs
        items={[
          {
            key: 'shops',
            label: <span>Cửa hàng NPC {dot(shops.dirty, shops.info?.overridden)}</span>,
            children: <ShopsTab cfg={shops} />,
          },
          {
            key: 'exchange',
            label: <span>Đổi Ken {dot(exchange.dirty, exchange.info?.overridden)}</span>,
            children: <ExchangeTab cfg={exchange} />,
          },
        ]}
      />
    </Card>
  )
}
