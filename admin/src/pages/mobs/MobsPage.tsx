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
import { EditOutlined, GiftOutlined, UndoOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { ElementTag } from '@/components/GameCells'
import { useConfigDraft, type ConfigDraft } from '@/hooks/useConfigDraft'
import { useWorldRefs } from '@/hooks/useWorldRefs'
import { useDebounce } from '@/hooks/useDebounce'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminWorldService } from '@/services/adminWorld.service'
import { ELEMENTS } from '@/lib/constants'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatPercent } from '@/lib/format'
import { fold, searchFilter } from '@/lib/text'
import { itemName } from '@/lib/constants'
import type { MobDrop, MobDrops, MobDropsMap, MobStats, SpawnDef } from '@/types'
import type { MobAiRules } from '@/types/rules'
import { MOB_LEVEL_MAX, personalityOf, tierLabel, tierOf } from '@/lib/mobAi'
import { SmartControl, useSmartness } from '@/pages/rules/MobAiPage'
import { dropsOf, entryOf, plainDrops } from '@/lib/mobDrops'

/** Đồ rơi riêng của một quái trong bản nháp `mob_drops` (không sửa riêng thì của world.toml), kèm cờ `drop_one`. */
export interface MobDropSummary {
  rows: MobDrop[]
  names: Map<number, string>
  edited: boolean
  dropOne: boolean
}

export function dropSummary(mob: number, draft: MobDropsMap | null, info?: MobDrops): MobDropSummary {
  const own = draft?.[String(mob)]
  const def = entryOf(plainDrops(info?.defaultDrops ?? []), info?.defaultNone ?? 0)
  const rows = dropsOf(own) ?? dropsOf(def) ?? []
  const names = new Map<number, string>()
  for (const d of [...(info?.drops ?? []), ...(info?.defaultDrops ?? [])]) names.set(d.item, d.name)
  return { rows, names, edited: own != null && JSON.stringify(own) !== JSON.stringify(def), dropOne: !!info?.dropOne }
}

/** Ô "Đồ rơi" của một quái: số dòng, kiểu rơi, đã sửa; bấm để sang tab Đồ rơi riêng của quái đó. */
function DropCell({ s, onOpen }: { s: MobDropSummary; onOpen: () => void }) {
  return (
    <Button type="link" size="small" icon={<GiftOutlined />} onClick={onOpen} style={{ paddingInline: 0 }}>
      {s.rows.length ? `${s.rows.length} món riêng` : 'theo bảng cấp'}
      {s.dropOne && <Tag color="purple" style={{ marginInlineStart: 6 }}>1 món/trận</Tag>}
      {s.edited && <Tag color="gold" style={{ marginInlineStart: 4 }}>sửa</Tag>}
    </Button>
  )
}

const ELEMENT_OPTIONS = [{ value: 0, label: 'Không hệ' }, ...Object.entries(ELEMENTS).map(([k, e]) => ({ value: Number(k), label: e.label }))]
const NUM_MAX = 2_000_000_000

const same = (a?: MobStats, b?: MobStats) => !!a && !!b && JSON.stringify(a) === JSON.stringify(b)

function MobDrawer({
  cfg,
  index,
  onClose,
  drops,
  onDrops,
}: {
  cfg: ConfigDraft<MobStats[]>
  index: number | null
  onClose: () => void
  drops: (id: number) => MobDropSummary
  onDrops: (id: number) => void
}) {
  const skills = useQuery({ queryKey: ['admin-skills'], queryFn: AdminWorldService.skills, staleTime: 5 * 60_000 })
  const spawns = useConfigDraft<SpawnDef[]>('spawns')
  const mobAi = useConfigDraft<MobAiRules>('mob_ai')
  const refs = useWorldRefs()
  const m = index != null ? cfg.draft?.[index] : undefined
  const rules = mobAi.draft
  const tier = rules && m && !m.boss ? tierOf(rules, m.level) : null
  const inherited = rules && m ? (m.boss ? rules.boss : rules.tiers[tier ?? 0].ai) : null
  // Thanh % nhân từ tính cách mặc định (world.toml), không từ số đang có (xem `personalityOf`).
  const personality = rules && m ? personalityOf(mobAi.info?.default ?? rules, m.boss ? 'boss' : m.level) : null
  const smart = useSmartness(inherited ? [inherited, ...(m?.ai ? [m.ai] : [])] : [])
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
          <Button
            icon={<UndoOutlined />}
            onClick={() =>
              set((x) => {
                delete x.ai
                Object.assign(x, structuredClone(def))
              })
            }
          >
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
          {num('level', 'Cấp', { min: 1, max: MOB_LEVEL_MAX })}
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
        <Typography.Title level={5}>Độ khôn</Typography.Title>
        <Radio.Group
          value={m.ai ? 'own' : 'auto'}
          onChange={(e) =>
            set((x) => {
              if (e.target.value === 'auto') delete x.ai
              else if (inherited) x.ai = structuredClone(inherited)
            })
          }
          disabled={!inherited}
          style={{ marginBottom: 8 }}
          options={[
            {
              value: 'auto',
              label: `Theo ${m.boss ? 'dòng Boss' : rules && tier != null ? tierLabel(rules, tier).toLowerCase() : 'bậc cấp'}${
                smart.data?.[0] != null ? ` (${smart.data[0]}%)` : ''
              }`,
            },
            { value: 'own', label: 'Tự đặt' },
          ]}
        />
        {m.ai && personality && (
          <div style={{ marginBottom: 12 }}>
            <SmartControl smart={smart.data?.[1]} base={personality} onChange={(ai) => set((x) => void (x.ai = ai))} width={300} />
          </div>
        )}
        {mobAi.query.error && <Typography.Text type="danger">{errorMessage(mobAi.query.error, 'Không đọc được Độ khôn quái')}</Typography.Text>}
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
            showSearch={searchFilter}
            options={(skills.data ?? []).map((k) => ({ value: k.id, label: `${k.name} · ${ELEMENTS[k.element]?.label ?? 'không hệ'} · #${k.id}` }))}
          />
        )}
        <Typography.Title level={5} style={{ marginTop: 16 }}>
          Đồ rơi
        </Typography.Title>
        {(() => {
          const d = drops(m.id)
          return (
            <Space orientation="vertical" size={6} style={{ width: '100%' }}>
              <Typography.Text type="secondary">
                {d.dropOne
                  ? 'Rớt đúng một món mỗi trận, bốc theo % dưới đây (không bốc bảng rơi theo cấp).'
                  : 'Mỗi dòng bốc riêng, rồi bốc thêm bảng rơi theo cấp của quái.'}
                {d.edited ? ' Đang sửa riêng (bản nháp hay đã lưu).' : ''}
              </Typography.Text>
              {d.rows.length > 0 && (
                <Descriptions size="small" column={1} bordered>
                  {d.rows.map((r, i) => (
                    <Descriptions.Item key={i} label={formatPercent(r.chance)}>
                      {itemName(r.item, d.names.get(r.item))} ×{r.qty}
                    </Descriptions.Item>
                  ))}
                </Descriptions>
              )}
              <Button icon={<GiftOutlined />} onClick={() => onDrops(m.id)}>
                Sửa đồ rơi của quái này
              </Button>
            </Space>
          )
        })()}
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

/**
 * Tab Chỉ số quái của màn Quái & đồ rơi (khoá `mobs`): bảng quái, sửa trong ngăn kéo; cột Đồ rơi và nút trong ngăn kéo
 * chuyển sang tab Đồ rơi riêng của đúng quái đó (`onDrops`).
 */
export function MobStatsEditor({
  cfg,
  drops,
  onDrops,
  luyenNguc,
  onlyLuyenNguc = false,
}: {
  cfg: ConfigDraft<MobStats[]>
  drops: (id: number) => MobDropSummary
  onDrops: (id: number) => void
  /** Mã quái đứng ở tầng Luyện Ngục: có thì hiện nút lọc "Chỉ quái Luyện Ngục" và nhãn LN. */
  luyenNguc?: Set<number>
  /** Bật sẵn lọc Luyện Ngục (từ tab Luyện Ngục, `?ln=1`). */
  onlyLuyenNguc?: boolean
}) {
  const [search, setSearch] = useState('')
  const [edited, setEdited] = useState(false)
  const [ln, setLn] = useState(onlyLuyenNguc)
  const [open, setOpen] = useState<number | null>(null)
  const q = useDebounce(fold(search))
  const defaults = cfg.info?.default
  const rows = useMemo(() => {
    const all = (cfg.draft ?? []).map((m, index) => ({ ...m, index, changed: !same(defaults?.find((d) => d.id === m.id), m) }))
    return all.filter(
      (m) => (!q || fold(m.name).includes(q) || String(m.id) === q) && (!edited || m.changed) && (!ln || !!luyenNguc?.has(m.id)),
    )
  }, [cfg.draft, defaults, q, edited, ln, luyenNguc])

  const columns: TableColumnsType<(typeof rows)[number]> = [
    { title: 'Mã', dataIndex: 'id', width: 70, sorter: (a, b) => a.id - b.id },
    {
      title: 'Tên',
      dataIndex: 'name',
      render: (v: string, r) => (
        <Space size={4}>
          <Typography.Text strong>{v}</Typography.Text>
          {r.boss && <Tag color="red">boss</Tag>}
          {luyenNguc?.has(r.id) && <Tag color="purple">Luyện Ngục</Tag>}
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
    { title: 'Đồ rơi', key: 'drops', render: (_, r) => <DropCell s={drops(r.id)} onOpen={() => onDrops(r.id)} /> },
    {
      title: '',
      key: 'act',
      width: 70,
      render: (_, r) => <Button size="small" icon={<EditOutlined />} aria-label={`Sửa ${r.name}`} onClick={() => setOpen(r.index)} />,
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Sửa tên, cấp, chỉ số, thưởng, kỹ năng của quái có sẵn (không thêm, bớt quái vì client vẽ quái theo mã). Bấm ô Đồ rơi để
          sửa đồ rơi riêng của quái đó (tab Đồ rơi › Đồ rơi riêng của quái, lưu riêng); chỗ quái đứng ở màn Bản đồ. Áp dụng xong người chơi thấy ngay,
          trận đang đánh giữ chỉ số cũ.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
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
          {luyenNguc && (
            <>
              <Switch checked={ln} onChange={setLn} /> <span>Chỉ quái Luyện Ngục</span>
            </>
          )}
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
      <MobDrawer cfg={cfg} index={open} onClose={() => setOpen(null)} drops={drops} onDrops={onDrops} />
    </Card>
  )
}
