import { useState } from 'react'
import { App, Button, Space, Tag, Typography } from 'antd'
import { CheckCircleOutlined, ClockCircleOutlined } from '@ant-design/icons'
import { ChangeEmailModal } from '@/components/ChangeEmailModal'
import { Guarded } from '@/components/Guarded'
import { useMarkVerified } from '@/hooks/useEmailVerifyQueries'
import { formatTime } from '@/lib/format'
import type { AccountVerify } from '@/types/emailVerify'

/** Gmail đầy đủ (chép được), đã hay chưa xác minh, nút đổi Gmail và đánh dấu tay. Dùng ở trang người chơi và trang Xác minh Gmail. */
export function AccountVerifyCell({ account }: { account: AccountVerify }) {
  const { modal } = App.useApp()
  const mark = useMarkVerified()
  const [changing, setChanging] = useState(false)
  const at = account.emailVerifiedAt

  const confirm = () =>
    modal.confirm({
      title: at ? 'Bỏ xác minh Gmail?' : 'Đánh dấu đã xác minh Gmail?',
      content: at
        ? `${account.username} sẽ bị hỏi xác minh lại ở lần đăng nhập sau (khi đang bật).`
        : `${account.username} (${account.email}) vào game không cần nhập mã. Chỉ làm khi bạn chắc đây là chủ tài khoản.`,
      okText: at ? 'Bỏ xác minh' : 'Đã xác minh',
      okButtonProps: { danger: !!at },
      cancelText: 'Huỷ',
      onOk: () => mark.mutateAsync({ username: account.username, verified: !at }).catch(() => undefined),
    })

  return (
    <Space size={8} wrap>
      <Typography.Text copyable={{ tooltips: ['Sao chép Gmail', 'Đã sao chép'] }}>{account.email}</Typography.Text>
      {at ? (
        <Tag color="success" icon={<CheckCircleOutlined />}>
          Đã xác minh {formatTime(at)}
        </Tag>
      ) : (
        <Tag color="warning" icon={<ClockCircleOutlined />}>
          Chưa xác minh
        </Tag>
      )}
      <Guarded need="commands.edit">
        <Button size="small" onClick={() => setChanging(true)}>
          Đổi Gmail
        </Button>
      </Guarded>
      <Guarded need="commands.edit">
        <Button size="small" danger={!!at} loading={mark.isPending} onClick={confirm}>
          {at ? 'Bỏ xác minh' : 'Đánh dấu đã xác minh'}
        </Button>
      </Guarded>
      {changing && <ChangeEmailModal account={account} onClose={() => setChanging(false)} />}
    </Space>
  )
}
