import { Alert, DatePicker, Form, Input, InputNumber, Space, Typography } from 'antd'
import dayjs from 'dayjs'
import { PlayerSelect } from '@/components/PlayerSelect'
import { formatCount } from '@/lib/format'
import { itemName } from '@/lib/constants'
import type { GiftTemplate } from '@/types'
import { GiftItemList, isLocked } from './GiftItemList'

const MONEY_MAX = 2_000_000_000
export const today = () => dayjs().format('YYYY-MM-DD')

/** Tóm tắt quà: tiền rồi vật phẩm. */
export function GiftSummary({ g, names }: { g: GiftTemplate; names: Map<number, { name: string }> }) {
  const parts = [
    g.xu ? `${formatCount(g.xu)} Xu` : '',
    g.xu_khoa ? `${formatCount(g.xu_khoa)} Xu khóa` : '',
    g.luong ? `${formatCount(g.luong)} Lượng` : '',
    ...g.items.map((it) => `${itemName(it[0], names.get(it[0])?.name)} ×${it[1]}${isLocked(it) ? '' : ' (không khoá)'}`),
  ].filter(Boolean)
  return parts.length ? <span>{parts.join(', ')}</span> : <Typography.Text type="danger">không có quà</Typography.Text>
}

/** Lỗi của phần quà dùng chung cho mã và lô (tiêu đề, quà, ngày); rỗng là được. */
export function templateErrors(g: GiftTemplate) {
  const noGift = !g.xu && !g.xu_khoa && !g.luong && g.items.length === 0
  const dates = !!g.from && !!g.until && g.from > g.until
  const bad = !g.title.trim() || noGift || dates || g.items.some((it) => it[1] <= 0)
  return { noGift, dates, bad }
}

/** Ngày, cấp, thư, tiền, vật phẩm, người được dùng: phần chung của mã dùng chung và lô mã. */
export function GiftFields<T extends GiftTemplate>({ g, setG }: { g: T; setG: (g: T) => void }) {
  const { noGift, dates } = templateErrors(g)
  const money = (key: 'xu' | 'xu_khoa' | 'luong', label: string) => (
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
        <Form.Item label="Từ ngày" help="Trống là dùng được ngay">
          <DatePicker
            value={g.from ? dayjs(g.from) : null}
            onChange={(d) => setG({ ...g, from: d ? d.format('YYYY-MM-DD') : undefined })}
            format="DD/MM/YYYY"
            style={{ width: 160 }}
          />
        </Form.Item>
        <Form.Item
          label="Hạn dùng"
          validateStatus={dates ? 'error' : undefined}
          help={dates ? 'Hạn dùng phải sau hay bằng Từ ngày' : 'Dùng được hết ngày này (giờ Việt Nam); trống là không hết hạn'}
        >
          <DatePicker
            value={g.until ? dayjs(g.until) : null}
            onChange={(d) => setG({ ...g, until: d ? d.format('YYYY-MM-DD') : undefined })}
            format="DD/MM/YYYY"
            style={{ width: 160 }}
          />
        </Form.Item>
        <Form.Item label="Cấp tối thiểu">
          <InputNumber min={0} max={150} value={g.min_level} onChange={(v) => setG({ ...g, min_level: Number(v ?? 0) })} />
        </Form.Item>
      </Space>
      <Form.Item label="Chỉ cho nhân vật" help="Trống là mọi người dùng được">
        <PlayerSelect value={g.characters ?? []} onChange={(v) => setG({ ...g, characters: v.length ? v : undefined })} />
      </Form.Item>
      <Form.Item label="Tiêu đề thư quà" validateStatus={g.title.trim() ? undefined : 'error'} help={g.title.trim() ? undefined : 'Nhập tiêu đề'}>
        <Input value={g.title} maxLength={100} onChange={(e) => setG({ ...g, title: e.target.value })} />
      </Form.Item>
      <Form.Item label="Nội dung thư">
        <Input.TextArea value={g.body} maxLength={1000} rows={2} onChange={(e) => setG({ ...g, body: e.target.value })} />
      </Form.Item>
      <Space wrap style={{ marginBottom: 16 }}>
        {money('xu', 'Xu')}
        {money('xu_khoa', 'Xu khóa')}
        {money('luong', 'Lượng')}
      </Space>
      <Form.Item label="Vật phẩm, trang bị, đá (tối đa 20)" style={{ marginBottom: 8 }}>
        <GiftItemList value={g.items} onChange={(items) => setG({ ...g, items })} />
      </Form.Item>
      {noGift && <Alert type="error" showIcon title="Phải có ít nhất một món quà (tiền hay vật phẩm)" />}
    </>
  )
}

