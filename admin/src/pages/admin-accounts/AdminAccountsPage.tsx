import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Alert, App, Button, Card, Form, Input, Modal, Select, Space, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { CrownOutlined, KeyOutlined, LockOutlined, PlusOutlined, SafetyCertificateOutlined, UnlockOutlined } from '@ant-design/icons'
import { AdminAccountsService } from '@/services/adminAccounts.service'
import { errorMessage } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import { GROUPS, permName } from '@/lib/perms'
import { ME_KEY } from '@/hooks/usePerms'
import { PermissionsDrawer, ROLES_KEY } from './PermissionsDrawer'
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
  roles,
  note,
  open,
  onClose,
  onSubmit,
}: {
  title: string
  okText: string
  withName?: boolean
  /** Ô chọn loại tài khoản (tạo tài khoản). */
  roles?: { value: string; label: string }[]
  note?: string
  open: boolean
  onClose: () => void
  onSubmit: (v: { username: string; password: string; role: string }) => Promise<void>
}) {
  const [form] = Form.useForm<{ username: string; password: string; again: string; role: string }>()
  const [busy, setBusy] = useState(false)
  async function submit() {
    const v = await form.validateFields().catch(() => null)
    if (!v) return
    setBusy(true)
    try {
      await onSubmit({ username: (v.username ?? '').trim().toLowerCase(), password: v.password, role: v.role ?? 'admin' })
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
      <Form form={form} layout="vertical" requiredMark={false} initialValues={{ role: 'admin' }}>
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
        {roles && (
          <Form.Item name="role" label="Loại tài khoản" extra="Admin thường: tích từng quyền sau khi tạo (nút Quyền)">
            <Select options={roles} />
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
  const [editing, setEditing] = useState<AdminAccountRow | null>(null)
  const catalog = useQuery({ queryKey: ROLES_KEY, queryFn: AdminAccountsService.roles, staleTime: Infinity })
  const roleOptions = (catalog.data?.roles ?? []).map((r) => ({ value: r.id, label: r.name }))
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: KEY })
    void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    // Quyền của chính mình có thể vừa đổi: menu, nút theo ngay.
    void queryClient.invalidateQueries({ queryKey: ME_KEY })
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
      title: 'Loại',
      key: 'role',
      width: 150,
      render: (_, r) =>
        r.role === 'super' ? (
          <Tag color="gold" icon={<CrownOutlined />}>
            {r.roleName}
          </Tag>
        ) : (
          <Tag>{r.roleName}</Tag>
        ),
    },
    {
      title: 'Quyền',
      key: 'perms',
      render: (_, r) => <PermSummary row={r} />,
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
      width: 300,
      fixed: 'right',
      render: (_, r) => (
        <Space size={6}>
          <Button size="small" icon={<SafetyCertificateOutlined />} onClick={() => setEditing(r)}>
            Quyền
          </Button>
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
          Super admin có mọi quyền và là người duy nhất tạo, khoá, đổi quyền tài khoản admin. Admin thường chỉ có các quyền được
          tích (nút Quyền). Server kiểm quyền ở mọi lệnh; luôn phải còn một Super admin đang mở. Không xoá tài khoản để
          giữ tên trong lịch sử thao tác; thôi dùng thì khoá. Đang mở {open}/{rows.length} tài khoản.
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
        roles={roleOptions}
        note="Admin thường mới tạo chỉ xem được mọi trang; tích thêm quyền Sửa ở nút Quyền. Gửi mật khẩu cho người dùng qua kênh riêng."
        open={creating}
        onClose={() => setCreating(false)}
        onSubmit={async (v) => {
          const r = await AdminAccountsService.create(v.username, v.password, v.role)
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
      <PermissionsDrawer account={editing} onClose={() => setEditing(null)} onSaved={refresh} />
    </Card>
  )
}

/** Tóm tắt quyền của một dòng: "Sửa: Lệnh, Thế giới · Xem: … · Tặng đồ/tiền". */
function PermSummary({ row }: { row: AdminAccountRow }) {
  if (row.role === 'super') return <Typography.Text type="secondary">Mọi quyền</Typography.Text>
  const have = new Set(row.perms)
  const edit = GROUPS.filter((g) => g.edit && have.has(g.edit))
  const view = GROUPS.filter((g) => have.has(g.view) && !(g.edit && have.has(g.edit)))
  if (!edit.length && !view.length && !have.has('gift')) return <Tag color="red">Không có quyền nào</Tag>
  return (
    <Tooltip title={<div style={{ whiteSpace: 'pre-line' }}>{row.perms.map(permName).join('\n')}</div>}>
      <Space size={4} wrap style={{ cursor: 'help', maxWidth: 420 }}>
        {edit.length > 0 && (
          <Typography.Text style={{ fontSize: 12.5 }}>
            <b>Sửa:</b> {edit.map((g) => g.name).join(', ')}
          </Typography.Text>
        )}
        {view.length > 0 && (
          <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
            {edit.length > 0 ? '· ' : ''}
            {view.length === GROUPS.length ? 'Xem mọi nhóm' : `Xem: ${view.map((g) => g.name).join(', ')}`}
          </Typography.Text>
        )}
        {have.has('gift') && <Tag color="gold">Tặng đồ/tiền</Tag>}
      </Space>
    </Tooltip>
  )
}
