import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Alert, Space, Table, Tabs, Tag, Typography } from 'antd'
import { ItemNameCell, OnlineTag } from '@/components/GameCells'
import { AdminWorldService } from '@/services/adminWorld.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import type { Item, MailRow } from '@/types'

/** Bạn của nhân vật (kết bạn một chiều như game gốc). */
export function FriendsTab({ id }: { id: number }) {
  const q = useQuery({ queryKey: ['admin-friends', id], queryFn: () => AdminWorldService.friends(id) })
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Typography.Text type="secondary">Kết bạn một chiều: người trong danh sách này chưa chắc có nhân vật này trong danh sách của họ.</Typography.Text>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được danh sách bạn')} />}
      <Table
        rowKey="id"
        size="small"
        loading={q.isLoading}
        dataSource={q.data ?? []}
        pagination={false}
        locale={{ emptyText: 'Chưa kết bạn với ai' }}
        columns={[
          { title: 'Nhân vật', dataIndex: 'name', render: (v: string, r) => <Link to={`/players/${r.id}`}>{v}</Link> },
          { title: 'Cấp', dataIndex: 'level', width: 80, align: 'right' },
          { title: '', key: 'on', width: 120, render: (_, r) => <OnlineTag online={r.online} /> },
        ]}
      />
    </Space>
  )
}

function Gifts({ xu = 0, xuKhoa = 0, luong = 0, items }: { xu?: number; xuKhoa?: number; luong?: number; items: Item[] }) {
  const money = [xu ? `${formatCount(xu)} Xu` : '', xuKhoa ? `${formatCount(xuKhoa)} Xu khóa` : '', luong ? `${formatCount(luong)} Lượng` : ''].filter(Boolean)
  if (!money.length && !items.length) return <Typography.Text type="secondary">—</Typography.Text>
  return (
    <Space orientation="vertical" size={2}>
      {money.length > 0 && <span>{money.join(', ')}</span>}
      {items.map((it) => (
        <ItemNameCell key={it.slot} it={it} />
      ))}
    </Space>
  )
}

function mailState(m: MailRow, now: number) {
  const gift = m.xu || m.xuKhoa || m.luong || m.items.length
  if (m.expiresAt != null && now >= m.expiresAt) return <Tag>hết hạn</Tag>
  if (gift && m.claimed) return <Tag color="green">đã nhận quà</Tag>
  if (gift) return <Tag color="gold">chưa nhận quà</Tag>
  return m.read ? <Tag>đã đọc</Tag> : <Tag color="blue">chưa đọc</Tag>
}

/** Hòm thư và Thư đã gửi (tối đa 50 thư mỗi bên, mới trước). */
export function MailsTab({ id }: { id: number }) {
  const q = useQuery({ queryKey: ['admin-player-mails', id], queryFn: () => AdminWorldService.mails(id) })
  const now = Date.now()
  const body = (v: string) => (
    <Typography.Paragraph type="secondary" ellipsis={{ rows: 2, expandable: true, symbol: 'xem thêm' }} style={{ margin: 0, maxWidth: 360 }}>
      {v || '—'}
    </Typography.Paragraph>
  )
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được thư')} />}
      <Tabs
        size="small"
        items={[
          {
            key: 'inbox',
            label: `Hòm thư (${q.data?.inbox.length ?? 0})`,
            children: (
              <Table
                rowKey="id"
                size="small"
                loading={q.isLoading}
                dataSource={q.data?.inbox ?? []}
                pagination={false}
                scroll={{ x: 'max-content' }}
                locale={{ emptyText: 'Hòm thư trống' }}
                columns={[
                  { title: 'Lúc gửi', dataIndex: 'sentAt', width: 160, render: (v: number) => formatTime(v) },
                  { title: 'Người gửi', dataIndex: 'sender', width: 140 },
                  { title: 'Tiêu đề', dataIndex: 'title', render: (v: string) => <Typography.Text strong>{v}</Typography.Text> },
                  { title: 'Nội dung', dataIndex: 'body', render: body },
                  { title: 'Quà', key: 'gift', render: (_, m) => <Gifts xu={m.xu} xuKhoa={m.xuKhoa} luong={m.luong} items={m.items} /> },
                  { title: 'Trạng thái', key: 'state', width: 130, render: (_, m) => mailState(m, now) },
                ]}
              />
            ),
          },
          {
            key: 'sent',
            label: `Thư đã gửi (${q.data?.sent.length ?? 0})`,
            children: (
              <Table
                rowKey="id"
                size="small"
                loading={q.isLoading}
                dataSource={q.data?.sent ?? []}
                pagination={false}
                scroll={{ x: 'max-content' }}
                locale={{ emptyText: 'Chưa gửi thư nào' }}
                columns={[
                  { title: 'Lúc gửi', dataIndex: 'sentAt', width: 160, render: (v: number) => formatTime(v) },
                  { title: 'Gửi cho', dataIndex: 'to', width: 140 },
                  { title: 'Tiêu đề', dataIndex: 'title', render: (v: string) => <Typography.Text strong>{v}</Typography.Text> },
                  { title: 'Nội dung', dataIndex: 'body', render: body },
                  { title: 'Món gửi kèm', key: 'gift', render: (_, m) => <Gifts items={m.items} /> },
                  {
                    title: 'Người nhận',
                    dataIndex: 'claimed',
                    width: 130,
                    render: (v: boolean, m) => (m.items.length === 0 ? '—' : v ? <Tag color="green">đã nhận</Tag> : <Tag color="gold">chưa nhận</Tag>),
                  },
                ]}
              />
            ),
          },
        ]}
      />
    </Space>
  )
}
