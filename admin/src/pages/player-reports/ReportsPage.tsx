import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { characterLink } from '@/pages/stats/historyCells'
import { AdminReportsService, REPORTS_PAGE } from '@/services/adminReports.service'
import type { PlayerReport } from '@/types/reports'

const SCHEMA = {} as const

/** Tên và màu của lý do báo (mã của game gốc, `c2s/1285`). */
const REASONS: Record<PlayerReport['reasonName'], { label: string; color: string }> = {
  other: { label: 'Khác', color: 'default' },
  spam: { label: 'Spam', color: 'gold' },
  insult: { label: 'Xúc phạm', color: 'volcano' },
  scam: { label: 'Lừa đảo', color: 'red' },
}

/**
 * Theo dõi › Báo cáo: người chơi báo nhau bằng nút Báo cáo trong menu người chơi (`GET /reports`). Mỗi dòng một cặp người báo,
 * người bị báo, lần báo gần nhất trước. Chỉ đọc: khoá, phạt ở trang nhân vật (bấm tên). Trang nằm trên URL.
 */
export function ReportsPage() {
  const f = useUrlFilters(SCHEMA)
  const { data, isFetching, refetch, error } = useQuery({
    queryKey: ['admin-reports', f.page],
    queryFn: () => AdminReportsService.list(f.page),
    placeholderData: (prev) => prev,
  })

  const columns: TableColumnsType<PlayerReport> = [
    { title: 'Lần gần nhất', dataIndex: 'at', width: 150, render: (v: number) => <span className="num">{formatTime(v)}</span> },
    {
      title: 'Người bị báo',
      key: 'target',
      render: (_, r) => (
        <Space size={6}>
          {characterLink(r.targetId, r.target)}
          {r.targetOnline && <Tag color="success">Đang online</Tag>}
        </Space>
      ),
    },
    {
      title: 'Lý do (lần gần nhất)',
      dataIndex: 'reasonName',
      width: 150,
      render: (v: PlayerReport['reasonName']) => {
        const x = REASONS[v] ?? REASONS.other
        return <Tag color={x.color}>{x.label}</Tag>
      },
    },
    { title: 'Số lần báo', dataIndex: 'count', width: 110, align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Người báo', key: 'reporter', render: (_, r) => characterLink(r.reporterId, r.reporter) },
  ]

  return (
    <Card
      title="Người chơi báo cáo nhau, lần báo gần nhất trước"
      extra={
        <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
          Làm mới
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Text type="secondary">
          Mỗi dòng là một người báo một người khác; báo lại cùng người thì cộng số lần và lấy lý do mới nhất. Bấm tên để mở trang nhân vật (khoá tài khoản, kick, xem lịch sử).
        </Typography.Text>
        {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được báo cáo người chơi')} />}
        <Table
          rowKey={(r) => `${r.reporterId}-${r.targetId}`}
          size="small"
          columns={columns}
          dataSource={data?.items}
          loading={isFetching}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Chưa có ai báo cáo' }}
          pagination={{
            current: f.page,
            pageSize: REPORTS_PAGE,
            total: data?.total ?? 0,
            showSizeChanger: false,
            showTotal: (t) => `${t.toLocaleString('vi-VN')} cặp báo cáo`,
            onChange: f.setPage,
          }}
        />
      </Space>
    </Card>
  )
}
