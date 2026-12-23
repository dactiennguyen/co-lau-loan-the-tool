import { DatePicker, Form, Space, Tag, Typography } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { dayOnly, endText, giftTimeBad, giftTimeState, startText, type GiftTimes } from '@/lib/giftTime'

const STATE = {
  upcoming: { color: 'blue', label: 'chưa bắt đầu' },
  running: { color: 'green', label: 'đang chạy' },
  ended: { color: 'red', label: 'hết hạn' },
} as const

/** Giờ đồng hồ đã chọn là giờ Việt Nam: ghi thẳng ra chuỗi, không đổi múi giờ. */
const write = (d: Dayjs | null) => (d ? d.format('YYYY-MM-DD HH:mm') : undefined)

/** Hai ô Bắt đầu, Kết thúc; trống là dùng được ngay, vĩnh viễn. */
export function GiftTimeFields({ value, onChange }: { value: GiftTimes; onChange: (t: { from?: string; until?: string }) => void }) {
  const bad = giftTimeBad(value)
  const from = value.from || undefined
  const until = value.until || undefined
  return (
    <Space wrap align="start">
      <Form.Item label="Bắt đầu (giờ Việt Nam)" help="Trống là dùng được ngay">
        <DatePicker
          showTime={{ format: 'HH:mm', defaultOpenValue: dayjs().startOf('day') }}
          format="HH:mm DD/MM/YYYY"
          placeholder="Dùng được ngay"
          value={from ? dayjs(from) : null}
          onChange={(d) => onChange({ from: write(d), until })}
          style={{ width: 200 }}
        />
      </Form.Item>
      <Form.Item
        label="Kết thúc (giờ Việt Nam)"
        validateStatus={bad ? 'error' : undefined}
        help={bad ? 'Kết thúc phải sau bắt đầu' : until && dayOnly(until) ? 'Dùng được hết ngày này' : 'Trống là vĩnh viễn'}
      >
        <DatePicker
          showTime={{ format: 'HH:mm', defaultOpenValue: dayjs().startOf('day').hour(23).minute(59) }}
          format="HH:mm DD/MM/YYYY"
          placeholder="Vĩnh viễn"
          // Mã cũ chỉ có ngày thì dùng được hết ngày đó.
          value={until ? dayjs(dayOnly(until) ? `${until} 23:59` : until) : null}
          onChange={(d) => onChange({ from, until: write(d) })}
          style={{ width: 200 }}
        />
      </Form.Item>
    </Space>
  )
}

/** Ô Thời gian của bảng: trạng thái, bắt đầu, kết thúc. `stopped`: lô đã ngừng nên không hiện trạng thái theo giờ. */
export function GiftTimeCell({ value, stopped = false }: { value: GiftTimes; stopped?: boolean }) {
  const state = STATE[giftTimeState(value, Date.now())]
  return (
    <Space orientation="vertical" size={0}>
      {!stopped && <Tag color={state.color}>{state.label}</Tag>}
      {value.from && (
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          từ {startText(value.from)}
        </Typography.Text>
      )}
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        {value.until ? (dayOnly(value.until) ? endText(value.until) : `đến ${endText(value.until)}`) : 'vĩnh viễn'}
      </Typography.Text>
    </Space>
  )
}
