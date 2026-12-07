import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Space, Table, Tag, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { PAGE_SIZE } from '@/lib/constants'
import { AdminClansService } from '@/services/adminClans.service'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { DebouncedInput, FilterBar, FilterField } from '@/components/FilterBar'
import { Money } from '@/components/GameCells'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import type { ClanRow } from '@/types/clans'

const SCHEMA = { q: 'string' } as const

/** Danh sách sứ quân (cả đang giải tán), xếp như danh sách trong game: cấp, Thanh thế giảm. */
export function ClansPage() {
  const f = useUrlFilters(SCHEMA)
  const { data, isFetching, error, refetch } = useQuery({
    queryKey: ['admin-clans', f.values, f.page],
    queryFn: () => AdminClansService.list({ ...f.values, page: f.page }),
    placeholderData: (prev) => prev,
  })

  const columns: TableColumnsType<ClanRow> = [
    { title: 'Mã', dataIndex: 'id', width: 80, align: 'right', render: (v: number) => <span className="num">{v}</span> },
    {
      title: 'Sứ quân',
      dataIndex: 'name',
      render: (v: string, c) => (
        <Space size={6}>
          <Link to={`/clans/${c.id}`} style={{ fontWeight: 600 }}>
            {v}
          </Link>
          {c.disbandAt > 0 && <Tag color="red">Giải tán lúc {formatTime(c.disbandAt)}</Tag>}
        </Space>
      ),
    },
    { title: 'Cấp', dataIndex: 'level', width: 70, align: 'right', render: (v: number) => <span className="num">{v}</span> },
    { title: 'Thanh thế', dataIndex: 'prestige', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Quân lương', dataIndex: 'fund', align: 'right', render: (v: number) => <Money kind="xu" value={v} /> },
    { title: 'Quân số', key: 'members', align: 'right', render: (_, c) => <span className="num">{`${c.members} / ${c.capacity}`}</span> },
    { title: 'Chủ soái', key: 'leader', render: (_, c) => (c.leaderId ? <Link to={`/players/${c.leaderId}`}>{c.leaderName}</Link> : '—') },
    { title: 'Đơn chờ', dataIndex: 'applications', width: 90, align: 'right', render: (v: number) => <span className="num">{v}</span> },
    { title: 'Lập lúc', dataIndex: 'createdAt', render: (v: number) => formatTime(v) },
  ]

  return (
    <Card
      title="Sứ quân"
      extra={
        <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
          Làm mới
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <FilterBar active={f.active} onReset={f.reset}>
          <FilterField label="Tìm">
            <DebouncedInput search value={f.values.q} onChange={(q) => f.set({ q })} placeholder="Tên chứa… hay mã" width={240} />
          </FilterField>
        </FilterBar>
        {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được danh sách sứ quân')} />}
        <Table
          rowKey="id"
          size="small"
          columns={columns}
          dataSource={data?.items}
          loading={isFetching}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: f.active ? 'Không có sứ quân nào khớp' : 'Chưa có sứ quân nào' }}
          pagination={{
            current: f.page,
            pageSize: PAGE_SIZE,
            total: data?.total ?? 0,
            showSizeChanger: false,
            showTotal: (t) => `${t.toLocaleString('vi-VN')} sứ quân`,
            onChange: f.setPage,
          }}
        />
      </Space>
    </Card>
  )
}
