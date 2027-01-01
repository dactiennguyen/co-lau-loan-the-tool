import { useMemo, useState } from 'react'
import { Alert, Button, Card, Checkbox, Form, Input, InputNumber, Popconfirm, Select, Space, Switch, Tabs, Tag, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined, UndoOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { useItemNames } from '@/components/config/ItemSelect'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { GEMS, PACE, TRIAL_BOSSES, TRIAL_EFFECTS, TRIAL_LIMITS as LIM, TRICKS, addGate, addGift, bandOverlaps, cardFloors, cardsTooHigh, fastestTurns, gateIsDefault, gateProblems, idleGems, levelsRise, newGift, ownNeeds, removeGate, resetGate, setTrick } from '@/lib/trials'
import { DrawLine, DrawModal } from '@/pages/bosses/PrizeDraws'
import { mutate } from '@/pages/drops/BandsEditor'
import { DecimalInput, PinnedFields, RulesShell } from '@/pages/rules/parts'
import type { Gem, TrialBlow, TrialGate, TrialGiftBand, TrialRules, Trick } from '@/types/trials'
import { TrialStatsCard } from './TrialStatsCard'

const LEVEL_MAX = 65_535
const STAT_MAX = 100_000_000

type SetRules = (fn: (d: TrialRules) => void) => void

const GRID = { display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(138px, 1fr))', columnGap: 16 } as const
const CARDS = { display: 'grid', gap: 16, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 420px), 1fr))' } as const

function GemSelect({ value, onChange, label, error }: { value: Gem; onChange: (v: Gem) => void; label: string; error?: boolean }) {
  return <Select<Gem> aria-label={label} value={value} options={GEMS} onChange={onChange} status={error ? 'error' : undefined} style={{ width: 118 }} />
}

/** Cặp Đỡ, Phản: hai loại viên phải khác nhau. */
function GemPair({ at, value, onChange }: { at: string; value: { guard: Gem; counter: Gem }; onChange: (k: 'guard' | 'counter', v: Gem) => void }) {
  const same = value.guard === value.counter
  return (
    <Space wrap size={[12, 6]}>
      <Space size={6}>
        Đỡ <GemSelect label={`${at}: viên Đỡ`} value={value.guard} error={same} onChange={(v) => onChange('guard', v)} />
      </Space>
      <Space size={6}>
        Phản <GemSelect label={`${at}: viên Phản`} value={value.counter} error={same} onChange={(v) => onChange('counter', v)} />
      </Space>
      {same && <Hint danger>Đỡ và Phản phải khác loại viên</Hint>}
    </Space>
  )
}

/** Một tuyệt chiêu: tên, % máu, hai loại viên, đổi viên giữa chừng, lối chơi. `onRemove`: chiêu thêm thì bỏ được. */
function BlowFields({ at, b, turns, edit, onRemove }: { at: string; b: TrialBlow; turns: number; edit: (fn: (x: TrialBlow) => void) => void; onRemove?: () => void }) {
  const trick = TRICKS.find((t) => t.value === b.trick)
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%', borderTop: '1px solid rgba(255,255,255,.12)', paddingTop: 10 }}>
      <Space wrap size={[12, 6]}>
        Lối chơi
        <Select<Trick> aria-label={`${at}: lối chơi`} value={b.trick} options={TRICKS} onChange={(v) => edit((x) => setTrick(x, v))} style={{ width: 'min(380px, calc(100vw - 96px))' }} />
        {trick?.range && <IntInput aria-label={`${at}: số của lối chơi`} min={trick.range[0]} max={trick.range[1]} width={130} suffix={trick.suffix} value={b.trick_value} onChange={(v) => edit((x) => void (x.trick_value = v))} />}
      </Space>
      <Space wrap size={[12, 6]}>
        <Space size={6}>
          Chiêu <Input aria-label={`${at}: tên chiêu`} maxLength={40} status={b.name.trim() ? undefined : 'error'} value={b.name} onChange={(e) => edit((x) => void (x.name = e.target.value))} style={{ width: 170 }} />
        </Space>
        <IntInput aria-label={`${at}: % máu mất`} min={1} max={100} width={150} prefix="Mất" suffix="% máu" value={b.percent} onChange={(v) => edit((x) => void (x.percent = v))} />
        {onRemove && <Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label={`${at}: bỏ chiêu này`} onClick={onRemove} />}
      </Space>
      <GemPair at={at} value={b} onChange={(k, v) => edit((x) => void (x[k] = v))} />
      {idleGems(b.trick) && <Hint>{idleGems(b.trick)}.</Hint>}
      <Checkbox checked={b.swap !== null} disabled={turns < 2 && b.swap === null} onChange={(e) => edit((x) => void (x.swap = e.target.checked ? { left: 1, guard: x.counter, counter: x.guard } : null))}>
        Đổi loại viên giữa chừng
      </Checkbox>
      {b.swap && (
        <Space wrap size={[12, 6]}>
          <IntInput aria-label={`${at}: đổi khi còn mấy lượt`} min={1} max={Math.max(1, turns - 1)} width={150} prefix="Khi còn" suffix="lượt" value={b.swap.left} onChange={(v) => edit((x) => void (x.swap!.left = v))} />
          <GemPair at={`${at}, sau khi đổi`} value={b.swap} onChange={(k, v) => edit((x) => void (x.swap![k] = v))} />
        </Space>
      )}
      <Space size={6}>
        Hiệu ứng
        <Select<number> aria-label={`${at}: hiệu ứng khi ra chiêu`} value={b.skill} options={TRIAL_EFFECTS} onChange={(v) => edit((x) => void (x.skill = v))} style={{ width: 200 }} />
      </Space>
    </Space>
  )
}

/** Một ải: sứ quân, chỉ số, tuyệt chiêu. `def`: bản gốc trong world.toml. */
function GateCard({ r, def, i, set }: { r: TrialRules; def?: TrialRules; i: number; set: SetRules }) {
  const g = r.gates[i]
  const at = `Tầng ${i + 1}`
  const bad = gateProblems(r, g)
  const edit = (fn: (x: TrialGate) => void) => set((d) => fn(d.gates[i]))
  const own = ownNeeds([g.blow, ...g.more])
  const stat = (label: string, key: 'hp' | 'attack' | 'defense' | 'accuracy' | 'evasion' | 'crit', min = 0, tooltip?: string) => (
    <Form.Item label={label} tooltip={tooltip} style={{ marginBottom: 10 }}>
      <IntInput min={min} max={STAT_MAX} width={130} value={g[key]} onChange={(v) => edit((x) => void (x[key] = v))} />
    </Form.Item>
  )
  return (
    <Card
      size="small"
      title={
        <Space>
          {at}
          <Input aria-label={`${at}: tên sứ quân`} size="small" maxLength={40} status={g.name.trim() ? undefined : 'error'} value={g.name} onChange={(e) => edit((x) => void (x.name = e.target.value))} style={{ width: 170 }} />
        </Space>
      }
      extra={
        <Space size={4}>
          {def?.gates[i] && (
            <Popconfirm
              title={`Đặt lại ${at.toLowerCase()} về mặc định (${def.gates[i].name})?`}
              description="Sứ quân, chỉ số, chiêu, số lần đánh tiếp và quà của riêng tầng này về như ban đầu. Bậc quà nào đã đổi khoảng cấp thì quà của bậc đó giữ nguyên. Tầng khác giữ nguyên. Bấm Áp dụng ở đầu trang mới lưu."
              okText="Đặt lại"
              cancelText="Huỷ"
              onConfirm={() => set((d) => resetGate(d, def, i))}
            >
              <Button size="small" type="text" icon={<UndoOutlined />} disabled={gateIsDefault(r, def, i)} aria-label={`Đặt lại ${at.toLowerCase()}`}>
                Đặt lại
              </Button>
            </Popconfirm>
          )}
          {r.gates.length > 1 && (
            <Popconfirm
              title={`Bỏ ${at.toLowerCase()}?`}
              description="Quà của tầng này bỏ theo, các tầng sau dồn lên. Nhớ xem lại chỗ nghỉ quân."
              okText="Bỏ tầng"
              cancelText="Huỷ"
              onConfirm={() => set((d) => removeGate(d, i))}
            >
              <Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label={`Bỏ ${at.toLowerCase()}`} />
            </Popconfirm>
          )}
        </Space>
      }
    >
      <Form layout="vertical" style={GRID}>
        <Form.Item label="Cấp sứ quân" tooltip="Không chặn ai vào. Người chơi thấp cấp hơn sứ quân thì đánh yếu đi, cao cấp hơn thì đánh mạnh lên" style={{ marginBottom: 10 }}>
          <IntInput min={1} max={LIM.level} width={130} value={g.level} onChange={(v) => edit((x) => void (x.level = v))} />
        </Form.Item>
        <Form.Item label="Đồ vừa sức" tooltip="Ghi chú để cân sức: tầng này nhắm tới người mặc đồ cộng mấy. Người chơi không thấy. Muốn tầng khó hay dễ hơn thì sửa Máu và Tấn công" style={{ marginBottom: 10 }}>
          <IntInput min={0} max={LIM.plus} width={130} prefix="+" value={g.plus} onChange={(v) => edit((x) => void (x.plus = v))} />
        </Form.Item>
        <Form.Item label="Hình sứ quân" style={{ marginBottom: 10 }}>
          <Select<number> aria-label={`${at}: hình sứ quân`} value={g.sprite} options={TRIAL_BOSSES} onChange={(v) => edit((x) => void (x.sprite = v))} />
        </Form.Item>
        {stat('Máu', 'hp', 1)}
        {stat('Tấn công', 'attack', 1)}
        {stat('Phòng thủ', 'defense')}
        {stat('Chính xác', 'accuracy')}
        {stat('Né tránh', 'evasion')}
        {stat('Chí mạng', 'crit')}
      </Form>
      <Form layout="vertical" style={{ ...GRID, gridTemplateColumns: 'repeat(auto-fill, minmax(112px, 1fr))', columnGap: 12, marginTop: 12 }}>
        {PACE.map(({ key, label, max }) => (
          <Form.Item key={key} label={label} tooltip={`Để trống thì theo số chung (${r[key]}) ở tab Luật và thẻ`} style={{ marginBottom: 10 }}>
            <InputNumber<number> aria-label={`${at}: ${label.toLowerCase()}`} min={1} max={max} precision={0} placeholder={`${r[key]} (chung)`} value={g[key]} onChange={(v) => edit((x) => void (x[key] = v))} style={{ width: '100%' }} />
          </Form.Item>
        ))}
      </Form>
      {bad.length > 0 && <Hint danger>{bad.join('. ')}.</Hint>}
      {own.length > 0 && <Hint>{own.join('. ')}.</Hint>}
      <Space orientation="vertical" size={10} style={{ width: '100%', marginTop: own.length > 0 ? 8 : 0 }}>
        <BlowFields at={at} b={g.blow} turns={fastestTurns(r, g, g.blow)} edit={(fn) => edit((x) => fn(x.blow))} />
        {g.more.map((b, k) => (
          <BlowFields key={k} at={`${at}, chiêu ${k + 2}`} b={b} turns={fastestTurns(r, g, b)} edit={(fn) => edit((x) => fn(x.more[k]))} onRemove={() => edit((x) => void x.more.splice(k, 1))} />
        ))}
        {g.more.length < LIM.more && (
          <Button size="small" icon={<PlusOutlined />} onClick={() => edit((x) => void x.more.push(structuredClone(x.more.at(-1) ?? x.blow)))}>
            Thêm chiêu (dùng lần lượt)
          </Button>
        )}
        <Space wrap size={[16, 6]}>
          <Checkbox checked={g.enraged} onChange={(e) => edit((x) => void (x.enraged = e.target.checked))}>
            Vào trận đã đầy nộ
          </Checkbox>
          <Checkbox checked={g.peach !== null} onChange={(e) => edit((x) => void (x.peach = e.target.checked ? 9 : null))}>
            Nộ mỗi viên đào riêng
          </Checkbox>
          {g.peach !== null && <DecimalInput aria-label={`${at}: nộ mỗi viên đào`} max={100} step={0.5} width={90} value={g.peach} onChange={(v) => edit((x) => void (x.peach = v))} />}
          <IntInput aria-label={`${at}: nổi giận khi máu dưới`} max={90} width={210} prefix="Nổi giận dưới" suffix="% máu" value={g.fury} onChange={(v) => edit((x) => void (x.fury = v))} />
        </Space>
        <Space wrap size={[12, 6]}>
          Thua thì đánh tiếp
          <IntInput aria-label={`${at}: số lần đánh tiếp`} max={LIM.continues} width={110} suffix="lần" value={g.continues} onChange={(v) => edit((x) => void (x.continues = v))} />
          <IntInput aria-label={`${at}: Kim mỗi lần đánh tiếp`} min={1} max={LIM.continueKim} disabled={g.continues === 0} width={170} prefix="mỗi lần" suffix="Kim" value={g.continue_kim} onChange={(v) => edit((x) => void (x.continue_kim = v))} />
          {g.continues === 0 && <Hint>thua tầng này là hết lượt</Hint>}
        </Space>
      </Space>
    </Card>
  )
}

function Gates({ r, def, set }: { r: TrialRules; def?: TrialRules; set: SetRules }) {
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Sức sứ quân">
        Sức sứ quân cố định, ai leo cũng gặp như nhau và phải đánh lần lượt từ tầng 1. Tăng Máu, Tấn công thì tầng đó cần cấp và đồ cao hơn mới qua được.
      </Explain>
      <div style={CARDS}>
        {r.gates.map((_, i) => (
          <GateCard key={i} r={r} def={def} i={i} set={set} />
        ))}
      </div>
      <Button icon={<PlusOutlined />} disabled={r.gates.length >= LIM.gates} onClick={() => set(addGate)}>
        Thêm tầng (chép tầng cuối)
      </Button>
    </Space>
  )
}

function Rules({ r, set }: { r: TrialRules; set: SetRules }) {
  const c = r.cards
  const card = (label: string, key: keyof TrialRules['cards'], max: number = LIM.percent, tooltip?: string) => (
    <Form.Item label={label} tooltip={tooltip}>
      <IntInput max={max} width={120} suffix="%" value={c[key]} onChange={(v) => set((d) => void (d.cards[key] = v))} />
    </Form.Item>
  )
  return (
    <div style={CARDS}>
      <Card size="small" title="Tuyệt chiêu: số chung" extra={<Hint>tầng nào có số riêng thì theo số riêng</Hint>}>
        <Form layout="vertical" style={GRID}>
          <Form.Item label="Số lượt tụ chiêu" tooltip="Người chơi có bấy nhiêu lượt để Đỡ hay Phản">
            <IntInput min={1} max={LIM.turns} width={110} value={r.charge_turns} onChange={(v) => set((d) => void (d.charge_turns = v))} />
          </Form.Item>
          <Form.Item label="Số lượt nghỉ giữa hai chiêu">
            <IntInput min={1} max={LIM.turns} width={110} value={r.rest_turns} onChange={(v) => set((d) => void (d.rest_turns = v))} />
          </Form.Item>
          <Form.Item label="Số viên để Đỡ đủ" tooltip="Ăn thiếu thì đỡ được một phần">
            <IntInput min={1} max={LIM.need} width={110} value={r.guard_need} onChange={(v) => set((d) => void (d.guard_need = v))} />
          </Form.Item>
          <Form.Item label="Số viên để Phản">
            <IntInput min={1} max={LIM.need} width={110} value={r.counter_need} onChange={(v) => set((d) => void (d.counter_need = v))} />
          </Form.Item>
          <Form.Item label="Sát thương thêm lúc sứ quân choáng" tooltip="100% là gấp đôi">
            <IntInput max={LIM.short} width={120} suffix="%" value={r.open_percent} onChange={(v) => set((d) => void (d.open_percent = v))} />
          </Form.Item>
        </Form>
      </Card>
      <Card size="small" title="Lượt leo">
        <Form layout="vertical" style={GRID}>
          <Form.Item label="Số lần đánh lại khi rớt mạng" tooltip="Cho cả lượt leo. Quá số này mà rớt mạng giữa trận thì tính là thua tầng đó">
            <IntInput max={LIM.replays} width={110} value={r.replays} onChange={(v) => set((d) => void (d.replays = v))} />
          </Form.Item>
          <Form.Item label="Nghỉ quân: hồi máu">
            <IntInput max={100} width={120} suffix="%" value={r.camp_heal} onChange={(v) => set((d) => void (d.camp_heal = v))} />
          </Form.Item>
          <Form.Item label="Liều: sứ quân tầng sau mạnh thêm">
            <IntInput max={LIM.short} width={120} suffix="%" value={r.risk_percent} onChange={(v) => set((d) => void (d.risk_percent = v))} />
          </Form.Item>
          <Form.Item label="Chọn Nghỉ quân / Liều sau tầng" style={{ gridColumn: '1 / -1' }}>
            <Checkbox.Group
              options={r.gates.slice(1).map((_, i) => ({ value: i + 1, label: `${i + 1}` }))}
              value={r.camps}
              onChange={(v) => set((d) => void (d.camps = [...v].sort((a, b) => a - b)))}
            />
          </Form.Item>
        </Form>
      </Card>
      <Card size="small" title="Thẻ Quân Lệnh (số ở bậc I)" style={{ gridColumn: '1 / -1' }}>
        <Form layout="vertical" style={GRID}>
          {card('Hỏa Công: kiếm rơi là kiếm lửa', 'fire_attack', 100, 'Bậc II, III cũng không được quá 100%')}
          {card('Liên Hoàn: sát thương nước được thêm lượt', 'chain')}
          {card('Dưỡng Quân: hồi máu sau mỗi tầng', 'nourish')}
          {card('Tử Chiến: sát thương thêm', 'last_stand')}
          {card('Tử Chiến: khi máu dưới', 'last_stand_below', 100)}
          <Form.Item label="Khí Thịnh: nội lực sẵn có">
            <IntInput max={LIM.percent} width={120} value={c.vigor} onChange={(v) => set((d) => void (d.cards.vigor = v))} />
          </Form.Item>
          <Form.Item label="Phá Trận: Phản cần ít hơn" tooltip="Bậc II gấp đôi, bậc III gấp ba, nhiều nhất là nửa số viên cần. Gạch thành cũng bớt bấy nhiêu">
            <IntInput max={LIM.breaker} width={120} suffix="viên" value={c.breaker} onChange={(v) => set((d) => void (d.cards.breaker = v))} />
          </Form.Item>
          <Form.Item label="Liệt Hỏa: nộ thêm mỗi kiếm lửa nổ">
            <IntInput max={100} width={120} value={c.blaze} onChange={(v) => set((d) => void (d.cards.blaze = v))} />
          </Form.Item>
          <Form.Item label="Hỏa Trận: số kiếm lửa có sẵn">
            <IntInput max={LIM.fireBoard} width={120} value={c.fire_board} onChange={(v) => set((d) => void (d.cards.fire_board = v))} />
          </Form.Item>
          {card('Huyết Thuẫn: máu hồi dư thành khiên', 'blood_shield')}
          {card('Huyết Thuẫn: khiên nhiều nhất', 'blood_shield_cap', 100, '% máu tối đa của người chơi; bậc nào cũng vậy')}
          {card('Phản Kích: khiên vỡ thì sứ quân mất máu', 'riposte', 50, '% máu tối đa của sứ quân; không đánh gục được sứ quân. Bậc II, III cũng không được quá 50%')}
          {card('Phản Kích: khiên có sẵn', 'riposte_shield', 100, '% máu tối đa của người chơi; bậc nào cũng vậy')}
          {card('Tiết Khí: kỹ năng bớt nội lực', 'thrift', 100, 'Bậc II, III cũng không được quá 100%')}
          {card('Thừa Thế: kỹ năng thêm sát thương lúc sứ quân choáng', 'seize')}
          {card('Bậc II so với bậc I', 'level2_percent', LIM.percent, '150% là gấp rưỡi')}
          {card('Bậc III so với bậc I', 'level3_percent', LIM.percent, '200% là gấp đôi')}
          {!levelsRise(c) && (
            <div style={{ gridColumn: '1 / -1', marginBottom: 12 }}>
              <Hint danger>Bậc II cần từ 100% bậc I, bậc III không được thấp hơn bậc II.</Hint>
            </div>
          )}
          {cardsTooHigh(c).length > 0 && (
            <div style={{ gridColumn: '1 / -1', marginBottom: 12 }}>
              <Hint danger>{cardsTooHigh(c).join('; ')}: hạ số của thẻ hay hạ số của bậc.</Hint>
            </div>
          )}
          {card('Trần sát thương thêm của các thẻ', 'damage_cap')}
          <Form.Item label="Số thẻ mang tối đa">
            <IntInput min={1} max={LIM.handMax} width={110} value={r.hand_max} onChange={(v) => set((d) => void (d.hand_max = v))} />
          </Form.Item>
          <Form.Item label="Cứ mấy tầng ra thẻ một lần" tooltip="1 là tầng nào cũng ra thẻ" extra={`Ra thẻ sau tầng ${cardFloors(r).join(', ')}`}>
            <IntInput min={1} max={LIM.gates} width={110} value={r.card_every} onChange={(v) => set((d) => void (d.card_every = v))} />
          </Form.Item>
          <Form.Item label="Quay lên bậc sau mỗi tầng: tỉ lệ trúng" tooltip="Trúng thì một thẻ đang mang lên một bậc. 0% là không quay">
            <IntInput max={100} width={120} suffix="%" value={r.spin_percent} onChange={(v) => set((d) => void (d.spin_percent = v))} />
          </Form.Item>
        </Form>
      </Card>
    </div>
  )
}

function GiftBand({ r, i, set }: { r: TrialRules; i: number; set: SetRules }) {
  const b = r.gifts[i]
  const [open, setOpen] = useState<number | null>(null)
  const names = useItemNames(useMemo(() => b.rows.flatMap((x) => x.picks.map((p) => p.item)), [b.rows]))
  const edit = (fn: (x: TrialGiftBand) => void) => set((d) => fn(d.gifts[i]))
  const at = (gate: number) => `Cấp ${b.from}–${b.to}: quà tầng ${gate}`
  const gates = [...new Set([...r.gates.map((_, k) => k + 1), ...b.rows.map((x) => x.gate)])].sort((x, y) => x - y)
  const editing = b.rows.find((x) => x.gate === open)
  return (
    <Card
      size="small"
      title={
        <Space wrap>
          Cấp
          <IntInput aria-label="Từ cấp" size="small" min={1} max={LEVEL_MAX} width={90} value={b.from} onChange={(v) => edit((x) => void (x.from = v))} />
          đến
          <IntInput aria-label="Đến cấp" size="small" min={1} max={LEVEL_MAX} width={90} value={b.to} onChange={(v) => edit((x) => void (x.to = v))} />
          {bandOverlaps(r.gifts, i) && <Hint danger>khoảng cấp bị ngược hay chồng lên bậc trước</Hint>}
        </Space>
      }
      extra={<Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label="Bỏ bậc cấp này" onClick={() => set((d) => void d.gifts.splice(i, 1))} />}
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        {gates.map((gate) => {
          const row = b.rows.find((x) => x.gate === gate)
          return row ? (
            <DrawLine
              key={gate}
              name={`Tầng ${gate}`}
              draw={row}
              names={names}
              label={at(gate)}
              onEdit={() => setOpen(gate)}
              onRemove={() => edit((x) => void (x.rows = x.rows.filter((y) => y.gate !== gate)))}
            />
          ) : (
            <Space key={gate} size={8}>
              <Tag>Tầng {gate}</Tag>
              <Hint danger>chưa có quà</Hint>
              <Button
                size="small"
                icon={<PlusOutlined />}
                onClick={() => {
                  edit((x) => addGift(x, gate))
                  setOpen(gate)
                }}
              >
                Thêm quà
              </Button>
            </Space>
          )
        })}
      </Space>
      {editing && (
        <DrawModal
          title={at(editing.gate)}
          draw={editing}
          names={names}
          note={
            <>
              Qua tầng này được <b>đúng một món</b> trong danh sách, bốc theo % ngay lúc thắng. Số lượng bốc đều từ ít nhất tới nhiều nhất.
              Người chơi thấy các món và % này trong game. Bấm Xong rồi Áp dụng ở đầu trang để lưu.
            </>
          }
          lockNote="Bốc một lần cho cả chồng món."
          fresh={newGift}
          set={(fn) => edit((x) => fn(x.rows.find((y) => y.gate === editing.gate)!.picks))}
          onClose={() => setOpen(null)}
        />
      )}
    </Card>
  )
}

function Gifts({ r, set }: { r: TrialRules; set: SetRules }) {
  const last = r.gifts.at(-1)
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Cách tính">
        Lấy theo cấp lúc xuất trận. Qua tầng nào thì bốc ngay một món của tầng đó. Dừng leo thì được quà của mọi tầng đã qua; leo tiếp mà thua, không trả Kim
        đánh tiếp, thì mất quà của tầng vừa qua (quà tầng 1 không mất). Quà không gửi thư: người chơi bấm nhận trong cửa sổ, qua 0:00 chưa nhận là mất. Không
        phát được Xu, Kim ở đây.
      </Explain>
      <div style={CARDS}>
        {r.gifts.map((_, i) => (
          <GiftBand key={i} r={r} i={i} set={set} />
        ))}
      </div>
      <Button
        icon={<PlusOutlined />}
        disabled={!!last && last.to >= LEVEL_MAX}
        onClick={() =>
          set((d) => {
            const from = (d.gifts.at(-1)?.to ?? d.min_level - 1) + 1
            d.gifts.push({ from, to: LEVEL_MAX, rows: structuredClone(d.gifts.at(-1)?.rows ?? []) })
          })
        }
      >
        Thêm bậc cấp
      </Button>
      {last && last.to >= LEVEL_MAX && <Hint>Bậc cuối đang tới cấp {fmt(LEVEL_MAX)} (mọi cấp trên): hạ số “đến” của bậc đó trước khi thêm bậc mới.</Hint>}
    </Space>
  )
}

/** Thập Nhị Ải (khoá `trials`, `[trials]` của world.toml): bật tắt, các ải, luật và thẻ, quà từng ải, thống kê. */
export function TrialsPage() {
  const cfg = useConfigDraft<TrialRules>('trials')
  const set: SetRules = (fn) => mutate(cfg, fn)
  const live = cfg.info?.value.enabled
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Mỗi ngày một lượt leo qua các tầng của sứ quân. Lưu xong có hiệu lực ngay cho tầng vào sau (trận đang đánh giữ số cũ); client vẽ theo số server
          gửi nên không cần bản mới. Cho một người leo lại trong ngày: trang của người chơi đó, tab Hằng ngày và Phúc lợi.
        </>
      }
    >
      {(r) => (
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Space wrap size={[24, 8]}>
            <Space>
              <Switch aria-label="Mở Vượt Tháp" checked={r.enabled} onChange={(v) => set((d) => void (d.enabled = v))} />
              <Typography.Text strong>
                {r.enabled === live ? (r.enabled ? 'Đang mở' : 'Đang tắt') : r.enabled ? 'Sẽ mở khi bấm Áp dụng' : 'Sẽ tắt khi bấm Áp dụng'}
              </Typography.Text>
            </Space>
            <Space>
              Từ cấp
              <IntInput aria-label="Cấp được vào" min={1} max={LIM.level} width={90} value={r.min_level} onChange={(v) => set((d) => void (d.min_level = v))} />
            </Space>
          </Space>
          {live === false && <Alert type="info" showIcon title="Đang tắt: bấm dòng Vượt Tháp ở NPC thì game báo chưa mở. Lượt đang leo dở được giữ tới hết ngày: người chơi vẫn dừng và nhận đủ quà được." />}
          <Tabs
            items={[
              { key: 'gates', label: `Các tầng (${r.gates.length})`, children: <Gates r={r} def={cfg.info?.default} set={set} /> },
              { key: 'rules', label: 'Luật và thẻ', children: <Rules r={r} set={set} /> },
              { key: 'gifts', label: 'Quà từng tầng', children: <Gifts r={r} set={set} /> },
              { key: 'stats', label: 'Thống kê', children: <TrialStatsCard r={r} /> },
              {
                key: 'pinned',
                label: 'Khác',
                children: (
                  <PinnedFields
                    rows={[
                      { label: 'Vào từ', value: `NPC ${r.npc}: “${r.label}”`, why: 'dòng nằm trong menu của NPC này' },
                    ]}
                  />
                ),
              },
            ]}
          />
        </Space>
      )}
    </RulesShell>
  )
}
