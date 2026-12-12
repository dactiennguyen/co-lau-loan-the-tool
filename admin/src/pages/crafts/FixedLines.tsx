import { Button, Segmented, Select, Space, Switch, Typography } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ElementTag } from '@/components/GameCells'
import { Hint, IntInput } from '@/components/config/fields'
import { ELEMENTS, STAT_LABELS } from '@/lib/constants'
import { FIXED_LINE_MAX, SLOTS_MAX, hasFixedLines, slotProblems, slotWarnings, slotsOf, withSlots, type SlotProblem } from '@/lib/fixedLines'
import type { CraftOutput, ElementLine, LineSlot, RandomStat, StatKey } from '@/types'

/** Chỉ số cộng số thẳng của trang bị (dòng % chỉ dành cho thú cưng, cánh). */
const STAT_OPTIONS = (['attack', 'power', 'agility', 'inner', 'vitality', 'defense', 'hp', 'accuracy', 'evasion', 'crit'] as StatKey[]).map((value) => ({
  value,
  label: STAT_LABELS[value],
}))

const ELEMENT_IDS = Object.keys(ELEMENTS).map(Number)

type Kind = LineSlot['kind']

const KIND_OPTIONS: { value: Kind; label: string }[] = [
  { value: 'fixed', label: 'Cố định' },
  { value: 'element', label: 'Theo hệ' },
  { value: 'random', label: 'Ngẫu nhiên' },
]

const problemText = (p: SlotProblem) => {
  switch (p.kind) {
    case 'too_many':
      return `Tối đa ${SLOTS_MAX} dòng`
    case 'value':
      return `Dòng ${p.slot + 1}: số cần 1–${FIXED_LINE_MAX.toLocaleString('vi-VN')}`
    case 'empty_pool':
      return `Dòng ${p.slot + 1}: chọn ít nhất một chỉ số để bốc`
    case 'pool':
      return `Dòng ${p.slot + 1}: ${STAT_LABELS[p.stat]} trùng hay khoảng số sai (1 ≤ từ ≤ đến)`
    case 'duplicate':
      return `Hệ ${ELEMENTS[p.element]?.label ?? p.element}: ${STAT_LABELS[p.stat]} có ở hai dòng`
  }
}

/** Chỉ số và số đầu của một dòng, để đổi kiểu dòng mà giữ lựa chọn cũ. */
function firstOf(s: LineSlot): { stat: StatKey; value: number } {
  if (s.kind === 'fixed') return { stat: s.stat, value: s.value }
  if (s.kind === 'element') return s.lines[0] ?? { stat: 'attack', value: 1 }
  return s.pool[0] ? { stat: s.pool[0].stat, value: s.pool[0].min } : { stat: 'attack', value: 1 }
}

function withKind(s: LineSlot, kind: Kind): LineSlot {
  if (s.kind === kind) return s
  const { stat, value } = firstOf(s)
  if (kind === 'fixed') return { kind, stat, value }
  if (kind === 'element') return { kind, lines: ELEMENT_IDS.map((element) => ({ element, stat, value })) }
  return { kind, pool: [{ stat, min: value, max: value }] }
}

function StatSelect({ label, value, onChange, allowClear }: { label: string; value?: StatKey; onChange: (v?: StatKey) => void; allowClear?: boolean }) {
  return (
    <Select<StatKey>
      aria-label={label}
      size="small"
      value={value}
      options={STAT_OPTIONS}
      allowClear={allowClear}
      placeholder="Không có"
      style={{ width: 130 }}
      onChange={(v) => onChange(v ?? undefined)}
    />
  )
}

const Num = ({ label, value, onChange }: { label: string; value: number; onChange: (v: number) => void }) => (
  <IntInput aria-label={label} size="small" prefix="+" min={1} max={FIXED_LINE_MAX} width={96} value={value} onChange={onChange} />
)

/** Dòng theo hệ: mỗi hệ một chỉ số và số; bỏ chọn chỉ số thì món hệ đó không có dòng này. */
function ElementEditor({ n, value, onChange }: { n: number; value: ElementLine[]; onChange: (v: ElementLine[]) => void }) {
  const set = (element: number, l?: ElementLine) =>
    onChange(
      [...value.filter((x) => x.element !== element), ...(l ? [l] : [])].sort((a, b) => a.element - b.element),
    )
  return (
    <Space orientation="vertical" size={4}>
      {ELEMENT_IDS.map((element) => {
        const l = value.find((x) => x.element === element)
        const name = `Dòng ${n}, hệ ${ELEMENTS[element].label}`
        return (
          <Space key={element} size={6}>
            <span style={{ display: 'inline-block', width: 56 }}>
              <ElementTag element={element} />
            </span>
            <StatSelect label={`${name}: chỉ số`} value={l?.stat} allowClear onChange={(stat) => set(element, stat ? { element, stat, value: l?.value ?? 1 } : undefined)} />
            {l && <Num label={`${name}: ${STAT_LABELS[l.stat]}`} value={l.value} onChange={(v) => set(element, { ...l, value: v })} />}
          </Space>
        )
      })}
    </Space>
  )
}

/** Dòng ngẫu nhiên: bộ chỉ số bốc được, mỗi chỉ số một khoảng số từ–đến. */
function PoolEditor({ n, value, onChange }: { n: number; value: RandomStat[]; onChange: (v: RandomStat[]) => void }) {
  const set = (i: number, r: RandomStat) => onChange(value.map((x, j) => (j === i ? r : x)))
  const free = STAT_OPTIONS.find((o) => !value.some((r) => r.stat === o.value))?.value
  return (
    <Space orientation="vertical" size={4}>
      {value.map((r, i) => (
        <Space key={i} size={6}>
          <StatSelect label={`Dòng ${n}: chỉ số bốc ${i + 1}`} value={r.stat} onChange={(stat) => stat && set(i, { ...r, stat })} />
          <Num label={`Dòng ${n}, ${STAT_LABELS[r.stat]}: từ`} value={r.min} onChange={(min) => set(i, { ...r, min })} />
          <Typography.Text type="secondary">đến</Typography.Text>
          <Num label={`Dòng ${n}, ${STAT_LABELS[r.stat]}: đến`} value={r.max} onChange={(max) => set(i, { ...r, max })} />
          <Button size="small" type="text" danger aria-label={`Dòng ${n}: bỏ ${STAT_LABELS[r.stat]}`} icon={<DeleteOutlined />} onClick={() => onChange(value.filter((_, j) => j !== i))} />
        </Space>
      ))}
      {free && (
        <Button size="small" type="dashed" icon={<PlusOutlined />} onClick={() => onChange([...value, { stat: free, min: 1, max: 1 }])}>
          Thêm chỉ số bốc
        </Button>
      )}
    </Space>
  )
}

function SlotRow({
  index,
  count,
  slot,
  onChange,
  onMove,
  onRemove,
}: {
  index: number
  count: number
  slot: LineSlot
  onChange: (s: LineSlot) => void
  onMove: (to: number) => void
  onRemove: () => void
}) {
  const n = index + 1
  return (
    <div style={{ borderLeft: '2px solid var(--ant-color-border, #d9d9d9)', paddingLeft: 8 }}>
      <Space size={6} wrap>
        <Typography.Text strong>Dòng {n}</Typography.Text>
        <Segmented<Kind> size="small" aria-label={`Dòng ${n}: kiểu`} value={slot.kind} options={KIND_OPTIONS} onChange={(k) => onChange(withKind(slot, k))} />
        <Button size="small" type="text" aria-label={`Đưa dòng ${n} lên`} icon={<ArrowUpOutlined />} disabled={index === 0} onClick={() => onMove(index - 1)} />
        <Button size="small" type="text" aria-label={`Đưa dòng ${n} xuống`} icon={<ArrowDownOutlined />} disabled={index === count - 1} onClick={() => onMove(index + 1)} />
        <Button size="small" type="text" danger aria-label={`Bỏ dòng ${n}`} icon={<DeleteOutlined />} onClick={onRemove} />
      </Space>
      <div style={{ marginTop: 4 }}>
        {slot.kind === 'fixed' && (
          <Space size={6}>
            <StatSelect label={`Dòng ${n}: chỉ số`} value={slot.stat} onChange={(stat) => stat && onChange({ ...slot, stat })} />
            <Num label={`Dòng ${n}: ${STAT_LABELS[slot.stat]}`} value={slot.value} onChange={(value) => onChange({ ...slot, value })} />
          </Space>
        )}
        {slot.kind === 'element' && <ElementEditor n={n} value={slot.lines} onChange={(lines) => onChange({ ...slot, lines })} />}
        {slot.kind === 'random' && <PoolEditor n={n} value={slot.pool} onChange={(pool) => onChange({ ...slot, pool })} />}
      </div>
    </div>
  )
}

/**
 * Món cố định bốc chỉ số (`roll`, Băng Kiếm): hệ theo nhân vật chế, và các dòng chỉ số do công thức đặt theo đúng thứ tự
 * hiện trong game. Mỗi dòng chọn kiểu Cố định (mọi hệ), Theo hệ (mỗi hệ một chỉ số) hay Ngẫu nhiên (bốc một chỉ số trong bộ
 * của dòng). Số nhập là số người chơi thấy ở +0, không nhân phẩm chất.
 */
export function FixedLinesEditor({ value, onChange }: { value: CraftOutput; onChange: (v: CraftOutput) => void }) {
  const on = hasFixedLines(value)
  const slots = slotsOf(value)
  const set = (next: LineSlot[]) => onChange(withSlots(value, next))
  const problems = slotProblems(value, ELEMENT_IDS)
  const warnings = slotWarnings(value, ELEMENT_IDS)
  const move = (from: number, to: number) => {
    const next = [...slots]
    const [s] = next.splice(from, 1)
    next.splice(to, 0, s)
    set(next)
  }
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space size={6}>
        <Switch size="small" aria-label="Hệ theo nhân vật chế" checked={!!value.own_element} onChange={(own_element) => onChange({ ...value, own_element })} />
        <Typography.Text type="secondary">Hệ theo nhân vật chế (tắt: hệ ngẫu nhiên)</Typography.Text>
      </Space>
      <Space size={6}>
        <Switch
          size="small"
          aria-label="Chỉ số đặt từng dòng"
          checked={on}
          onChange={(checked) => set(checked ? [{ kind: 'fixed', stat: 'attack', value: 1 }] : [])}
        />
        <Typography.Text type="secondary">Chỉ số đặt từng dòng (tắt: bốc như trang bị cùng cấp)</Typography.Text>
      </Space>
      {on && (
        <>
          {slots.map((slot, i) => (
            <SlotRow
              key={i}
              index={i}
              count={slots.length}
              slot={slot}
              onChange={(s) => set(slots.map((x, j) => (j === i ? s : x)))}
              onMove={(to) => move(i, to)}
              onRemove={() => set(slots.filter((_, j) => j !== i))}
            />
          ))}
          {slots.length < SLOTS_MAX && (
            <Button
              size="small"
              type="dashed"
              icon={<PlusOutlined />}
              style={{ alignSelf: 'flex-start' }}
              onClick={() => set([...slots, { kind: 'random', pool: [{ stat: 'vitality', min: 1, max: 1 }] }])}
            >
              Thêm dòng
            </Button>
          )}
          {problems.length > 0 && <Hint danger>{problems.map(problemText).join('; ')}</Hint>}
          {warnings.length > 0 && (
            <Hint danger>
              {warnings.map((w) => `Dòng ${w.slot + 1}: món hệ ${ELEMENTS[w.element]?.label ?? w.element} có thể không bốc được`).join('; ')} (mọi chỉ
              số trong bộ đã có ở dòng khác; thêm chỉ số vào bộ).
            </Hint>
          )}
          <Hint>
            Thứ tự dòng là thứ tự người chơi thấy, tối đa {SLOTS_MAX} dòng. Dòng ngẫu nhiên bốc một chỉ số trong bộ của nó, mỗi chỉ số
            cùng cơ hội, số đều trong khoảng từ–đến, bỏ chỉ số đã có ở dòng khác. Mỗi món chế ra giữ dòng ngẫu nhiên của nó; Đổi hệ giữ
            dòng ngẫu nhiên trừ dòng trùng chỉ số của hệ mới. Món chế trước khi có dòng ngẫu nhiên được bốc khi người chơi vào game. Thêm,
            bỏ, đổi chỗ một dòng hay sửa bộ của dòng ngẫu nhiên trước có thể đổi dòng ngẫu nhiên sau trên mọi món đã chế.
          </Hint>
          <Hint>Số người chơi thấy ở +0, không nhân phẩm chất; cường hoá cộng như mọi món. Đổi dòng thì món đã chế cũng đổi theo.</Hint>
        </>
      )}
    </Space>
  )
}
