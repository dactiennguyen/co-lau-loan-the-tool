import { useEffect, useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, App, Button, Checkbox, Drawer, Radio, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { CrownOutlined, SaveOutlined, UserOutlined } from '@ant-design/icons'
import { AdminAccountsService } from '@/services/adminAccounts.service'
import { errorMessage } from '@/lib/apiError'
import { VIEWS, normalize } from '@/lib/perms'
import type { AdminAccountRow, RolesCatalog } from '@/types'

export const ROLES_KEY = ['admin-accounts', 'roles']

/** Một hàng của lưới: nhóm (Xem, Sửa) hay quyền riêng (một ô). */
interface Row {
  key: string
  name: string
  description?: string
  view: string
  edit: string | null
  special?: boolean
}

/**
 * Quyền của một tài khoản: chọn Super admin (mọi quyền, lưới khoá) hay Admin thường (tích từng ô Xem / Sửa và Tặng
 * đồ/tiền). Tích Sửa thì tích luôn Xem, bỏ Xem thì bỏ luôn Sửa (như server chuẩn hoá). Lưu:
 * `PUT /admin-accounts/{id}/permissions`.
 */
export function PermissionsDrawer({
  account,
  onClose,
  onSaved,
}: {
  account: AdminAccountRow | null
  onClose: () => void
  onSaved: (row: AdminAccountRow) => void
}) {
  const { message } = App.useApp()
  const catalog = useQuery({ queryKey: ROLES_KEY, queryFn: AdminAccountsService.roles, staleTime: Infinity })
  const [role, setRole] = useState('admin')
  const [perms, setPerms] = useState<string[]>([])
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (!account) return
    setRole(account.role)
    // Super admin hạ xuống Admin thường: bắt đầu từ Xem mọi nhóm.
    setPerms(account.role === 'super' ? VIEWS : account.perms)
  }, [account])

  const isSuper = role === 'super'
  const have = useMemo(() => new Set(perms), [perms])
  const saved = useMemo(() => new Set(account?.role === 'admin' ? account.perms : []), [account])
  const dirty =
    account != null &&
    (role !== account.role || (!isSuper && (perms.length !== saved.size || perms.some((p) => !saved.has(p)))))
  const rows: Row[] = useMemo(() => rowsOf(catalog.data), [catalog.data])
  const roleDef = catalog.data?.roles.find((r) => r.id === role)

  function toggle(p: string, on: boolean, group: Row) {
    if (on) setPerms(normalize([...perms, p]))
    // Bỏ Xem của một nhóm thì bỏ luôn Sửa của nhóm đó.
    else setPerms(normalize(perms.filter((x) => x !== p), p === group.view ? [p] : []))
  }

  async function save() {
    if (!account) return
    setBusy(true)
    try {
      const row = await AdminAccountsService.setPermissions(account.id, role, isSuper ? null : perms)
      message.success(`Đã lưu quyền của ${row.username}`)
      onSaved(row)
      onClose()
    } catch (err) {
      message.error(errorMessage(err, 'Không lưu được quyền'))
    } finally {
      setBusy(false)
    }
  }

  const cell = (p: string | null, group: Row) => {
    if (!p) return <Typography.Text type="secondary">—</Typography.Text>
    return (
      <Checkbox
        checked={isSuper || have.has(p)}
        disabled={isSuper}
        aria-label={`${group.name}${group.special ? '' : p === group.edit ? ' (Sửa)' : ' (Xem)'}`}
        onChange={(e) => toggle(p, e.target.checked, group)}
      />
    )
  }

  const columns: TableColumnsType<Row> = [
    {
      title: 'Nhóm',
      key: 'name',
      render: (_, r) => (
        <Space orientation="vertical" size={0}>
          <Typography.Text strong={r.special}>{r.name}</Typography.Text>
          {r.description && (
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {r.description}
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: 'Xem',
      key: 'view',
      width: 90,
      align: 'center',
      onCell: (r) => ({ colSpan: r.special ? 2 : 1 }),
      render: (_, r) => cell(r.view, r),
    },
    {
      title: 'Sửa',
      key: 'edit',
      width: 90,
      align: 'center',
      onCell: (r) => ({ colSpan: r.special ? 0 : 1 }),
      render: (_, r) => cell(r.edit, r),
    },
  ]

  const demotingSelf = account?.me && account.role === 'super' && !isSuper
  const promoting = account && account.role !== 'super' && isSuper

  return (
    <Drawer
      title={`Quyền của ${account?.username ?? ''}`}
      size={600}
      open={account != null}
      onClose={onClose}
      extra={
        <Space>
          {dirty && <Tag color="gold">chưa lưu</Tag>}
          <Button type="primary" icon={<SaveOutlined />} loading={busy} disabled={!catalog.data || !dirty} onClick={save}>
            Lưu
          </Button>
        </Space>
      }
    >
      <Space orientation="vertical" size={14} style={{ width: '100%' }}>
        {catalog.error && <Alert type="error" showIcon title={errorMessage(catalog.error, 'Không đọc được danh sách quyền')} />}
        <Space orientation="vertical" size={6}>
          <Typography.Text strong>Loại tài khoản</Typography.Text>
          <Radio.Group
            value={role}
            optionType="button"
            buttonStyle="solid"
            aria-label="Loại tài khoản"
            onChange={(e) => setRole(e.target.value as string)}
            options={[
              {
                value: 'super',
                label: (
                  <Space size={6}>
                    <CrownOutlined />
                    Super admin
                  </Space>
                ),
              },
              {
                value: 'admin',
                label: (
                  <Space size={6}>
                    <UserOutlined />
                    Admin thường
                  </Space>
                ),
              },
            ]}
          />
          {roleDef && (
            <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
              {roleDef.description}.
            </Typography.Text>
          )}
        </Space>
        {!isSuper && (
          <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
            Tích Sửa thì có luôn Xem; — là nhóm chỉ có Xem. Tạo, khoá, đổi quyền tài khoản admin chỉ Super admin làm được.
          </Typography.Text>
        )}
        <Table
          rowKey="key"
          size="small"
          pagination={false}
          loading={catalog.isLoading}
          columns={columns}
          dataSource={rows}
        />
        {demotingSelf && (
          <Alert
            type="warning"
            showIcon
            title="Bạn sẽ không còn là Super admin"
            description="Lưu xong thì không mở được màn Tài khoản quản trị nữa. Server từ chối nếu không còn Super admin nào khác đang mở."
          />
        )}
        {promoting && (
          <Alert
            type="warning"
            showIcon
            title={`${account?.username} sẽ có mọi quyền`}
            description="Kể cả Tặng đồ/tiền và tạo, khoá, đổi quyền mọi tài khoản admin (cả của bạn)."
          />
        )}
        {!isSuper && have.has('gift') && !saved.has('gift') && (
          <Alert
            type="info"
            showIcon
            title="Tặng đồ/tiền: tài khoản này gửi được thư có đồ, tiền, thêm đồ, sửa tiền, hoàn đồ và tạo lô mã quà tặng"
          />
        )}
      </Space>
    </Drawer>
  )
}

function rowsOf(c: RolesCatalog | undefined): Row[] {
  if (!c) return []
  return [
    ...c.groups.map((g) => ({ key: g.id, name: g.name, view: g.view, edit: g.edit })),
    ...c.special.map((s) => ({ key: s.id, name: s.name, description: s.description, view: s.id, edit: null, special: true })),
  ]
}
