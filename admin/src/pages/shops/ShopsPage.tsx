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
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { AdminConfigService } from '@/services/adminConfig.service'
import { mutate } from '@/pages/drops/BandsEditor'
import type { Currency, ExchangeRules, ShopDef, ShopNpc, ShopRowDef } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { searchFilter } from '@/lib/text'

const CURRENCIES: { value: Currency; label: string; color: string }[] = [
  { value: 0, label: 'Xu', color: 'gold' },
  { value: 1, label: 'Xu khóa', color: 'green' },
  { value: 2, label: 'Lượng', color: 'magenta' },
]
const currencyOf = (c: number) => CURRENCIES.find((x) => x.value === c) ?? CURRENCIES[0]
const num = (v: number) => v.toLocaleString('vi-VN')
/** Giá tối đa khi trả bằng vật phẩm (core `shops::PAY_ITEM_PRICE_MAX`). */
const PAY_ITEM_PRICE_MAX = 999
/** Mã 65535 dành cho danh sách cửa hàng của NPC (core `NPC_LIST_SHOP`). */
const SHOP_ID_MAX = 65534
const PRICE_MAX = 1_000_000_000_000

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
                    Vật phẩm #{s.pay_item}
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
  }, [shops, npcs, filterItem, defaults])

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
  const names = useItemNames(shop.rows.map((r) => r.item))
  const defaults = cfg.info?.default.find((d) => d.id === shop.id)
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
          <Input value={shop.name} maxLength={100} onChange={(e) => set((s) => void (s.name = e.target.value))} style={{ width: 220 }} />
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
        <Form.Item label="Tiền" style={{ margin: 0 }}>
          <Select
            value={shop.currency}
            onChange={(v) => set((s) => void (s.currency = v))}
            style={{ width: 120 }}
            options={CURRENCIES.map(({ value, label }) => ({ value, label }))}
          />
        </Form.Item>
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
            width: 76,
            render: (_, r, i) => (
              <InputNumber
                min={0}
                value={r.slot}
                status={dupSlots.has(r.slot) ? 'error' : undefined}
                onChange={(v) => set((s) => void (s.rows[i].slot = Number(v ?? 0)))}
                style={{ width: 62 }}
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
              return (
                <Space orientation="vertical" size={0}>
                  <InputNumber
                    min={1}
                    max={shop.pay_item ? PAY_ITEM_PRICE_MAX : PRICE_MAX}
                    value={r.price}
                    status={r.price < 1 || low ? 'error' : undefined}
                    formatter={(v) => `${v}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}
                    parser={(v) => Number((v ?? '').replace(/\./g, ''))}
                    onChange={(v) => set((s) => void (s.rows[i].price = Number(v ?? 0)))}
                    style={{ width: 136 }}
                  />
                  {before != null && before !== r.price && (
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      mặc định {num(before)}
                    </Typography.Text>
                  )}
                  {sell != null && sell > 0 && (
                    <Typography.Text type={low ? 'danger' : 'secondary'} style={{ fontSize: 12 }}>
                      NPC mua lại {num(sell)} Xu
                    </Typography.Text>
                  )}
                </Space>
              )
            },
          },
          {
            title: shop.pay_item ? `Tiền: vật phẩm #${shop.pay_item}` : 'Tiền',
            width: 150,
            render: (_, r, i) =>
              shop.pay_item ? (
                // Cửa hàng trả bằng vật phẩm (Lôi Đài): sửa pay_item, week trong world.toml.
                <span>{r.week ? `${r.week} / tuần` : 'không giới hạn tuần'}</span>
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
      {dupSlots.size > 0 && <Alert type="error" showIcon title={`Ô trùng: ${[...dupSlots].join(', ')}`} />}
      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
        Ô là số gửi khi mua (không phải mã món), lấy từ game gốc; giữ nguyên ô của món cũ. Kéo dòng (hay phím mũi tên ở tay
        nắm) để đổi thứ tự hiện trong cửa hàng, ô không đổi. Đổi cửa hàng lúc người chơi đang mở thì lần mua đó bị từ chối và
        họ nhận cửa hàng mới, nên không ai mua nhầm.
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
        formatter={(v) => `${v}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}
        parser={(v) => Number((v ?? '').replace(/\./g, ''))}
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
