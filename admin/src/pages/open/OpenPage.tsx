import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, App, Button, Card, Form, Select, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { ShareHint, ShareInput, usePins } from '@/components/config/ShareInput'
import { addRow, removeRow } from '@/lib/rebalance'
import { CONFIG_KEY, useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminConfigService } from '@/services/adminConfig.service'
import { errorMessage } from '@/lib/apiError'
import { QUALITY_COLORS, QUALITY_NAMES, itemName as nameOf } from '@/lib/constants'
import type { ExchangeRules, OpenDef, OpenGift, ShopDef } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { CURRENCIES, OPEN_LIMITS, RARE_JUMP, expectedValue, feeValue, giftKey, giftProblem, giftValue, share, shares, shopPrices, totalWeight, type Prices } from './openMath'

const CURRENCY_OPTIONS = CURRENCIES.map((label, value) => ({ value, label }))
const QUALITY_OPTIONS = QUALITY_NAMES.map((label, value) => ({ value, label }))
const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`
const money = (v: number) => Math.round(v).toLocaleString('vi-VN')

/** Mở hộp (khoá `open`): trứng, rương, Bình Huyết Linh (Đầy). Danh sách hộp ở trên, bấm một hộp để sửa phí và bảng quà. */
export function OpenPage() {
  const { modal } = App.useApp()
  const cfg = useConfigDraft<OpenDef[]>('open')
  useLeaveGuard(cfg.dirty)
  const rows = useMemo(() => cfg.draft ?? [], [cfg.draft])
  const defaults = useMemo(() => new Map((cfg.info?.default ?? []).map((o) => [o.item, o])), [cfg.info])
  const [picked, setPicked] = useState(0)
  const at = Math.min(picked, Math.max(rows.length - 1, 0))
  const box = rows[at]
  const pins = usePins()
  const pinGroup = `${at}-${box?.item ?? 0}`
  const pinned = pins.get(pinGroup)
  const weights = box ? box.gifts.map((g) => g.weight) : []
  /** Đặt lại trọng số mọi quà của hộp đang chọn (sau khi sửa %, thêm, bỏ quà). */
  const setWeights = (o: OpenDef, w: number[]) => o.gifts.forEach((g, j) => void (g.weight = w[j]))
  /** Thêm quà: lấy phần của nó từ các quà chưa ghim, tổng vẫn 100%. */
  const addGift = (gift: Omit<OpenGift, 'weight'>) =>
    set((o) => {
      const w = addRow(o.gifts.map((g) => g.weight), pinned)
      o.gifts.push({ ...gift, weight: 0 })
      setWeights(o, w)
    })
  // Lượng tính ra Xu theo Đổi Lượng đang chạy (như cảnh báo của server); không đọc được thì 0.
  const exchange = useQuery({
    queryKey: [CONFIG_KEY, 'luong_exchange'],
    queryFn: () => AdminConfigService.get<ExchangeRules>('luong_exchange'),
    staleTime: 60_000,
  })
  const ex = exchange.data?.value
  const luong = ex && ex.luong > 0 ? ex.xu / ex.luong : 0
  // Món không có giá mua lại tính theo giá rẻ nhất ở cửa hàng NPC đang chạy (như server).
  const shops = useQuery({
    queryKey: [CONFIG_KEY, 'shops'],
    queryFn: () => AdminConfigService.get<ShopDef[]>('shops'),
    staleTime: 60_000,
  })
  const prices: Prices = useMemo(() => ({ luong, shop: shopPrices(shops.data?.value ?? [], luong) }), [luong, shops.data])
  const names = useItemNames(
    rows.flatMap((o) => [o.item, ...o.gifts.flatMap((g) => (g.gear ? g.gear.pools.flatMap((p) => p.items) : g.item != null ? [g.item] : []))]),
  )
  const itemName = (id: number) => nameOf(id, names.get(id)?.name)
  const dupBoxes = useMemo(() => {
    const seen = new Set<number>()
    const dup = new Set<number>()
    for (const o of rows) (seen.has(o.item) ? dup : seen).add(o.item)
    return dup
  }, [rows])

  const set = (fn: (o: OpenDef) => void) => mutate(cfg, (d) => fn(d[at]))
  const setGift = (i: number, fn: (g: OpenGift) => void) => set((o) => fn(o.gifts[i]))

  const listColumns: TableColumnsType<Keyed<OpenDef>> = [
    {
      title: 'Hộp',
      key: 'item',
      render: (_, o) => (
        <Space size={4} wrap>
          <span>{itemName(o.item)}</span>
          <Typography.Text type="secondary">#{o.item}</Typography.Text>
          {!defaults.has(o.item) ? (
            <Tag color="blue">mới</Tag>
          ) : JSON.stringify(defaults.get(o.item)) !== JSON.stringify(rows.find((x) => x.item === o.item)) ? (
            <Tag color="gold">sửa</Tag>
          ) : null}
          {dupBoxes.has(o.item) && <Tag color="red">trùng</Tag>}
        </Space>
      ),
    },
    { title: 'Phí', key: 'fee', align: 'right', render: (_, o) => (o.fee ? `${fmt(o.fee)} ${CURRENCIES[o.currency] ?? '?'}` : <Typography.Text type="secondary">miễn phí</Typography.Text>) },
    { title: 'Cấp', key: 'level', align: 'right', render: (_, o) => (o.level ? o.level : '') },
    { title: 'Số quà', key: 'gifts', align: 'right', render: (_, o) => o.gifts.length },
    {
      title: 'Kỳ vọng / lần',
      key: 'ev',
      align: 'right',
      className: 'col-computed',
      render: (_, o) => {
        const ev = expectedValue(o, names, prices)
        const fee = feeValue(o, luong)
        const over = o.fee > 0 && ev.value > fee
        return (
          <Space size={4}>
            <span className="num">
              {ev.rough ? 'ước ' : ''}
              {money(ev.value)} Xu
            </span>
            {o.fee > 0 && <Tag color={over ? 'gold' : 'default'}>{fee ? pct((ev.value * 100) / fee) : '—'} phí</Tag>}
          </Space>
        )
      },
    },
  ]

  const dflt = box ? defaults.get(box.item) : undefined
  const before = dflt ? shares(dflt) : new Map<string, number>()
  const now = box ? shares(box) : new Map<string, number>()

  const giftColumns: TableColumnsType<Keyed<OpenGift>> = [
    {
      title: '% ra',
      key: 'pct',
      width: 190,
      render: (_, g, i) => {
        const k = giftKey(g)
        const was = before.get(k)
        const jump = was != null ? (now.get(k) ?? 0) > was * RARE_JUMP : dflt != null
        return (
          <Space orientation="vertical" size={0}>
            <ShareInput
              label={`Quà ${i + 1}`}
              weights={weights}
              index={i}
              pinned={pinned}
              onPin={() => pins.toggle(pinGroup, i)}
              onChange={(w) => set((o) => setWeights(o, w))}
              showRaw={false}
            />
            {box && Math.abs(share(box, g) - (now.get(k) ?? 0)) > 0.005 && <Hint>cộng các dòng cùng quà: {pct(now.get(k) ?? 0)}</Hint>}
            {was != null && Math.abs((now.get(k) ?? 0) - was) > 0.005 && (
              <Typography.Text type={jump ? 'warning' : 'secondary'} style={{ fontSize: 12 }}>
                mặc định {pct(was)}
              </Typography.Text>
            )}
            {was == null && dflt && <Hint>mặc định không có</Hint>}
          </Space>
        )
      },
    },
    {
      title: <Typography.Text type="secondary">weight</Typography.Text>,
      key: 'weight',
      width: 100,
      render: (_, g, i) => (
        <IntInput size="small" aria-label="Weight" min={0} max={1_000_000_000} width={88} value={g.weight} status={g.weight > 0 ? undefined : 'error'} onChange={(v) => setGift(i, (x) => void (x.weight = v))} />
      ),
    },
    {
      title: 'Quà',
      key: 'gift',
      render: (_, g, i) =>
        g.gear ? (
          <GearGiftEditor gift={g} names={names} onChange={(fn) => setGift(i, (x) => fn(x.gear!))} />
        ) : (
          <ItemSelect money names={names} value={g.item ?? null} onChange={(v) => setGift(i, (x) => void (x.item = v))} style={{ width: 260 }} />
        ),
    },
    {
      title: 'Số lượng (bốc đều)',
      key: 'qty',
      render: (_, g, i) =>
        g.gear ? (
          <Hint>1 món</Hint>
        ) : (
          <Space size={4}>
            <IntInput size="small" aria-label="Ít nhất" min={0} max={OPEN_LIMITS.moneyMax} width={88} value={g.min} onChange={(v) => setGift(i, (x) => void (x.min = v))} />
            <Typography.Text type="secondary">–</Typography.Text>
            <IntInput size="small" aria-label="Nhiều nhất" min={0} max={OPEN_LIMITS.moneyMax} width={88} value={g.max} onChange={(v) => setGift(i, (x) => void (x.max = v))} />
          </Space>
        ),
    },
    {
      title: 'Giá trị TB',
      key: 'value',
      align: 'right',
      className: 'col-computed',
      render: (_, g) => {
        if (!box) return null
        const v = giftValue(box, g, names, prices)
        if (v.unpriced && !g.gear) return <Hint>chưa có giá</Hint>
        return (
          <span className="num">
            {v.rough ? 'ước ' : ''}
            {money(v.value)}
            {v.unpriced ? '+' : ''}
          </span>
        )
      },
    },
    {
      title: '',
      key: 'check',
      render: (_, g) => {
        const p = giftProblem(g, names)
        return p ? <Hint danger>{p}</Hint> : null
      },
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => (
        <Button
          type="text"
          danger
          size="small"
          icon={<DeleteOutlined />}
          aria-label="Bỏ quà"
          onClick={() => {
            set((o) => {
              const w = removeRow(o.gifts.map((g) => g.weight), i, pinned)
              o.gifts.splice(i, 1)
              setWeights(o, w)
            })
            pins.remove(pinGroup, i)
          }}
        />
      ),
    },
  ]

  const ev = box ? expectedValue(box, names, prices) : null
  const fee = box ? feeValue(box, luong) : 0
  const jumps = box
    ? [...now.entries()].filter(([k, v]) => (before.has(k) ? v > before.get(k)! * RARE_JUMP : dflt != null))
    : []

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Đập trứng, mở rương: mỗi lần mở trừ phí rồi ra đúng <b>một</b> phần quà chọn theo weight (số lượng bốc đều trong khoảng;
          quà trang bị bốc một món theo cấp, giới tính của nhân vật, mang hệ nhân vật, đã khoá). Server bốc quà, client chỉ nhận
          kết quả, nên đổi ở đây là người chơi thấy ngay (bảng phí OpenFees cũng theo bản mới). Số trong world.toml: Trứng Gà,
          Linh Điểu đo trên game gốc, còn lại suy luận (docs/rules/open.md).
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} extra={<Typography.Text type="secondary">{rows.length} hộp</Typography.Text>} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        <Table<Keyed<OpenDef>>
          rowKey="_key"
          size="small"
          columns={listColumns}
          dataSource={keyed(rows)}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          rowClassName={(_, i) => (i === at ? 'ant-table-row-selected' : '')}
          onRow={(_, i) => ({ onClick: () => setPicked(i ?? 0), style: { cursor: 'pointer' } })}
        />
        <Space wrap>
          <Button
            icon={<PlusOutlined />}
            onClick={() => {
              mutate(cfg, (d) => void d.push({ item: 1, fee: 0, currency: 0, level: 0, gifts: [{ weight: 1, item: 41, min: 100, max: 100 }] }))
              setPicked(rows.length)
            }}
          >
            Thêm hộp
          </Button>
        </Space>
        {box && (
          <Card
            size="small"
            title={
              <Space wrap>
                <span>
                  {itemName(box.item)} <Typography.Text type="secondary">#{box.item}</Typography.Text>
                </span>
                <Typography.Text type="secondary" style={{ fontWeight: 400 }}>
                  tổng weight {fmt(totalWeight(box))}
                </Typography.Text>
              </Space>
            }
            extra={
              <Button
                danger
                size="small"
                icon={<DeleteOutlined />}
                onClick={() =>
                  modal.confirm({
                    title: `Bỏ hộp ${itemName(box.item)}?`,
                    content: 'Món này sẽ không mở được nữa ("không mở được"). Chỉ đổi bản nháp; bấm Áp dụng mới có hiệu lực.',
                    okText: 'Bỏ',
                    okButtonProps: { danger: true },
                    cancelText: 'Thôi',
                    onOk: () => {
                      mutate(cfg, (d) => void d.splice(at, 1))
                      setPicked(0)
                    },
                  })
                }
              >
                Bỏ hộp
              </Button>
            }
          >
            <Space orientation="vertical" size={10} style={{ width: '100%' }}>
              <Form layout="inline" style={{ rowGap: 10 }}>
                <Form.Item label="Món hộp">
                  <ItemSelect names={names} value={box.item} status={dupBoxes.has(box.item) ? 'error' : undefined} onChange={(v) => set((o) => void (o.item = v))} style={{ width: 260 }} />
                </Form.Item>
                <Form.Item label="Phí">
                  <IntInput max={OPEN_LIMITS.feeMax} width={130} value={box.fee} onChange={(v) => set((o) => void (o.fee = v))} />
                </Form.Item>
                <Form.Item label="Tiền">
                  <Select value={box.currency} options={CURRENCY_OPTIONS} onChange={(v) => set((o) => void (o.currency = v))} style={{ width: 110 }} />
                </Form.Item>
                <Form.Item label="Cấp cần" tooltip="Cấp nhân vật thấp nhất được mở; 0 là không đòi">
                  <IntInput max={OPEN_LIMITS.levelMax} width={90} value={box.level} onChange={(v) => set((o) => void (o.level = v))} />
                </Form.Item>
              </Form>
              {ev && (
                <Alert
                  type={box.fee > 0 && ev.value > fee ? 'warning' : 'info'}
                  showIcon
                  title={
                    <span>
                      Kỳ vọng mỗi lần mở: {ev.rough ? <b>ước </b> : ''}
                      <b>{money(ev.value)} Xu</b> theo giá cửa hàng mua lại, không có thì giá rẻ nhất ở cửa hàng NPC (Xu, Xu khóa
                      tính thẳng{luong ? `, 1 Lượng = ${money(luong)} Xu theo Đổi Lượng` : ''})
                      {box.fee > 0 ? ` · phí ${money(fee)} Xu (${fee ? pct((ev.value * 100) / fee) : '—'})` : ' · không phí'}
                      {box.fee > 0 && ev.value > fee ? ' · kỳ vọng cao hơn phí' : ''}
                    </span>
                  }
                  description={
                    ev.rough
                      ? 'Ước: món chưa có giá nào (đá, nguyên liệu, trứng…) tính 0 nên kỳ vọng thật cao hơn; quà trang bị tính theo giá trung bình của các món mẫu trong bảng của cấp hộp (chưa tính +, phẩm chất).'
                      : undefined
                  }
                />
              )}
              {jumps.length > 0 && (
                <Alert
                  type="warning"
                  showIcon
                  title={`${jumps.length} quà ra nhiều hơn ${RARE_JUMP} lần so với mặc định (hay mới thêm). Server cảnh báo khi đó là quà hiếm: hộp, Đá cấp ≥ 5, trang bị Sử Thi.`}
                />
              )}
              <ShareHint />
              <Table<Keyed<OpenGift>>
                rowKey="_key"
                size="small"
                columns={giftColumns}
                dataSource={keyed(box.gifts, `${at}-`)}
                pagination={false}
                scroll={{ x: 'max-content' }}
                locale={{ emptyText: 'Chưa có quà: hộp không mở được' }}
              />
              <Space wrap>
                <Button size="small" icon={<PlusOutlined />} disabled={box.gifts.length >= OPEN_LIMITS.giftsMax} onClick={() => addGift({ item: 9, min: 1, max: 1 })}>
                  Thêm quà món
                </Button>
                <Button
                  size="small"
                  icon={<PlusOutlined />}
                  disabled={box.gifts.length >= OPEN_LIMITS.giftsMax}
                  onClick={() => addGift({ min: 1, max: 1, gear: { plus: 0, quality: 1, pools: [{ min_level: Math.max(box.level, 1), items: [] }] } })}
                >
                  Thêm quà trang bị
                </Button>
              </Space>
            </Space>
          </Card>
        )}
      </Space>
    </Card>
  )
}

/** Quà trang bị: cấp +, phẩm chất, các bảng theo cấp nhân vật. */
function GearGiftEditor({
  gift,
  names,
  onChange,
}: {
  gift: OpenGift
  names: ReturnType<typeof useItemNames>
  onChange: (fn: (g: NonNullable<OpenGift['gear']>) => void) => void
}) {
  const g = gift.gear!
  return (
    <Space orientation="vertical" size={6}>
      <Space wrap size={6}>
        <Tag color={QUALITY_COLORS[g.quality]}>Trang bị</Tag>
        <IntInput size="small" aria-label="Cấp +" prefix="+" max={OPEN_LIMITS.plusMax} width={72} value={g.plus} onChange={(v) => onChange((x) => void (x.plus = v))} />
        <Select size="small" aria-label="Phẩm chất" value={g.quality} options={QUALITY_OPTIONS} onChange={(v) => onChange((x) => void (x.quality = v))} style={{ width: 100 }} />
      </Space>
      {g.pools.map((p, j) => (
        <Space key={j} wrap size={4} align="start">
          <IntInput size="small" aria-label="Từ cấp nhân vật" prefix="cấp ≥" max={OPEN_LIMITS.levelMax} width={104} value={p.min_level} onChange={(v) => onChange((x) => void (x.pools[j].min_level = v))} />
          <ItemSelect mode="multiple" names={names} value={p.items} onChange={(v) => onChange((x) => void (x.pools[j].items = v))} style={{ width: 300 }} />
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {p.items.length} món
          </Typography.Text>
          <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ bảng" disabled={g.pools.length <= 1} onClick={() => onChange((x) => void x.pools.splice(j, 1))} />
        </Space>
      ))}
      <Button
        size="small"
        type="dashed"
        icon={<PlusOutlined />}
        disabled={g.pools.length >= OPEN_LIMITS.poolsMax}
        onClick={() => onChange((x) => void x.pools.push({ min_level: (x.pools[x.pools.length - 1]?.min_level ?? 0) + 50, items: [] }))}
      >
        Thêm bảng theo cấp
      </Button>
    </Space>
  )
}
