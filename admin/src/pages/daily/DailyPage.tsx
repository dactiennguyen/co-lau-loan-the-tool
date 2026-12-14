import { useMemo } from 'react'
import { Alert, Button, Card, Col, Form, Input, Row, Select, Space, Switch, Table, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { nextId, searchLabel, useWorldRefs } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { DailyDef, DailyKind, DailyReward, DailyRules } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'

const KINDS: { value: DailyKind; label: string }[] = [
  { value: 'xu', label: 'Nhặt Xu khóa từ quái' },
  { value: 'use_item', label: 'Dùng vật phẩm trong trận' },
  { value: 'boss', label: 'Thắng quái boss' },
  { value: 'kill', label: 'Đánh thắng quái (của project)' },
  { value: 'upgrade', label: 'Nâng cấp thành công' },
]
const PREVIEW_LEVELS = [10, 30, 50, 80, 100, 150]

/** Thưởng ở cấp `level` (`DailyRules::reward`): làm tròn xuống bậc, nội suy thẳng giữa và ngoài các mốc. */
function rewardAt(d: DailyRules, level: number): [number, number, number] {
  const step = Math.max(1, d.reward_step)
  const tier = Math.max(step, Math.floor(level / step) * step)
  const pts = d.rewards
  if (!pts.length) return [0, 0, 0]
  if (pts.length === 1) return [pts[0].exp, pts[0].xu, pts[0].plain_xu ?? 0]
  let i = pts.findIndex((_, j) => j < pts.length - 1 && tier <= pts[j + 1].level)
  if (i < 0) i = pts.length - 2
  const [a, b] = [pts[i], pts[i + 1]]
  const t = (tier - a.level) / (b.level - a.level || 1)
  const lerp = (x: number, y: number) => Math.min(XU_MAX, Math.max(0, Math.round(x + (y - x) * t)))
  return [lerp(a.exp, b.exp), lerp(a.xu, b.xu), lerp(a.plain_xu ?? 0, b.plain_xu ?? 0)]
}

/** Nhiệm vụ hằng ngày (khoá `daily`): NPC giao, số nhiệm vụ mỗi ngày, thưởng theo cấp, danh sách nhiệm vụ. */
export function DailyPage() {
  const cfg = useConfigDraft<DailyRules>('daily')
  useLeaveGuard(cfg.dirty)
  const refs = useWorldRefs()
  const d = cfg.draft
  const set = (fn: (x: DailyRules) => void) => mutate(cfg, fn)
  const quests = useMemo(() => d?.quest ?? [], [d])
  const dupIds = useMemo(() => {
    const seen = new Set<number>()
    const dup = new Set<number>()
    for (const q of quests) (seen.has(q.id) ? dup : seen).add(q.id)
    return dup
  }, [quests])

  const rewardCols: TableColumnsType<Keyed<DailyReward>> = [
    {
      title: 'Cấp',
      key: 'level',
      render: (_, r, i) => {
        const bad = i > 0 && r.level <= (d?.rewards[i - 1].level ?? 0)
        return <IntInput size="small" aria-label="Cấp mốc" max={65535} width={80} value={r.level} status={bad ? 'error' : undefined} onChange={(v) => set((x) => void (x.rewards[i].level = v))} />
      },
    },
    { title: 'Kinh nghiệm', key: 'exp', render: (_, r, i) => <IntInput size="small" aria-label="Kinh nghiệm" max={XU_MAX} width={120} value={r.exp} onChange={(v) => set((x) => void (x.rewards[i].exp = v))} /> },
    { title: 'Xu khóa', key: 'xu', render: (_, r, i) => <IntInput size="small" aria-label="Xu khóa" max={XU_MAX} width={120} value={r.xu} onChange={(v) => set((x) => void (x.rewards[i].xu = v))} /> },
    { title: 'Xu', key: 'plain_xu', render: (_, r, i) => <IntInput size="small" aria-label="Xu" max={XU_MAX} width={120} value={r.plain_xu ?? 0} onChange={(v) => set((x) => void (x.rewards[i].plain_xu = v))} /> },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ mốc" onClick={() => set((x) => void x.rewards.splice(i, 1))} />,
    },
  ]

  const questCols: TableColumnsType<Keyed<DailyDef>> = [
    {
      title: 'Mã',
      key: 'id',
      width: 84,
      render: (_, q, i) => <IntInput size="small" aria-label="Mã nhiệm vụ" max={2_147_483_647} width={70} value={q.id} status={dupIds.has(q.id) ? 'error' : undefined} onChange={(v) => set((x) => void (x.quest[i].id = v))} />,
    },
    {
      title: 'Tên',
      key: 'name',
      render: (_, q, i) => <Input size="small" aria-label="Tên" maxLength={100} value={q.name} status={q.name.trim() ? undefined : 'error'} onChange={(e) => set((x) => void (x.quest[i].name = e.target.value))} style={{ width: 150 }} />,
    },
    {
      title: 'Lời (%d là tiến độ)',
      key: 'text',
      render: (_, q, i) => (
        <Space orientation="vertical" size={2}>
          <Input size="small" aria-label="Lời nhiệm vụ" maxLength={500} value={q.text} status={q.text.includes('%d') ? undefined : 'error'} onChange={(e) => set((x) => void (x.quest[i].text = e.target.value))} style={{ width: 250 }} />
          {!q.text.includes('%d') && <Hint danger>Cần có %d</Hint>}
        </Space>
      ),
    },
    {
      title: 'Loại',
      key: 'kind',
      render: (_, q, i) => <Select size="small" aria-label="Loại" value={q.kind} options={KINDS} onChange={(v) => set((x) => void (x.quest[i].kind = v))} style={{ width: 180 }} popupMatchSelectWidth={false} />,
    },
    {
      title: 'Mục tiêu',
      key: 'target',
      render: (_, q, i) => (
        <Space orientation="vertical" size={2}>
          <Space size={4}>
            <IntInput size="small" aria-label="Số cố định" max={2_147_483_647} width={72} value={q.count} onChange={(v) => set((x) => void (x.quest[i].count = v))} />
            <Typography.Text type="secondary">+</Typography.Text>
            <IntInput size="small" aria-label="Thêm mỗi cấp" max={2_147_483_647} width={60} value={q.per_level} onChange={(v) => set((x) => void (x.quest[i].per_level = v))} />
            <Typography.Text type="secondary">× cấp</Typography.Text>
          </Space>
          <Hint danger={q.count === 0 && q.per_level === 0}>cấp 50: {fmt(q.count + q.per_level * 50)}</Hint>
        </Space>
      ),
    },
    {
      title: 'Bật',
      key: 'enabled',
      render: (_, q, i) => <Switch size="small" aria-label="Bật" checked={q.enabled} onChange={(v) => set((x) => void (x.quest[i].enabled = v))} />,
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ nhiệm vụ" onClick={() => set((x) => void x.quest.splice(i, 1))} />,
    },
  ]

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
            Mỗi ngày người chơi nhận một số nhiệm vụ ngẫu nhiên ở NPC; xong mỗi nhiệm vụ nhận kinh nghiệm, Xu khóa và Xu theo cấp
            lúc nhận. Mục tiêu = số cố định + thêm mỗi cấp × cấp lúc nhận. Số mặc định theo game gốc.
          </Typography.Paragraph>
          <ConfigBar cfg={cfg} />
          {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
          {d && (
            <Form layout="inline" style={{ rowGap: 12 }}>
              <Form.Item label="NPC giao">
                <Select showSearch={searchLabel} value={d.npc} onChange={(v) => set((x) => void (x.npc = v))} options={[{ value: 0, label: 'Không có (tắt)' }, ...refs.npcOptions]} style={{ width: 'min(300px, calc(100vw - 150px))' }} />
              </Form.Item>
              <Form.Item label="Nhiệm vụ mỗi ngày">
                <IntInput min={1} max={100} width={80} value={d.per_day} onChange={(v) => set((x) => void (x.per_day = v))} />
              </Form.Item>
              <Form.Item label="Bậc cấp" tooltip="Cấp lúc nhận làm tròn xuống bội số của số này (ít nhất một bậc)">
                <IntInput min={1} max={65535} width={80} value={d.reward_step} onChange={(v) => set((x) => void (x.reward_step = v))} />
              </Form.Item>
            </Form>
          )}
        </Space>
      </Card>
      {d && (
        <Row gutter={[16, 16]}>
          {/* Bảng nhiệm vụ rộng (6 cột sửa được): để hết chiều ngang cho khỏi phải cuộn. */}
          <Col xs={24}>
            <Card size="small" title={`Nhiệm vụ (${quests.length})`}>
              <Space orientation="vertical" size={10} style={{ width: '100%' }}>
                {dupIds.size > 0 && <Alert type="error" showIcon title={`Mã trùng: ${[...dupIds].join(', ')}`} />}
                <Table<Keyed<DailyDef>> rowKey="_key" size="small" pagination={false} dataSource={keyed(quests)} columns={questCols} scroll={{ x: 'max-content' }} />
                <Button
                  size="small"
                  icon={<PlusOutlined />}
                  onClick={() => set((x) => void x.quest.push({ id: nextId(x.quest.map((q) => q.id)), name: 'Nhiệm vụ mới', text: 'Hoàn thành %d lần', kind: 'kill', count: 10, per_level: 0, enabled: true }))}
                >
                  Thêm nhiệm vụ
                </Button>
                <Hint>Mã 113 Nhặt xu, 116 Sử dụng vật phẩm là mã của game gốc; giữ nguyên mã của nhiệm vụ cũ.</Hint>
              </Space>
            </Card>
          </Col>
          <Col xs={24} xl={14} xxl={12}>
            <Card size="small" title="Thưởng theo cấp (mỗi nhiệm vụ)">
              <Space orientation="vertical" size={10} style={{ width: '100%' }}>
                <Table<Keyed<DailyReward>> rowKey="_key" size="small" pagination={false} dataSource={keyed(d.rewards)} columns={rewardCols} scroll={{ x: 'max-content' }} />
                <Button size="small" icon={<PlusOutlined />} onClick={() => set((x) => void x.rewards.push({ ...(x.rewards[x.rewards.length - 1] ?? { exp: 0, xu: 0, plain_xu: 0 }), level: (x.rewards[x.rewards.length - 1]?.level ?? 0) + 10 }))}>
                  Thêm mốc
                </Button>
                <Hint>Mốc theo cấp tăng dần; giữa và ngoài các mốc nội suy thẳng. Ví dụ theo bảng đang sửa:</Hint>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: '4px 16px', fontSize: 12.5 }} className="num">
                  {PREVIEW_LEVELS.map((lv) => {
                    const [exp, xu, plainXu] = rewardAt(d, lv)
                    return (
                      <span key={lv}>
                        cấp {lv}: {fmt(exp)} KN, {fmt(xu)} Xu khóa{plainXu > 0 && <>, {fmt(plainXu)} Xu</>}
                      </span>
                    )
                  })}
                </div>
              </Space>
            </Card>
          </Col>
        </Row>
      )}
    </Space>
  )
}
