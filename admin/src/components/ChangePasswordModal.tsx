import { App, Form, Input, Modal } from 'antd'
import { AdminAuthService } from '@/services/adminAuth.service'
import { errorMessage } from '@/lib/apiError'

const MIN = 12

/** Đổi mật khẩu của mình (cần mật khẩu đang dùng); xong thì các phiên khác của tài khoản bị huỷ. */
export function ChangePasswordModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { message } = App.useApp()
  const [form] = Form.useForm<{ current: string; next: string; again: string }>()

  async function submit() {
    const v = await form.validateFields().catch(() => null)
    if (!v) return
    try {
      const r = await AdminAuthService.changePassword(v.current, v.next)
      message.success(
        r.closedSessions ? `Đã đổi mật khẩu, đăng xuất ${r.closedSessions} phiên khác` : 'Đã đổi mật khẩu',
      )
      form.resetFields()
      onClose()
    } catch (err) {
      form.setFields([{ name: 'current', errors: [errorMessage(err, 'Không đổi được mật khẩu')] }])
    }
  }

  return (
    <Modal
      title="Đổi mật khẩu"
      open={open}
      okText="Đổi mật khẩu"
      cancelText="Thôi"
      onOk={submit}
      onCancel={() => {
        form.resetFields()
        onClose()
      }}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" requiredMark={false}>
        <Form.Item name="current" label="Mật khẩu đang dùng" rules={[{ required: true, message: 'Nhập mật khẩu đang dùng' }]}>
          <Input.Password autoComplete="current-password" />
        </Form.Item>
        <Form.Item
          name="next"
          label="Mật khẩu mới"
          extra={`Ít nhất ${MIN} ký tự. Các phiên đăng nhập khác của bạn sẽ bị đăng xuất.`}
          rules={[
            { required: true, message: 'Nhập mật khẩu mới' },
            { min: MIN, message: `Ít nhất ${MIN} ký tự` },
            { max: 128, message: 'Tối đa 128 ký tự' },
          ]}
        >
          <Input.Password autoComplete="new-password" />
        </Form.Item>
        <Form.Item
          name="again"
          label="Nhập lại mật khẩu mới"
          dependencies={['next']}
          rules={[
            { required: true, message: 'Nhập lại mật khẩu mới' },
            ({ getFieldValue }) => ({
              validator: (_, v) =>
                !v || v === getFieldValue('next') ? Promise.resolve() : Promise.reject(new Error('Hai lần nhập không khớp')),
            }),
          ]}
        >
          <Input.Password autoComplete="new-password" />
        </Form.Item>
      </Form>
    </Modal>
  )
}
