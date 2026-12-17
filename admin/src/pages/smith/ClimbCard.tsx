import { useState } from 'react'
import { Card, Select, Space, Switch, Table, Tooltip, Typography } from 'antd'
import { Hint } from '@/components/config/fields'
import type { SmithRules } from '@/types'
import { BRAND, GAME } from '@/theme'
import { CHARM_TIERS, climbTable, stonesForStep, type ClimbCost } from './climb'
import { GEAR_KINDS, plusMaxOf, type GearKind } from './smithMath'

/** Số trung bình: dưới 10 giữ một chữ số thập phân, lớn hơn làm tròn. */
const avg = (v: number) => (v > 0 && v < 0.05 ? '< 0,1' : v.toLocaleString('vi-VN', { maximumFractionDigits: v < 10 ? 1 : 0 }))

const never = (
  <Tooltip title="Có một lần nâng tỉ lệ 0% với cách nâng này (đá quá ít so với độ khó, hay tỉ lệ tối đa 0%)">
    <Typography.Text type="danger">không lên được</Typography.Text>
  </Tooltip>
)

/**
 * "Trung bình từ +a lên +N tốn bao nhiêu": tính đúng theo tỉ lệ từng lần nâng và luật tụt cấp (+4/+8/+12/+14/+16), không
 * mô phỏng. Hai cách: không bùa, và có bùa ở mọi lần nâng sẽ tụt cấp.
 */
export function ClimbCard({ s, kind, stone }: { s: SmithRules; kind: GearKind; stone: number }) {
  const [picked, setFrom] = useState(0)
  const from = Math.min(picked, plusMaxOf(kind) - 1)
  const [careful, setCareful] = useState(false)
  const plain = climbTable(s, { kind, stone, careful, protect: false }, from)
  const charm = climbTable(s, { kind, stone, careful, protect: true }, from)
  const rows = plain.map((r, i) => ({ target: r.target, plain: r.cost, charm: charm[i].cost }))
  const kindLabel = GEAR_KINDS.find((g) => g.kind === kind)?.label ?? kind
  type Row = (typeof rows)[number]

  const cols = (pick: (r: Row) => ClimbCost | null, withCharm: boolean) => [
    {
      title: 'Lần nâng',
      key: 'tries',
      align: 'right' as const,
      render: (_: unknown, r: Row) => {
        const c = pick(r)
        return c ? <span className="num">{avg(c.tries)}</span> : never
      },
    },
    {
      title: `quy ra Đá cấp ${stone}`,
      key: 'stones',
      align: 'right' as const,
      render: (_: unknown, r: Row) => {
        const c = pick(r)
        return c ? <span className="num">{avg(c.stones)}</span> : null
      },
    },
    {
      title: 'Xu khóa',
      key: 'fee',
      align: 'right' as const,
      render: (_: unknown, r: Row) => {
        const c = pick(r)
        return c ? (
          <span className="num" style={{ color: GAME.currency.xuKhoa }}>
            {avg(c.fee)}
          </span>
        ) : null
      },
    },
    ...(careful
      ? [
          {
            title: 'Ken',
            key: 'luong',
            align: 'right' as const,
            render: (_: unknown, r: Row) => {
              const c = pick(r)
              return c ? (
                <span className="num" style={{ color: GAME.currency.luong }}>
                  {avg(c.luong)}
                </span>
              ) : null
            },
          },
        ]
      : []),
    ...(withCharm
      ? [
          {
            title: 'Bùa',
            key: 'charms',
            align: 'right' as const,
            render: (_: unknown, r: Row) => {
              const c = pick(r)
              if (!c) return null
              const total = c.charms.reduce((a, x) => a + x, 0)
              if (total === 0) return <Typography.Text type="secondary">0</Typography.Text>
              return (
                <Tooltip
                  title={CHARM_TIERS.map((t, i) => (c.charms[i] > 0 ? `bùa dùng tới +${t}: ${avg(c.charms[i])}` : null))
                    .filter(Boolean)
                    .join(' · ')}
                >
                  <span className="num" style={{ borderBottom: `1px dotted ${BRAND.textMuted}` }}>
                    {avg(total)}
                  </span>
                </Tooltip>
              )
            },
          },
        ]
      : []),
  ]

  return (
    <Card
      size="small"
      title={`Trung bình từ +${from} lên +N (${kindLabel})`}
      extra={
        <Space wrap size={12}>
          <Select<number>
            size="small"
            aria-label="Bắt đầu từ +"
            value={from}
            onChange={setFrom}
            options={Array.from({ length: plusMaxOf(kind) }, (_, i) => ({ value: i, label: `từ +${i}` }))}
            style={{ width: 90 }}
          />
          <Space size={6}>
            <Switch size="small" checked={careful} onChange={setCareful} aria-label="Tính với Cẩn thận" />
            <Typography.Text type="secondary">Cẩn thận</Typography.Text>
          </Space>
        </Space>
      }
    >
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Hint>
          Mỗi lần bỏ đá cấp thấp nhất mà không quá {s.upgrade_stones} viên vẫn chạm tỉ lệ tối đa (rê chuột cột “Lên” xem đá từng
          lần); số đá quy ra Đá cấp {stone} (1 Đá cấp k = 4 viên cấp k−1). Đã tính cả lần thất bại tụt về +4/+8/+12/+14/+16 rồi phải
          nâng lại. “Có bùa”: dùng bùa bảo vệ ở mọi lần nâng mà thất bại sẽ tụt cấp, tức từ +5 → +6 (bùa mất cả khi thành công). Đổi loại món
          và cấp đá ở thanh trên bảng các lần nâng. Là số trung bình: có người may tốn ít hơn nhiều, người xui tốn nhiều hơn.
        </Hint>
        <Table<Row>
          rowKey="target"
          size="small"
          pagination={false}
          dataSource={rows}
          scroll={{ x: 'max-content' }}
          columns={[
            {
              title: 'Lên',
              key: 'target',
              width: 60,
              render: (_, r) => {
                const st = s.steps[r.target - 1]
                const use = st ? stonesForStep(s, st, kind) : null
                return (
                  <Tooltip title={use ? `Lần +${r.target - 1} → +${r.target}: ${use.count} Đá cấp ${use.level}, tỉ lệ tối đa ${st.cap}%` : undefined}>
                    <b style={{ color: GAME.plus }}>+{r.target}</b>
                  </Tooltip>
                )
              },
            },
            { title: 'Không bùa', children: cols((r) => r.plain, false) },
            { title: 'Có bùa (lần sẽ tụt cấp)', children: cols((r) => r.charm, true) },
          ]}
        />
      </Space>
    </Card>
  )
}
