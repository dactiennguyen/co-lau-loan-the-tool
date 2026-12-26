import { useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Select, Space, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { EyeOutlined } from '@ant-design/icons'
import { ELEMENTS, PAGE_SIZE } from '@/lib/constants'
import { usePlayers } from '@/hooks/usePlayerQueries'
import { useMaps } from '@/hooks/useStatusQueries'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { DebouncedInput, FilterBar, FilterField, RangeInput, TriState } from '@/components/FilterBar'
import { ElementTag, LockedTag, Money, OnlineTag } from '@/components/GameCells'
import { AdminClansService } from '@/services/adminClans.service'
import { errorMessage } from '@/lib/apiError'
import { PLATFORM_LABELS, platformLabel } from '@/lib/device'
import { formatCount } from '@/lib/format'
import type { PlayerRow } from '@/types'
import { searchFilter } from '@/lib/text'

const SCHEMA = {
  q: 'string',
  minLevel: 'number',
  maxLevel: 'number',
  map: 'number',
  online: 'bool',
  element: 'number',
  minXu: 'number',
  maxXu: 'number',
  minKim: 'number',
  maxKim: 'number',
  minGoldBar: 'number',
  maxGoldBar: 'number',
  locked: 'bool',
  clone: 'bool',
  character: 'bool',
  clan: 'string',
  platform: 'string',
  ip: 'string',
  sort: 'string',
} as const

/** Cột bấm sắp xếp được: key của cột = tên sort của `GET /players` (lớn trước; `-` phía trước là nhỏ trước). */
const SORTABLE = ['level', 'xu', 'kim', 'goldBar']

/** Ô trống của tài khoản chưa tạo nhân vật. */
const NONE = <Typography.Text type="secondary">—</Typography.Text>

/** Ô lọc Nhân vật: Tất cả (mặc định, gồm cả tài khoản chưa tạo nhân vật), Đã tạo, Chưa tạo. */
const scopeOf = (v: boolean | undefined) => (v === undefined ? 'any' : v ? 'with' : 'without')

/** Ô của cột theo nhân vật: tài khoản chưa tạo nhân vật thì "—". */
const charCell =
  <T,>(render: (v: T, p: PlayerRow) => React.ReactNode) =>
  (v: T, p: PlayerRow) =>
    p.id == null ? NONE : render(v, p)

export function PlayersPage() {
  const navigate = useNavigate()
  const f = useUrlFilters(SCHEMA)
  const maps = useMaps(false)
  const { data, isFetching, error } = usePlayers({ ...f.values, character: scopeOf(f.values.character), page: f.page })
  const open = (p: PlayerRow) => p.id != null && navigate(`/players/${p.id}`)
  const clans = useQuery({ queryKey: ['admin-clans', 'options'], queryFn: () => AdminClansService.list({ limit: 100 }), staleTime: 60_000 })
  const sort = f.values.sort
  const sortOf = (key: string) => (sort === key ? 'descend' : sort === `-${key}` ? 'ascend' : null)

  const columns: TableColumnsType<PlayerRow> = [
    { title: 'Mã', dataIndex: 'id', width: 80, align: 'right', render: charCell((v: number) => <span className="num">{v}</span>) },
    { title: 'ID game', dataIndex: 'gameId', width: 110, align: 'right', render: charCell((v: number) => <span className="num">{v}</span>) },
    {
      title: 'Nhân vật',
      dataIndex: 'name',
      render: (_, p) =>
        p.id == null ? (
          <div style={{ lineHeight: 1.25 }}>
            <div style={{ fontWeight: 600 }}>{p.username}</div>
            <Tag style={{ marginTop: 2 }}>Chưa tạo nhân vật</Tag>
          </div>
        ) : (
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
      sortOrder: sortOf('level'),
      render: charCell((v: number) => <span className="num">{v}</span>),
    },
    { title: 'Hệ', dataIndex: 'element', width: 70, render: charCell((v: number) => <ElementTag element={v} />) },
    {
      title: 'Xu',
      dataIndex: 'xu',
      key: 'xu',
      align: 'right',
      sorter: true,
      sortOrder: sortOf('xu'),
      render: charCell((v: number) => <Money kind="xu" value={v} />),
    },
    { title: 'Kim', dataIndex: 'kim', key: 'kim', align: 'right', sorter: true, sortOrder: sortOf('kim'), render: charCell((v: number) => <Money kind="kim" value={v} />) },
    {
      title: 'Thanh vàng',
      dataIndex: 'goldBar',
      key: 'goldBar',
      align: 'right',
      sorter: true,
      sortOrder: sortOf('goldBar'),
      render: charCell((v: number) => <span className="num">{formatCount(v)}</span>),
    },
    { title: 'Bản đồ (đã lưu)', dataIndex: 'mapName', render: charCell((v: string) => v) },
    { title: 'Sứ quân', dataIndex: 'clanName', render: (v: string | null) => v ?? NONE },
    { title: 'Nền tảng', dataIndex: 'platform', render: charCell((v: string) => platformLabel(v)) },
    {
      title: 'Trạng thái',
      dataIndex: 'online',
      width: 120,
      render: (v: boolean, p) => (
        <Space size={4} wrap>
          {p.id != null && <OnlineTag online={v} />}
          {p.locked && <LockedTag>Khoá</LockedTag>}
          {p.clone && <Tag color="orange">Clone</Tag>}
        </Space>
      ),
    },
    {
      title: '',
      key: 'act',
      width: 90,
      render: (_, p) =>
        p.id == null ? (
          <Tooltip title="Chưa tạo nhân vật nên chưa có trang chi tiết">
            <Button size="small" icon={<EyeOutlined />} disabled>
              Xem
            </Button>
          </Tooltip>
        ) : (
          <Button size="small" icon={<EyeOutlined />} onClick={() => open(p)}>
            Xem
          </Button>
        ),
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <FilterBar active={f.active} onReset={f.reset}>
          <FilterField label="Tên đăng nhập, nhân vật hay ID game">
            <DebouncedInput search value={f.values.q} onChange={(q) => f.set({ q })} placeholder="Tiền tố tên hoặc ID game…" width={240} />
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
              showSearch={searchFilter}
              options={(maps.data ?? []).map((m) => ({ value: m.id, label: `${m.name} · M${m.id}` }))}
            />
          </FilterField>
          <FilterField label="Trạng thái">
            <TriState value={f.values.online} onChange={(online) => f.set({ online })} yes="Online" no="Offline" />
          </FilterField>
          <FilterField label="Hệ">
            <Select
              allowClear
              placeholder="Mọi hệ"
              style={{ width: 110 }}
              value={f.values.element}
              onChange={(element) => f.set({ element })}
              options={Object.entries(ELEMENTS).map(([v, e]) => ({ value: Number(v), label: e.label }))}
            />
          </FilterField>
          <FilterField label="Tài khoản">
            <TriState value={f.values.locked} onChange={(locked) => f.set({ locked })} yes="Đang khoá" no="Không khoá" />
          </FilterField>
          <FilterField label="Clone">
            <TriState value={f.values.clone} onChange={(clone) => f.set({ clone })} yes="Clone" no="Không clone" />
          </FilterField>
          <FilterField label="Nhân vật">
            <TriState value={f.values.character} onChange={(character) => f.set({ character })} yes="Đã tạo" no="Chưa tạo" />
          </FilterField>
          <FilterField label="Xu">
            <RangeInput min={f.values.minXu} max={f.values.maxXu} width={120} onChange={(minXu, maxXu) => f.set({ minXu, maxXu })} />
          </FilterField>
          <FilterField label="Kim">
            <RangeInput min={f.values.minKim} max={f.values.maxKim} width={100} onChange={(minKim, maxKim) => f.set({ minKim, maxKim })} />
          </FilterField>
          <FilterField label="Thanh vàng">
            <RangeInput min={f.values.minGoldBar} max={f.values.maxGoldBar} width={90} onChange={(minGoldBar, maxGoldBar) => f.set({ minGoldBar, maxGoldBar })} />
          </FilterField>
          <FilterField label="Sứ quân">
            <Select
              allowClear
              placeholder="Mọi người"
              style={{ width: 180 }}
              value={f.values.clan}
              onChange={(clan) => f.set({ clan })}
              showSearch={searchFilter}
              options={[
                { value: 'any', label: 'Có sứ quân' },
                { value: 'none', label: 'Không sứ quân' },
                ...(clans.data?.items ?? []).map((c) => ({ value: String(c.id), label: `${c.name} · #${c.id}` })),
              ]}
            />
          </FilterField>
          <FilterField label="Nền tảng">
            <Select
              allowClear
              placeholder="Mọi nền tảng"
              style={{ width: 140 }}
              value={f.values.platform}
              onChange={(platform) => f.set({ platform })}
              options={Object.entries(PLATFORM_LABELS).map(([value, label]) => ({ value, label: value === 'unknown' ? 'Chưa rõ' : label }))}
            />
          </FilterField>
          <FilterField label="IP đã đăng nhập">
            <DebouncedInput value={f.values.ip} onChange={(ip) => f.set({ ip })} placeholder="Đúng cả IP" width={150} />
          </FilterField>
        </FilterBar>
        {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được danh sách người chơi')} />}
        <Table
          rowKey={(p) => (p.id == null ? `u:${p.username}` : String(p.id))}
          size="small"
          columns={columns}
          dataSource={data?.items}
          loading={isFetching}
          scroll={{ x: 'max-content' }}
          onRow={(p) => ({ onDoubleClick: () => open(p) })}
          onChange={(_, __, sorter) => {
            const s = Array.isArray(sorter) ? sorter[0] : sorter
            const key = String(s?.columnKey ?? '')
            const next = SORTABLE.includes(key) && s?.order ? (s.order === 'descend' ? key : `-${key}`) : undefined
            if (next !== sort) f.set({ sort: next })
          }}
          pagination={{
            current: f.page,
            pageSize: PAGE_SIZE,
            total: data?.total ?? 0,
            showSizeChanger: false,
            showTotal: (t) => `${t.toLocaleString('vi-VN')} ${f.values.character ? 'nhân vật' : 'tài khoản'}`,
            onChange: f.setPage,
          }}
        />
      </Space>
    </Card>
  )
}
