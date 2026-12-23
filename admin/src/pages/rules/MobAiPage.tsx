import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { App, Button, Card, Collapse, Descriptions, InputNumber, Slider, Space, Spin, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, SplitCellsOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { LEVEL_TOP, mobAiErrors, personalityOf, removeTier, splitTier, tierLabel, tierOf, tierRange } from '@/lib/mobAi'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminMobAiService } from '@/services/adminMobAi.service'
import type { MobStats } from '@/types'
import type { AiWeights, MobAiRules } from '@/types/rules'
import { RulesShell } from './parts'

/**
 * Độ khôn % (0–100) của các bộ trọng số, hỏi server một lần cho cả trang; giữ số cũ trong lúc hỏi lại, trừ khi số bộ đã
 * khác (vừa tách hay bỏ bậc: số cũ lệch hàng).
 */
export function useSmartness(list: AiWeights[]) {
  const q = useQuery({
    queryKey: ['mob-ai-smart', JSON.stringify(list)],
    queryFn: () => AdminMobAiService.smartness(list),
    enabled: list.length > 0,
    placeholderData: keepPreviousData,
    staleTime: Infinity,
  })
  return { data: q.data?.length === list.length ? q.data : undefined, error: q.error }
}

const MARKS = { 0: '0%', 20: '20', 40: '40', 60: '60', 80: '80', 100: '100%' }

/**
 * Thanh độ khôn của một bộ trọng số: kéo xong thì server nhân tính cách `base` cho độ khôn đó (`POST /config/mob-ai/weights`)
 * rồi gọi `onChange`. `base` là tính cách mặc định ([`personalityOf`]), không phải `value`: `value` có thể toàn 0 (vừa kéo về 0%)
 * hay là bộ chấm đều (vừa kéo trên ~80%), nhân tiếp từ nó thì kẹt ở 0 hay mất tính cách.
 */
export function SmartControl({
  smart,
  base,
  onChange,
  width = 320,
}: {
  smart: number | undefined
  base: AiWeights
  onChange: (ai: AiWeights) => void
  width?: number
}) {
  const { message } = App.useApp()
  const [drag, setDrag] = useState<number | null>(null)
  const [busy, setBusy] = useState(false)
  const apply = async (v: number) => {
    setBusy(true)
    try {
      const r = await AdminMobAiService.weights(base, v)
      onChange(r.ai)
      if (Math.abs(r.smart - v) >= 1) message.info(`Gần nhất làm được: ${r.smart}%`)
    } catch (e) {
      message.error(errorMessage(e, 'Không tính được trọng số'))
    } finally {
      setBusy(false)
      setDrag(null)
    }
  }
  const shown = drag ?? smart
  return (
    <Space size={12} align="center">
      <Slider
        aria-label="Độ khôn"
        min={0}
        max={100}
        marks={MARKS}
        value={shown ?? 0}
        disabled={busy || smart == null}
        onChange={(v) => setDrag(v)}
        onChangeComplete={(v) => void apply(v)}
        tooltip={{ formatter: (v) => `${v}%` }}
        style={{ width, margin: '0 8px 12px' }}
      />
      <InputNumber<number>
        aria-label="Độ khôn %"
        min={0}
        max={100}
        precision={0}
        suffix="%"
        value={shown == null ? null : Math.round(shown)}
        disabled={busy || smart == null}
        onPressEnter={(e) => void apply(Number((e.target as HTMLInputElement).value.replace(/[^\d.]/g, '')) || 0)}
        onBlur={(e) => {
          const v = Number(e.target.value.replace(/[^\d.]/g, ''))
          if (smart != null && Number.isFinite(v) && Math.round(v) !== Math.round(smart)) void apply(Math.min(100, Math.max(0, v)))
        }}
        style={{ width: 90 }}
      />
      {busy && <Spin size="small" />}
    </Space>
  )
}

/** Trọng số chi tiết của một bộ (chỉ xem; sửa tay trong world.toml). */
function WeightsView({ ai }: { ai: AiWeights }) {
  const [sword, heart, yin, peach, drop, star, gold] = ai.piece
  return (
    <Descriptions size="small" column={4} bordered>
      <Descriptions.Item label="Kiếm">{sword}</Descriptions.Item>
      <Descriptions.Item label="Tim">{heart}</Descriptions.Item>
      <Descriptions.Item label="Âm dương">{yin}</Descriptions.Item>
      <Descriptions.Item label="Đào">{peach}</Descriptions.Item>
      <Descriptions.Item label="Giọt">{drop}</Descriptions.Item>
      <Descriptions.Item label="Sao">{star}</Descriptions.Item>
      <Descriptions.Item label="Vàng">{gold}</Descriptions.Item>
      <Descriptions.Item label="Chuỗi rơi">{ai.cascade}</Descriptions.Item>
      <Descriptions.Item label="Thêm lượt">{ai.extra_turn}</Descriptions.Item>
      <Descriptions.Item label="Nước đầu khi quét">{ai.first_found}</Descriptions.Item>
    </Descriptions>
  )
}

type Row = { key: string; index: number | 'boss'; label: string; ai: AiWeights; smart?: number; mobs: MobStats[] }

/**
 * Trận & nhân vật › Độ khôn quái (khoá `mob_ai`, `[[ai_tier]]` + `[ai_boss]` của world.toml): bậc theo cấp quái và boss, mỗi
 * bậc một thanh độ khôn 0–100%. Quái tự đặt độ khôn riêng ở màn Quái › Chỉ số quái.
 */
export function MobAiPage() {
  const cfg = useConfigDraft<MobAiRules>('mob_ai')
  const mobs = useConfigDraft<MobStats[]>('mobs')
  const set = (fn: (d: MobAiRules) => void) => mutate(cfg, fn)
  const r = cfg.draft
  const list = r ? [...r.tiers.map((t) => t.ai), r.boss] : []
  const smart = useSmartness(list)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Quái chọn nước đổi viên theo điểm của từng nước rồi bốc thăm: độ khôn 0% là chọn bừa, 100% là lúc nào cũng chọn nước tốt nhất
          (ăn nhiều viên, được thêm lượt). Quái thường theo bậc của cấp, boss bản đồ theo dòng Boss, quái tự đặt độ khôn riêng (màn
          Quái › Chỉ số quái) theo số của nó. Số mới áp dụng <b>từ nước sau</b>, kể cả trận đang đánh.
        </>
      }
    >
      {(d) => {
        const err = mobAiErrors(d)
        const def = cfg.info?.default ?? d
        const all = mobs.draft ?? []
        const rows: Row[] = [
          ...d.tiers.map((t, i) => ({
            key: `t${i}`,
            index: i,
            label: tierLabel(d, i),
            ai: t.ai,
            smart: smart.data?.[i],
            mobs: all.filter((m) => !m.boss && !m.ai && tierOf(d, m.level) === i),
          })),
          { key: 'boss', index: 'boss', label: 'Boss bản đồ (mọi cấp)', ai: d.boss, smart: smart.data?.[d.tiers.length], mobs: all.filter((m) => m.boss && !m.ai) },
        ]
        const own = all.filter((m) => m.ai)
        const columns: TableColumnsType<Row> = [
          {
            title: 'Bậc',
            key: 'label',
            width: 230,
            render: (_, row) =>
              row.index === 'boss' ? (
                <b>{row.label}</b>
              ) : (
                <Space orientation="vertical" size={2}>
                  <b>{row.label}</b>
                  {row.index < d.tiers.length - 1 ? (
                    <Space size={6}>
                      <Typography.Text type="secondary">tới cấp</Typography.Text>
                      <IntInput
                        aria-label="Tới cấp"
                        min={tierRange(d, row.index).from}
                        max={LEVEL_TOP - 1}
                        width={90}
                        status={err[row.index] ? 'error' : undefined}
                        value={d.tiers[row.index].max_level}
                        onChange={(v) => set((x) => void (x.tiers[row.index as number].max_level = v))}
                      />
                    </Space>
                  ) : (
                    <Typography.Text type="secondary">mọi cấp từ đây trở lên</Typography.Text>
                  )}
                  {err[row.index] && <Typography.Text type="danger">{err[row.index]}</Typography.Text>}
                </Space>
              ),
          },
          {
            title: 'Độ khôn',
            key: 'smart',
            render: (_, row) => (
              <SmartControl
                smart={row.smart}
                base={personalityOf(def, row.index === 'boss' ? 'boss' : tierRange(d, row.index).from)}
                onChange={(ai) =>
                  set((x) => {
                    if (row.index === 'boss') x.boss = ai
                    else x.tiers[row.index].ai = ai
                  })
                }
              />
            ),
          },
          {
            title: 'Quái theo bậc',
            key: 'mobs',
            width: 260,
            render: (_, row) =>
              row.mobs.length ? (
                <Tooltip title={row.mobs.map((m) => `${m.name} (cấp ${m.level})`).join(', ')}>
                  <span>
                    {row.mobs.length} quái: {row.mobs.slice(0, 3).map((m) => m.name).join(', ')}
                    {row.mobs.length > 3 ? '…' : ''}
                  </span>
                </Tooltip>
              ) : (
                <Typography.Text type="secondary">không có quái nào</Typography.Text>
              ),
          },
          {
            title: '',
            key: 'act',
            width: 90,
            render: (_, row) =>
              row.index === 'boss' ? null : (
                <Space size={0}>
                  <Tooltip title="Tách đôi bậc này (thêm một bậc)">
                    <Button type="text" size="small" icon={<SplitCellsOutlined />} aria-label="Tách bậc" onClick={() => set((x) => void splitTier(x, row.index as number))} />
                  </Tooltip>
                  <Tooltip title={d.tiers.length > 1 ? 'Bỏ bậc này: quái của nó sang bậc sau' : 'Phải còn ít nhất một bậc'}>
                    <Button
                      type="text"
                      size="small"
                      danger
                      icon={<DeleteOutlined />}
                      aria-label="Bỏ bậc"
                      disabled={d.tiers.length <= 1}
                      onClick={() => set((x) => void removeTier(x, row.index as number))}
                    />
                  </Tooltip>
                </Space>
              ),
          },
        ]
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              Độ khôn đo như đã đo quái game gốc: điểm mỗi nước = số viên kiếm, tim, âm dương, đào của đợt đầu, cộng 10 nếu được thêm
              lượt; độ khôn = nước quái chọn hơn trung bình bao nhiêu so với nước tốt nhất. Game gốc: quái cấp 7–29 khôn 33–45%, 30–46
              khoảng 50%, 47–83 khoảng 64%, từ 85 khoảng 80%, boss 80–86%. Kéo thanh thì giữ "tính cách" mặc định của bậc (thích kiếm hơn tim
              bao nhiêu…, theo world.toml), chỉ đổi độ chắc tay; trên khoảng 80% thì quái chuyển sang chấm đúng theo thước đo, kéo về thấp
              lại có tính cách cũ.
            </Explain>
            {smart.error && <Typography.Text type="danger">{errorMessage(smart.error, 'Không tính được độ khôn')}</Typography.Text>}
            <Card size="small" title="Bậc theo cấp quái">
              <Table<Row> rowKey="key" size="small" pagination={false} columns={columns} dataSource={rows} />
            </Card>
            {own.length > 0 && (
              <Typography.Text type="secondary">
                Tự đặt độ khôn riêng (không theo bảng trên):{' '}
                {own.map((m) => (
                  <Tag key={m.id}>
                    {m.name} (cấp {m.level})
                  </Tag>
                ))}
              </Typography.Text>
            )}
            <Collapse
              size="small"
              items={[
                {
                  key: 'w',
                  label: 'Trọng số chi tiết (chỉ xem)',
                  children: (
                    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                      {rows.map((row) => (
                        <div key={row.key}>
                          <Typography.Text strong>{row.label}</Typography.Text>
                          <WeightsView ai={row.ai} />
                        </div>
                      ))}
                    </Space>
                  ),
                },
              ]}
            />
          </Space>
        )
      }}
    </RulesShell>
  )
}
