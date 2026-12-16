import { useMemo, useState } from 'react'
import { Alert, App, Button, Card, Form, Select, Space, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PlayerActionsLink } from '@/components/PlayerActionsLink'
import { ActionStatsCard } from '@/pages/stats/actionStats'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { ShareHint, ShareInput, usePins } from '@/components/config/ShareInput'
import { GiftWheel } from '@/components/config/GiftWheel'
import { TERM_DAYS_MAX } from '@/lib/term'
import { LockCell } from '@/components/config/LockCell'
import { LOCK_SCALE, lockMode, lockOf, setLockMode, setLockRate } from '@/lib/lock'
import { addRow, removeRow } from '@/lib/rebalance'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import { QUALITY_COLORS, QUALITY_NAMES, itemName as nameOf } from '@/lib/constants'
import type { ItemDef, OpenDef, OpenGift } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { CURRENCIES, MONEY, OPEN_LIMITS, RARE_JUMP, expectedValue, feeValue, giftKey, giftProblem, giftValue, share, shares, totalWeight, usesMarket } from './openMath'
import { MARKET_DAYS, usePrices } from './usePrices'
import { OneIn, RateLegend, barColor } from '@/components/config/Explain'
import { RollItems, gearPresets, useItemDefs } from '@/pages/drops/RollItems'
import { GAME } from '@/theme'

const CURRENCY_OPTIONS = CURRENCIES.map((label, value) => ({ value, label }))
const QUALITY_OPTIONS = QUALITY_NAMES.map((label, value) => ({ value, label }))
const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`
const money = (v: number) => Math.round(v).toLocaleString('vi-VN')

/** Mở hộp (khoá `open`): trứng, rương, Bình Huyết Linh (Đầy). Danh sách hộp ở trên, bấm một hộp để sửa phí và bảng quà. */
/** Thiếu quyền đọc giá (Cửa hàng, Đổi Ken): Ken và giá cửa hàng NPC tính 0, nên kỳ vọng chỉ là ước, không kết luận lời/thu. */
/** Ghi chú khi kỳ vọng có món tính theo giá Chợ trời (server không dùng giá này). */
const MARKET_NOTE = `Có món tính theo giá trung vị Chợ trời ${MARKET_DAYS} ngày. Server không dùng giá này (coi món đó chưa có giá, tính 0), nên cảnh báo "kỳ vọng cao hơn phí" của server lúc lưu có thể khác số ở đây.`

const withMissing = <T extends { rough: boolean }>(ev: T, missing: boolean): T => (missing ? { ...ev, rough: true } : ev)

/**
 * Ô "Sửa từng món" đang mở có khoá "hộp-quà-bảng". Bỏ phần tử thứ `index` ở tầng ngay sau `prefix` (bỏ hộp: [], bỏ quà:
 * [hộp], bỏ bảng: [hộp, quà]) thì bỏ khoá của nó và lùi khoá các phần tử sau, để ô đang mở không nhảy sang dòng khác.
 */
function dropKey(open: Set<string>, prefix: number[], index: number): Set<string> {
  const next = new Set<string>()
  for (const k of open) {
    const parts = k.split('-').map(Number)
    if (prefix.some((v, d) => parts[d] !== v)) next.add(k)
    else if (parts[prefix.length] !== index) {
      if (parts[prefix.length] > index) parts[prefix.length]--
      next.add(parts.join('-'))
    }
  }
  return next
}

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
  const { prices, luong, missing } = usePrices()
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
        const ev = withMissing(expectedValue(o, names, prices), missing)
        const fee = feeValue(o, luong)
        const over = o.fee > 0 && ev.value > fee
        return (
          <Space size={4}>
            <span className="num">
              {ev.rough ? 'ước ' : ''}
              {money(ev.value)} Xu
            </span>
            {o.fee > 0 && fee > 0 && ev.rough && !over && (
              <Tooltip title={missing ? 'Thiếu quyền xem Cửa hàng/Đổi Ken/Chợ trời: Ken, giá cửa hàng NPC hay giá Chợ trời tính 0, chưa biết người chơi lời hay lỗ' : 'Có quà chưa có giá (tính 0) nên kỳ vọng thật cao hơn: chưa biết người chơi lời hay lỗ'}>
                <Tag>chưa so được ({pct((ev.value * 100) / fee)} phí trở lên)</Tag>
              </Tooltip>
            )}
            {usesMarket(o, names, prices) && (
              <Tooltip title={MARKET_NOTE}>
                <Tag>có giá Chợ trời</Tag>
              </Tooltip>
            )}
            {o.fee > 0 && fee > 0 && !(ev.rough && !over) && (
              <Tooltip title={over ? 'Trung bình người chơi được nhiều hơn phí bỏ ra' : 'Trung bình phí lớn hơn quà: server thu về'}>
                <Tag color={over ? 'orange' : 'green'}>
                  {over ? 'người chơi lời' : 'server thu'} {money(Math.abs(ev.value - fee))} Xu ({pct((ev.value * 100) / fee)} phí)
                </Tag>
              </Tooltip>
            )}
          </Space>
        )
      },
    },
  ]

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
        const leak = !!box && box.fee > 0 && box.currency === 1 && rate < LOCK_SCALE
        return (
          <LockCell
            mode={lockMode(g)}
            rate={rate}
            autoLabel="Mặc định"
            label={`Khóa giao dịch quà ${i + 1}`}
            warning={leak ? 'Phí Xu khóa mà quà ra không khóa: người chơi đổi được Xu khóa ra đồ bán được' : null}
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
  const fee = box ? feeValue(box, luong) : 0
  const boxMarket = box ? usesMarket(box, names, prices) : false
  const jumps = box
    ? [...now.entries()].filter(([k, v]) => (before.has(k) ? v > before.get(k)! * RARE_JUMP : dflt != null))
    : []

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Đập trứng, mở rương: mỗi lần mở trừ phí rồi ra đúng <b>một</b> phần quà chọn theo weight (số lượng bốc đều trong khoảng;
          quà trang bị bốc một món theo cấp, giới tính của nhân vật, mang hệ nhân vật). Quà ra khóa giao dịch theo cột Khóa: mặc định luôn khóa, đặt Không khóa hay Ngẫu nhiên % thì mỗi món bốc riêng. Server bốc quà, client chỉ nhận
          kết quả, nên đổi ở đây là người chơi thấy ngay (bảng phí OpenFees cũng theo bản mới). Số trong world.toml: Trứng Gà,
          Linh Điểu đo trên game gốc, còn lại suy luận (docs/rules/open.md).
        </Typography.Paragraph>
        <ConfigBar
          cfg={cfg}
          extra={
            <>
              <Typography.Text type="secondary">{rows.length} hộp</Typography.Text>
              <PlayerActionsLink kinds={[{ kind: 'open', label: 'Mở hộp' }]} />
            </>
          }
        />
        <ActionStatsCard kinds={['open']} title="Mở hộp" />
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
          {absent.map((o) => (
            <Tooltip key={o.item} title="Hộp này có trong mặc định nhưng bản đang chạy chưa có nên chưa mở được. Bấm để thêm với bảng quà mặc định, rồi sửa và lưu.">
              <Button
                icon={<PlusOutlined />}
                onClick={() => {
                  mutate(cfg, (d) => void d.push(structuredClone(o)))
                  setPicked(rows.length)
                }}
              >
                {itemName(o.item)} #{o.item} (mặc định)
              </Button>
            </Tooltip>
          ))}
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
                      setOpenPools((o) => dropKey(o, [], at))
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
                      tính thẳng{luong ? `, 1 Ken = ${money(luong)} Xu theo Đổi Ken` : ''}; không có giá nào thì lấy trung vị Chợ trời {MARKET_DAYS} ngày)
                      {box.fee > 0 ? ` · phí ${money(fee)} Xu (${fee ? pct((ev.value * 100) / fee) : '—'})` : ' · không phí'}
                      {box.fee > 0 && ev.value > fee ? ' · kỳ vọng cao hơn phí' : ''}
                    </span>
                  }
                  description={
                    ev.rough || boxMarket ? (
                      <>
                        {ev.rough &&
                          `Ước: món chưa có giá nào (đá, nguyên liệu, trứng…) tính 0 nên kỳ vọng thật cao hơn; quà trang bị tính theo giá trung bình của các món mẫu trong bảng của cấp hộp (chưa tính +, phẩm chất).${missing ? ' Thiếu quyền xem Cửa hàng/Đổi Ken/Chợ trời: Ken, giá cửa hàng NPC hay giá Chợ trời cũng tính 0.' : ''}`}
                        {ev.rough && boxMarket && ' '}
                        {boxMarket && MARKET_NOTE}
                      </>
                    ) : undefined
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
              <RateLegend />
              <GiftWheel
                parts={box.gifts.map((g, i) => ({
                  label: giftLabel(g),
                  value: g.weight,
                  color: g.gear ? GAME.quality[g.gear.quality] ?? barColor(i) : barColor(i),
                }))}
              />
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
  defs,
  presets,
  editing,
  setEditing,
  onChange,
  onRemovePool,
}: {
  gift: OpenGift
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
