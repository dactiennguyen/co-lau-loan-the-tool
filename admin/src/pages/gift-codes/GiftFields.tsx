import { Alert, Checkbox, Form, Input, InputNumber, Space, Typography } from 'antd'
import { PlayerSelect } from '@/components/PlayerSelect'
import { formatCount } from '@/lib/format'
import { itemName } from '@/lib/constants'
import { giftTimeBad } from '@/lib/giftTime'
import type { GiftTemplate } from '@/types'
import { GiftItemList, isLocked } from './GiftItemList'
import { GiftTimeFields } from './GiftTime'

const MONEY_MAX = 2_000_000_000
/** Trùng `tuning::levels::LEVELS_MAX` của game-server: cấp tối đa đặt được ở Bảng EXP. */
const LEVEL_MAX = 1000

/** Tóm tắt quà: tiền rồi vật phẩm. */
export function GiftSummary({ g, names }: { g: GiftTemplate; names: Map<number, { name: string }> }) {
  const parts = [
    g.xu ? `${formatCount(g.xu)} Xu` : '',
    g.kim ? `${formatCount(g.kim)} Kim` : '',
    ...g.items.map((it) => `${itemName(it[0], names.get(it[0])?.name)} ×${it[1]}${isLocked(it) ? '' : ' (không khoá)'}`),
  ].filter(Boolean)
  return parts.length ? <span>{parts.join(', ')}</span> : <Typography.Text type="danger">không có quà</Typography.Text>
}

/** Lỗi của phần quà dùng chung cho mã và lô (tiêu đề, quà, thời gian); rỗng là được. */
export function templateErrors(g: GiftTemplate) {
  const noGift = !g.xu && !g.kim && g.items.length === 0
  const bad = !g.title.trim() || noGift || giftTimeBad(g) || g.items.some((it) => it[1] <= 0)
  return { noGift, bad }
}

/** Thời gian, cấp, thư, tiền, vật phẩm, người được dùng, chặn clone: phần chung của mã dùng chung và lô mã. */
export function GiftFields<T extends GiftTemplate>({ g, setG }: { g: T; setG: (g: T) => void }) {
  const { noGift } = templateErrors(g)
  const money = (key: 'xu' | 'kim', label: string) => (
    <Form.Item label={label} style={{ marginBottom: 0 }}>
      <InputNumber
        min={0}
        max={MONEY_MAX}
        value={g[key]}
        onChange={(v) => setG({ ...g, [key]: Number(v ?? 0) })}
        formatter={(v) => `${v}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}
        parser={(v) => Number((v ?? '').replace(/\./g, ''))}
        style={{ width: 160 }}
      />
    </Form.Item>
  )
  return (
    <>
      <Space wrap align="start">
        <GiftTimeFields value={g} onChange={(t) => setG({ ...g, ...t })} />
        <Form.Item label="Cấp tối thiểu">
          <InputNumber min={0} max={LEVEL_MAX} precision={0} value={g.min_level} onChange={(v) => setG({ ...g, min_level: Number(v ?? 0) })} />
        </Form.Item>
      </Space>
      <Form.Item label="Chỉ cho nhân vật" help="Trống là mọi người dùng được">
        <PlayerSelect value={g.characters ?? []} onChange={(v) => setG({ ...g, characters: v.length ? v : undefined })} />
      </Form.Item>
      <Form.Item help="Tài khoản đánh dấu clone (Người chơi › Đánh dấu clone) nhập mã thì bị từ chối: “Tài khoản này không dùng được mã quà tặng này”">
        <Checkbox checked={!!g.no_clone} onChange={(e) => setG({ ...g, no_clone: e.target.checked || undefined })}>
          Không dùng cho tài khoản clone
        </Checkbox>
      </Form.Item>
      <Form.Item label="Tiêu đề thư quà" validateStatus={g.title.trim() ? undefined : 'error'} help={g.title.trim() ? undefined : 'Nhập tiêu đề'}>
        <Input value={g.title} maxLength={100} onChange={(e) => setG({ ...g, title: e.target.value })} />
      </Form.Item>
      <Form.Item label="Nội dung thư">
        <Input.TextArea value={g.body} maxLength={1000} rows={2} onChange={(e) => setG({ ...g, body: e.target.value })} />
      </Form.Item>
      <Space wrap style={{ marginBottom: 16 }}>
        {money('xu', 'Xu')}
        {money('kim', 'Kim')}
      </Space>
      <Form.Item label="Vật phẩm, trang bị, đá (tối đa 20)" style={{ marginBottom: 8 }}>
        <GiftItemList value={g.items} onChange={(items) => setG({ ...g, items })} />
      </Form.Item>
      {noGift && <Alert type="error" showIcon title="Phải có ít nhất một món quà (tiền hay vật phẩm)" />}
    </>
  )
}

