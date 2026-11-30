import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Button, Card, Input, Space, Table, Typography, type TableColumnsType } from 'antd'
import { PAGE_SIZE } from '@/lib/constants'
import { EyeOutlined, SearchOutlined } from '@ant-design/icons'
import { useDebounce } from '@/hooks/useDebounce'
import { usePlayers } from '@/hooks/usePlayerQueries'
import { OnlineTag } from '@/components/GameCells'
import type { PlayerRow } from '@/types'

export function PlayersPage() {
  const navigate = useNavigate()
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const q = useDebounce(search.trim())
  const { data, isFetching } = usePlayers({ q, page })

  const columns: TableColumnsType<PlayerRow> = [
    { title: 'Mã', dataIndex: 'id', width: 80, align: 'right' },
    {
      title: 'Nhân vật',
      dataIndex: 'name',
      render: (_, p) => (
        <div style={{ lineHeight: 1.25 }}>
          <div style={{ fontWeight: 600 }}>{p.name}</div>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {p.username}
          </Typography.Text>
        </div>
      ),
    },
    { title: 'Cấp', dataIndex: 'level', width: 80, align: 'right' },
    { title: 'Bản đồ (đã lưu)', dataIndex: 'mapName' },
    { title: 'Trạng thái', dataIndex: 'online', width: 120, render: (v: boolean) => <OnlineTag online={v} /> },
    {
      title: '',
      key: 'act',
      width: 90,
      render: (_, p) => (
        <Button size="small" icon={<EyeOutlined />} onClick={() => navigate(`/players/${p.id}`)}>
          Xem
        </Button>
      ),
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        <Input
          allowClear
          prefix={<SearchOutlined />}
          placeholder="Tên đăng nhập hay tên nhân vật (tiền tố)…"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(1)
          }}
          style={{ maxWidth: 420 }}
        />
        <Table
          rowKey="id"
          columns={columns}
          dataSource={data?.items}
          loading={isFetching}
          scroll={{ x: 'max-content' }}
          onRow={(p) => ({ onDoubleClick: () => navigate(`/players/${p.id}`) })}
          pagination={{
            current: page,
            pageSize: PAGE_SIZE,
            total: data?.total ?? 0,
            showSizeChanger: false,
            showTotal: (t) => `${t.toLocaleString('vi-VN')} nhân vật`,
            onChange: setPage,
          }}
        />
      </Space>
    </Card>
  )
}
