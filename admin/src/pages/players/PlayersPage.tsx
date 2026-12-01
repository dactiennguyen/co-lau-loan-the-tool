import { useNavigate } from 'react-router-dom'
import { Alert, Button, Card, Select, Space, Table, Typography, type TableColumnsType } from 'antd'
import { EyeOutlined } from '@ant-design/icons'
import { PAGE_SIZE } from '@/lib/constants'
import { usePlayers } from '@/hooks/usePlayerQueries'
import { useMaps } from '@/hooks/useStatusQueries'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { DebouncedInput, FilterBar, FilterField, RangeInput, TriState } from '@/components/FilterBar'
import { OnlineTag } from '@/components/GameCells'
import { errorMessage } from '@/lib/apiError'
import type { PlayerRow } from '@/types'

const SCHEMA = { q: 'string', minLevel: 'number', maxLevel: 'number', map: 'number', online: 'bool', sort: 'string' } as const

export function PlayersPage() {
  const navigate = useNavigate()
  const f = useUrlFilters(SCHEMA)
  const maps = useMaps(false)
  const { data, isFetching, error } = usePlayers({ ...f.values, page: f.page })
  const sort = f.values.sort

  const columns: TableColumnsType<PlayerRow> = [
    { title: 'Mã', dataIndex: 'id', width: 80, align: 'right', render: (v: number) => <span className="num">{v}</span> },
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
    {
      title: 'Cấp',
      dataIndex: 'level',
      key: 'level',
      width: 90,
      align: 'right',
      sorter: true,
      sortOrder: sort === 'level' ? 'descend' : sort === '-level' ? 'ascend' : null,
      render: (v: number) => <span className="num">{v}</span>,
    },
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
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <FilterBar active={f.active} onReset={f.reset}>
          <FilterField label="Tên đăng nhập hay nhân vật">
            <DebouncedInput search value={f.values.q} onChange={(q) => f.set({ q })} placeholder="Tiền tố…" width={240} />
          </FilterField>
          <FilterField label="Cấp">
            <RangeInput min={f.values.minLevel} max={f.values.maxLevel} width={80} onChange={(minLevel, maxLevel) => f.set({ minLevel, maxLevel })} />
          </FilterField>
          <FilterField label="Bản đồ">
            <Select
              allowClear
              placeholder="Mọi bản đồ"
              style={{ width: 200 }}
              value={f.values.map}
              onChange={(map) => f.set({ map })}
              showSearch={{ filterOption: (input, o) => String(o?.label ?? '').toLowerCase().includes(input.toLowerCase()) }}
              options={(maps.data ?? []).map((m) => ({ value: m.id, label: `${m.name} · M${m.id}` }))}
            />
          </FilterField>
          <FilterField label="Trạng thái">
            <TriState value={f.values.online} onChange={(online) => f.set({ online })} yes="Online" no="Offline" />
          </FilterField>
        </FilterBar>
        {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được danh sách người chơi')} />}
        <Table
          rowKey="id"
          size="small"
          columns={columns}
          dataSource={data?.items}
          loading={isFetching}
          scroll={{ x: 'max-content' }}
          onRow={(p) => ({ onDoubleClick: () => navigate(`/players/${p.id}`) })}
          onChange={(_, __, sorter) => {
            const s = Array.isArray(sorter) ? sorter[0] : sorter
            const next = s?.columnKey === 'level' && s.order ? (s.order === 'descend' ? 'level' : '-level') : undefined
            if (next !== sort) f.set({ sort: next })
          }}
          pagination={{
            current: f.page,
            pageSize: PAGE_SIZE,
            total: data?.total ?? 0,
            showSizeChanger: false,
            showTotal: (t) => `${t.toLocaleString('vi-VN')} nhân vật`,
            onChange: f.setPage,
          }}
        />
      </Space>
    </Card>
  )
}
