import type { ReactNode } from 'react'
import { Alert, Card, Select, Space, Table, Tag, Tooltip, Typography } from 'antd'
import { LockOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Explain } from '@/components/config/Explain'
import { IntInput, fmt } from '@/components/config/fields'
import { statColor } from '@/components/GameCells'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { ATTACK_STATS, ELEMENT_LIMITS, POTENTIAL_NAMES, elementErrors, elementStats, potentialsAt, type ElementField } from '@/lib/elements'
import { mutate } from '@/pages/drops/BandsEditor'
import { BRAND } from '@/theme'
import type { CharacterRules, ElementDef } from '@/types/rules'
import { DecimalInput, num } from './parts'

/** Cấp ví dụ của dòng "Người chơi thấy". */
const SAMPLE_LEVEL = 60

type Row = { key: string; label: ReactNode; extra?: string; cell: (e: ElementDef, i: number) => ReactNode }

/**
 * Hệ số theo hệ (khoá `elements`, `[[element]]` của world.toml): tiềm năng gốc, công thức tấn công, HP, chính xác, né
 * tránh, chí mạng của Hỏa, Lôi, Thủy. Mỗi hệ một cột; tên hệ chỉ sửa trong world.toml (client tự vẽ tên hệ). Dòng cuối tính
 * thử chỉ số không đồ theo cả `[character]` đang sửa trên cùng trang.
 */
export function ElementsCard({ cfg, rules }: { cfg: ConfigDraft<ElementDef[]>; rules: CharacterRules | null }) {
  const set = (i: number, fn: (e: ElementDef) => void) => mutate(cfg, (d) => fn(d[i]))
  const list = cfg.draft
  const L = ELEMENT_LIMITS
  const errOf = (e: ElementDef, f: ElementField) => elementErrors(e)[f]
  const status = (e: ElementDef, f: ElementField) => (errOf(e, f) ? ('error' as const) : undefined)
  const decimal = (f: 'attack_mul' | 'attack_power_mul' | 'attack_add' | 'accuracy_per_agility' | 'evasion_per_agility', max: number, step: number) => (e: ElementDef, i: number) => (
    <DecimalInput step={step} max={max} status={status(e, f)} value={e[f]} onChange={(v) => set(i, (x) => void (x[f] = v))} />
  )
  const rows: Row[] = [
    {
      key: 'name',
      label: (
        <Space size={6}>
          <LockOutlined style={{ color: BRAND.textMuted }} />
          Tên hệ
        </Space>
      ),
      extra: 'Chỉ sửa trong world.toml: client tự vẽ tên hệ, server chỉ dùng trong lời Pháp sư',
      cell: (e) => <Tag style={{ marginInlineEnd: 0 }}>{e.name}</Tag>,
    },
    {
      key: 'start',
      label: 'Tiềm năng gốc',
      extra: `Cộng vào mọi nhân vật của hệ, cả nhân vật đã tạo; 0–${fmt(L.startMax)} mỗi ô`,
      cell: (e, i) => (
        <Space orientation="vertical" size={4}>
          {POTENTIAL_NAMES.map((n, k) => (
            <Space key={n} size={6}>
              <span style={{ color: statColor(n), display: 'inline-block', width: 72 }}>{n}</span>
              <IntInput max={L.startMax} width={80} status={status(e, 'start')} value={e.start[k]} onChange={(v) => set(i, (x) => void (x.start[k] = v))} />
            </Space>
          ))}
        </Space>
      ),
    },
    {
      key: 'attack_stat',
      label: 'Tấn công theo',
      cell: (e, i) => (
        <Select
          value={e.attack_stat}
          status={status(e, 'attack_stat')}
          onChange={(v) => set(i, (x) => void (x.attack_stat = v))}
          options={ATTACK_STATS.map((s) => ({ value: s.value, label: s.label }))}
          style={{ width: 120 }}
        />
      ),
    },
    { key: 'attack_mul', label: 'Hệ số tấn công', extra: `× tiềm năng tấn công; 0–${L.mulMax}`, cell: decimal('attack_mul', L.mulMax, 0.05) },
    { key: 'attack_power_mul', label: 'Tấn công thêm mỗi Cường Lực', extra: `0–${L.mulMax}`, cell: decimal('attack_power_mul', L.mulMax, 0.01) },
    { key: 'attack_add', label: 'Tấn công cộng thẳng', extra: `0–${fmt(L.addMax)}`, cell: decimal('attack_add', L.addMax, 1) },
    {
      key: 'hp_per_vitality',
      label: 'HP mỗi Thể Lực',
      extra: `1–${fmt(L.hpMax)}`,
      cell: (e, i) => <IntInput min={1} max={L.hpMax} width={100} status={status(e, 'hp_per_vitality')} value={e.hp_per_vitality} onChange={(v) => set(i, (x) => void (x.hp_per_vitality = v))} />,
    },
    { key: 'accuracy_per_agility', label: 'Chính xác mỗi Thân Pháp', extra: `0–${L.mulMax}`, cell: decimal('accuracy_per_agility', L.mulMax, 0.1) },
    { key: 'evasion_per_agility', label: 'Né tránh mỗi Thân Pháp', extra: `0–${L.mulMax}`, cell: decimal('evasion_per_agility', L.mulMax, 0.1) },
    {
      key: 'crit_agility_divisor',
      label: 'Thân Pháp cho 1% chí mạng',
      extra: `${L.critDivMin}–${fmt(L.critDivMax)}; chí mạng gốc và trần ở khung Chỉ số nhân vật`,
      cell: (e, i) => (
        <DecimalInput
          min={L.critDivMin}
          max={L.critDivMax}
          step={0.5}
          status={status(e, 'crit_agility_divisor')}
          value={e.crit_agility_divisor}
          onChange={(v) => set(i, (x) => void (x.crit_agility_divisor = v))}
        />
      ),
    },
  ]
  if (rules) {
    const seen = (e: ElementDef, level: number, main: number) => {
      const s = elementStats(e, rules, potentialsAt(e, rules, level, main))
      return (
        <Typography.Text style={{ fontSize: 12 }}>
          Tấn công {fmt(s.attack)} · HP {fmt(s.maxHp)} · Chính xác {fmt(s.accuracy)} · Né {fmt(s.evasion)} · Chí mạng {s.crit}%
        </Typography.Text>
      )
    }
    rows.push(
      { key: 'level1', label: 'Cấp 1 (chưa cộng điểm)', cell: (e) => seen(e, 1, -1) },
      {
        key: 'levelN',
        label: `Cấp ${SAMPLE_LEVEL}, dồn hết điểm vào tiềm năng tấn công`,
        cell: (e) => seen(e, SAMPLE_LEVEL, ATTACK_STATS.find((s) => s.value === e.attack_stat)?.index ?? 0),
      },
    )
  }
  const bad = (list ?? []).flatMap((e) => Object.values(elementErrors(e)).map((t) => `${e.name}: ${t}`))
  return (
    <Card title="Hệ số theo hệ">
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Mỗi hệ (Hỏa, Lôi, Thủy) có tiềm năng gốc và hệ số riêng; phần chung cho mọi hệ ở khung Chỉ số nhân vật bên trên. Không thêm, bỏ hệ được (tạo nhân vật chỉ có ba hệ). Server tính chỉ số mỗi
          lần đọc nhân vật: lưu xong mọi người online nhận lại CharacterInfo (đang trong trận thì khi trận xong).
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {list != null && (
          <>
            <Alert
              type="warning"
              showIcon
              title="Tiềm năng gốc không chỉ cho nhân vật mới"
              description="Tiềm năng của nhân vật = tiềm năng gốc của hệ + điểm đã cộng (+ Thể Lực mỗi cấp), tính lại mỗi lần đọc. Đổi tiềm năng gốc là đổi ngay chỉ số của mọi nhân vật hệ đó, kể cả nhân vật đã tạo."
            />
            <Explain title="Cách tính">
              Tấn công = ⌊hệ số tấn công × tiềm năng tấn công + tấn công thêm × Cường Lực + cộng thẳng⌋ + đồ. HP = HP mỗi Thể Lực × Thể Lực + đồ. Chính xác, né tránh = hệ số × Thân Pháp + đồ. Chí mạng
              = ⌊min(chí mạng gốc + Thân Pháp / số Thân Pháp cho 1%, trần)⌋% + đồ.{' '}
              {list.map((e) => `${e.name}: tấn công theo ${ATTACK_STATS.find((s) => s.value === e.attack_stat)?.label ?? e.attack_stat} × ${num(e.attack_mul, 4)}`).join('; ')}.
            </Explain>
            {bad.length > 0 && <Alert type="error" showIcon title="Ô ngoài khoảng" description={bad.join(' · ')} />}
            <Table<Row>
              size="small"
              bordered
              pagination={false}
              rowKey="key"
              dataSource={rows}
              scroll={{ x: 'max-content' }}
              columns={[
                {
                  title: 'Ô',
                  key: 'label',
                  width: 240,
                  render: (_, r) => (
                    <Space orientation="vertical" size={0}>
                      <span>{r.label}</span>
                      {r.extra && (
                        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                          {r.extra}
                        </Typography.Text>
                      )}
                    </Space>
                  ),
                },
                ...list.map((e, i) => ({
                  title: (
                    <Tooltip title={`Mã hệ ${e.id}`}>
                      <b>{e.name}</b>
                    </Tooltip>
                  ),
                  key: String(e.id),
                  render: (_: unknown, r: Row) => r.cell(e, i),
                })),
              ]}
            />
          </>
        )}
      </Space>
    </Card>
  )
}
