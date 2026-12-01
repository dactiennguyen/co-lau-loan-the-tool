import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import {
  Alert,
  Button,
  Card,
  Descriptions,
  Drawer,
  Form,
  Input,
  InputNumber,
  Radio,
  Select,
  Space,
  Switch,
  Table,
  Tag,
  Typography,
  type TableColumnsType,
} from 'antd'
import { EditOutlined, UndoOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { ElementTag } from '@/components/GameCells'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { useWorldRefs } from '@/hooks/useWorldRefs'
import { useDebounce } from '@/hooks/useDebounce'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminWorldService } from '@/services/adminWorld.service'
import { ELEMENTS } from '@/lib/constants'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import type { MobStats, SpawnDef } from '@/types'

const ELEMENT_OPTIONS = [{ value: 0, label: 'Không hệ' }, ...Object.entries(ELEMENTS).map(([k, e]) => ({ value: Number(k), label: e.label }))]
const NUM_MAX = 2_000_000_000

const same = (a?: MobStats, b?: MobStats) => !!a && !!b && JSON.stringify(a) === JSON.stringify(b)

function MobDrawer({ cfg, index, onClose }: { cfg: ConfigDraft<MobStats[]>; index: number | null; onClose: () => void }) {
  const skills = useQuery({ queryKey: ['admin-skills'], queryFn: AdminWorldService.skills, staleTime: 5 * 60_000 })
  const spawns = useConfigDraft<SpawnDef[]>('spawns')
  const refs = useWorldRefs()
  const m = index != null ? cfg.draft?.[index] : undefined
  const def = cfg.info?.default.find((d) => d.id === m?.id)
  const set = (fn: (x: MobStats) => void) => index != null && mutate(cfg, (d) => fn(d[index]))
  if (!m) return <Drawer open={false} />
  const num = (key: keyof MobStats, label: string, o: { min?: number; max?: number; step?: number; help?: string } = {}) => (
    <Form.Item
      label={label}
      extra={o.help ?? (def && def[key] !== m[key] ? `Mặc định: ${String(def[key])}` : undefined)}
      style={{ marginBottom: 12 }}
    >
      <InputNumber
        min={o.min ?? 0}
        max={o.max ?? NUM_MAX}
        step={o.step ?? 1}
        value={m[key] as number}
        onChange={(v) => set((x) => void ((x[key] as number) = Number(v ?? 0)))}
        style={{ width: 160 }}
      />
    </Form.Item>
  )
  const where = (spawns.draft ?? []).filter((s) => s.mob === m.id)
  return (
    <Drawer
      title={`Quái #${m.id} ${m.name}`}
      open
      onClose={onClose}
      size={620}
      extra={
        def && !same(def, m) ? (
          <Button icon={<UndoOutlined />} onClick={() => set((x) => Object.assign(x, structuredClone(def)))}>
            Về mặc định
          </Button>
        ) : null
      }
    >
      <Form layout="vertical" requiredMark={false}>
        <Space wrap align="start">
          <Form.Item label="Tên" style={{ marginBottom: 12 }} validateStatus={m.name.trim() ? undefined : 'error'}>
            <Input value={m.name} maxLength={50} onChange={(e) => set((x) => void (x.name = e.target.value))} style={{ width: 240 }} />
          </Form.Item>
          {num('level', 'Cấp', { min: 1, max: 150 })}
          <Form.Item label="Hệ" style={{ marginBottom: 12 }}>
            <Select value={m.element} options={ELEMENT_OPTIONS} onChange={(v) => set((x) => void (x.element = v))} style={{ width: 130 }} />
          </Form.Item>
        </Space>
        <Typography.Title level={5}>Chiến đấu</Typography.Title>
        <Space wrap align="start">
          {num('hp', 'HP', { min: 1 })}
          {num('attack', 'Tấn công')}
          {num('defense', 'Phòng thủ')}
          {num('crit', 'Chí mạng (%)', { max: 100 })}
          {num('accuracy', 'Chính xác', { min: -NUM_MAX })}
          {num('evasion', 'Né tránh', { min: -NUM_MAX })}
        </Space>
        <Space wrap align="start">
          {num('heart', 'Mỗi viên tim (HP)', { step: 0.5, max: 10_000 })}
          {num('yin', 'Mỗi viên âm dương (nội lực)', { step: 0.5, max: 10_000 })}
          {num('peach', 'Mỗi viên đào (nộ)', { step: 0.5, max: 10_000 })}
        </Space>
        <Form.Item label="Boss" extra="Chọn nước như boss; người chơi thua không mất EXP" style={{ marginBottom: 12 }}>
          <Switch checked={m.boss} onChange={(v) => set((x) => void (x.boss = v))} />
        </Form.Item>
        <Typography.Title level={5}>Thưởng</Typography.Title>
        <Space wrap align="start">
          <Form.Item label="EXP" extra="Trống là theo công thức của cấp" style={{ marginBottom: 12 }}>
            <InputNumber
              min={0}
              max={NUM_MAX}
              value={m.exp}
              placeholder="tự tính"
              onChange={(v) => set((x) => void (x.exp = v == null ? null : Number(v)))}
              style={{ width: 160 }}
            />
          </Form.Item>
          {num('xu', 'Xu')}
        </Space>
        <Typography.Title level={5}>Kỹ năng</Typography.Title>
        <Radio.Group
          value={m.skills == null ? 'auto' : 'list'}
          onChange={(e) => set((x) => void (x.skills = e.target.value === 'auto' ? null : []))}
          style={{ marginBottom: 8 }}
          options={[
            { value: 'auto', label: 'Mọi kỹ năng cùng hệ' },
            { value: 'list', label: 'Chọn kỹ năng (bỏ trống là không dùng)' },
          ]}
        />
        {m.skills != null && (
          <Select
            mode="multiple"
            value={m.skills}
            onChange={(v) => set((x) => void (x.skills = v))}
            loading={skills.isLoading}
            style={{ width: '100%' }}
            placeholder="Không dùng kỹ năng"
            showSearch={{ filterOption: (input, o) => String(o?.label ?? '').toLowerCase().includes(input.toLowerCase()) }}
            options={(skills.data ?? []).map((k) => ({ value: k.id, label: `${k.name} · ${ELEMENTS[k.element]?.label ?? 'không hệ'} · #${k.id}` }))}
          />
        )}
        <Typography.Title level={5} style={{ marginTop: 16 }}>
          Đứng ở đâu
        </Typography.Title>
        {where.length ? (
          <Descriptions size="small" column={1} bordered>
            {where.map((s) => (
              <Descriptions.Item key={s.id} label={`Chỗ #${s.id}`}>
                {refs.mapName(s.map)} ({s.x}, {s.y}), hồi sinh {s.respawn_secs} giây
              </Descriptions.Item>
            ))}
          </Descriptions>
        ) : (
          <Typography.Text type="secondary">Không đứng trên bản đồ nào (quái tỷ thí hay boss sự kiện). Sửa chỗ đứng ở màn Bản đồ.</Typography.Text>
        )}
      </Form>
    </Drawer>
  )
}

export function MobsPage() {
  const cfg = useConfigDraft<MobStats[]>('mobs')
  useLeaveGuard(cfg.dirty)
  const [search, setSearch] = useState('')
  const [edited, setEdited] = useState(false)
  const [open, setOpen] = useState<number | null>(null)
  const q = useDebounce(search.trim().toLowerCase())
  const defaults = cfg.info?.default
  const rows = useMemo(() => {
    const all = (cfg.draft ?? []).map((m, index) => ({ ...m, index, changed: !same(defaults?.find((d) => d.id === m.id), m) }))
    return all.filter(
      (m) => (!q || m.name.toLowerCase().includes(q) || String(m.id) === q) && (!edited || m.changed),
    )
  }, [cfg.draft, defaults, q, edited])

  const columns: TableColumnsType<(typeof rows)[number]> = [
    { title: 'Mã', dataIndex: 'id', width: 70, sorter: (a, b) => a.id - b.id },
    {
      title: 'Tên',
      dataIndex: 'name',
      render: (v: string, r) => (
        <Space size={4}>
          <Typography.Text strong>{v}</Typography.Text>
          {r.boss && <Tag color="red">boss</Tag>}
          {r.changed && <Tag color="gold">sửa</Tag>}
        </Space>
      ),
    },
    { title: 'Cấp', dataIndex: 'level', width: 70, align: 'right', sorter: (a, b) => a.level - b.level, defaultSortOrder: 'ascend' },
    { title: 'Hệ', dataIndex: 'element', width: 80, render: (v: number) => <ElementTag element={v} /> },
    { title: 'HP', dataIndex: 'hp', width: 100, align: 'right', render: (v: number) => formatCount(v), sorter: (a, b) => a.hp - b.hp },
    { title: 'Tấn công', dataIndex: 'attack', width: 90, align: 'right', render: (v: number) => formatCount(v) },
    { title: 'Phòng thủ', dataIndex: 'defense', width: 90, align: 'right', render: (v: number) => formatCount(v) },
    {
      title: 'EXP',
      dataIndex: 'exp',
      width: 90,
      align: 'right',
      render: (v: number | null) => (v == null ? <Typography.Text type="secondary">tự tính</Typography.Text> : formatCount(v)),
    },
    { title: 'Xu', dataIndex: 'xu', width: 80, align: 'right', render: (v: number) => formatCount(v) },
    {
      title: '',
      key: 'act',
      width: 70,
      render: (_, r) => <Button size="small" icon={<EditOutlined />} aria-label={`Sửa ${r.name}`} onClick={() => setOpen(r.index)} />,
    },
  ]

  return (
    <Card title="Chỉ số quái">
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <ConfigBar cfg={cfg} />
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Sửa tên, cấp, chỉ số, thưởng, kỹ năng của quái có sẵn (không thêm, bớt quái vì client vẽ quái theo mã). Đồ rơi sửa ở màn
          Đồ rơi; chỗ quái đứng ở màn Bản đồ. Áp dụng xong người chơi thấy ngay, trận đang đánh giữ chỉ số cũ.
        </Typography.Paragraph>
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được danh sách quái')} />}
        <Space wrap>
          <Input.Search
            allowClear
            placeholder="Tìm theo tên hay mã"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            style={{ width: 260 }}
          />
          <Switch checked={edited} onChange={setEdited} /> <span>Chỉ quái đã sửa</span>
        </Space>
        <Table
          rowKey="id"
          size="small"
          loading={cfg.query.isLoading}
          dataSource={rows}
          columns={columns}
          pagination={{ pageSize: 50, size: 'small', showSizeChanger: false }}
          scroll={{ x: 'max-content' }}
          onRow={(r) => ({ onDoubleClick: () => setOpen(r.index) })}
        />
      </Space>
      <MobDrawer cfg={cfg} index={open} onClose={() => setOpen(null)} />
    </Card>
  )
}
