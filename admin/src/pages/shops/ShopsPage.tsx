import { useEffect, useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import {
  Alert,
  App,
  Button,
  Card,
  Col,
  Empty,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Space,
  Table,
  Tabs,
  Tag,
  Tree,
  Typography,
} from 'antd'
import { DeleteOutlined, HolderOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { ItemSelect, useAllItems, useItemNames } from '@/components/config/ItemSelect'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { AdminConfigService } from '@/services/adminConfig.service'
import { mutate } from '@/pages/drops/BandsEditor'
import type { Currency, ExchangeRules, ShopDef, ShopNpc, ShopRowDef } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { searchFilter } from '@/lib/text'
import {
  PAY_ITEM_PRICE_MAX,
  PRICE_MAX,
  SHOP_NAME_MAX,
  WEEK_MAX,
  priceEffect,
  setPayItem,
  setWeek,
  shopProblems,
  weekEffect,
} from '@/lib/shops'

const CURRENCIES: { value: Currency; label: string; color: string }[] = [
  { value: 0, label: 'Xu', color: 'gold' },
  { value: 1, label: 'Xu khóa', color: 'green' },
  { value: 2, label: 'Lượng', color: 'magenta' },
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
                  #{s.id} {s.name || <i>chưa đặt tên</i>}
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
  const defaults = cfg.info?.default.find((d) => d.id === shop.id)
  // Kiểm như server (`shops::config::problems`); món có thật chỉ kiểm khi đã tải cả bảng vật phẩm.
  const known = useMemo(() => (all.data ? new Set(all.data.map((d) => d.id)) : null), [all.data])
  const exists = known ? (id: number) => known.has(id) : undefined
  const problems = shopProblems(shop, (id) => names.get(id), exists)
  const pay = shop.pay_item ? payName(names, shop.pay_item) : ''
  const slotW = Math.max(62, 30 + 9 * Math.max(...shop.rows.map((r) => String(r.slot).length), 1))
  const dupSlots = useMemo(() => {
    const seen = new Set<number>()
    const dup = new Set<number>()
    for (const r of shop.rows) (seen.has(r.slot) ? dup : seen).add(r.slot)
    return dup
  }, [shop.rows])
  const [dragFrom, setDragFrom] = useState<number | null>(null)
  const [dragOver, setDragOver] = useState<number | null>(null)
  // Kéo dòng `from` tới chỗ `to`: gói Shop gửi dòng theo thứ tự này; ô (số gửi khi mua, lấy từ game gốc) giữ nguyên.
  const move = (from: number, to: number) => {
    if (from === to || to < 0 || to >= shop.rows.length) return
    set((s) => {
      const [row] = s.rows.splice(from, 1)
      s.rows.splice(to, 0, row)
    })
  }

  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={12}>
      <Space wrap align="end">
        <Form.Item label="Tên" style={{ margin: 0 }} validateStatus={shop.name.trim() ? undefined : 'error'}>
          <Input value={shop.name} maxLength={SHOP_NAME_MAX} onChange={(e) => set((s) => void (s.name = e.target.value))} style={{ width: 220 }} />
        </Form.Item>
        <Form.Item label="NPC" style={{ margin: 0 }}>
          <Select
            showSearch={searchFilter}
            value={shop.npc}
            onChange={(v) => set((s) => void (s.npc = v))}
            style={{ width: 260 }}
            options={(npcs ?? []).map((n) => ({ value: n.id, label: `${n.name} · ${n.mapName} · #${n.id}` }))}
          />
        </Form.Item>
        <Form.Item label="Trả bằng" style={{ margin: 0 }}>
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
            style={{ width: 130 }}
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
      <Table<Keyed<ShopRowDef>>
        rowKey="_key"
        size="small"
        pagination={false}
        dataSource={keyed(shop.rows)}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Cửa hàng phải có ít nhất một dòng hàng' }}
        onRow={(_, i) => ({
          onDragOver: (e) => {
            if (dragFrom == null || i == null) return
            e.preventDefault()
            if (dragOver !== i) setDragOver(i)
          },
          onDrop: (e) => {
            e.preventDefault()
            if (dragFrom != null && i != null) move(dragFrom, i)
            setDragFrom(null)
            setDragOver(null)
          },
          className: i === dragFrom ? 'dragging' : i === dragOver && dragFrom != null ? 'drop-target' : undefined,
        })}
        columns={[
          {
            title: '',
            width: 36,
            render: (_, r, i) => (
              <span
                className="drag-handle"
                role="button"
                tabIndex={0}
                draggable
                aria-label={`Kéo để đổi thứ tự dòng ô ${r.slot}; phím mũi tên lên, xuống cũng được`}
                title="Kéo để đổi thứ tự (mũi tên lên, xuống)"
                onDragStart={(e) => {
                  e.dataTransfer.effectAllowed = 'move'
                  setDragFrom(i)
                }}
                onDragEnd={() => {
                  setDragFrom(null)
                  setDragOver(null)
                }}
                onKeyDown={(e) => {
                  if (e.key === 'ArrowUp' || e.key === 'ArrowDown') {
                    e.preventDefault()
                    move(i, e.key === 'ArrowUp' ? i - 1 : i + 1)
                  }
                }}
              >
                <HolderOutlined />
              </span>
            ),
          },
          {
            title: 'Ô',
            width: slotW + 14,
            // Ô của Cửa hàng Lôi Đài là 1000000000 + n (đo DS1): ô số rộng theo số dài nhất.
            render: (_, r, i) => (
              <InputNumber
                min={0}
                value={r.slot}
                status={dupSlots.has(r.slot) ? 'error' : undefined}
                onChange={(v) => set((s) => void (s.rows[i].slot = Number(v ?? 0)))}
                style={{ width: slotW }}
              />
            ),
          },
          {
            title: 'Món',
            render: (_, r, i) => (
              <ItemSelect names={names} value={r.item} onChange={(v) => set((s) => void (s.rows[i].item = v))} style={{ width: 230 }} />
            ),
          },
          {
            title: 'Giá',
            width: 150,
            render: (_, r, i) => {
              const before = defaults?.rows.find((d) => d.slot === r.slot && d.item === r.item)?.price
              const sell = names.get(r.item)?.sell
              const low = !shop.pay_item && sell != null && (r.currency ?? shop.currency) === 0 && r.price < sell
              const bad = r.price < 1 || r.price > (shop.pay_item ? PAY_ITEM_PRICE_MAX : PRICE_MAX)
              return (
                <Space orientation="vertical" size={0}>
                  <InputNumber
                    min={1}
                    value={r.price}
                    status={bad || low ? 'error' : undefined}
                    formatter={dots}
                    parser={undots}
                    onChange={(v) => set((s) => void (s.rows[i].price = Number(v ?? 0)))}
                    style={{ width: 136 }}
                  />
                  <Typography.Text type={bad ? 'danger' : undefined} style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
                    {priceEffect(shop, r, pay, currencyOf(r.currency ?? shop.currency).label)}
                  </Typography.Text>
                  {before != null && before !== r.price && (
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      mặc định {num(before)}
                    </Typography.Text>
                  )}
                  {!shop.pay_item && sell != null && sell > 0 && (
                    <Typography.Text type={low ? 'danger' : 'secondary'} style={{ fontSize: 12 }}>
                      NPC mua lại {num(sell)} Xu
                    </Typography.Text>
                  )}
                </Space>
              )
            },
          },
          {
            title: 'Tiền',
            width: 150,
            render: (_, r, i) =>
              shop.pay_item ? (
                // Cả cửa hàng trả bằng vật phẩm: `currency` của dòng không dùng tới.
                <Tag color="purple" style={{ marginInlineEnd: 0 }}>
                  {pay}
                </Tag>
              ) : (
                <Select
                  value={r.currency ?? -1}
                  onChange={(v) =>
                    set((s) => {
                      if (v === -1) delete s.rows[i].currency
                      else s.rows[i].currency = v as Currency
                    })
                  }
                  style={{ width: 138 }}
                  popupMatchSelectWidth={false}
                  options={[
                    { value: -1, label: 'Như cửa hàng' },
                    ...CURRENCIES.map(({ value, label }) => ({ value, label })),
                  ]}
                />
              ),
          },
          {
            title: 'Giới hạn tuần',
            width: 150,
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
                    aria-label={`Giới hạn tuần ô ${r.slot}`}
                    formatter={dots}
                    parser={undots}
                    onChange={(v) => set((s) => setWeek(s.rows[i], Number(v ?? 0)))}
                    style={{ width: 110 }}
                  />
                  <Typography.Text type={week ? undefined : 'secondary'} style={{ fontSize: 12 }}>
                    {weekEffect(r)}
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
            render: (_, __, i) => <Button type="text" danger icon={<DeleteOutlined />} onClick={() => set((s) => void s.rows.splice(i, 1))} />,
          },
        ]}
      />
      <Button
        icon={<PlusOutlined />}
        onClick={() =>
          set((s) => {
            const slot = s.rows.reduce((m, r) => Math.max(m, r.slot), 0) + 1
            // Cửa hàng trả bằng vật phẩm: giá tối đa 999 (core PAY_ITEM_PRICE_MAX).
            const price = s.pay_item ? Math.min(s.rows[s.rows.length - 1]?.price ?? 1, PAY_ITEM_PRICE_MAX) : 1000
            s.rows.push({ slot, item: s.rows[s.rows.length - 1]?.item ?? 1, price })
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
      {!!shop.pay_item && (
        <Alert
          type="info"
          showIcon
          title={`Mọi dòng trả bằng ${pay} lấy trong túi (chồng khoá trừ trước); món mua về bị khoá giao dịch. Giá 1–${PAY_ITEM_PRICE_MAX}, không so với giá NPC mua lại.`}
        />
      )}
      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
        Ô là số gửi khi mua (không phải mã món), lấy từ game gốc; giữ nguyên ô của món cũ. Kéo dòng (hay phím mũi tên ở tay
        nắm) để đổi thứ tự hiện trong cửa hàng, ô không đổi. Giới hạn tuần là số món mỗi nhân vật mua được mỗi tuần (làm mới 0
        giờ thứ Hai), 0 là không giới hạn; cửa hàng có dòng giới hạn thì ô hàng trong game ghi còn/giới hạn. Đổi cửa hàng lúc
        người chơi đang mở thì lần mua đó bị từ chối và họ nhận cửa hàng mới, nên không ai mua nhầm.
      </Typography.Text>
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
        Đổi Lượng lấy Xu hay Xu khóa ở một NPC. Số 0 là tắt lựa chọn đó; NPC 0 là tắt hẳn.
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
        {field('luong', 'Số Lượng mỗi lần đổi', 'Người chơi trả bấy nhiêu Lượng')}
        {field('xu', 'Nhận Xu', '0 là không cho đổi ra Xu')}
        {field('xu_khoa', 'Nhận Xu khóa', '0 là không cho đổi ra Xu khóa')}
      </Form>
      {e.luong > 0 && (e.xu > 0 || e.xu_khoa > 0) && (
        <Alert
          type="info"
          showIcon
          title={`1 Lượng = ${[e.xu ? `${num(Math.round(e.xu / e.luong))} Xu` : '', e.xu_khoa ? `${num(Math.round(e.xu_khoa / e.luong))} Xu khóa` : '']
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
            label: <span>Đổi Lượng {dot(exchange.dirty, exchange.info?.overridden)}</span>,
            children: <ExchangeTab cfg={exchange} />,
          },
        ]}
      />
    </Card>
  )
}
