import { useMemo, useState } from 'react'
import {
  Alert,
  Button,
  Card,
  Col,
  Empty,
  Form,
  Input,
  InputNumber,
  Row,
  Select,
  Space,
  Table,
  Tabs,
  Tag,
  Typography,
} from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PickList } from '@/components/config/PickList'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { nextId, searchLabel, useWorldRefs } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { MapDef, NpcDef, PortalDef, SpawnDef } from '@/types'
import { matchesFolded } from '@/lib/text'

const NAME_MAX = 50
const TILE = 48

const draftTag = (cfg: ConfigDraft<unknown>) =>
  cfg.dirty ? <Tag color="blue">nháp</Tag> : cfg.info?.overridden ? <Tag color="gold">đã sửa</Tag> : null

/** Ô toạ độ trong bản đồ `map` (0..width-1, 0..height-1). */
function Coord({ value, max, onChange }: { value: number; max: number; onChange: (v: number) => void }) {
  return (
    <InputNumber
      min={0}
      max={Math.max(0, max - 1)}
      value={value}
      onChange={(v) => onChange(Number(v ?? 0))}
      status={value < max ? undefined : 'error'}
      style={{ width: 90 }}
    />
  )
}

/** Dòng của `list` nằm trên bản đồ `map`, kèm vị trí trong cả danh sách để sửa nháp. */
function onMap<T extends { map: number }>(list: T[] | null, map: number) {
  return (list ?? []).map((x, index) => ({ ...x, index })).filter((x) => x.map === map)
}

function SpawnsTab({ cfg, map }: { cfg: ConfigDraft<SpawnDef[]>; map: MapDef }) {
  const refs = useWorldRefs()
  const rows = onMap(cfg.draft, map.id)
  const set = (i: number, fn: (s: SpawnDef) => void) => mutate(cfg, (d) => fn(d[i]))
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <ConfigBar cfg={cfg} />
      <Typography.Text type="secondary">
        Chỗ quái đứng (mỗi khu có một bản của mọi con). Toạ độ là điểm ảnh của bản đồ, 1 ô = {TILE}. Bỏ chỗ đứng của boss bản đồ hay boss
        thế giới thì bị từ chối; sửa boss ở màn Boss.
      </Typography.Text>
      <Table
        rowKey="id"
        size="small"
        pagination={false}
        dataSource={rows}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Bản đồ này chưa có quái' }}
        columns={[
          { title: 'Mã chỗ', dataIndex: 'id', width: 80 },
          {
            title: 'Quái',
            dataIndex: 'mob',
            render: (v: number, r) => (
              <Select
                showSearch={searchLabel}
                value={v}
                options={refs.mobOptions}
                onChange={(x) => set(r.index, (s) => void (s.mob = x))}
                style={{ width: 280 }}
              />
            ),
          },
          { title: 'X', dataIndex: 'x', width: 100, render: (v: number, r) => <Coord value={v} max={map.width} onChange={(x) => set(r.index, (s) => void (s.x = x))} /> },
          { title: 'Y', dataIndex: 'y', width: 100, render: (v: number, r) => <Coord value={v} max={map.height} onChange={(x) => set(r.index, (s) => void (s.y = x))} /> },
          {
            title: 'Hồi sinh (giây)',
            dataIndex: 'respawn_secs',
            width: 130,
            render: (v: number, r) => (
              <InputNumber min={1} max={86_400} value={v} onChange={(x) => set(r.index, (s) => void (s.respawn_secs = Number(x ?? 10)))} style={{ width: 110 }} />
            ),
          },
          {
            title: '',
            key: 'del',
            width: 50,
            render: (_, r) => (
              <Button type="text" danger icon={<DeleteOutlined />} aria-label="Bỏ chỗ đứng" onClick={() => mutate(cfg, (d) => void d.splice(r.index, 1))} />
            ),
          },
        ]}
      />
      <Button
        icon={<PlusOutlined />}
        disabled={!cfg.draft || !refs.mobs.length}
        onClick={() =>
          mutate(cfg, (d) =>
            d.push({ id: nextId(d.map((s) => s.id)), mob: refs.mobs[0].id, map: map.id, x: Math.floor(map.width / 2), y: Math.floor(map.height / 2), respawn_secs: 10 }),
          )
        }
      >
        Thêm quái vào bản đồ này
      </Button>
    </Space>
  )
}

function NpcsTab({ cfg, map }: { cfg: ConfigDraft<NpcDef[]>; map: MapDef }) {
  const rows = onMap(cfg.draft, map.id)
  const set = (i: number, fn: (n: NpcDef) => void) => mutate(cfg, (d) => fn(d[i]))
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <ConfigBar cfg={cfg} />
      <Typography.Text type="secondary">
        Đổi tên, dời chỗ NPC. NPC đang giao nhiệm vụ hay mở cửa hàng thì không bỏ được (bị từ chối khi kiểm). Người chơi thấy thay đổi khi
        vào lại bản đồ.
      </Typography.Text>
      <Table
        rowKey="id"
        size="small"
        pagination={false}
        dataSource={rows}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Bản đồ này không có NPC' }}
        columns={[
          { title: 'Mã', dataIndex: 'id', width: 70 },
          {
            title: 'Tên',
            dataIndex: 'name',
            render: (v: string, r) => (
              <Input value={v} maxLength={NAME_MAX} status={v.trim() ? undefined : 'error'} onChange={(e) => set(r.index, (n) => void (n.name = e.target.value))} style={{ width: 220 }} />
            ),
          },
          { title: 'X', dataIndex: 'x', width: 100, render: (v: number, r) => <Coord value={v} max={map.width} onChange={(x) => set(r.index, (n) => void (n.x = x))} /> },
          { title: 'Y', dataIndex: 'y', width: 100, render: (v: number, r) => <Coord value={v} max={map.height} onChange={(x) => set(r.index, (n) => void (n.y = x))} /> },
          {
            title: 'Cửa hàng',
            dataIndex: 'shop',
            width: 110,
            render: (v: number[]) => (v.length ? <Tag>bán {v.length} món</Tag> : <Typography.Text type="secondary">—</Typography.Text>),
          },
          {
            title: '',
            key: 'del',
            width: 50,
            render: (_, r) => <Button type="text" danger icon={<DeleteOutlined />} aria-label="Bỏ NPC" onClick={() => mutate(cfg, (d) => void d.splice(r.index, 1))} />,
          },
        ]}
      />
      <Button
        icon={<PlusOutlined />}
        disabled={!cfg.draft}
        onClick={() => mutate(cfg, (d) => d.push({ id: nextId(d.map((n) => n.id)), name: 'NPC mới', map: map.id, x: Math.floor(map.width / 2), y: Math.floor(map.height / 2), shop: [] }))}
      >
        Thêm NPC
      </Button>
      <Alert type="warning" showIcon title="NPC mới có thể không có hình trong client nếu mã chưa có sẵn trong game." />
    </Space>
  )
}

const LOOK_OPTIONS = [
  { value: 'sign', label: 'Biển' },
  { value: 'vortex', label: 'Vòng xoáy' },
]

function PortalsTab({ cfg, map }: { cfg: ConfigDraft<PortalDef[]>; map: MapDef }) {
  const refs = useWorldRefs()
  const rows = onMap(cfg.draft, map.id)
  const set = (i: number, fn: (p: PortalDef) => void) => mutate(cfg, (d) => fn(d[i]))
  const size = (id: number) => refs.maps.find((m) => m.id === id) ?? { width: 0, height: 0 }
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <ConfigBar cfg={cfg} />
      <Typography.Text type="secondary">Cổng đi từ bản đồ này sang chỗ khác. Người chơi thấy cổng mới khi vào lại bản đồ.</Typography.Text>
      <Table
        rowKey="id"
        size="small"
        pagination={false}
        dataSource={rows}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Bản đồ này không có cổng' }}
        columns={[
          { title: 'Mã', dataIndex: 'id', width: 70 },
          {
            title: 'Tên',
            dataIndex: 'name',
            render: (v: string, r) => (
              <Input value={v} maxLength={NAME_MAX} status={v.trim() ? undefined : 'error'} onChange={(e) => set(r.index, (p) => void (p.name = e.target.value))} style={{ width: 180 }} />
            ),
          },
          { title: 'X', dataIndex: 'x', width: 100, render: (v: number, r) => <Coord value={v} max={map.width} onChange={(x) => set(r.index, (p) => void (p.x = x))} /> },
          { title: 'Y', dataIndex: 'y', width: 100, render: (v: number, r) => <Coord value={v} max={map.height} onChange={(x) => set(r.index, (p) => void (p.y = x))} /> },
          {
            title: 'Đến bản đồ',
            dataIndex: 'to_map',
            render: (v: number, r) => (
              <Select showSearch={searchLabel} value={v} options={refs.mapOptions} onChange={(x) => set(r.index, (p) => void (p.to_map = x))} style={{ width: 220 }} />
            ),
          },
          { title: 'Đến X', dataIndex: 'to_x', width: 100, render: (v: number, r) => <Coord value={v} max={size(r.to_map).width} onChange={(x) => set(r.index, (p) => void (p.to_x = x))} /> },
          { title: 'Đến Y', dataIndex: 'to_y', width: 100, render: (v: number, r) => <Coord value={v} max={size(r.to_map).height} onChange={(x) => set(r.index, (p) => void (p.to_y = x))} /> },
          {
            title: 'Hình',
            dataIndex: 'look',
            width: 130,
            render: (v: PortalDef['look'], r) => (
              <Select
                value={v ?? 'sign'}
                options={LOOK_OPTIONS}
                onChange={(x) => set(r.index, (p) => (x === 'vortex' ? void (p.look = x) : void delete p.look))}
                style={{ width: 120 }}
              />
            ),
          },
          {
            title: 'Cấp từ',
            dataIndex: 'min_level',
            width: 90,
            render: (v: number, r) => <InputNumber min={0} max={150} value={v} onChange={(x) => set(r.index, (p) => void (p.min_level = Number(x ?? 0)))} style={{ width: 70 }} />,
          },
          {
            title: '',
            key: 'del',
            width: 50,
            render: (_, r) => <Button type="text" danger icon={<DeleteOutlined />} aria-label="Bỏ cổng" onClick={() => mutate(cfg, (d) => void d.splice(r.index, 1))} />,
          },
        ]}
      />
      <Button
        icon={<PlusOutlined />}
        disabled={!cfg.draft}
        onClick={() =>
          mutate(cfg, (d) =>
            d.push({ id: nextId(d.map((p) => p.id)), name: 'Cổng mới', map: map.id, x: Math.floor(map.width / 2), y: Math.floor(map.height / 2), to_map: map.id, to_x: TILE, to_y: TILE, min_level: 0 }),
          )
        }
      >
        Thêm cổng
      </Button>
    </Space>
  )
}

export function MapsPage() {
  const maps = useConfigDraft<MapDef[]>('maps')
  const spawns = useConfigDraft<SpawnDef[]>('spawns')
  const npcs = useConfigDraft<NpcDef[]>('npcs')
  const portals = useConfigDraft<PortalDef[]>('portals')
  useLeaveGuard(maps.dirty || spawns.dirty || npcs.dirty || portals.dirty)
  const [selected, setSelected] = useState<number | null>(null)
  const [search, setSearch] = useState('')
  const list = useMemo(() => maps.draft ?? [], [maps.draft])
  const shown = list.filter((m) => !search.trim() || matchesFolded(m.name, search) || String(m.id) === search.trim())
  const index = list.findIndex((m) => m.id === selected)
  const map = index >= 0 ? list[index] : null
  const count = (rows: { map: number }[] | null, id: number) => (rows ?? []).filter((r) => r.map === id).length
  const def = maps.info?.default.find((d) => d.id === map?.id)

  return (
    <Card title="Bản đồ, NPC, cổng và quái">
      {maps.query.error && <Alert type="error" showIcon title={errorMessage(maps.query.error, 'Không đọc được bản đồ')} style={{ marginBottom: 12 }} />}
      <Row gutter={16}>
        <Col xs={24} md={8} lg={6}>
          <Input.Search allowClear placeholder="Tìm bản đồ" value={search} onChange={(e) => setSearch(e.target.value)} style={{ marginBottom: 8 }} />
          <PickList
            items={shown}
            rowKey={(m) => m.id}
            selected={selected}
            onSelect={setSelected}
            loading={maps.query.isLoading}
            empty="Không có bản đồ"
            render={(m) => (
              <Space orientation="vertical" size={0}>
                <Typography.Text strong>
                  #{m.id} {m.name}
                </Typography.Text>
                <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                  {count(spawns.draft, m.id)} quái · {count(npcs.draft, m.id)} NPC · {count(portals.draft, m.id)} cổng
                </Typography.Text>
              </Space>
            )}
          />
        </Col>
        <Col xs={24} md={16} lg={18}>
          {!map ? (
            <Empty description="Chọn một bản đồ bên trái" />
          ) : (
            <Space orientation="vertical" size={12} style={{ width: '100%' }}>
              <Space wrap align="end">
                <Form.Item label="Tên bản đồ" style={{ margin: 0 }} validateStatus={map.name.trim() ? undefined : 'error'} extra={def && def.name !== map.name ? `Mặc định: ${def.name}` : undefined}>
                  <Input value={map.name} maxLength={NAME_MAX} onChange={(e) => mutate(maps, (d) => void (d[index].name = e.target.value))} style={{ width: 260 }} />
                </Form.Item>
                <Typography.Text type="secondary">
                  {map.width} × {map.height} điểm ảnh (theo bản đồ vẽ sẵn, không đổi được)
                </Typography.Text>
              </Space>
              {maps.dirty || maps.info?.overridden || maps.info?.defaultChanged || maps.info?.baseUnknown || maps.info?.invalid ? (
                <ConfigBar cfg={maps} />
              ) : null}
              <Tabs
                items={[
                  { key: 'spawns', label: <span>Quái {draftTag(spawns as ConfigDraft<unknown>)}</span>, children: <SpawnsTab cfg={spawns} map={map} /> },
                  { key: 'npcs', label: <span>NPC {draftTag(npcs as ConfigDraft<unknown>)}</span>, children: <NpcsTab cfg={npcs} map={map} /> },
                  { key: 'portals', label: <span>Cổng {draftTag(portals as ConfigDraft<unknown>)}</span>, children: <PortalsTab cfg={portals} map={map} /> },
                ]}
              />
            </Space>
          )}
        </Col>
      </Row>
    </Card>
  )
}
