import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Alert, App, Button, Card, Form, Input, Modal, Space, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { KeyOutlined, LockOutlined, PlusOutlined, UnlockOutlined } from '@ant-design/icons'
import { AdminAccountsService } from '@/services/adminAccounts.service'
import { errorMessage } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import type { AdminAccountRow } from '@/types'

const KEY = ['admin-accounts']
const MIN = 12
const NAME_RULE = /^[a-z0-9_.-]{3,32}$/

const passwordRules = [
  { required: true, message: 'Nhập mật khẩu' },
  { min: MIN, message: `Ít nhất ${MIN} ký tự` },
  { max: 128, message: 'Tối đa 128 ký tự' },
]

/** Form một mật khẩu (tạo tài khoản, đặt lại mật khẩu). */
function PasswordModal({
  title,
  okText,
  withName,
  note,
  open,
  onClose,
  onSubmit,
}: {
  title: string
  okText: string
  withName?: boolean
  note?: string
  open: boolean
  onClose: () => void
  onSubmit: (v: { username: string; password: string }) => Promise<void>
}) {
  const [form] = Form.useForm<{ username: string; password: string; again: string }>()
  const [busy, setBusy] = useState(false)
  async function submit() {
    const v = await form.validateFields().catch(() => null)
    if (!v) return
    setBusy(true)
    try {
      await onSubmit({ username: (v.username ?? '').trim().toLowerCase(), password: v.password })
      form.resetFields()
      onClose()
    } catch (err) {
      form.setFields([{ name: withName ? 'username' : 'password', errors: [errorMessage(err, 'Không lưu được')] }])
    } finally {
      setBusy(false)
    }
  }
  return (
    <Modal
      title={title}
      open={open}
      okText={okText}
      cancelText="Thôi"
      confirmLoading={busy}
      onOk={submit}
      onCancel={() => {
        form.resetFields()
        onClose()
      }}
      destroyOnHidden
    >
      {note && <Alert type="info" showIcon title={note} style={{ marginBottom: 16 }} />}
      <Form form={form} layout="vertical" requiredMark={false}>
        {withName && (
          <Form.Item
            name="username"
            label="Tên đăng nhập"
            extra="3–32 ký tự: chữ thường không dấu, số, _ . -"
            rules={[
              { required: true, message: 'Nhập tên đăng nhập' },
              {
                validator: (_, v: string) =>
                  !v || NAME_RULE.test(v.trim().toLowerCase())
                    ? Promise.resolve()
                    : Promise.reject(new Error('Chỉ chữ thường không dấu, số, _ . - (3–32 ký tự)')),
              },
            ]}
          >
            <Input autoComplete="off" autoCapitalize="none" spellCheck={false} />
          </Form.Item>
        )}
        <Form.Item name="password" label="Mật khẩu" extra={`Ít nhất ${MIN} ký tự`} rules={passwordRules}>
          <Input.Password autoComplete="new-password" />
        </Form.Item>
        <Form.Item
          name="again"
          label="Nhập lại mật khẩu"
          dependencies={['password']}
          rules={[
            { required: true, message: 'Nhập lại mật khẩu' },
            ({ getFieldValue }) => ({
              validator: (_, v) =>
                !v || v === getFieldValue('password') ? Promise.resolve() : Promise.reject(new Error('Hai lần nhập không khớp')),
            }),
          ]}
        >
          <Input.Password autoComplete="new-password" />
        </Form.Item>
      </Form>
    </Modal>
  )
}

export function AdminAccountsPage() {
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const q = useQuery({ queryKey: KEY, queryFn: AdminAccountsService.list })
  const [creating, setCreating] = useState(false)
  const [resetting, setResetting] = useState<AdminAccountRow | null>(null)
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: KEY })
    void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
  }
  const lock = useMutation({
    mutationFn: ({ id, locked }: { id: number; locked: boolean }) => AdminAccountsService.setLocked(id, locked),
    onSettled: refresh,
  })
  const rows = q.data ?? []
  const open = rows.filter((r) => !r.locked).length

  function confirmLock(r: AdminAccountRow) {
    const locking = !r.locked
    modal.confirm({
      title: locking ? `Khoá tài khoản ${r.username}?` : `Mở khoá ${r.username}?`,
      content: locking
        ? `${r.username} không đăng nhập được nữa; ${r.sessions ? `${r.sessions} phiên đang mở bị đăng xuất ngay` : 'hiện không có phiên nào đang mở'}. Tên vẫn giữ trong lịch sử thao tác.`
        : `${r.username} đăng nhập lại được bằng mật khẩu cũ.`,
      okText: locking ? 'Khoá' : 'Mở khoá',
      okButtonProps: { danger: locking },
      cancelText: 'Thôi',
      onOk: async () => {
        try {
          await lock.mutateAsync({ id: r.id, locked: locking })
          message.success(locking ? `Đã khoá ${r.username}` : `Đã mở khoá ${r.username}`)
        } catch (err) {
          message.error(errorMessage(err, 'Không đổi được'))
        }
      },
    })
  }

  const columns: TableColumnsType<AdminAccountRow> = [
    {
      title: 'Tên đăng nhập',
      dataIndex: 'username',
      render: (v: string, r) => (
        <Space size={6}>
          <Typography.Text strong className="num">
            {v}
          </Typography.Text>
          {r.me && <Tag color="green">bạn</Tag>}
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      key: 'state',
      width: 130,
      render: (_, r) => (r.locked ? <Tag color="red">Đã khoá</Tag> : <Tag color="green">Đang mở</Tag>),
    },
    {
      title: 'Phiên đang mở',
      dataIndex: 'sessions',
      width: 130,
      align: 'right',
      render: (v: number) => <span className="num">{v}</span>,
    },
    { title: 'Đăng nhập lần cuối', dataIndex: 'lastLoginAt', width: 170, render: (v: number | null) => (v ? formatTime(v) : 'chưa') },
    { title: 'Đổi mật khẩu', dataIndex: 'passwordChangedAt', width: 160, render: formatTime },
    { title: 'Tạo lúc', dataIndex: 'createdAt', width: 160, render: formatTime },
    {
      title: '',
      key: 'act',
      width: 230,
      render: (_, r) => (
        <Space size={6}>
          <Tooltip title={r.me ? 'Mật khẩu của bạn đổi ở menu góc trên (cần mật khẩu cũ)' : ''}>
            <Button size="small" icon={<KeyOutlined />} disabled={r.me} onClick={() => setResetting(r)}>
              Đặt lại mật khẩu
            </Button>
          </Tooltip>
          <Tooltip title={r.me && !r.locked ? 'Không khoá được chính mình' : ''}>
            <Button
              size="small"
              danger={!r.locked}
              icon={r.locked ? <UnlockOutlined /> : <LockOutlined />}
              disabled={r.me && !r.locked}
              onClick={() => confirmLock(r)}
            >
              {r.locked ? 'Mở' : 'Khoá'}
            </Button>
          </Tooltip>
        </Space>
      ),
    },
  ]

  return (
    <Card
      title="Tài khoản quản trị"
      extra={
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
          Tạo tài khoản
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Mọi tài khoản đều toàn quyền (không chia vai trò). Không xoá tài khoản để giữ tên trong lịch sử thao tác; thôi
          dùng thì khoá. Đang mở {open}/{rows.length} tài khoản.
        </Typography.Paragraph>
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được danh sách tài khoản')} />}
        <Table
          rowKey="id"
          size="small"
          columns={columns}
          dataSource={rows}
          loading={q.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
        />
      </Space>
      <PasswordModal
        title="Tạo tài khoản quản trị"
        okText="Tạo"
        withName
        note="Tài khoản mới toàn quyền như mọi tài khoản khác. Gửi mật khẩu cho người dùng qua kênh riêng."
        open={creating}
        onClose={() => setCreating(false)}
        onSubmit={async (v) => {
          const r = await AdminAccountsService.create(v.username, v.password)
          message.success(`Đã tạo ${r.username}`)
          refresh()
        }}
      />
      <PasswordModal
        title={`Đặt lại mật khẩu cho ${resetting?.username ?? ''}`}
        okText="Đặt lại"
        note={
          resetting?.sessions
            ? `${resetting.sessions} phiên đang mở của ${resetting.username} sẽ bị đăng xuất.`
            : 'Người đó đăng nhập lại bằng mật khẩu mới.'
        }
        open={resetting != null}
        onClose={() => setResetting(null)}
        onSubmit={async (v) => {
          if (!resetting) return
          await AdminAccountsService.resetPassword(resetting.id, v.password)
          message.success(`Đã đặt lại mật khẩu cho ${resetting.username}`)
          refresh()
        }}
      />
    </Card>
  )
}
