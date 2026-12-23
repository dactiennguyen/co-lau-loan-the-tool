import { Checkbox, Form, Select, Space, Switch } from 'antd'
import { IntInput } from '@/components/config/fields'
import { LockCell } from '@/components/config/LockCell'
import type { Pins } from '@/components/config/ShareInput'
import { GEAR_KINDS, setChoose, setSimple, type SimpleBox } from '@/lib/chooseBox'
import { QUALITY_NAMES } from '@/lib/constants'
import { gearLevels } from '@/lib/dropGroups'
import { LOCK_SCALE, lockOf, setLockMode, setLockRate, type LockMode } from '@/lib/lock'
import type { ItemDef, OpenDef } from '@/types'
import { OPEN_LIMITS } from './openMath'

/** Cấp trang bị duy nhất lên quá +16 (`GearGift::plus_of`). */
const HIGH_LEVEL = 151
const plusMax = (level: number) => (level >= HIGH_LEVEL ? OPEN_LIMITS.plusMax : OPEN_LIMITS.gearPlusMax)

/** Ba kiểu khoá của form gọn; Luôn khóa là bảng mặc định (không ghi `lock_rate`). */
const LOCK_MODES: LockMode[] = ['locked', 'free', 'random']

/**
 * Form gọn của hộp chọn loại đồ: cấp đồ, số +, phẩm chất, khoá (luôn, không, hay ngẫu nhiên theo % kéo trên vòng tròn) và các loại hiện
 * trong menu của game.
 */
export function ChooseBoxForm({
  box,
  simple,
  defs,
  set,
  pins,
  pinKey,
}: {
  box: OpenDef
  simple: SimpleBox
  defs: ItemDef[]
  set: (fn: (o: OpenDef) => void) => void
  pins: Pins
  pinKey: string
}) {
  const gift = box.gifts[0]
  const gear = gift.gear!
  const lock = lockOf(gift, LOCK_SCALE)
  const lockMode: LockMode = lock >= LOCK_SCALE ? 'locked' : lock <= 0 ? 'free' : 'random'
  const setLevel = (level: number) =>
    set((o) => {
      setSimple(o, defs, level, simple.kinds)
      o.gifts[0].gear!.plus = Math.min(gear.plus, plusMax(level))
    })
  return (
    <Space orientation="vertical" size={12}>
      <Form layout="inline" style={{ rowGap: 10 }}>
        <Form.Item label="Đồ cấp">
          <Select aria-label="Đồ cấp" value={simple.level} options={gearLevels(defs).map((value) => ({ value, label: value }))} onChange={setLevel} style={{ width: 90 }} />
        </Form.Item>
        <Form.Item label="Cường hóa">
          <IntInput aria-label="Cường hóa" prefix="+" max={plusMax(simple.level)} width={90} value={gear.plus} onChange={(v) => set((o) => void (o.gifts[0].gear!.plus = v))} />
        </Form.Item>
        <Form.Item label="Phẩm chất">
          <Select aria-label="Phẩm chất" value={gear.quality} options={QUALITY_NAMES.map((label, value) => ({ value, label }))} onChange={(v) => set((o) => void (o.gifts[0].gear!.quality = v))} style={{ width: 120 }} />
        </Form.Item>
        <Form.Item label="Khóa giao dịch">
          <LockCell
            mode={lockMode}
            rate={lock}
            modes={LOCK_MODES}
            autoLabel="Mặc định"
            label="Khóa giao dịch"
            note="Mỗi lần mở hộp bốc riêng: món ra khóa hay không khóa theo tỉ lệ này."
            pins={pins}
            pinKey={pinKey}
            onMode={(m) => set((o) => setLockMode(o.gifts[0], m === 'locked' ? 'auto' : m))}
            onRate={(r) => set((o) => setLockRate(o.gifts[0], r))}
          />
        </Form.Item>
      </Form>
      <Form layout="inline" style={{ rowGap: 10 }}>
        <Form.Item label="Cho người chơi chọn loại đồ">
          <Switch aria-label="Người chơi chọn loại đồ" checked onChange={(v) => set((o) => setChoose(o, v))} />
        </Form.Item>
        <Form.Item label="Loại trong menu">
          <Checkbox.Group options={GEAR_KINDS} value={simple.kinds} onChange={(v) => set((o) => setSimple(o, defs, simple.level, v))} />
        </Form.Item>
      </Form>
    </Space>
  )
}
