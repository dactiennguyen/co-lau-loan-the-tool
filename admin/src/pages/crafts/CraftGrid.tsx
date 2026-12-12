import type { ReactNode } from 'react'
import { Button, Card, Popover, Space, Switch, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { EditOutlined, UndoOutlined } from '@ant-design/icons'
import { IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { rateInput } from '@/components/config/Explain'
import type { Pins } from '@/components/config/ShareInput'
import { craftPerSuccess } from '@/lib/odds'
import type { CraftDef, EquipSlotName } from '@/types'
import { slotLabel } from './CraftDetail'
import { OutputOddsEditor, OutputTag, gearPool, setOutputItems } from './OutputOdds'
import { useAllItems } from '@/components/config/ItemSelect'
import { LockOddsEditor, LockTag, QualityOddsEditor, QualityTags, lockOdds, qualityOdds, qualityShares, setLock, setOdds } from './QualityOdds'

/** Thứ tự dòng như danh sách công thức của game: Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền. */
const SLOT_ORDER: EquipSlotName[] = ['hat', 'armor', 'weapon', 'ring', 'shoes', 'necklace']
const ROMAN = ['I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII']

/** Công thức trang bị ngẫu nhiên (nhóm Trang bị, món ra theo ô + cấp) kèm vị trí gốc trong bản nháp. */
export type GridCraft = { key: number; craft: CraftDef }

/** Chia công thức trang bị theo bậc (cấp món ra), trong mỗi bậc xếp theo ô. Cánh, Băng Kiếm, món cố định không vào đây. */
export function craftTiers(rows: CraftDef[]): { level: number; crafts: GridCraft[] }[] {
  const byLevel = new Map<number, GridCraft[]>()
  rows.forEach((craft, key) => {
    if (craft.group !== 0 || craft.output.slot == null) return
    const list = byLevel.get(craft.output.level) ?? []
    list.push({ key, craft })
    byLevel.set(craft.output.level, list)
  })
  const rank = (s: EquipSlotName | null | undefined) => {
    const i = SLOT_ORDER.indexOf(s as EquipSlotName)
    return i < 0 ? SLOT_ORDER.length : i
  }
  return [...byLevel.entries()]
    .sort(([a], [b]) => a - b)
    .map(([level, crafts]) => ({ level, crafts: crafts.sort((a, b) => rank(a.craft.output.slot) - rank(b.craft.output.slot) || a.craft.id - b.craft.id) }))
}

/** Giá trị chung của cả bậc, hay `null` khi các món đang khác nhau. */
function common<T>(list: GridCraft[], get: (c: CraftDef) => T): T | null {
  const first = get(list[0].craft)
  return list.every((g) => get(g.craft) === first) ? first : null
}

/** Ba tỉ lệ của một món mà bậc đặt chung, món sửa riêng được: thành công, phẩm chất, khóa. */
type Part = 'rate' | 'quality' | 'lock'
const PARTS: Part[] = ['rate', 'quality', 'lock']
const PART_NAME: Record<Part, string> = { rate: 'tỉ lệ thành công', quality: 'tỉ lệ phẩm chất', lock: 'tỉ lệ khóa' }

/** Khoá so sánh một phần (phẩm chất so theo %, trọng số khác thang vẫn bằng). */
const partKey: Record<Part, (c: CraftDef) => string> = {
  rate: (c) => String(c.rate),
  quality: (c) => qualityShares(c).map((v) => v.toFixed(2)).join('/'),
  lock: (c) => String(lockOdds(c)),
}

/**
 * Món mang giá trị của bậc ở một phần: giá trị nhiều món có nhất (hoà thì món đứng trước). Món khác giá trị đó là món
 * "riêng"; món trùng là đi theo bậc. Server không biết bậc, mỗi món vẫn lưu số của nó.
 */
function tierBase(list: GridCraft[], part: Part): CraftDef {
  const key = partKey[part]
  const count = new Map<string, number>()
  list.forEach((g) => count.set(key(g.craft), (count.get(key(g.craft)) ?? 0) + 1))
  let best = list[0].craft
  for (const g of list) if ((count.get(key(g.craft)) ?? 0) > (count.get(key(best)) ?? 0)) best = g.craft
  return best
}

/** Hàm chép một phần từ món mang giá trị của bậc sang món khác (đọc số ngay, không giữ tham chiếu bản nháp). */
function copier(from: CraftDef, part: Part): (c: CraftDef) => void {
  if (part === 'rate') {
    const v = from.rate
    return (c) => void (c.rate = v)
  }
  if (part === 'quality') {
    const w = [...qualityOdds(from)]
    return (c) => setOdds(c, [...w])
  }
  const r = lockOdds(from)
  return (c) => setLock(c, r)
}

type Props = {
  rows: CraftDef[]
  itemName: (id: number) => string
  /** Thẻ "mới"/"sửa" của một công thức, như ở danh sách. */
  mark: (c: CraftDef, key: number) => ReactNode
  onSet: (key: number, fn: (c: CraftDef) => void) => void
  /** Mở công thức ở danh sách bên dưới để sửa đủ (nguyên liệu, món ra, khoá…). */
  onOpen: (key: number) => void
  pins: Pins
}

/**
 * Trang bị chế tạo gom theo bậc nguyên liệu: mỗi bậc một khối. Đầu khối là tỉ lệ của bậc (thành công, khóa, 4 phẩm chất;
 * tỉ lệ chia phần là vòng tròn kéo được); món chưa sửa riêng đi theo, món sửa riêng ở dòng của nó (thẻ "riêng") giữ số
 * riêng, nút ↶ đưa về theo bậc. Bảng dưới là từng món: hai loại nguyên liệu, phí, ba tỉ lệ.
 */
export function CraftGrid({ rows, itemName, mark, onSet, onOpen, pins }: Props) {
  const tiers = craftTiers(rows)
  if (!tiers.length) return null
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      {tiers.map(({ level, crafts }, t) => (
        <Tier key={level} index={t} level={level} crafts={crafts} rows={rows} itemName={itemName} mark={mark} onSet={onSet} onOpen={onOpen} pins={pins} />
      ))}
    </Space>
  )
}

function Tier({
  index,
  level,
  crafts,
  rows,
  itemName,
  mark,
  onSet,
  onOpen,
  pins,
}: Props & { index: number; level: number; crafts: GridCraft[] }) {
  const items = useAllItems().data ?? []
  const all = (fn: (c: CraftDef) => void) => crafts.forEach((g) => onSet(g.key, fn))
  const need = common(crafts, (c) => c.level)
  const xuKhoa = common(crafts, (c) => c.xu_khoa)
  const base = Object.fromEntries(PARTS.map((p) => [p, tierBase(crafts, p)])) as Record<Part, CraftDef>
  const own = (c: CraftDef, part: Part) => partKey[part](c) !== partKey[part](base[part])
  const owners = (part: Part) => crafts.filter((g) => own(g.craft, part)).length
  /** Sửa ở đầu khối: chỉ đổi các món đang theo bậc, món riêng giữ số của nó. */
  const setTier = (part: Part, fn: (c: CraftDef) => void) => crafts.forEach((g) => !own(g.craft, part) && onSet(g.key, fn))
  const rate = base.rate.rate
  const maxInputs = Math.max(...crafts.map((g) => g.craft.inputs.length))
  const roman = ROMAN[index] ?? String(index + 1)
  /** Bậc nguyên liệu đọc từ tên nguyên liệu đầu ("Quặng Bậc 3"): Bậc IV của Vũ khí dùng nguyên liệu bậc 4 (từ 12/12). */
  const materialTier = /Bậc (\d+)/.exec(itemName(crafts[0].craft.inputs[0]?.[0] ?? 0))?.[1] ?? String(index + 1)

  /** Thẻ "riêng" + nút về theo bậc, hay chữ mờ "theo bậc". */
  const ownMark = (key: number, c: CraftDef, part: Part) =>
    own(c, part) ? (
      <Space size={2}>
        <Tag color="blue" style={{ marginInlineEnd: 0 }}>
          riêng
        </Tag>
        <Tooltip title={`Bỏ số riêng, ${PART_NAME[part]} về theo Bậc ${roman}`}>
          <Button type="text" size="small" icon={<UndoOutlined />} aria-label={`${c.name}: ${PART_NAME[part]} về theo bậc`} onClick={() => onSet(key, copier(base[part], part))} />
        </Tooltip>
      </Space>
    ) : (
      <Typography.Text type="secondary" style={{ fontSize: 11 }}>
        theo bậc
      </Typography.Text>
    )

  /** Ô bấm mở vòng tròn % của riêng một món. */
  const wheelCell = (key: number, c: CraftDef, part: 'quality' | 'lock') => (
    <Space size={4} align="center" wrap={false}>
      <Popover
        trigger="click"
        title={`${c.name}: ${part === 'quality' ? 'phẩm chất món ra' : 'khóa giao dịch món ra'} (riêng món này)`}
        content={
          part === 'quality' ? (
            <QualityOddsEditor craft={c} pins={pins} pinKey={`row-q-${c.id}`} onChange={(w) => onSet(key, (x) => setOdds(x, [...w]))} />
          ) : (
            <LockOddsEditor craft={c} pins={pins} pinKey={`row-lock-${c.id}`} onChange={(r) => onSet(key, (x) => setLock(x, r))} />
          )
        }
      >
        <span role="button" tabIndex={0} style={{ cursor: 'pointer', whiteSpace: 'nowrap' }} title="Bấm để kéo tỉ lệ riêng món này">
          {part === 'quality' ? <QualityTags craft={c} /> : <LockTag craft={c} />}
          <EditOutlined style={{ opacity: 0.6, marginInlineStart: 4 }} />
        </span>
      </Popover>
      {ownMark(key, c, part)}
    </Space>
  )

  const columns: TableColumnsType<GridCraft> = [
    {
      title: 'Món',
      key: 'slot',
      render: (_, { key, craft: c }) => (
        <Space size={6} wrap>
          <Typography.Text strong>{c.output.slot ? slotLabel(c.output.slot) : c.name}</Typography.Text>
          {mark(c, key)}
        </Space>
      ),
    },
    {
      title: 'Món ra',
      key: 'output',
      render: (_, { key, craft: c }) => {
        const pool = gearPool(items, c, rows)
        return (
          <Popover
            trigger="click"
            placement="right"
            title={`${c.name}: chọn món ra và % từng món`}
            content={
              <div style={{ maxHeight: 640, overflowY: 'auto' }}>
                <OutputOddsEditor craft={c} crafts={rows} pins={pins} pinKey={`row-out-${c.id}`} onChange={(v) => onSet(key, (x) => setOutputItems(x, v))} />
              </div>
            }
          >
            <span role="button" tabIndex={0} style={{ cursor: 'pointer', whiteSpace: 'nowrap' }} title="Bấm để chọn món ra">
              <OutputTag craft={c} pool={pool} />
              <EditOutlined style={{ opacity: 0.6, marginInlineStart: 4 }} />
            </span>
          </Popover>
        )
      },
    },
    ...Array.from({ length: maxInputs }, (_, n) => ({
      title: `Nguyên liệu ${n + 1}`,
      key: `in${n}`,
      render: (_: unknown, { key, craft: c }: GridCraft) => {
        const it = c.inputs[n]
        if (!it) return <Typography.Text type="secondary">—</Typography.Text>
        return (
          <Space size={6} align="center" style={{ whiteSpace: 'nowrap' }}>
            <IntInput
              size="small"
              aria-label={`Số ${itemName(it[0])} của ${c.name}`}
              min={1}
              max={999}
              width={64}
              value={it[1]}
              onChange={(v) => onSet(key, (x) => void (x.inputs[n] = [x.inputs[n][0], v]))}
            />
            <Typography.Text>{itemName(it[0])}</Typography.Text>
          </Space>
        )
      },
    })),
    {
      title: 'Phí mỗi lần',
      key: 'xu',
      render: (_, { key, craft: c }) => {
        const per = craftPerSuccess(c.rate, c.inputs, c.fail_lose, c.xu)
        return (
          <Space orientation="vertical" size={0}>
            <Space size={6} align="center" style={{ whiteSpace: 'nowrap' }}>
              <IntInput size="small" aria-label={`Phí ${c.name}`} max={XU_MAX} width={96} value={c.xu} onChange={(v) => onSet(key, (x) => void (x.xu = v))} />
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                {c.xu_khoa ? 'Xu khóa/Xu' : 'Xu'}
              </Typography.Text>
            </Space>
            {per && c.rate < 100 && (
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                mỗi món ra ≈ <span className="num">{fmt(Math.round(per.fee))}</span>
              </Typography.Text>
            )}
          </Space>
        )
      },
    },
    {
      title: 'Tỉ lệ thành công',
      key: 'rate',
      render: (_, { key, craft: c }) => (
        <Space size={4} align="center" style={{ whiteSpace: 'nowrap' }}>
          <IntInput
            size="small"
            aria-label={`Tỉ lệ thành công ${c.name}`}
            min={1}
            max={100}
            width={72}
            suffix="%"
            {...rateInput(c.rate)}
            value={c.rate}
            onChange={(v) => onSet(key, (x) => void (x.rate = v))}
          />
          {ownMark(key, c, 'rate')}
        </Space>
      ),
    },
    {
      title: 'Phẩm chất',
      key: 'quality',
      render: (_, { key, craft: c }) => wheelCell(key, c, 'quality'),
    },
    {
      title: 'Khóa',
      key: 'lock',
      render: (_, { key, craft: c }) => wheelCell(key, c, 'lock'),
    },
    {
      title: '',
      key: 'open',
      render: (_, { key }) => (
        <Button type="link" size="small" style={{ padding: 0 }} onClick={() => onOpen(key)}>
          Sửa đủ
        </Button>
      ),
    },
  ]

  /** Dòng nhắc dưới một tỉ lệ của bậc khi có món sửa riêng. */
  const ownNote = (part: Part) => {
    const n = owners(part)
    return n > 0 ? (
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        {n} món đang có {PART_NAME[part]} riêng, kéo ở đây không đổi các món đó (bấm <UndoOutlined /> ở dòng món để về theo bậc)
      </Typography.Text>
    ) : null
  }

  return (
    <Card
      size="small"
      title={
        <Space size={8} wrap>
          <Typography.Text strong style={{ fontSize: 15 }}>
            Bậc {roman}
          </Typography.Text>
          <Typography.Text type="secondary">
            nguyên liệu bậc {materialTier} · {need != null ? `cần cấp ${need}` : 'cấp cần khác nhau'} · ra đồ cấp {level}
          </Typography.Text>
        </Space>
      }
      extra={<Typography.Text type="secondary">{crafts.length} món</Typography.Text>}
    >
      <div style={{ display: 'flex', flexWrap: 'wrap', gap: '12px 40px', marginBottom: 12 }}>
        <Space orientation="vertical" size={8} style={{ width: 470 }}>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            Tỉ lệ của Bậc {roman}: món nào chưa sửa riêng thì đi theo đây
          </Typography.Text>
          <Space size={8} align="center">
            <Typography.Text style={{ width: 128, display: 'inline-block' }}>Tỉ lệ thành công</Typography.Text>
            <IntInput
              size="small"
              aria-label={`Tỉ lệ thành công Bậc ${roman}`}
              min={1}
              max={100}
              width={80}
              suffix="%"
              {...rateInput(rate)}
              value={rate}
              onChange={(v) => setTier('rate', (x) => void (x.rate = v))}
            />
            {rate < 100 && (
              <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
                TB {(100 / rate).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} lần/món
              </Typography.Text>
            )}
          </Space>
          {ownNote('rate')}
          <Space size={8} align="center">
            <Typography.Text style={{ width: 128, display: 'inline-block' }}>Cấp nhân vật cần</Typography.Text>
            <IntInput
              size="small"
              aria-label={`Cấp cần Bậc ${roman}`}
              max={65535}
              width={80}
              value={need ?? crafts[0].craft.level}
              status={need == null ? 'warning' : undefined}
              onChange={(v) => all((x) => void (x.level = v))}
            />
          </Space>
          <Space size={8} align="center">
            <Typography.Text style={{ width: 128, display: 'inline-block' }}>Trả bằng Xu khóa</Typography.Text>
            <Switch
              size="small"
              aria-label={`Bậc ${roman} trả Xu khóa hoặc Xu`}
              checked={xuKhoa ?? false}
              disabled={crafts.some((g) => g.craft.xu === 0)}
              onChange={(v) => all((x) => void (x.xu_khoa = v))}
            />
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {xuKhoa == null ? 'các món đang khác nhau' : xuKhoa ? 'được trả Xu khóa (trả Xu khóa thì món ra luôn khóa)' : 'chỉ trả Xu'}
            </Typography.Text>
          </Space>
          <Typography.Text style={{ marginTop: 4 }}>Khóa giao dịch món ra</Typography.Text>
          <LockOddsEditor craft={base.lock} pins={pins} pinKey={`tier-lock-${level}`} onChange={(r) => setTier('lock', (x) => setLock(x, r))} />
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            Tỉ lệ khi trả Xu{xuKhoa !== false ? '; trả Xu khóa thì luôn khóa' : ''}
          </Typography.Text>
          {ownNote('lock')}
        </Space>
        <Space orientation="vertical" size={6}>
          <Typography.Text>Phẩm chất món ra (khi thành công)</Typography.Text>
          <QualityOddsEditor craft={base.quality} pins={pins} pinKey={`tier-${level}`} onChange={(w) => setTier('quality', (x) => setOdds(x, [...w]))} />
          {ownNote('quality')}
        </Space>
      </div>
      <Table<GridCraft> rowKey="key" size="small" columns={columns} dataSource={crafts} pagination={false} scroll={{ x: 'max-content' }} />
    </Card>
  )
}
