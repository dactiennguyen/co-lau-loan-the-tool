import { Checkbox, Radio, Select, Space, Switch, Typography } from 'antd'
import type { Pins } from '@/components/config/ShareInput'
import { Hint, IntInput } from '@/components/config/fields'
import { ItemQtyList } from '@/components/config/ItemQtyList'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { QUALITY_NAMES, itemName } from '@/lib/constants'
import { craftPerSuccess } from '@/lib/odds'
import { GAME } from '@/theme'
import type { CraftDef, CraftOutput, EquipSlotName } from '@/types'
import { withoutRoll } from '@/lib/fixedLines'
import { FixedLinesEditor } from './FixedLines'
import { OutputOddsEditor, setOutputItems } from './OutputOdds'
import { LockOddsEditor, QualityOddsEditor, qualityShares, rollsQuality, setLock, setOdds } from './QualityOdds'

export const SLOT_OPTIONS: { value: EquipSlotName; label: string }[] = [
  { value: 'weapon', label: 'Vũ khí' },
  { value: 'armor', label: 'Áo' },
  { value: 'hat', label: 'Nón' },
  { value: 'shoes', label: 'Giày' },
  { value: 'ring', label: 'Nhẫn' },
  { value: 'necklace', label: 'Dây chuyền' },
  { value: 'pet', label: 'Thú cưng' },
  { value: 'wing', label: 'Cánh' },
]
export const slotLabel = (s: EquipSlotName | null) => SLOT_OPTIONS.find((o) => o.value === s)?.label ?? '—'

/** Số nguyên liệu tối đa (`craft::INPUTS_MAX`) và số lượng mỗi món (`QTY_MAX`). */
export const INPUTS_MAX = 8
export const QTY_MAX = 999

function OutputEditor({ value, onChange }: { value: CraftOutput; onChange: (v: CraftOutput) => void }) {
  const names = useItemNames(value.item ? [value.item] : [])
  const random = value.slot != null
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Radio.Group
        value={random ? 'slot' : 'item'}
        onChange={(e) =>
          onChange(
            e.target.value === 'slot'
              ? { item: 0, slot: 'weapon', level: value.level || 21, qty: 1 }
              : { item: value.item || 1, slot: null, level: 0, qty: value.qty || 1 },
          )
        }
        options={[
          { value: 'item', label: 'Món cố định' },
          { value: 'slot', label: 'Trang bị ngẫu nhiên' },
        ]}
      />
      {random ? (
        <Space wrap>
          <Select<EquipSlotName>
            aria-label="Ô trang bị"
            value={value.slot ?? 'weapon'}
            onChange={(slot) => onChange({ ...value, slot })}
            options={SLOT_OPTIONS}
            style={{ width: 140 }}
          />
          <IntInput aria-label="Cấp mặc" prefix="cấp" min={0} max={65535} width={110} value={value.level} onChange={(level) => onChange({ ...value, level })} />
        </Space>
      ) : (
        <ItemSelect names={names} value={value.item || null} onChange={(item) => onChange({ ...value, item })} style={{ width: 280 }} />
      )}
      {!random && (
        <Space size={6}>
          <Switch
            size="small"
            aria-label="Bốc hệ và chỉ số"
            checked={!!value.roll}
            onChange={(roll) => onChange(roll ? { ...value, roll, qty: 1 } : withoutRoll(value))}
          />
          <Typography.Text type="secondary">Bốc hệ, chỉ số, phẩm chất như trang bị ngẫu nhiên</Typography.Text>
        </Space>
      )}
      {!random && value.roll && <FixedLinesEditor value={value} onChange={onChange} />}
      <IntInput aria-label="Số lượng ra" prefix="×" min={1} max={QTY_MAX} width={110} value={value.qty} onChange={(qty) => onChange({ ...value, qty })} />
      {random && <Hint>Một trang bị ngẫu nhiên của ô đó có đúng cấp mặc này (không tính món cố định), hệ ngẫu nhiên.</Hint>}
    </Space>
  )
}

/** Nguyên liệu mà lấy phải bản khoá thì món ra khoá (`lock_from`), chọn trong các nguyên liệu của công thức. */
function LockFrom({ craft, onChange }: { craft: CraftDef; onChange: (fn: (c: CraftDef) => void) => void }) {
  const names = useItemNames(craft.inputs.map((x) => x[0]))
  const options = [...new Set(craft.inputs.map((x) => x[0]))].map((id) => ({ value: id, label: itemName(id, names.get(id)?.name) }))
  const stray = craft.lock_from.filter((id) => !options.some((o) => o.value === id))
  return (
    <div style={{ marginTop: 10 }}>
      <Typography.Text type="secondary">Dùng bản khoá của nguyên liệu này thì món ra khoá</Typography.Text>
      <div style={{ marginTop: 4 }}>
        <Checkbox.Group
          aria-label="Nguyên liệu khoá làm món ra khoá"
          options={options}
          value={craft.lock_from}
          onChange={(v) => onChange((c) => void (c.lock_from = v as number[]))}
        />
      </div>
      {stray.length > 0 && <Hint danger>Không phải nguyên liệu: {stray.join(', ')}</Hint>}
    </div>
  )
}

const avg = (v: number) => v.toLocaleString('vi-VN', { maximumFractionDigits: v < 10 ? 1 : 0 })

/** "Mỗi món ra trung bình": số lần chế, phí, nguyên liệu (kể cả phần mất khi thất bại), món Sử Thi. */
function PerSuccess({ craft }: { craft: CraftDef }) {
  const names = useItemNames([...craft.inputs, ...craft.fail_lose].map((x) => x[0]))
  const r = craftPerSuccess(craft.rate, craft.inputs, craft.fail_lose, craft.xu)
  if (!r) return null
  const epic = rollsQuality(craft) ? qualityShares(craft)[3] : 0
  return (
    <div style={{ minWidth: 240 }}>
      <Typography.Text strong>Mỗi món ra, trung bình</Typography.Text>
      <div style={{ marginTop: 6, fontSize: 13, lineHeight: 1.7 }}>
        <div>
          <span className="num">{avg(r.tries)}</span> lần chế
          {craft.rate < 100 ? <Typography.Text type="secondary"> (tỉ lệ {craft.rate}%)</Typography.Text> : null}
        </div>
        {craft.xu > 0 && (
          <div>
            Phí <span className="num" style={{ color: craft.xu_khoa ? GAME.currency.xuKhoa : GAME.currency.xu }}>{avg(r.fee)}</span>{' '}
            {craft.xu_khoa ? 'Xu khóa hoặc Xu' : 'Xu'}
          </div>
        )}
        {r.items.map(([id, q]) => (
          <div key={id}>
            <span className="num">{avg(q)}</span> × {itemName(id, names.get(id)?.name)}
          </div>
        ))}
        {epic > 0 && (
          <div style={{ color: GAME.quality[3] }}>
            {QUALITY_NAMES[3]}: {avg(epic)}% mỗi món, trung bình {avg(100 / epic)} món ra mới có 1 (≈ {avg((100 / epic) * r.tries)} lần chế)
          </div>
        )}
      </div>
    </div>
  )
}

/** Phần mở rộng của một công thức: nguyên liệu, món ra, món mất khi thất bại. */
export function CraftDetail({ craft, crafts, pins, onChange }: { craft: CraftDef; crafts: CraftDef[]; pins: Pins; onChange: (fn: (c: CraftDef) => void) => void }) {
  return (
    // width 0 + minWidth 100%: phần mở rộng không kéo rộng bảng, chỉ lấp đúng bề ngang đang có rồi xuống dòng.
    <div style={{ width: 0, minWidth: '100%', boxSizing: 'border-box', display: 'flex', flexWrap: 'wrap', gap: '16px 32px', padding: '4px 8px' }}>
      <div>
        <Typography.Text strong>Nguyên liệu mỗi lần</Typography.Text>
        <div style={{ marginTop: 6 }}>
          <ItemQtyList value={craft.inputs} max={INPUTS_MAX} qtyMax={QTY_MAX} selectWidth={260} onChange={(v) => onChange((c) => void (c.inputs = v))} />
        </div>
        {!craft.inputs.length && <Hint danger>Cần ít nhất một nguyên liệu</Hint>}
      </div>
      <div style={{ maxWidth: 340 }}>
        <Typography.Text strong>Món ra</Typography.Text>
        <div style={{ marginTop: 6 }}>
          <OutputEditor
            value={craft.output}
            onChange={(v) =>
              onChange((c) => {
                // Đổi ô hay cấp thì danh sách món ra cũ không còn đúng: về chia đều.
                const same = v.slot === c.output.slot && v.level === c.output.level && v.item === c.output.item
                c.output = { ...v }
                if (!same) delete c.output.items
              })
            }
          />
        </div>
        <Space wrap size={[16, 8]} style={{ marginTop: 10 }}>
          <Space size={6}>
            <Switch
              size="small"
              aria-label="Trả Xu khóa hoặc Xu"
              checked={craft.xu_khoa}
              disabled={craft.xu === 0}
              onChange={(v) => onChange((c) => void (c.xu_khoa = v))}
            />
            <Typography.Text type="secondary">Phí trả Xu khóa hoặc Xu (Xu khóa thì món ra khoá)</Typography.Text>
          </Space>
        </Space>
        <LockFrom craft={craft} onChange={onChange} />
      </div>
      <div>
        <Typography.Text strong>Khóa giao dịch món ra</Typography.Text>
        <div style={{ marginTop: 6 }}>
          <LockOddsEditor craft={craft} pins={pins} pinKey={`craft-lock-${craft.id}`} onChange={(r) => onChange((c) => setLock(c, r))} />
        </div>
        <Hint>Trả Xu khóa hay dùng nguyên liệu khóa thì món ra luôn khóa</Hint>
      </div>
      {craft.output.slot != null && (
        <div>
          <Typography.Text strong>Món ra cụ thể</Typography.Text>
          <div style={{ marginTop: 6 }}>
            <OutputOddsEditor craft={craft} crafts={crafts} pins={pins} pinKey={`craft-out-${craft.id}`} onChange={(v) => onChange((c) => setOutputItems(c, v))} />
          </div>
        </div>
      )}
      {rollsQuality(craft) && (
        <div>
          <Typography.Text strong>Phẩm chất món ra</Typography.Text>
          <div style={{ marginTop: 6 }}>
            <QualityOddsEditor craft={craft} pins={pins} pinKey={`craft-${craft.id}`} onChange={(w) => onChange((c) => setOdds(c, [...w]))} />
          </div>
        </div>
      )}
      <div>
        <Typography.Text strong>Thất bại thì mất</Typography.Text>
        <div style={{ marginTop: 6 }}>
          <ItemQtyList value={craft.fail_lose} max={INPUTS_MAX} qtyMax={QTY_MAX} selectWidth={260} onChange={(v) => onChange((c) => void (c.fail_lose = v))} />
        </div>
        <Hint>Trống: thất bại mất cả nguyên liệu. Tỉ lệ 100% thì không bao giờ thất bại.</Hint>
      </div>
      <PerSuccess craft={craft} />
    </div>
  )
}
