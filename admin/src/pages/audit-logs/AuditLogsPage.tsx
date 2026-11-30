import { useInfiniteQuery } from '@tanstack/react-query'
import { Button, Card, Col, Row, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { AdminAuditService } from '@/services/adminAudit.service'
import { JsonBlock } from '@/components/GameCells'
import { formatTime } from '@/lib/format'
import type { AuditRow } from '@/types'

const PAGE = 50

const ACTION: Record<string, string> = {
  'admin.login': 'Đăng nhập',
  'mail.send': 'Gửi thư',
  'player.kick': 'Đẩy ra',
  'player.edit': 'Sửa nhân vật',
  'account.lock': 'Khoá tài khoản',
  'account.unlock': 'Mở khoá',
  'server.announce': 'Thông báo',
  'market.remove': 'Gỡ tin Chợ trời',
  'boss.start': 'Gọi boss',
  'events.set': 'Đổi sự kiện',
}

export function AuditLogsPage() {
  const q = useInfiniteQuery({
    queryKey: ['admin-audit'],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => AdminAuditService.list({ limit: PAGE, offset: pageParam }),
    getNextPageParam: (last) => {
      const next = last.offset + last.items.length
      return next < last.total ? next : undefined
    },
  })
  const rows = q.data?.pages.flatMap((p) => p.items) ?? []

  const columns: TableColumnsType<AuditRow> = [
    { title: '#', dataIndex: 'id', width: 70, align: 'right' },
    { title: 'Lúc', dataIndex: 'at', width: 160, render: formatTime },
    { title: 'Ai', dataIndex: 'actor', render: (v: string) => <Typography.Text code>{v}</Typography.Text> },
    { title: 'Lệnh', dataIndex: 'action', render: (v: string) => ACTION[v] ?? v },
    { title: 'Đối tượng', dataIndex: 'target', render: (v: string | null) => (v ? <Typography.Text code>{v}</Typography.Text> : '—') },
    {
      title: 'Kết quả',
      key: 'ok',
      render: (_, r) =>
        r.ok ? <Tag color="green">Xong</Tag> : <Tag color="red">{(r.result as { error?: string } | null)?.error ?? 'Bị từ chối'}</Tag>,
    },
  ]

  return (
    <Card
      title="Mọi lệnh ghi, kể cả lệnh bị từ chối"
      extra={
        <Button icon={<ReloadOutlined />} loading={q.isFetching && !q.isFetchingNextPage} onClick={() => q.refetch()}>
          Làm mới
        </Button>
      }
    >
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        <Table
          rowKey="id"
          columns={columns}
          dataSource={rows}
          loading={q.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Chưa có thao tác nào' }}
          expandable={{
            expandedRowRender: (r) => (
              <Row gutter={16}>
                <Col xs={24} md={12}>
                  <Typography.Text type="secondary">Request</Typography.Text>
                  <JsonBlock value={r.request} />
                </Col>
                <Col xs={24} md={12}>
                  <Typography.Text type="secondary">Kết quả</Typography.Text>
                  <JsonBlock value={r.result} />
                </Col>
              </Row>
            ),
          }}
        />
        {q.hasNextPage && (
          <Button loading={q.isFetchingNextPage} onClick={() => q.fetchNextPage()}>
            Tải thêm
          </Button>
        )}
      </Space>
    </Card>
  )
}
