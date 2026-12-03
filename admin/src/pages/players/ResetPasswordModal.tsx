import { useState } from 'react'
import { App, Alert, Button, Form, Input, Modal, Radio, Space, Typography } from 'antd'
import { useResetPassword } from '@/hooks/usePlayerQueries'
import { ApiError, errorMessage } from '@/lib/apiError'
import type { PlayerDetail, ResetPasswordResult } from '@/types'
import { BRAND } from '@/theme'

const MIN = 6
const MAX = 50

interface Values {
  mode: 'random' | 'manual'
  password?: string
}

/**
 * Đặt lại mật khẩu tài khoản người chơi. Mật khẩu (nhập tay hay server tạo) chỉ nằm trong state của modal, không ghi
 * console, không vào localStorage, và mất khi đóng modal.
 */
export function ResetPasswordModal({ open, player, onClose }: { open: boolean; player: PlayerDetail; onClose: () => void }) {
  const { message } = App.useApp()
  const [form] = Form.useForm<Values>()
  const reset = useResetPassword()
  const mode = Form.useWatch('mode', form)
  const [result, setResult] = useState<ResetPasswordResult | null>(null)
  const user = player.account.username

  function close() {
    // Khi đang hiện mật khẩu thì Form đã gỡ (đã xoá giá trị trước khi chuyển màn).
    if (!result) form.resetFields()
    setResult(null)
    reset.reset()
    onClose()
  }

  async function onOk() {
    const v = await form.validateFields().catch(() => null)
    if (!v) return
    const password = v.mode === 'manual' ? (v.password ?? '') : null
    try {
      const r = await reset.mutateAsync({ username: user, password })
      if (r.password) {
        form.resetFields()
        setResult(r)
        return
      }
      message.success(`Đã đặt mật khẩu mới cho ${r.username}${r.kicked ? ' và đẩy ra khỏi game' : ''}`)
      close()
    } catch (err) {
      const text = errorMessage(err, 'Đặt lại mật khẩu thất bại')
      if (password !== null && err instanceof ApiError && err.status === 400) {
        form.setFields([{ name: 'password', errors: [text] }])
      } else {
        message.error(err instanceof ApiError && err.status === 404 ? `Không có tài khoản ${user}` : text)
      }
    }
  }

  if (result?.password) {
    return (
      <Modal
        open={open}
        title="Mật khẩu mới"
        mask={{ closable: false }}
        onCancel={close}
        footer={
          <Button type="primary" onClick={close}>
            Đã gửi, đóng
          </Button>
        }
        destroyOnHidden
      >
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <Typography.Text>
            Đã đặt lại mật khẩu cho <b>{result.username}</b> ({player.character.name}).
          </Typography.Text>
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              padding: '14px 12px',
              background: BRAND.surfaceAlt,
              border: `1px solid ${BRAND.border}`,
              borderRadius: 6,
            }}
          >
            <Typography.Text
              className="num"
              copyable={{ text: result.password, tooltips: ['Sao chép', 'Đã sao chép'] }}
              style={{ fontSize: 20, letterSpacing: '0.06em', color: BRAND.primaryHover }}
            >
              {result.password}
            </Typography.Text>
          </div>
          <Alert type="warning" showIcon title="Mật khẩu chỉ hiện một lần, hãy gửi cho người chơi." />
          {result.kicked && <Alert type="info" showIcon title="Người chơi đang online đã bị đẩy ra khỏi game." />}
        </Space>
      </Modal>
    )
  }

  return (
    <Modal
      open={open}
      title="Đặt lại mật khẩu"
      okText="Đặt lại mật khẩu"
      okButtonProps={{ danger: true, loading: reset.isPending }}
      cancelText="Huỷ"
      onOk={onOk}
      onCancel={close}
      destroyOnHidden
    >
      <Space orientation="vertical" style={{ width: '100%' }}>
        <Typography.Text>
          Đặt mật khẩu mới cho tài khoản <b>{user}</b> ({player.character.name}).
        </Typography.Text>
        <Alert
          type="warning"
          showIcon
          title="Các phiên đang chơi của tài khoản sẽ kết thúc và mật khẩu cũ không dùng được nữa."
        />
        <Form form={form} layout="vertical" initialValues={{ mode: 'random' }} requiredMark={false} autoComplete="off">
          <Form.Item name="mode" label="Mật khẩu mới">
            <Radio.Group
              optionType="button"
              options={[
                { value: 'random', label: 'Tạo mật khẩu ngẫu nhiên' },
                { value: 'manual', label: 'Tự nhập mật khẩu' },
              ]}
            />
          </Form.Item>
          {mode === 'manual' ? (
            <Form.Item
              name="password"
              label="Mật khẩu"
              rules={[
                { required: true, message: 'Nhập mật khẩu mới' },
                { min: MIN, max: MAX, message: `Mật khẩu từ ${MIN} đến ${MAX} ký tự` },
                {
                  validator: (_, v?: string) =>
                    !v || v.trim() === v
                      ? Promise.resolve()
                      : Promise.reject(new Error('Không để khoảng trắng ở đầu hay cuối mật khẩu')),
                },
              ]}
            >
              <Input.Password autoComplete="new-password" maxLength={MAX} showCount />
            </Form.Item>
          ) : (
            <Typography.Text type="secondary">
              Server tạo mật khẩu 10 ký tự và hiện ở đây một lần để bạn gửi cho người chơi.
            </Typography.Text>
          )}
        </Form>
      </Space>
    </Modal>
  )
}
