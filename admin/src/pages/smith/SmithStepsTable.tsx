import { useState } from 'react'
import { Segmented, Select, Space, Switch, Table, Tooltip, Typography, type TableColumnsType } from 'antd'
import { IntInput, fmt } from '@/components/config/fields'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import type { SmithRules, SmithStep } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { GEAR_KINDS, STONE_MAX, needFor, rateFor, stoneValue, stonesText, valueForCap, type GearKind } from './smithMath'

const FEE_MAX = 1_000_000_000
const NEED_MAX = 2 ** 40
const STONE_OPTIONS = Array.from({ length: STONE_MAX }, (_, i) => ({ value: i + 1, label: `Đá cấp ${i + 1}` }))

/** Bảng 16 lần nâng: R, trần, phí theo loại, Lượng Cẩn thận; cột xám tính sẵn theo công thức của server. */
export function SmithStepsTable({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const [stone, setStone] = useState(6)
  const [kind, setKind] = useState<GearKind>('ring')
  const s = cfg.draft
  if (!s) return null
  const def = cfg.info?.default.steps
  const set = (i: number, fn: (st: SmithStep) => void) => mutate(cfg, (d) => fn(d.steps[i]))
  const changed = (i: number, k: keyof SmithStep) => def?.[i] != null && def[i][k] !== s.steps[i]?.[k]
  const num = (k: Exclude<keyof SmithStep, 'typed'>, label: string, max: number, width = 78, min = 0) => ({
    title: label,
    key: k,
    width: width + 8,
    render: (_: unknown, st: SmithStep, i: number) => (
      <IntInput
        size="small"
        aria-label={`${label} lần nâng +${i}`}
        min={min}
        max={max}
        width={width}
        value={st[k]}
        status={changed(i, k) ? 'warning' : undefined}
        onChange={(v) => set(i, (x) => void (x[k] = v))}
      />
    ),
  })

  const columns: TableColumnsType<Keyed<SmithStep>> = [
    {
      title: 'Lần nâng',
      key: 'n',
      fixed: 'left',
      width: 76,
      render: (_, __, i) => (
        <Typography.Text strong className="num">
          +{i}→+{i + 1}
        </Typography.Text>
      ),
    },
    num('need', 'R (nhẫn)', NEED_MAX, 96, 1),
    {
      title: <Tooltip title="Bật: R của áo, nón, giày và vũ khí nhân theo hệ số bên dưới. Tắt: mọi loại cùng R.">Theo loại</Tooltip>,
      key: 'typed',
      width: 64,
      render: (_, st, i) => (
        <Switch size="small" aria-label={`R theo loại lần nâng +${i}`} checked={st.typed} onChange={(v) => set(i, (x) => void (x.typed = v))} />
      ),
    },
    num('need_armor', 'R áo (0: theo nhẫn)', NEED_MAX, 96),
    num('need_weapon', 'R vũ khí (0: theo nhẫn)', NEED_MAX, 96),
    {
      title: 'Trần %',
      key: 'cap',
      width: 72,
      render: (_, st, i) => {
        const up = i > 0 && st.cap > s.steps[i - 1].cap
        return (
          <Tooltip title={up ? 'Trần không được cao hơn dòng trên' : undefined}>
            <IntInput
              size="small"
              aria-label={`Trần % lần nâng +${i}`}
              min={1}
              max={100}
              width={58}
              value={st.cap}
              status={up ? 'error' : changed(i, 'cap') ? 'warning' : undefined}
              onChange={(v) => set(i, (x) => void (x.cap = v))}
            />
          </Tooltip>
        )
      },
    },
    num('fee_ring', 'Phí nhẫn', FEE_MAX),
    num('fee_armor', 'Phí áo', FEE_MAX),
    num('fee_weapon', 'Phí vũ khí', FEE_MAX),
    num('luong', 'Lượng Cẩn thận', FEE_MAX, 60),
    {
      title: 'R',
      key: 'r',
      className: 'col-computed',
      render: (_, st) => <span className="num">{fmt(needFor(s, st, kind))}</span>,
    },
    {
      title: <Tooltip title="Giá trị đá ít nhất (tính bằng Đá cấp 1) của loại món đang chọn để chạm trần: ⌈trần × R ÷ 100⌉. Rê chuột xem số viên ít nhất.">Đá cho trần</Tooltip>,
      key: 'capv',
      className: 'col-computed',
      render: (_, st) => {
        const v = valueForCap(s, st, kind)
        return (
          <Tooltip title={stonesText(v)}>
            <span className="num">{fmt(v)}</span>
          </Tooltip>
        )
      },
    },
    {
      title: <Tooltip title={`Tỉ lệ Thường khi bỏ đúng 1 viên Đá cấp ${stone}`}>1 viên cấp {stone}</Tooltip>,
      key: 'one',
      className: 'col-computed',
      render: (_, st) => <span className="num">{rateFor(s, st, kind, stoneValue(stone))}%</span>,
    },
    {
      title: <Tooltip title="Trần khi chọn Cẩn thận: trần × hệ số Cẩn thận, tối đa 100%">Cẩn thận</Tooltip>,
      key: 'careful',
      className: 'col-computed',
      render: (_, st) => (
        <span className="num">{Math.min(100, Math.floor((st.cap * s.careful[0]) / Math.max(1, s.careful[1])))}%</span>
      ),
    },
  ]

  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space wrap size={8} style={{ justifyContent: 'space-between', width: '100%' }}>
        <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
          Tỉ lệ = min(trần, giá trị đá × 100 ÷ R), giá trị Đá cấp k = 4^(k−1) Đá cấp 1. Cột xám tính sẵn cho loại món đang chọn.
          Ô viền vàng là khác mặc định.
        </Typography.Text>
        <Space size={8} wrap>
          <Segmented<GearKind>
            size="small"
            value={kind}
            onChange={setKind}
            options={GEAR_KINDS.map((g) => ({ value: g.kind, label: g.label }))}
          />
          <Select size="small" aria-label="Cấp đá của cột %" value={stone} onChange={setStone} options={STONE_OPTIONS} style={{ width: 118 }} />
        </Space>
      </Space>
      <Table<Keyed<SmithStep>>
        rowKey="_key"
        size="small"
        pagination={false}
        dataSource={keyed(s.steps)}
        columns={columns}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Bảng phải có đúng 16 dòng' }}
      />
    </Space>
  )
}
