import { useState } from 'react'
import { Alert, Form, Input, Modal } from 'antd'
import { useChangeEmail } from '@/hooks/useEmailVerifyQueries'
import { errorMessage } from '@/lib/apiError'
import type { AccountVerify } from '@/types/emailVerify'

/** Đổi Gmail của người chơi (gõ sai lúc đăng ký, mất hòm cũ). Người chơi không tự đổi được trong game. */
export function ChangeEmailModal({ account, onClose }: { account: AccountVerify; onClose: () => void }) {
  const [email, setEmail] = useState('')
  const change = useChangeEmail()
  const value = email.trim()
  const submit = () => value && change.mutate({ username: account.username, email: value }, { onSuccess: onClose })

  return (
    <Modal
      open
      title={`Đổi Gmail của ${account.username}`}
      okText="Đổi Gmail"
      cancelText="Huỷ"
      okButtonProps={{ disabled: !value }}
      confirmLoading={change.isPending}
      onOk={submit}
      onCancel={onClose}
    >
      <Form layout="vertical" onFinish={submit}>
        <Form.Item label="Gmail đang dùng">{account.email}</Form.Item>
        <Form.Item label="Gmail mới" extra="Đổi xong người chơi phải xác minh lại. Mã đã gửi tới Gmail cũ hết dùng.">
          <Input
            autoFocus
            placeholder="tenban@gmail.com"
            value={email}
            onChange={(e) => {
              setEmail(e.target.value)
              if (change.isError) change.reset()
            }}
          />
        </Form.Item>
      </Form>
      {change.error && <Alert type="error" showIcon title={errorMessage(change.error, 'Không đổi được')} />}
    </Modal>
  )
}
