import { Button, Select, Space, Switch, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ElementTag } from '@/components/GameCells'
import { Hint, IntInput } from '@/components/config/fields'
import { ELEMENTS, STAT_LABELS } from '@/lib/constants'
import { FIXED_LINE_MAX, fixedProblems, hasFixedLines, withElementLines, type FixedProblem } from '@/lib/fixedLines'
import type { CraftOutput, FixedLine, StatKey } from '@/types'

/** Số dòng tối đa mỗi danh sách trong ô sửa (server không giới hạn; giữ ô gọn). */
const LINES_MAX = 6

/** Chỉ số cộng số thẳng của trang bị (dòng % chỉ dành cho thú cưng, cánh). */
const STAT_OPTIONS = (['attack', 'power', 'agility', 'inner', 'vitality', 'defense', 'hp', 'accuracy', 'evasion', 'crit'] as StatKey[]).map((value) => ({
  value,
  label: STAT_LABELS[value],
}))

const ELEMENT_IDS = Object.keys(ELEMENTS).map(Number)

const problemText = (p: FixedProblem) =>
  p.kind === 'duplicate' ? `${STAT_LABELS[p.stat]} trùng` : `${STAT_LABELS[p.stat]} cần 1–${FIXED_LINE_MAX.toLocaleString('vi-VN')}`

function LinesEditor({ label, value, onChange }: { label: string; value: FixedLine[]; onChange: (v: FixedLine[]) => void }) {
  const set = (i: number, l: FixedLine) => onChange(value.map((x, j) => (j === i ? l : x)))
  const free = STAT_OPTIONS.find((o) => !value.some((l) => l.stat === o.value))?.value ?? 'attack'
  return (
    <Space orientation="vertical" size={4}>
      {value.map((l, i) => (
        <Space key={i} size={6}>
          <Select<StatKey> aria-label={`${label}: chỉ số dòng ${i + 1}`} size="small" value={l.stat} options={STAT_OPTIONS} style={{ width: 130 }} onChange={(stat) => set(i, { ...l, stat })} />
          <IntInput
            aria-label={`${label}: ${STAT_LABELS[l.stat]}`}
            size="small"
            prefix="+"
            min={1}
            max={FIXED_LINE_MAX}
            width={96}
            value={l.value}
            onChange={(v) => set(i, { ...l, value: v })}
          />
          <Button size="small" type="text" danger aria-label={`Bỏ dòng ${STAT_LABELS[l.stat]}`} icon={<DeleteOutlined />} onClick={() => onChange(value.filter((_, j) => j !== i))} />
        </Space>
      ))}
      {value.length < LINES_MAX && (
        <Button size="small" type="dashed" icon={<PlusOutlined />} onClick={() => onChange([...value, { stat: free, value: 1 }])}>
          Thêm dòng
        </Button>
      )}
    </Space>
  )
}

/**
 * Món cố định bốc chỉ số (`roll`, Băng Kiếm): hệ theo nhân vật chế, và chỉ số cố định thay cho chỉ số bốc (dòng chung
 * cho mọi hệ, rồi dòng riêng từng hệ). Số nhập là số người chơi thấy ở +0, không nhân phẩm chất.
 */
export function FixedLinesEditor({ value, onChange }: { value: CraftOutput; onChange: (v: CraftOutput) => void }) {
  const fixed = hasFixedLines(value)
  const forElement = (element: number) => value.element_lines?.find((e) => e.element === element)?.lines ?? []
  const setElement = (element: number, lines: FixedLine[]) => onChange(withElementLines(value, element, lines))
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space size={6}>
        <Switch size="small" aria-label="Hệ theo nhân vật chế" checked={!!value.own_element} onChange={(own_element) => onChange({ ...value, own_element })} />
        <Typography.Text type="secondary">Hệ theo nhân vật chế (tắt: hệ ngẫu nhiên)</Typography.Text>
      </Space>
      <Space size={6}>
        <Switch
          size="small"
          aria-label="Chỉ số cố định"
          checked={fixed}
          onChange={(on) =>
            onChange(on ? { ...value, lines: [{ stat: 'attack', value: 1 }] } : { ...value, lines: [], element_lines: [] })
          }
        />
        <Typography.Text type="secondary">Chỉ số cố định (tắt: bốc như trang bị cùng cấp)</Typography.Text>
      </Space>
      {fixed && (
        <>
          <div>
            <Typography.Text>Mọi hệ</Typography.Text>
            <div style={{ marginTop: 4 }}>
              <LinesEditor label="Mọi hệ" value={value.lines ?? []} onChange={(lines) => onChange({ ...value, lines })} />
            </div>
          </div>
          {ELEMENT_IDS.map((element) => {
            const bad = fixedProblems(value, element)
            return (
              <div key={element}>
                <ElementTag element={element} />
                <div style={{ marginTop: 4 }}>
                  <LinesEditor label={`Hệ ${ELEMENTS[element].label}`} value={forElement(element)} onChange={(lines) => setElement(element, lines)} />
                </div>
                {bad.length > 0 && <Hint danger>{bad.map(problemText).join(', ')}</Hint>}
              </div>
            )
          })}
          <Hint>Số người chơi thấy ở +0, không nhân phẩm chất; cường hoá cộng như mọi món. Đổi số thì món đã chế cũng đổi theo.</Hint>
        </>
      )}
    </Space>
  )
}
