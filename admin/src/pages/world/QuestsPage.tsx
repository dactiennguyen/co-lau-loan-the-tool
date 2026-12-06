import { useMemo, useState } from 'react'
import {
  Alert,
  App,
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
  Switch,
  Tag,
  Typography,
} from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PickList } from '@/components/config/PickList'
import { ItemQtyList } from '@/components/config/ItemQtyList'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { nextId, searchLabel, useWorldRefs } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { PanelKind, QuestDef, QuestStep, StepKind } from '@/types'
import { matchesFolded } from '@/lib/text'

const STEPS_MAX = 20
const TEXT_MAX = 500

const KINDS: { value: StepKind; label: string; help: string }[] = [
  { value: 'talk', label: 'Nói chuyện', help: 'Nói chuyện với NPC' },
  { value: 'kill', label: 'Giết quái', help: 'Thắng quái đủ số lần' },
  { value: 'give', label: 'Nộp đồ', help: 'Mang đủ món tới NPC' },
  { value: 'level', label: 'Đạt cấp', help: 'Lên tới cấp này' },
  { value: 'reach', label: 'Đến bản đồ', help: 'Vào bản đồ này' },
  { value: 'damage', label: 'Gây sát thương', help: 'Đánh quái tổng đủ sát thương' },
  { value: 'duel', label: 'Tỷ thí', help: 'Thắng quái tỷ thí của NPC (quái không đứng trên bản đồ)' },
  { value: 'stat', label: 'Cộng điểm', help: 'Cộng điểm tiềm năng' },
  { value: 'skill', label: 'Học kỹ năng', help: 'Học một kỹ năng' },
  { value: 'open', label: 'Mở bảng', help: 'Mở một bảng của game (Nhiệm vụ tân thủ)' },
]

const PANELS: { value: PanelKind; label: string }[] = [
  { value: 'guide', label: 'Cẩm nang' },
  { value: 'character', label: 'Bản thân' },
  { value: 'stats', label: 'Bản thân, tab Chỉ số' },
  { value: 'skills', label: 'Bản thân, tab Kỹ năng' },
]

/** Bước mới loại `kind`, giữ lời dẫn và lời NPC. */
function stepOf(kind: StepKind, old: QuestStep, ids: { npc: number; mob: number; map: number }): QuestStep {
  const base = { kind, text: old.text, ...(old.say ? { say: old.say } : {}) }
  switch (kind) {
    case 'level':
      return { ...base, level: old.level ?? 10 }
    case 'talk':
      return { ...base, npc: old.npc ?? ids.npc }
    case 'give':
      return { ...base, npc: old.npc ?? ids.npc, item: old.item ?? 1, count: old.count ?? 1 }
    case 'kill':
      return { ...base, mob: old.mob ?? ids.mob, count: old.count ?? 5 }
    case 'reach':
      return { ...base, map: old.map ?? ids.map }
    case 'damage':
      return { ...base, mob: old.mob ?? ids.mob, amount: old.amount ?? 1000 }
    case 'duel':
      return { ...base, npc: old.npc ?? ids.npc, mob: old.mob ?? ids.mob, count: old.count ?? 1 }
    case 'open':
      return { ...base, panel: old.panel ?? 'guide' }
    default:
      return base
  }
}

function StepCard({
  step,
  n,
  total,
  onChange,
  onMove,
  onRemove,
}: {
  step: QuestStep
  n: number
  total: number
  onChange: (s: QuestStep) => void
  onMove: (d: -1 | 1) => void
  onRemove: () => void
}) {
  const refs = useWorldRefs()
  const names = useItemNames(step.item != null ? [step.item] : [])
  const ids = { npc: refs.npcs[0]?.id ?? 0, mob: refs.mobs[0]?.id ?? 0, map: refs.maps[0]?.id ?? 0 }
  const set = (patch: Partial<QuestStep>) => onChange({ ...step, ...patch })
  const field = (label: string, node: React.ReactNode) => (
    <Form.Item label={label} style={{ marginBottom: 8 }}>
      {node}
    </Form.Item>
  )
  return (
    <Card
      size="small"
      title={<span>Bước {n + 1}</span>}
      extra={
        <Space size={2}>
          <Button type="text" size="small" icon={<ArrowUpOutlined />} disabled={n === 0} aria-label="Lên" onClick={() => onMove(-1)} />
          <Button type="text" size="small" icon={<ArrowDownOutlined />} disabled={n === total - 1} aria-label="Xuống" onClick={() => onMove(1)} />
          <Button type="text" size="small" danger icon={<DeleteOutlined />} disabled={total <= 1} aria-label="Bỏ bước" onClick={onRemove} />
        </Space>
      }
    >
      <Space wrap align="start">
        {field(
          'Loại',
          <Select
            value={step.kind}
            onChange={(k) => onChange(stepOf(k, step, ids))}
            style={{ width: 170 }}
            options={KINDS.map((k) => ({ value: k.value, label: k.label, title: k.help }))}
          />,
        )}
        {(step.kind === 'talk' || step.kind === 'give' || step.kind === 'duel') &&
          field('NPC', <Select showSearch={searchLabel} value={step.npc} options={refs.npcOptions} onChange={(v) => set({ npc: v })} style={{ width: 280 }} />)}
        {(step.kind === 'kill' || step.kind === 'damage' || step.kind === 'duel') &&
          field('Quái', <Select showSearch={searchLabel} value={step.mob} options={refs.mobOptions} onChange={(v) => set({ mob: v })} style={{ width: 280 }} />)}
        {step.kind === 'give' && field('Món', <ItemSelect names={names} value={step.item ?? null} onChange={(v) => set({ item: v })} style={{ width: 260 }} />)}
        {(step.kind === 'give' || step.kind === 'kill' || step.kind === 'duel') &&
          field(step.kind === 'duel' ? 'Số lần thắng' : 'Số lượng', <InputNumber min={1} max={100_000} value={step.count} onChange={(v) => set({ count: Number(v ?? 1) })} />)}
        {step.kind === 'damage' &&
          field('Tổng sát thương', <InputNumber min={1} max={2_000_000_000} value={step.amount} onChange={(v) => set({ amount: Number(v ?? 1) })} style={{ width: 150 }} />)}
        {step.kind === 'level' && field('Cấp', <InputNumber min={1} max={150} value={step.level} onChange={(v) => set({ level: Number(v ?? 1) })} />)}
        {step.kind === 'open' &&
          field('Bảng', <Select value={step.panel} options={PANELS} onChange={(v) => set({ panel: v })} style={{ width: 220 }} />)}
        {step.kind === 'reach' &&
          field('Bản đồ', <Select showSearch={searchLabel} value={step.map} options={refs.mapOptions} onChange={(v) => set({ map: v })} style={{ width: 260 }} />)}
      </Space>
      <Form.Item label="Lời dẫn (hiện trong bảng nhiệm vụ)" style={{ marginBottom: 8 }} validateStatus={step.text.trim() ? undefined : 'error'}>
        <Input.TextArea rows={2} maxLength={TEXT_MAX} value={step.text} onChange={(e) => set({ text: e.target.value })} />
      </Form.Item>
      <Form.Item label="Lời NPC khi xong bước (không bắt buộc)" style={{ marginBottom: 0 }}>
        <Input.TextArea
          rows={2}
          maxLength={TEXT_MAX}
          value={step.say ?? ''}
          onChange={(e) => {
            const say = e.target.value
            const next: QuestStep = { ...step, say }
            if (!say) delete next.say
            onChange(next)
          }}
        />
      </Form.Item>
    </Card>
  )
}

function QuestEditor({ cfg, index, onDeleted }: { cfg: ConfigDraft<QuestDef[]>; index: number; onDeleted: () => void }) {
  const { modal } = App.useApp()
  const refs = useWorldRefs()
  const q = cfg.draft![index]
  const set = (fn: (x: QuestDef) => void) => mutate(cfg, (d) => fn(d[index]))
  const def = cfg.info?.default.find((d) => d.id === q.id)
  const others = (cfg.draft ?? []).filter((x) => x.id !== q.id)
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap align="end">
        <Form.Item label="Tên" style={{ margin: 0 }} validateStatus={q.name.trim() ? undefined : 'error'}>
          <Input value={q.name} maxLength={50} onChange={(e) => set((x) => void (x.name = e.target.value))} style={{ width: 260 }} />
        </Form.Item>
        <Form.Item label="NPC giao" style={{ margin: 0 }}>
          <Select showSearch={searchLabel} value={q.giver} options={refs.npcOptions} onChange={(v) => set((x) => void (x.giver = v))} style={{ width: 280 }} />
        </Form.Item>
        <Button
          danger
          icon={<DeleteOutlined />}
          onClick={() =>
            modal.confirm({
              title: `Bỏ nhiệm vụ #${q.id} ${q.name}?`,
              content: 'Người đang làm giữ tiến độ nhưng không làm tiếp được; nhiệm vụ cần nhiệm vụ này không ai nhận được nữa. Chỉ bỏ trong nháp.',
              okText: 'Bỏ',
              okButtonProps: { danger: true },
              cancelText: 'Thôi',
              onOk: () => {
                mutate(cfg, (d) => void d.splice(index, 1))
                onDeleted()
              },
            })
          }
        >
          Bỏ nhiệm vụ
        </Button>
      </Space>
      <Form layout="vertical">
        <Form.Item label="Mô tả" style={{ marginBottom: 8 }}>
          <Input.TextArea rows={2} maxLength={1000} value={q.description} onChange={(e) => set((x) => void (x.description = e.target.value))} />
        </Form.Item>
        <Space wrap align="start">
          <Form.Item label="Nhận từ cấp" style={{ marginBottom: 8 }}>
            <InputNumber min={0} max={150} value={q.requires.level} onChange={(v) => set((x) => void (x.requires.level = Number(v ?? 0)))} />
          </Form.Item>
          <Form.Item label="Cần xong nhiệm vụ" style={{ marginBottom: 8 }}>
            <Select
              allowClear
              showSearch={searchLabel}
              placeholder="Không cần"
              value={q.requires.quest}
              onChange={(v) =>
                set((x) => {
                  if (v == null) delete x.requires.quest
                  else x.requires.quest = v
                })
              }
              options={others.map((o) => ({ value: o.id, label: `#${o.id} ${o.name}` }))}
              style={{ width: 300 }}
            />
          </Form.Item>
        </Space>
      </Form>
      <Typography.Title level={5} style={{ margin: 0 }}>
        Các bước
      </Typography.Title>
      {def && q.steps.length < def.steps.length && (
        <Alert type="warning" showIcon title={`Ít bước hơn mặc định (${def.steps.length}): người đang ở bước bị bỏ được tính xong và nhận thưởng ngay.`} />
      )}
      <Form layout="vertical">
        <Space orientation="vertical" size={8} style={{ width: '100%' }}>
          {q.steps.map((s, i) => (
            <StepCard
              key={i}
              step={s}
              n={i}
              total={q.steps.length}
              onChange={(next) => set((x) => void (x.steps[i] = next))}
              onMove={(d) =>
                set((x) => {
                  const [row] = x.steps.splice(i, 1)
                  x.steps.splice(i + d, 0, row)
                })
              }
              onRemove={() => set((x) => void x.steps.splice(i, 1))}
            />
          ))}
        </Space>
      </Form>
      <Button
        icon={<PlusOutlined />}
        disabled={q.steps.length >= STEPS_MAX}
        onClick={() => set((x) => void x.steps.push({ kind: 'talk', npc: x.giver, text: 'Nói chuyện với người giao nhiệm vụ' }))}
      >
        Thêm bước
      </Button>
      <Typography.Title level={5} style={{ margin: 0 }}>
        Phần thưởng
      </Typography.Title>
      <Form layout="vertical">
        <Space wrap align="start">
          <Form.Item label="EXP" style={{ marginBottom: 8 }}>
            <InputNumber min={0} max={2_000_000_000} value={q.reward.exp} onChange={(v) => set((x) => void (x.reward.exp = Number(v ?? 0)))} style={{ width: 160 }} />
          </Form.Item>
          <Form.Item label="Xu" style={{ marginBottom: 8 }}>
            <InputNumber min={0} max={2_000_000_000} value={q.reward.xu} onChange={(v) => set((x) => void (x.reward.xu = Number(v ?? 0)))} style={{ width: 160 }} />
          </Form.Item>
        </Space>
        <Form.Item label="Vật phẩm" style={{ marginBottom: 8 }}>
          <ItemQtyList locked={false} value={q.reward.items} max={10} onChange={(v) => set((x) => void (x.reward.items = v))} />
        </Form.Item>
        <Form.Item label="Nhân vật nữ nhận khác" style={{ marginBottom: 8 }}>
          <Space orientation="vertical" style={{ width: '100%' }}>
            <Switch
              checked={q.reward.female != null}
              onChange={(on) =>
                set((x) => {
                  if (on) x.reward.female = structuredClone(x.reward.items)
                  else delete x.reward.female
                })
              }
            />
            {q.reward.female != null && <ItemQtyList locked={false} value={q.reward.female} max={10} onChange={(v) => set((x) => void (x.reward.female = v))} />}
          </Space>
        </Form.Item>
        <Form.Item label="Thêm một món trong các món sau (mỗi nhân vật luôn ra cùng một món)" style={{ marginBottom: 8 }}>
          <ItemQtyList locked={false} value={q.reward.one_of} max={10} onChange={(v) => set((x) => void (x.reward.one_of = v))} />
        </Form.Item>
      </Form>
    </Space>
  )
}

export function QuestsPage() {
  const cfg = useConfigDraft<QuestDef[]>('quests')
  useLeaveGuard(cfg.dirty)
  const refs = useWorldRefs()
  const [selected, setSelected] = useState<number | null>(null)
  const [search, setSearch] = useState('')
  const list = useMemo(() => cfg.draft ?? [], [cfg.draft])
  const s = search.trim()
  const shown = list.filter((q) => !s || matchesFolded(q.name, s) || String(q.id) === s)
  const index = list.findIndex((q) => q.id === selected)
  const saved = cfg.info?.default ?? []
  return (
    <Card
      title="Nhiệm vụ"
      extra={
        <Button
          type="primary"
          icon={<PlusOutlined />}
          disabled={!cfg.draft}
          onClick={() => {
            const id = nextId(list.map((q) => q.id))
            const giver = refs.npcs[0]?.id ?? 0
            mutate(cfg, (d) =>
              void d.push({
                id,
                name: 'Nhiệm vụ mới',
                description: '',
                giver,
                requires: { level: 1 },
                steps: [{ kind: 'talk', npc: giver, text: 'Nói chuyện với người giao nhiệm vụ' }],
                reward: { exp: 0, xu: 0, items: [], one_of: [] },
              }),
            )
            setSelected(id)
          }}
        >
          Thêm nhiệm vụ
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Nhiệm vụ chính: người chơi nhận tự động khi đủ cấp và xong nhiệm vụ trước. Nhiệm vụ mới thêm được nhận ngay khi người chơi đủ điều
          kiện. Tiến độ lưu theo số thứ tự bước, nên đổi thứ tự hay bỏ bớt bước sẽ đổi bước người đang làm.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được nhiệm vụ')} />}
        <Row gutter={16}>
          <Col xs={24} md={8} lg={7}>
            <Input.Search allowClear placeholder="Tìm nhiệm vụ" value={search} onChange={(e) => setSearch(e.target.value)} style={{ marginBottom: 8 }} />
            <PickList
              items={shown}
              rowKey={(q) => q.id}
              selected={selected}
              onSelect={setSelected}
              loading={cfg.query.isLoading}
              empty="Không có nhiệm vụ"
              maxHeight={720}
              render={(q) => {
                const d = saved.find((x) => x.id === q.id)
                return (
                  <Space orientation="vertical" size={0}>
                    <Space size={4} wrap>
                      <Typography.Text strong>
                        #{q.id} {q.name}
                      </Typography.Text>
                      {!d ? <Tag color="blue">mới</Tag> : JSON.stringify(d) !== JSON.stringify(q) ? <Tag color="gold">sửa</Tag> : null}
                    </Space>
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      {refs.npcName(q.giver)} · cấp {q.requires.level} · {q.steps.length} bước
                    </Typography.Text>
                  </Space>
                )
              }}
            />
          </Col>
          <Col xs={24} md={16} lg={17}>
            {index < 0 ? <Empty description="Chọn một nhiệm vụ bên trái" /> : <QuestEditor cfg={cfg} index={index} onDeleted={() => setSelected(null)} />}
          </Col>
        </Row>
      </Space>
    </Card>
  )
}
