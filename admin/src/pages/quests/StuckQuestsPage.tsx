import { Alert, Button, Card, Space, Table } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { useStuckQuests } from '@/hooks/usePlayerQueries'
import { formatCount } from '@/lib/format'

export function StuckQuestsPage() {
  const { data, isFetching, error, refetch } = useStuckQuests()
  return (
    <Card
      title="Số nhân vật ở mỗi bước chưa xong"
      extra={
        <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
          Làm mới
        </Button>
      }
    >
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        <Alert type="info" showIcon title="Nhiều người dừng ở một bước thường là bước khó hay dữ liệu nhiệm vụ sai." />
        {error && <Alert type="error" showIcon title={error.message} />}
        <Table
          rowKey={(r) => `${r.quest_id}-${r.step}`}
          loading={isFetching}
          dataSource={data}
          scroll={{ x: 'max-content' }}
          pagination={{ pageSize: 50, hideOnSinglePage: true }}
          locale={{ emptyText: 'Không ai kẹt' }}
          columns={[
            { title: 'Mã', dataIndex: 'quest_id', width: 80, align: 'right', sorter: (a, b) => a.quest_id - b.quest_id },
            { title: 'Nhiệm vụ', dataIndex: 'name' },
            { title: 'Bước', dataIndex: 'step', width: 80, align: 'right' },
            { title: 'Nội dung bước', dataIndex: 'step_text', render: (v: string) => v || '—' },
            {
              title: 'Số người',
              dataIndex: 'players',
              width: 110,
              align: 'right',
              defaultSortOrder: 'descend',
              sorter: (a, b) => a.players - b.players,
              render: (v: number) => <b>{formatCount(v)}</b>,
            },
          ]}
        />
      </Space>
    </Card>
  )
}
