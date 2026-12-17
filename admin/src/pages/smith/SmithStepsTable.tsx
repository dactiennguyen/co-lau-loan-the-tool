import { useEffect, useState } from 'react'
import { InputNumber, Select, Space, Switch, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { QuestionCircleOutlined } from '@ant-design/icons'
import { IntInput, fmt } from '@/components/config/fields'
import { Rate, rateInput } from '@/components/config/Explain'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import type { SmithRules, SmithStep } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import {
  FEE_KEY,
  feeFor,
  GEAR_KINDS,
  NEED_KEY,
  PLUS_MAX,
  STONE_MAX,
  failLevel,
  needFor,
  needForPercent,
  plusMaxOf,
  stoneValue,
  stonesForCap,
  type GearKind,
} from './smithMath'

const FEE_MAX = 1_000_000_000
const NEED_MAX = 2 ** 40
export const STONE_OPTIONS = Array.from({ length: STONE_MAX }, (_, i) => ({ value: i + 1, label: `Đá cấp ${i + 1}` }))

const pct2 = (x: number) => Math.round(x * 100) / 100
/** % 1 viên chưa chặn tối đa có thể quá 100 (đá cấp cao ở lần nâng dễ); không kẹp về 100 để rời ô không đổi độ khó. */
const ONE_MAX = 1_000_000

/**
 * Ô % của 1 viên đá: gõ tự do, chỉ đổi ra độ khó R khi Enter, rời ô hay bấm mũi tên (đổi ra R làm tròn, nếu đổi mỗi phím thì
 * số đang gõ bị viết lại).
 */
function OnePercentInput({
  label,
  raw,
  status,
  onCommit,
}: {
  label: string
  raw: number
  status?: 'warning'
  onCommit: (pct: number) => void
}) {
  const shown = pct2(raw)
  const [text, setText] = useState<number | null>(shown)
  useEffect(() => setText(shown), [shown])
  const commit = (x: number | null) => {
    // Luôn về số thật: R mới đổi thì effect cập nhật tiếp; R không đổi (kẹp R = 1, làm tròn ra cùng R) thì giữ số cũ.
    setText(shown)
    if (x != null && x > 0 && pct2(x) !== shown) onCommit(x)
  }
  return (
    <InputNumber<number>
      size="small"
      aria-label={label}
      min={0.01}
      max={ONE_MAX}
      step={1}
      precision={2}
      value={text}
      suffix="%"
      status={status}
      {...rateInput(raw, { width: 118 })}
      onChange={setText}
      onBlur={() => commit(text)}
      onPressEnter={() => commit(text)}
      onStep={(x) => commit(x)}
    />
  )
}

function Head({ title, tip }: { title: string; tip: string }) {
  return (
    <Tooltip title={tip}>
      <span>
        {title} <QuestionCircleOutlined style={{ opacity: 0.55 }} />
      </span>
    </Tooltip>
  )
}

/**
 * Bảng các lần nâng (vũ khí 20, loại khác 16) nhìn theo người chơi: % một viên đá (sửa được, admin tự đổi ra độ khó R), số viên để đạt tỉ lệ tối đa,
 * tỉ lệ tối đa, phí của loại món đang chọn, Ken Cẩn thận. "Nâng cao" hiện các cột R và phí của cả ba loại.
 */
export function SmithStepsTable({
  cfg,
  kind,
  stone,
  advanced,
}: {
  cfg: ConfigDraft<SmithRules>
  kind: GearKind
  stone: number
  advanced: boolean
}) {
  const s = cfg.draft
  if (!s) return null
  const def = cfg.info?.default.steps
  const set = (i: number, fn: (st: SmithStep) => void) => mutate(cfg, (d) => fn(d.steps[i]))
  const changed = (i: number, k: keyof SmithStep) => def?.[i] != null && (def[i][k] ?? 0) !== (s.steps[i]?.[k] ?? 0)
  const v = stoneValue(stone)
  const kindLabel = GEAR_KINDS.find((g) => g.kind === kind)!.label.toLowerCase()
  const careful = (cap: number) => Math.min(100, Math.floor((cap * s.careful[0]) / Math.max(1, s.careful[1])))
  const num = (k: Exclude<keyof SmithStep, 'typed'>, label: string, max: number, width = 96, min = 0) => ({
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
        value={st[k] ?? 0}
        status={changed(i, k) ? 'warning' : undefined}
        onChange={(x) => set(i, (y) => void (y[k] = x))}
      />
    ),
  })

  const columns: TableColumnsType<Keyed<SmithStep>> = [
    {
      title: 'Lần nâng',
      key: 'n',
      fixed: 'left',
      width: 84,
      render: (_, __, i) => (
        <Typography.Text strong className="num">
          +{i} → +{i + 1}
        </Typography.Text>
      ),
    },
    {
      title: (
        <Head
          title={`1 viên Đá cấp ${stone}`}
          tip={`Tỉ lệ khi bỏ đúng 1 viên Đá cấp ${stone} vào ${kindLabel} (chưa chặn tỉ lệ tối đa). Sửa số này thì admin tự tính lại độ khó R của lần nâng${kind === 'ring' ? '' : ` (đặt R riêng cho ${kindLabel})`}. Nhiều viên thì cộng dồn: 2 viên gấp đôi. Game làm tròn xuống tổng %.`}
        />
      ),
      key: 'one',
      width: 130,
      render: (_, st, i) => {
        const need = Math.max(1, needFor(s, st, kind))
        const raw = (v * 100) / need
        return (
          <Space orientation="vertical" size={0}>
            <OnePercentInput
              label={`% một viên Đá cấp ${stone} lần nâng +${i}`}
              raw={raw}
              status={changed(i, NEED_KEY[kind]) ? 'warning' : undefined}
              onCommit={(x) => set(i, (y) => void (y[NEED_KEY[kind]] = Math.min(NEED_MAX, needForPercent(v, x))))}
            />
            {raw >= st.cap && (
              <Tooltip title={`1 viên Đá cấp ${stone} đã chạm tỉ lệ tối đa (${st.cap}%), nên trong game chỉ thấy ${st.cap}%. Chọn đá cấp thấp hơn ở thanh chọn để xem rõ độ khó dòng này.`}>
                <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                  1 viên đã đủ tối đa
                </Typography.Text>
              </Tooltip>
            )}
          </Space>
        )
      },
    },
    {
      title: <Head title="Để đạt tối đa" tip={`Số viên Đá cấp ${stone} ít nhất để chạm tỉ lệ tối đa. Đỏ: nhiều hơn số đá được bỏ một lần (${s.upgrade_stones} viên), không bao giờ chạm tối đa bằng đá cấp này.`} />,
      key: 'tocap',
      className: 'col-computed',
      width: 110,
      render: (_, st) => {
        const n = stonesForCap(s, st, kind, stone)
        return n > s.upgrade_stones ? (
          <Tooltip title={`Quá ${s.upgrade_stones} viên một lần: chọn đá cấp cao hơn để xem`}>
            <Typography.Text type="danger" className="num">
              {fmt(n)} viên
            </Typography.Text>
          </Tooltip>
        ) : (
          <span className="num">{fmt(n)} viên</span>
        )
      },
    },
    {
      title: <Head title="Tỉ lệ tối đa" tip="Bỏ bao nhiêu đá cũng không vượt số này (Thường). Không được cao hơn dòng trên." />,
      key: 'cap',
      width: 96,
      render: (_, st, i) => {
        const up = i > 0 && st.cap > s.steps[i - 1].cap
        return (
          <IntInput
            size="small"
            aria-label={`Tỉ lệ tối đa lần nâng +${i}`}
            min={1}
            max={100}
            width={80}
            suffix="%"
            {...rateInput(st.cap)}
            value={st.cap}
            status={up ? 'error' : changed(i, 'cap') ? 'warning' : undefined}
            onChange={(x) => set(i, (y) => void (y.cap = x))}
          />
        )
      },
    },
    {
      title: <Head title="Cẩn thận tối đa" tip={`Tỉ lệ tối đa khi chọn Cẩn thận: tỉ lệ × ${s.careful[0]}/${s.careful[1]}, không quá 100%`} />,
      key: 'careful',
      className: 'col-computed',
      width: 96,
      render: (_, st) => <Rate pct={careful(st.cap)} />,
    },
    advanced
      ? { ...num('fee_ring', 'Phí nhẫn', FEE_MAX), title: 'Phí nhẫn' }
      : kind === 'wing' || kind === 'costume'
        ? {
            title: <Head title="Phí (Xu khóa)" tip={`Phí mỗi lần nâng ${kindLabel}, mất cả khi thất bại. Chưa đặt riêng thì bằng phí ${kind === 'wing' ? 'áo' : 'cánh'}; sửa số này là đặt phí riêng cho ${kindLabel}.`} />,
            key: FEE_KEY[kind],
            width: 118,
            render: (_: unknown, st: SmithStep, i: number) => (
              <IntInput
                size="small"
                aria-label={`Phí ${kindLabel} lần nâng +${i}`}
                min={0}
                max={FEE_MAX}
                width={110}
                value={feeFor(st, kind)}
                status={changed(i, FEE_KEY[kind]) ? 'warning' : undefined}
                onChange={(x) => set(i, (y) => void (y[FEE_KEY[kind]] = x))}
              />
            ),
          }
        : {
            ...num(FEE_KEY[kind], `Phí ${kindLabel}`, FEE_MAX, 110),
            title: <Head title="Phí (Xu khóa)" tip={`Phí mỗi lần nâng ${kindLabel}, mất cả khi thất bại. Thiếu Xu khóa thì lấy cả Xu.`} />,
          },
    ...(advanced ? [num('fee_armor', 'Phí áo', FEE_MAX), num('fee_weapon', 'Phí vũ khí', FEE_MAX), num('fee_wing', 'Phí cánh (0: theo áo)', FEE_MAX, 110), num('fee_costume', 'Phí cải trang (0: theo cánh)', FEE_MAX, 110)] : []),
    {
      ...num('luong', 'Ken Cẩn thận', FEE_MAX, 70),
      title: <Head title="Ken Cẩn thận" tip="Ken tốn thêm khi chọn Cẩn thận" />,
    },
    {
      title: <Head title="Thất bại về" tip="Thất bại không có bùa bảo vệ: món về mốc gần nhất bên dưới (+4, +8, +12, +14, +16); dưới +4 giữ nguyên. Cố định trong code." />,
      key: 'fail',
      className: 'col-computed',
      width: 90,
      render: (_, __, i) => <span className="num">+{failLevel(i)}</span>,
    },
  ]

  if (advanced)
    columns.splice(
      1,
      0,
      num('need', 'R nhẫn', NEED_MAX, 100, 1),
      {
        title: <Head title="Theo loại" tip="Bật: R áo, nón, giày và vũ khí = R nhẫn × hệ số ở mục Giới hạn (khi chưa đặt R riêng). Tắt: mọi loại cùng R." />,
        key: 'typed',
        width: 84,
        render: (_, st, i) => (
          <Switch size="small" aria-label={`R theo loại lần nâng +${i}`} checked={st.typed} onChange={(x) => set(i, (y) => void (y.typed = x))} />
        ),
      },
      num('need_armor', 'R áo (0: theo nhẫn)', NEED_MAX, 100),
      num('need_weapon', 'R vũ khí (0: theo nhẫn)', NEED_MAX, 100),
      num('need_wing', 'R cánh (0: theo áo)', NEED_MAX, 100),
      num('need_costume', 'R cải trang (0: theo cánh)', NEED_MAX, 100),
    )

  return (
    <Table<Keyed<SmithStep>>
      rowKey="_key"
      size="small"
      pagination={false}
      dataSource={keyed(s.steps).slice(0, plusMaxOf(kind))}
      columns={columns}
      scroll={{ x: 'max-content' }}
      locale={{ emptyText: `Bảng phải có đúng ${PLUS_MAX} dòng` }}
    />
  )
}

/** Thanh chọn của bảng: loại món, cấp đá tính %, bật cột nâng cao. */
export function StepsToolbar({
  kind,
  setKind,
  stone,
  setStone,
  advanced,
  setAdvanced,
}: {
  kind: GearKind
  setKind: (k: GearKind) => void
  stone: number
  setStone: (n: number) => void
  advanced: boolean
  setAdvanced: (v: boolean) => void
}) {
  return (
    <Space size={12} wrap>
      <Select<GearKind>
        size="small"
        aria-label="Loại món"
        value={kind}
        onChange={setKind}
        options={GEAR_KINDS.map((g) => ({ value: g.kind, label: g.label }))}
        style={{ width: 160 }}
      />
      <Select size="small" aria-label="Cấp đá tính %" value={stone} onChange={setStone} options={STONE_OPTIONS} style={{ width: 118 }} />
      <Space size={6}>
        <Switch size="small" checked={advanced} onChange={setAdvanced} aria-label="Hiện cột nâng cao" />
        <Typography.Text type="secondary">Nâng cao (độ khó R, phí cả bốn loại)</Typography.Text>
      </Space>
      <Tag color="gold">Ô viền vàng: khác mặc định</Tag>
    </Space>
  )
}
