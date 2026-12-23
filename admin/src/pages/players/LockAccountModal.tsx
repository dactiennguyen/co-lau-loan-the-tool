import { useState } from 'react'
import { App, Alert, DatePicker, Form, Input, Modal, Radio, Space, Typography } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { useLockAccount } from '@/hooks/usePlayerQueries'
import { errorMessage } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import { LIMITS } from '@/lib/constants'
import type { PlayerDetail } from '@/types'

const CHOICES = [
  { value: '1h', label: '1 giờ', ms: 3_600_000 },
  { value: '1d', label: '1 ngày', ms: 86_400_000 },
  { value: '7d', label: '7 ngày', ms: 7 * 86_400_000 },
  { value: 'forever', label: 'Vĩnh viễn', ms: null },
  { value: 'custom', label: 'Tự chọn', ms: null },
] as const

interface Values {
  period: (typeof CHOICES)[number]['value']
  until?: Dayjs
  reason: string
}

export function LockAccountModal({ open, player, onClose }: { open: boolean; player: PlayerDetail; onClose: () => void }) {
  const { message } = App.useApp()
  const [form] = Form.useForm<Values>()
  const lock = useLockAccount()
  const period = Form.useWatch('period', form)
  const until = Form.useWatch('until', form)
  const [now] = useState(() => Date.now())

  const untilMs = (v: Partial<Values>): number | null => {
    const c = CHOICES.find((x) => x.value === v.period)
    if (!c || c.value === 'forever') return null
    if (c.value === 'custom') return v.until ? v.until.valueOf() : NaN
    return Date.now() + (c.ms ?? 0)
  }
  const preview = untilMs({ period, until })

  async function onOk() {
    const v = await form.validateFields().catch(() => null)
    if (!v) return
    try {
      const r = await lock.mutateAsync({ username: player.account.username, untilMs: untilMs(v), reason: v.reason.trim() })
      message.success(`Đã khoá ${player.account.username}${r.kicked ? ' và đẩy ra khỏi game' : ''}`)
      form.resetFields()
      onClose()
    } catch (err) {
      message.error(errorMessage(err, 'Khoá thất bại'))
    }
  }

  return (
    <Modal
      open={open}
      title="Khoá tài khoản"
      okText="Khoá"
      okButtonProps={{ danger: true, loading: lock.isPending }}
      cancelText="Huỷ"
      onOk={onOk}
      onCancel={onClose}
      destroyOnHidden
    >
      <Space orientation="vertical" style={{ width: '100%' }}>
        <Typography.Text>
          Khoá <b>{player.account.username}</b> ({player.character.name})
          {preview === null ? ' vĩnh viễn' : Number.isFinite(preview) ? ` tới ${formatTime(preview)}` : ''}.
        </Typography.Text>
        {player.online && <Alert type="warning" showIcon title="Người chơi đang online sẽ bị đẩy ra với câu báo khoá." />}
        <Form form={form} layout="vertical" initialValues={{ period: '1d', reason: '' }} requiredMark={false} preserve={false}>
          <Form.Item name="period" label="Thời hạn">
            <Radio.Group optionType="button" options={CHOICES.map((c) => ({ value: c.value, label: c.label }))} />
          </Form.Item>
          {period === 'custom' && (
            <Form.Item
              name="until"
              label="Khoá tới"
              rules={[
                { required: true, message: 'Chọn thời điểm' },
                { validator: (_, v?: Dayjs) => (v && v.valueOf() > Date.now() ? Promise.resolve() : Promise.reject(new Error('Phải sau bây giờ'))) },
              ]}
            >
              <DatePicker showTime format="HH:mm DD/MM/YYYY" style={{ width: '100%' }} minDate={dayjs(now)} />
            </Form.Item>
          )}
          <Form.Item
            name="reason"
            label="Lý do (người chơi thấy khi đăng nhập)"
            rules={[
              { required: true, whitespace: true, message: 'Cần lý do khoá' },
              { max: LIMITS.reasonMax, message: `Tối đa ${LIMITS.reasonMax} ký tự` },
            ]}
          >
            <Input.TextArea rows={2} showCount maxLength={LIMITS.reasonMax} />
          </Form.Item>
        </Form>
      </Space>
    </Modal>
  )
}
