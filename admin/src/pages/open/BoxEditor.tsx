import { useMemo, useState, type ReactNode } from 'react'
import { Alert, Button, Card, Form, Select, Space, Switch, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { ShareHint, ShareInput, usePins } from '@/components/config/ShareInput'
import { GiftWheel } from '@/components/config/GiftWheel'
import { TERM_DAYS_MAX } from '@/lib/term'
import { LockCell } from '@/components/config/LockCell'
import { LOCK_SCALE, lockMode, lockOf, setLockMode, setLockRate } from '@/lib/lock'
import { addRow, removeRow } from '@/lib/rebalance'
import { chooseProblem, PICK_MAX, pickProblem, setChoose, setPick, simpleBox } from '@/lib/chooseBox'
import { ChooseBoxForm } from './ChooseBoxForm'
import { QUALITY_COLORS, QUALITY_NAMES, itemName as nameOf } from '@/lib/constants'
import type { ItemDef, OpenDef, OpenGift } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { CURRENCY_OPTIONS, MONEY, OPEN_LIMITS, RARE_JUMP, expectedValue, feeValue, giftKey, giftProblem, giftValue, share, shares, totalWeight, usesMarket } from './openMath'
import { MARKET_DAYS, usePrices } from './usePrices'
import { MARKET_NOTE, dropKey, money, pct, withMissing } from './openText'
import { OneIn, RateLegend, barColor } from '@/components/config/Explain'
import { RollItems, gearPresets, useItemDefs } from '@/pages/drops/RollItems'
import { GAME } from '@/theme'

const QUALITY_OPTIONS = QUALITY_NAMES.map((label, value) => ({ value, label }))

/**
 * Dữ liệu chung của các trang sửa bảng quà của hộp (Mở hộp, Sự kiện Noel): tên món, giá, và ghim, ô đang mở giữ theo hộp khi chuyển
 * hộp. `rows` là bản nháp, `defaultRows` là mặc định world.toml, `edit` sửa hộp thứ `at` của nháp.
 */
export function useBoxes(rows: OpenDef[], defaultRows: OpenDef[] | undefined, edit: (at: number, fn: (o: OpenDef) => void) => void) {
  const defaults = useMemo(() => new Map((defaultRows ?? []).map((o) => [o.item, o])), [defaultRows])
  const pins = usePins()
  const { prices, kim, missing } = usePrices()
  const defs = useItemDefs()
  // Dòng trang bị đang mở "Sửa từng món": "hộp-quà-bảng" (giữ theo dòng, xoá quà thì dời theo).
  const [openPools, setOpenPools] = useState<Set<string>>(() => new Set())
  /** Hộp có trong mặc định (world.toml) nhưng bản đang chạy chưa có: bản sửa lưu trước khi thêm hộp mới (rương thú cưng,
   * rương cánh...) thay cả khoá `open`, nên hộp mới không mở được cho tới khi thêm vào đây. */
  const absent = useMemo(() => [...defaults.values()].filter((o) => !rows.some((r) => r.item === o.item)), [defaults, rows])
  const names = useItemNames([
    ...absent.map((o) => o.item),
    ...rows.flatMap((o) => [o.item, ...o.gifts.flatMap((g) => (g.gear ? g.gear.pools.flatMap((p) => p.items) : g.item != null ? [g.item] : []))]),
  ])
  const itemName = (id: number) => nameOf(id, names.get(id)?.name)
  const dupBoxes = useMemo(() => {
    const seen = new Set<number>()
    const dup = new Set<number>()
    for (const o of rows) (seen.has(o.item) ? dup : seen).add(o.item)
    return dup
  }, [rows])
  return { edit, rows, defaults, absent, names, itemName, dupBoxes, pins, prices, kim, missing, defs, openPools, setOpenPools }
}

export type Boxes = ReturnType<typeof useBoxes>

/** Phí và bảng quà của hộp thứ `at`. `giftsOnly`: hộp không có phí, cấp riêng (hộp sự kiện), chỉ hiện bảng quà. */
export function BoxEditor({ b, at, extra, giftsOnly }: { b: Boxes; at: number; extra?: ReactNode; giftsOnly?: boolean }) {
  const { edit, rows, defaults, names, itemName, dupBoxes, pins, prices, kim, missing, defs, openPools, setOpenPools } = b
  const box = rows[at]
  // Hộp chọn loại đang mở bảng đầy đủ (mã món hộp); mặc định chỉ hiện form gọn.
  const [detailed, setDetailed] = useState<number | null>(null)
  const pinGroup = `${at}-${box?.item ?? 0}`
  const pinned = pins.get(pinGroup)
  const weights = box ? box.gifts.map((g) => g.weight) : []
  /** Đặt lại trọng số mọi quà của hộp đang chọn (sau khi sửa %, thêm, bỏ quà). */
  const setWeights = (o: OpenDef, w: number[]) => o.gifts.forEach((g, j) => void (g.weight = w[j]))
  const set = (fn: (o: OpenDef) => void) => edit(at, fn)
  const setGift = (i: number, fn: (g: OpenGift) => void) => set((o) => fn(o.gifts[i]))
  /** Thêm quà: lấy phần của nó từ các quà chưa ghim, tổng vẫn 100%. */
  const addGift = (gift: Omit<OpenGift, 'weight'>) =>
    set((o) => {
      const w = addRow(o.gifts.map((g) => g.weight), pinned)
      o.gifts.push({ ...gift, weight: 0 })
      setWeights(o, w)
    })

  // "Trang bị cấp L" chép danh sách đang dùng ở các hộp khác (dòng đầu gặp), không có thì mọi trang bị của cấp.
  const presets = gearPresets(
    rows.map((o) => ({ min_level: 0, max_level: 0, rolls: o.gifts.flatMap((g) => (g.gear ? g.gear.pools.map((p) => ({ chance: 0, items: p.items, min: 1, max: 1, quality: 0 })) : [])) })),
    defs,
  )
  const isCostume = (id?: number | null) => id != null && names.get(id)?.slot === 'costume'
  const giftLabel = (g: OpenGift) =>
    g.gear
      ? `Trang bị +${g.gear.plus} ${QUALITY_NAMES[g.gear.quality] ?? ''}`
      : `${itemName(g.item ?? 0)}${g.min === g.max ? ` ×${fmt(g.min)}` : ` ×${fmt(g.min)}–${fmt(g.max)}`}${g.days ? ` (${g.days} ngày)` : ''}`
  const dflt = box ? defaults.get(box.item) : undefined
  const before = dflt ? shares(dflt) : new Map<string, number>()
  const now = box ? shares(box) : new Map<string, number>()

  const giftColumns: TableColumnsType<Keyed<OpenGift>> = [
    {
      title: '% ra',
      key: 'pct',
      width: 360,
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
            />
            {box && <OneIn p={share(box, g) / 100} unit="lần mở" />}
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
      title: 'Quà',
      key: 'gift',
      render: (_, g, i) =>
        g.gear ? (
          <GearGiftEditor
            gift={g}
            choose={!!box?.choose}
            names={names}
            defs={defs}
            presets={presets}
            editing={(j) => openPools.has(`${at}-${i}-${j}`)}
            setEditing={(j, v) =>
              setOpenPools((o) => {
                const next = new Set(o)
                if (v) next.add(`${at}-${i}-${j}`)
                else next.delete(`${at}-${i}-${j}`)
                return next
              })
            }
            onChange={(fn) => setGift(i, (x) => fn(x.gear!))}
            onRemovePool={(j) => setOpenPools((o) => dropKey(o, [at, i], j))}
          />
        ) : (
          <ItemSelect money names={names} value={g.item ?? null} onChange={(v) =>
              setGift(i, (x) => {
                x.item = v
                // Tiền vào ví, không có khoá: bỏ tỉ lệ khoá (server từ chối tiền có lock_rate, ô Khóa cũng ẩn).
                if (MONEY.has(v)) delete x.lock_rate
                if (!isCostume(v)) delete x.days
              })
            }
            style={{ width: 260 }} />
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
    ...(box?.gifts.some((g) => isCostume(g.item) || g.days)
      ? [
          {
            title: 'Hạn dùng',
            key: 'days',
            render: (_: unknown, g: Keyed<OpenGift>, i: number) =>
              isCostume(g.item) || g.days ? (
                <Space orientation="vertical" size={2}>
                  <IntInput
                    size="small"
                    aria-label={`Hạn dùng quà ${i + 1}`}
                    min={0}
                    max={TERM_DAYS_MAX}
                    width={100}
                    suffix="ngày"
                    value={g.days ?? 0}
                    onChange={(v) =>
                      setGift(i, (x) => {
                        if (v > 0) x.days = v
                        else delete x.days
                      })
                    }
                  />
                  {!g.days && <Hint>vĩnh viễn</Hint>}
                </Space>
              ) : null,
          },
        ]
      : []),
    {
      title: 'Khóa',
      key: 'lock',
      width: 160,
      render: (_, g, i) => {
        if (g.item != null && MONEY.has(g.item)) return <Hint>tiền vào ví</Hint>
        const rate = lockOf(g, LOCK_SCALE)
        return (
          <LockCell
            mode={lockMode(g)}
            rate={rate}
            autoLabel="Mặc định"
            label={`Khóa giao dịch quà ${i + 1}`}
            pins={pins}
            pinKey={`open-${pinGroup}-lock-${i}`}
            onMode={(m) => setGift(i, (x) => setLockMode(x, m))}
            onRate={(r) => setGift(i, (x) => setLockRate(x, r))}
          />
        )
      },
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
        // Quà trang bị: có món mẫu nào trong bảng của cấp hộp lấy giá Chợ trời (như `usesMarket` của cả hộp).
        const fromMarket = usesMarket({ ...box, gifts: [g] }, names, prices)
        return (
          <Space orientation="vertical" size={0} style={{ alignItems: 'flex-end' }}>
            <span className="num">
              {v.rough ? 'ước ' : ''}
              {money(v.value)}
              {v.unpriced ? '+' : ''}
            </span>
            {fromMarket && (
              <Tooltip title={`${g.gear ? 'Có món mẫu' : 'Món'} không có giá cửa hàng: lấy giá trung vị mỗi cái ở Chợ trời ${MARKET_DAYS} ngày qua (tab Chợ trời → Giá)`}>
                <Hint>giá Chợ trời</Hint>
              </Tooltip>
            )}
          </Space>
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
            setOpenPools((o) => dropKey(o, [at], i))
          }}
        />
      ),
    },
  ]

  const ev = box ? withMissing(expectedValue(box, names, prices), missing) : null
  const fee = box ? feeValue(box, kim) : 0
  const boxMarket = box ? usesMarket(box, names, prices) : false
  const jumps = box
    ? [...now.entries()].filter(([k, v]) => (before.has(k) ? v > before.get(k)! * RARE_JUMP : dflt != null))
    : []

  if (!box) return null
  const simple = giftsOnly || detailed === box.item ? null : simpleBox(box, defs.list)
  if (simple)
    return (
      <Card
        size="small"
        title={
          <span>
            {itemName(box.item)} <Typography.Text type="secondary">#{box.item}</Typography.Text>
          </span>
        }
        extra={extra}
      >
        <ChooseBoxForm box={box} simple={simple} defs={defs.list} set={set} pins={pins} pinKey={`open-${pinGroup}-lock-0`} />
        <Button type="link" size="small" style={{ display: 'block', paddingInline: 0, marginTop: 8 }} onClick={() => setDetailed(box.item)}>
          Sửa chi tiết (phí, từng món, tỉ lệ)
        </Button>
      </Card>
    )
  const chooseError = chooseProblem(box)
  const pickError = pickProblem(box)
  const full = box.gifts.length >= (box.choose ? 1 : box.pick ? PICK_MAX : OPEN_LIMITS.giftsMax)
  // Hộp chọn món: người chơi lấy đúng món đã chọn, nên tỉ lệ, vòng % không có nghĩa; giá trị so với phí là quà đáng giá nhất.
  const random = !box.pick
  return (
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
      extra={extra}
    >
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        {!giftsOnly && (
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
            <Form.Item label="Người chơi chọn loại đồ" tooltip="Bật: mở hộp thì hiện menu Nón, Áo, Vũ khí, Nhẫn… để chọn loại, món trong loại đó bốc ngẫu nhiên. Tắt: bốc ngẫu nhiên trong cả bảng.">
              <Space>
                <Switch aria-label="Người chơi chọn loại đồ" checked={!!box.choose} onChange={(v) => set((o) => setChoose(o, v))} />
                {chooseError && <Hint danger>{chooseError}</Hint>}
              </Space>
            </Form.Item>
            <Form.Item
              label="Người chơi chọn món"
              tooltip={`Bật: mở hộp thì hiện các quà (icon, tên) để người chơi chạm chọn đúng một món, ví dụ chọn thú cưng, chọn cánh. Chỉ quà món, không lặp, tối đa ${PICK_MAX} quà; tỉ lệ không dùng. Tắt: bốc ngẫu nhiên theo tỉ lệ.`}
            >
              <Space>
                <Switch aria-label="Người chơi chọn món" checked={!!box.pick} onChange={(v) => set((o) => setPick(o, v))} />
                {pickError && <Hint danger>{pickError}</Hint>}
              </Space>
            </Form.Item>
          </Form>
        )}
        {detailed === box.item && simpleBox(box, defs.list) && (
          <Button size="small" onClick={() => setDetailed(null)}>
            Về form gọn
          </Button>
        )}
        {box.pick && (
          <Alert
            type="info"
            showIcon
            title={`Hộp chọn món: game hiện ${box.gifts.length} quà theo thứ tự trong bảng, người chơi chọn một và nhận đúng món đó (số lượng, hạn dùng, khóa như cột bên dưới). Cột % ra không dùng.`}
          />
        )}
        {ev && (
          <Alert
            type={box.fee > 0 && ev.value > fee ? 'warning' : 'info'}
            showIcon
            title={
              <span>
                {random ? 'Kỳ vọng mỗi lần mở' : 'Quà đáng giá nhất người chơi chọn được'}: {ev.rough ? <b>ước </b> : ''}
                <b>{money(ev.value)} Xu</b> theo giá cửa hàng mua lại, không có thì giá rẻ nhất ở cửa hàng NPC (Xu
                tính thẳng{kim ? `, 1 Kim = ${money(kim)} Xu theo Đổi Kim` : ''}; không có giá nào thì lấy trung vị Chợ trời {MARKET_DAYS} ngày)
                {box.fee > 0 ? ` · phí ${money(fee)} Xu (${fee ? pct((ev.value * 100) / fee) : '—'})` : ' · không phí'}
                {box.fee > 0 && ev.value > fee ? (random ? ' · kỳ vọng cao hơn phí' : ' · cao hơn phí') : ''}
              </span>
            }
            description={
              ev.rough || boxMarket ? (
                <>
                  {ev.rough &&
                    `Ước: món chưa có giá nào (đá, nguyên liệu, trứng…) tính 0 nên kỳ vọng thật cao hơn; quà trang bị tính theo giá trung bình của các món mẫu trong bảng của cấp hộp (chưa tính +, phẩm chất).${missing ? ' Thiếu quyền xem Cửa hàng/Đổi Kim/Chợ trời: Kim, giá cửa hàng NPC hay giá Chợ trời cũng tính 0.' : ''}`}
                  {ev.rough && boxMarket && ' '}
                  {boxMarket && MARKET_NOTE}
                </>
              ) : undefined
            }
          />
        )}
        {random && jumps.length > 0 && (
          <Alert
            type="warning"
            showIcon
            title={`${jumps.length} quà ra nhiều hơn ${RARE_JUMP} lần so với mặc định (hay mới thêm). Server cảnh báo khi đó là quà hiếm: hộp, Đá cấp ≥ 5, trang bị Sử Thi.`}
          />
        )}
        {random && <ShareHint />}
        {random && <RateLegend />}
        {random && <GiftWheel
          parts={box.gifts.map((g, i) => ({
            label: giftLabel(g),
            value: g.weight,
            color: g.gear ? GAME.quality[g.gear.quality] ?? barColor(i) : barColor(i),
          }))}
        />}
        <Table<Keyed<OpenGift>>
          rowKey="_key"
          size="small"
          columns={random ? giftColumns : giftColumns.filter((c) => c.key !== 'pct' && c.key !== 'value')}
          dataSource={keyed(box.gifts, `${at}-`)}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Chưa có quà: hộp không mở được' }}
        />
        <Space wrap>
          <Button size="small" icon={<PlusOutlined />} disabled={full} onClick={() => addGift({ item: 9, min: 1, max: 1 })}>
            Thêm quà món
          </Button>
          <Button
            size="small"
            icon={<PlusOutlined />}
            disabled={full || !!box.pick}
            onClick={() => addGift({ min: 1, max: 1, gear: { plus: 0, quality: 1, pools: [{ min_level: Math.max(box.level, 1), items: [] }] } })}
          >
            Thêm quà trang bị
          </Button>
        </Space>
      </Space>
    </Card>
  )
}

/** Quà trang bị: cấp +, phẩm chất, các bảng theo cấp nhân vật. */
function GearGiftEditor({
  gift,
  choose,
  names,
  defs,
  presets,
  editing,
  setEditing,
  onChange,
  onRemovePool,
}: {
  gift: OpenGift
  /** Hộp chọn loại đồ. */
  choose: boolean
  names: Map<number, ItemDef>
  defs: ReturnType<typeof useItemDefs>
  presets: Map<number, number[]>
  editing: (pool: number) => boolean
  setEditing: (pool: number, v: boolean) => void
  onChange: (fn: (g: NonNullable<OpenGift['gear']>) => void) => void
  onRemovePool: (pool: number) => void
}) {
  const g = gift.gear!
  return (
    <Space orientation="vertical" size={6}>
      <Space wrap size={6}>
        <Tag color={QUALITY_COLORS[g.quality]}>Trang bị</Tag>
        <IntInput size="small" aria-label="Cấp +" prefix="+" max={OPEN_LIMITS.plusMax} width={72} value={g.plus} onChange={(v) => onChange((x) => void (x.plus = v))} />
        <Select size="small" aria-label="Phẩm chất" value={g.quality} options={QUALITY_OPTIONS} onChange={(v) => onChange((x) => void (x.quality = v))} style={{ width: 100 }} />
        {g.plus > OPEN_LIMITS.gearPlusMax && <Hint>trang bị cấp 151 ra +{g.plus}, món khác ra +{OPEN_LIMITS.gearPlusMax}</Hint>}
      </Space>
      {g.pools.map((p, j) => (
        <Space key={j} wrap size={4} align="start">
          <IntInput size="small" aria-label="Từ cấp nhân vật" prefix="cấp ≥" max={OPEN_LIMITS.levelMax} width={104} value={p.min_level} onChange={(v) => onChange((x) => void (x.pools[j].min_level = v))} />
          <RollItems
            items={p.items}
            names={names}
            defs={defs}
            presets={presets}
            money={false}
            bySlot={choose}
            width={300}
            editing={editing(j)}
            setEditing={(v) => setEditing(j, v)}
            onChange={(v) => onChange((x) => void (x.pools[j].items = v))}
          />
          <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ bảng" disabled={g.pools.length <= 1} onClick={() => {
              onChange((x) => void x.pools.splice(j, 1))
              onRemovePool(j)
            }}
          />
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
