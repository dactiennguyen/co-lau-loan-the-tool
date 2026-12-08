import type { ReactNode } from 'react'
import { Button, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { rateInput } from '@/components/config/Explain'
import { craftPerSuccess } from '@/lib/odds'
import { QUALITY_COLORS, QUALITY_NAMES } from '@/lib/constants'
import type { CraftDef, EquipSlotName } from '@/types'
import { slotLabel } from './CraftDetail'

/** Thứ tự dòng như danh sách công thức của game: Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền. */
const SLOT_ORDER: EquipSlotName[] = ['hat', 'armor', 'weapon', 'ring', 'shoes', 'necklace']
const ROMAN = ['I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII']

/** Công thức trang bị ngẫu nhiên (nhóm Trang bị, món ra theo ô + cấp) kèm vị trí gốc trong bản nháp. */
export type GridCraft = { key: number; craft: CraftDef }

/** Chia công thức trang bị thành ô (ô mặc × cấp món ra). Công thức khác (Cánh, Băng Kiếm, món cố định) không vào bảng. */
export function craftGrid(rows: CraftDef[]): { slots: EquipSlotName[]; levels: number[]; cells: Map<string, GridCraft[]> } {
  const cells = new Map<string, GridCraft[]>()
  rows.forEach((craft, key) => {
    const { slot, level } = craft.output
    if (craft.group !== 0 || slot == null) return
    const k = `${slot}:${level}`
    cells.set(k, [...(cells.get(k) ?? []), { key, craft }])
  })
  const used = [...cells.keys()].map((k) => k.split(':'))
  const slotSet = new Set(used.map(([s]) => s as EquipSlotName))
  const slots = [...SLOT_ORDER.filter((s) => slotSet.has(s)), ...[...slotSet].filter((s) => !SLOT_ORDER.includes(s))]
  const levels = [...new Set(used.map(([, l]) => Number(l)))].sort((a, b) => a - b)
  return { slots, levels, cells }
}

type Props = {
  rows: CraftDef[]
  itemName: (id: number) => string
  /** Thẻ "mới"/"sửa" của một công thức, như ở danh sách. */
  mark: (c: CraftDef, key: number) => ReactNode
  onSet: (key: number, fn: (c: CraftDef) => void) => void
  /** Mở công thức ở danh sách bên dưới để sửa đủ (nguyên liệu, món ra, khoá…). */
  onOpen: (key: number) => void
}

/**
 * Bảng trang bị chế tạo: mỗi dòng một loại món (Nón, Áo…), mỗi cột một bậc (cấp món ra). Ô sửa nhanh tỉ lệ và phí, hiện
 * phí trung bình mỗi món ra; các trường khác sửa ở danh sách (nút "Sửa đủ").
 */
export function CraftGrid({ rows, itemName, mark, onSet, onOpen }: Props) {
  const { slots, levels, cells } = craftGrid(rows)
  if (!slots.length) return null

  const cell = ({ key, craft: c }: GridCraft) => {
    const per = craftPerSuccess(c.rate, c.inputs, c.fail_lose, c.xu)
    const epic = c.quality < 3 && c.epic_rate > 0 ? c.epic_rate : 0
    return (
      <div key={key} style={{ minWidth: 190 }}>
        <Space size={6} wrap style={{ marginBottom: 4 }}>
          <Typography.Text strong>{c.name}</Typography.Text>
          {mark(c, key)}
        </Space>
        <Space size={6} align="center" style={{ display: 'flex' }}>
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
          {c.rate > 0 && c.rate < 100 && (
            <Typography.Text type="secondary" className="num" style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
              TB {(100 / c.rate).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} lần/món
            </Typography.Text>
          )}
        </Space>
        <Space size={6} align="center" style={{ display: 'flex', marginTop: 4 }}>
          <IntInput size="small" aria-label={`Phí ${c.name}`} max={XU_MAX} width={96} value={c.xu} onChange={(v) => onSet(key, (x) => void (x.xu = v))} />
          <Typography.Text type="secondary" style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
            {c.xu_khoa ? 'Xu khóa hoặc Xu' : 'Xu'} / lần
          </Typography.Text>
        </Space>
        {per && c.rate < 100 && (
          <div style={{ fontSize: 12.5, marginTop: 4 }}>
            Mỗi món ra: <span className="num">{fmt(Math.round(per.fee))}</span> {c.xu_khoa ? 'Xu khóa/Xu' : 'Xu'}
          </div>
        )}
        <Typography.Text type="secondary" style={{ display: 'block', fontSize: 12, lineHeight: 1.4, marginTop: 4, maxWidth: 230 }}>
          {c.inputs.length ? c.inputs.map(([id, q]) => `${q} ${itemName(id)}`).join(', ') : 'chưa có nguyên liệu'}
        </Typography.Text>
        <Space size={4} wrap style={{ marginTop: 4 }}>
          {c.quality > 0 && <Tag color={QUALITY_COLORS[c.quality]}>{QUALITY_NAMES[c.quality]}</Tag>}
          {epic > 0 && <Tag color={QUALITY_COLORS[3]}>{epic}% {QUALITY_NAMES[3]}</Tag>}
          {c.level !== c.output.level && <Tag>cần cấp {c.level}</Tag>}
          {c.locked && <Tag>khoá</Tag>}
          <Button type="link" size="small" style={{ padding: 0 }} onClick={() => onOpen(key)}>
            Sửa đủ
          </Button>
        </Space>
      </div>
    )
  }

  const columns: TableColumnsType<EquipSlotName> = [
    { title: 'Món', key: 'slot', fixed: 'left', render: (_, s) => <Typography.Text strong>{slotLabel(s)}</Typography.Text> },
    ...levels.map((level, i) => ({
      title: (
        <span>
          Bậc {ROMAN[i] ?? i + 1} <Typography.Text type="secondary">(món cấp {level})</Typography.Text>
        </span>
      ),
      key: `l${level}`,
      onCell: () => ({ style: { verticalAlign: 'top' as const } }),
      render: (_: unknown, s: EquipSlotName) => {
        const list = cells.get(`${s}:${level}`) ?? []
        return list.length ? (
          <Space orientation="vertical" size={10}>
            {list.map(cell)}
          </Space>
        ) : (
          <Typography.Text type="secondary">—</Typography.Text>
        )
      },
    })),
  ]

  return (
    <Table<EquipSlotName>
      rowKey={(s) => s}
      size="small"
      columns={columns}
      dataSource={slots}
      pagination={false}
      scroll={{ x: 'max-content' }}
    />
  )
}
