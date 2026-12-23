import { useMemo, useState, type ReactNode } from 'react'
import { Button, Card, Col, InputNumber, Row, Segmented, Select, Space, Tag, Tooltip as AntTooltip, Typography } from 'antd'
import { AimOutlined, CalculatorOutlined, SafetyOutlined, SwapOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { CartesianGrid, Legend, Line, LineChart, ReferenceLine, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { hitOutcome, type Fighter, type HitOutcome } from '@/lib/hitCalc'
import { BRAND, CHART, chartProps, tint } from '@/theme'
import type { BattleRules } from '@/types/rules'
import { num } from './parts'

/** Một cột so sánh: tên, màu, luật. */
interface Column {
  key: 'origin' | 'live' | 'draft'
  label: string
  note: string
  color: string
  rules: BattleRules
}

/** Mẫu nhanh (số người chơi, quái trên production 11/12; các ô không đo được để bằng bên kia). */
const PRESETS: { label: string; a: Fighter; b: Fighter }[] = [
  { label: 'Hai bên ngang nhau', a: { acc: 1000, eva: 1000, crit: 30 }, b: { acc: 1000, eva: 1000, crit: 30 } },
  { label: 'Cùng 100% chí mạng', a: { acc: 1000, eva: 1000, crit: 100 }, b: { acc: 1000, eva: 1000, crit: 100 } },
  { label: '100% chí mạng đánh 120%', a: { acc: 1000, eva: 1000, crit: 100 }, b: { acc: 1000, eva: 1000, crit: 120 } },
  { label: 'Người mới (Chính xác 40) đánh quái Né tránh 1.365', a: { acc: 40, eva: 40, crit: 5 }, b: { acc: 1365, eva: 1365, crit: 0 } },
  { label: 'Chính xác 536 đánh Né tránh 1.803', a: { acc: 536, eva: 536, crit: 30 }, b: { acc: 1803, eva: 1803, crit: 6 } },
  { label: 'Chính xác 5.001 đánh quái Né tránh 1.365', a: { acc: 5001, eva: 5001, crit: 30 }, b: { acc: 1365, eva: 1365, crit: 0 } },
  { label: 'Quái Chính xác 3.796, chí mạng 50% đánh người', a: { acc: 3796, eva: 3796, crit: 50 }, b: { acc: 3033, eva: 3033, crit: 30 } },
]

/** Các dòng kết quả: tên, lấy số, số càng cao càng tốt cho bên đánh không, thang. */
const ROWS: { key: keyof HitOutcome; label: string; hint: string; good: boolean; max?: number }[] = [
  { key: 'miss', label: 'Đòn kiếm hụt', hint: 'Chính xác bên đánh so với Né tránh bên bị đánh', good: false },
  { key: 'skillMiss', label: 'Kỹ năng bị né', hint: '"Kỹ năng bị né theo" % tỉ lệ hụt của đòn kiếm', good: false },
  { key: 'crit', label: 'Đòn kiếm chí mạng', hint: 'Chí mạng bên đánh, theo công thức chí mạng', good: true },
  { key: 'skillCrit', label: 'Kỹ năng chí mạng', hint: '"Kỹ năng chí mạng theo" % của tỉ lệ đòn kiếm', good: true },
  { key: 'avgHit', label: 'Sát thương trung bình', hint: 'Mỗi đòn kiếm so với một đòn trúng thường: tính cả hụt và chí mạng', good: true, max: 200 },
]

const pct = (v: number) => `${num(v, 1)}%`

/** Chỉ so các ô hụt, chí mạng (ô khác như EXP không đổi kết quả bảng này). */
const HIT_KEYS = ['miss_mode', 'miss_scale', 'miss_k', 'miss_min', 'miss_max', 'skill_miss_rate', 'crit_mode', 'crit_k', 'crit_cap', 'crit_multiplier', 'skill_crit_rate'] as const
const same = (x: BattleRules, y: BattleRules) => HIT_KEYS.every((k) => x[k] === y[k])

/** Bảng tính thử: nhập chỉ số hai bên, so hụt và chí mạng theo game gốc, bản đang chạy và bản nháp, kèm hai đường cong. */
export function HitCalculator({ draft, live, origin }: { draft: BattleRules; live?: BattleRules; origin?: BattleRules }) {
  const [a, setA] = useState<Fighter>(PRESETS[0].a)
  const [b, setB] = useState<Fighter>(PRESETS[0].b)
  const [preset, setPreset] = useState<number | null>(0)

  const columns = useMemo(() => {
    const all: Column[] = []
    if (origin) all.push({ key: 'origin', label: 'Game gốc', note: 'world.toml, chưa ai sửa', color: CHART.axis, rules: origin })
    if (live) all.push({ key: 'live', label: 'Đang chạy', note: 'số server đang dùng', color: CHART.series[1], rules: live })
    if (!live || !same(live, draft)) all.push({ key: 'draft', label: 'Bản nháp', note: 'chưa áp dụng', color: BRAND.primary, rules: draft })
    // Hai bản luật giống hệt nhau (chưa ai sửa) thì gộp một cột: "Game gốc = Đang chạy".
    const out: Column[] = []
    for (const c of all) {
      const twin = out.find((o) => same(o.rules, c.rules))
      if (twin) Object.assign(twin, { key: c.key, label: `${twin.label} = ${c.label}`, note: c.note, color: c.color })
      else out.push({ ...c })
    }
    return out
  }, [origin, live, draft])

  const pick = (i: number) => {
    setPreset(i)
    setA(PRESETS[i].a)
    setB(PRESETS[i].b)
  }
  const edit = (side: 'a' | 'b', k: keyof Fighter, v: number) => {
    setPreset(null)
    ;(side === 'a' ? setA : setB)((f) => ({ ...f, [k]: v }))
  }

  return (
    <Card
      size="small"
      title={
        <Space size={8}>
          <CalculatorOutlined style={{ color: BRAND.primary }} />
          Tính thử và so sánh: hụt, chí mạng
        </Space>
      }
      extra={
        <Select
          size="small"
          style={{ width: 320 }}
          placeholder="Mẫu nhanh"
          value={preset}
          onChange={pick}
          options={PRESETS.map((p, i) => ({ value: i, label: p.label }))}
        />
      }
    >
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) auto minmax(0, 1fr)', gap: 12, alignItems: 'stretch' }}>
          <FighterBox title="Bên A" icon={<ThunderboltOutlined />} tone={BRAND.warning} value={a} onChange={(k, v) => edit('a', k, v)} />
          <div style={{ display: 'flex', alignItems: 'center' }}>
            <AntTooltip title="Đổi chỗ hai bên">
              <Button
                shape="circle"
                icon={<SwapOutlined />}
                onClick={() => {
                  setA(b)
                  setB(a)
                  setPreset(null)
                }}
              />
            </AntTooltip>
          </div>
          <FighterBox title="Bên B" icon={<SafetyOutlined />} tone={BRAND.info} value={b} onChange={(k, v) => edit('b', k, v)} />
        </div>

        <Row gutter={[16, 16]}>
          <Col xs={24} xxl={12}>
            <ResultTable title="A đánh B" columns={columns} atk={a} def={b} />
          </Col>
          <Col xs={24} xxl={12}>
            <ResultTable title="B đánh A" columns={columns} atk={b} def={a} />
          </Col>
        </Row>

        <Curves columns={columns} a={a} b={b} />
      </Space>
    </Card>
  )
}

function FighterBox({
  title,
  icon,
  tone,
  value,
  onChange,
}: {
  title: string
  icon: ReactNode
  tone: string
  value: Fighter
  onChange: (k: keyof Fighter, v: number) => void
}) {
  const field = (k: keyof Fighter, label: string, max: number, suffix?: string) => (
    <div style={{ minWidth: 0 }}>
      <Typography.Text style={{ fontSize: 12, color: BRAND.textMuted }}>{label}</Typography.Text>
      <InputNumber<number>
        min={0}
        max={max}
        value={value[k]}
        suffix={suffix}
        onChange={(v) => onChange(k, Number(v ?? 0))}
        formatter={(v) => (v == null ? '' : Number(v).toLocaleString('vi-VN'))}
        parser={(s) => Number((s ?? '').replace(/\D/g, ''))}
        style={{ width: '100%' }}
      />
    </div>
  )
  return (
    <div
      style={{
        background: tint(tone, 0.07),
        border: `1px solid ${tint(tone, 0.3)}`,
        borderTop: `3px solid ${tone}`,
        borderRadius: 8,
        padding: '10px 12px',
      }}
    >
      <Space size={6} style={{ marginBottom: 6 }}>
        <span style={{ color: tone }}>{icon}</span>
        <Typography.Text strong style={{ color: tone }}>
          {title}
        </Typography.Text>
      </Space>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, minmax(0, 1fr))', gap: 8 }}>
        {field('acc', 'Chính xác', 1_000_000)}
        {field('eva', 'Né tránh', 1_000_000)}
        {field('crit', 'Chí mạng', 1000, '%')}
      </div>
    </div>
  )
}

/** Bảng một chiều đánh: mỗi dòng một số, mỗi cột một bản luật, có thanh và chênh so với bản đang chạy. */
function ResultTable({ title, columns, atk, def }: { title: string; columns: Column[]; atk: Fighter; def: Fighter }) {
  const out = columns.map((c) => hitOutcome(c.rules, atk, def))
  const liveIdx = columns.findIndex((c) => c.key === 'live')
  const grid = `minmax(130px, 1.1fr) repeat(${columns.length}, minmax(0, 1fr))`
  return (
    <div style={{ border: `1px solid ${BRAND.border}`, borderRadius: 8, overflow: 'hidden' }}>
      <div style={{ display: 'grid', gridTemplateColumns: grid, background: BRAND.head, padding: '8px 12px', gap: 12, alignItems: 'end' }}>
        <Space size={6}>
          <AimOutlined style={{ color: BRAND.goldSoft }} />
          <Typography.Text strong style={{ color: BRAND.goldSoft }}>
            {title}
          </Typography.Text>
        </Space>
        {columns.map((c) => (
          <div key={c.key} style={{ minWidth: 0 }}>
            <Space size={6}>
              <span style={{ width: 8, height: 8, borderRadius: 4, background: c.color, display: 'inline-block' }} />
              <Typography.Text strong style={{ fontSize: 13 }}>
                {c.label}
              </Typography.Text>
            </Space>
            <div style={{ fontSize: 11, color: BRAND.textMuted }}>{c.note}</div>
          </div>
        ))}
      </div>
      {ROWS.map((r, i) => (
        <div
          key={r.key}
          style={{
            display: 'grid',
            gridTemplateColumns: grid,
            gap: 12,
            padding: '8px 12px',
            alignItems: 'center',
            borderTop: i ? `1px solid ${BRAND.border}` : undefined,
            background: r.key === 'avgHit' ? tint(BRAND.primary, 0.05) : undefined,
          }}
        >
          <AntTooltip title={r.hint} placement="topLeft">
            <Typography.Text style={{ fontSize: 13, color: BRAND.textSoft, cursor: 'help' }}>{r.label}</Typography.Text>
          </AntTooltip>
          {columns.map((c, ci) => {
            const v = out[ci][r.key]
            const base = liveIdx >= 0 && c.key === 'draft' ? out[liveIdx][r.key] : undefined
            return <Meter key={c.key} value={v} color={c.color} max={r.max ?? 100} delta={base == null ? undefined : v - base} good={r.good} />
          })}
        </div>
      ))}
    </div>
  )
}

/** Thanh ngang + số %, kèm chênh (▲/▼, xanh khi có lợi cho bên đánh). */
function Meter({ value, color, max, delta, good }: { value: number; color: string; max: number; delta?: number; good: boolean }) {
  const w = Math.max(0, Math.min(value / max, 1)) * 100
  const showDelta = delta != null && Math.abs(delta) >= 0.05
  const better = showDelta && (delta! > 0) === good
  return (
    <div style={{ minWidth: 0 }}>
      <Space size={6} align="baseline" wrap={false}>
        <span className="num" style={{ fontWeight: 600, color: BRAND.text }}>
          {pct(value)}
        </span>
        {showDelta && (
          <span className="num" style={{ fontSize: 11, color: better ? BRAND.success : BRAND.error }}>
            {delta! > 0 ? '▲' : '▼'} {num(Math.abs(delta!), 1)}
          </span>
        )}
      </Space>
      <div style={{ height: 6, borderRadius: 3, background: BRAND.surfaceAlt, marginTop: 4, overflow: 'hidden' }}>
        <div style={{ width: `${w}%`, height: '100%', borderRadius: 3, background: color, transition: 'width .2s' }} />
      </div>
    </div>
  )
}

/** Hai đường cong theo bên B: hụt theo Né tránh, chí mạng theo Chí mạng, giữ chỉ số bên A; vạch đứng là số đang nhập. */
function Curves({ columns, a, b }: { columns: Column[]; a: Fighter; b: Fighter }) {
  const [what, setWhat] = useState<'miss' | 'crit'>('miss')
  const data = useMemo(() => {
    const top = what === 'miss' ? Math.max(b.eva * 2, a.acc * 4, 100) : Math.max(b.crit * 2, a.crit * 2, 150)
    const step = top / 40
    return Array.from({ length: 41 }, (_, i) => {
      const x = Math.round(i * step)
      const row: Record<string, number> = { x }
      for (const c of columns) {
        const r = hitOutcome(c.rules, a, what === 'miss' ? { ...b, eva: x } : { ...b, crit: x })
        row[c.key] = what === 'miss' ? r.miss : r.crit
      }
      return row
    })
  }, [what, columns, a, b])
  const label = (k: string) => columns.find((c) => c.key === k)?.label ?? k
  const marker = what === 'miss' ? b.eva : b.crit

  return (
    <div style={{ border: `1px solid ${BRAND.border}`, borderRadius: 8, padding: '10px 12px' }}>
      <Space style={{ width: '100%', justifyContent: 'space-between' }} wrap>
        <Typography.Text style={{ color: BRAND.textSoft, fontSize: 13 }}>
          {what === 'miss'
            ? `A (Chính xác ${num(a.acc, 0)}) đánh hụt bao nhiêu khi Né tránh của B đổi`
            : `A (Chí mạng ${num(a.crit, 0)}%) chí mạng bao nhiêu khi Chí mạng của B đổi`}
          {' · vạch đứng là số đang nhập'}
        </Typography.Text>
        <Segmented
          size="small"
          value={what}
          onChange={(v) => setWhat(v as 'miss' | 'crit')}
          options={[
            { value: 'miss', label: 'Hụt' },
            { value: 'crit', label: 'Chí mạng' },
          ]}
        />
      </Space>
      <div style={{ height: 260, marginTop: 8 }}>
        <ResponsiveContainer>
          <LineChart data={data} margin={{ top: 8, right: 16, bottom: 4, left: 0 }}>
            <CartesianGrid {...chartProps.grid} />
            <XAxis
              dataKey="x"
              type="number"
              domain={[0, 'dataMax']}
              {...chartProps.axis}
              tickFormatter={(v) => (what === 'crit' ? `${v}%` : Number(v).toLocaleString('vi-VN'))}
            />
            <YAxis {...chartProps.axis} width={48} domain={[0, 100]} tickFormatter={(v) => `${v}%`} />
            <Tooltip
              {...chartProps.tooltip}
              labelFormatter={(x) => (what === 'miss' ? `Né tránh B ${Number(x).toLocaleString('vi-VN')}` : `Chí mạng B ${x}%`)}
              formatter={(v, k) => [pct(Number(v)), label(String(k))]}
            />
            <Legend formatter={(k) => label(String(k))} wrapperStyle={{ fontSize: 12 }} />
            <ReferenceLine x={marker} stroke={BRAND.info} strokeDasharray="4 4" />
            {columns.map((c) => (
              <Line
                key={c.key}
                type="monotone"
                dataKey={c.key}
                stroke={c.color}
                strokeWidth={c.key === 'draft' ? 2.5 : 2}
                strokeDasharray={c.key === 'origin' ? '5 4' : undefined}
                dot={false}
                isAnimationActive={false}
              />
            ))}
          </LineChart>
        </ResponsiveContainer>
      </div>
      {columns.length > 1 && (
        <Space size={6} wrap style={{ marginTop: 4 }}>
          {columns.map((c) => (
            <Tag key={c.key} color={tint(c.color, 0.18)} style={{ color: BRAND.text, border: `1px solid ${tint(c.color, 0.5)}` }}>
              {c.label}: {formula(c.rules, what)}
            </Tag>
          ))}
        </Space>
      )}
    </div>
  )
}

/** Công thức của một bản luật bằng chữ ngắn. */
function formula(r: BattleRules, what: 'miss' | 'crit'): string {
  if (what === 'miss')
    return (r.miss_mode ?? 'logistic') === 'ratio'
      ? `tỉ lệ, k ${num(r.miss_k ?? 3)}, ${r.miss_min ?? 0}–${r.miss_max ?? 100}%`
      : `hiệu số, thang ${num(r.miss_scale)}${(r.miss_min ?? 0) > 0 || (r.miss_max ?? 100) < 100 ? `, ${r.miss_min ?? 0}–${r.miss_max ?? 100}%` : ''}`
  return (r.crit_mode ?? 'flat') === 'ratio' ? `chia, k ${num(r.crit_k ?? 100)}, trần ${r.crit_cap}%` : `bên đánh, trần ${r.crit_cap}%`
}
