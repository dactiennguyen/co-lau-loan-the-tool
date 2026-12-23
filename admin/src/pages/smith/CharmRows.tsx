import { Card, InputNumber, Select, Space, Switch, Table, Tooltip, Typography, type TableColumnsType } from 'antd'
import { ArrowRightOutlined, QuestionCircleOutlined } from '@ant-design/icons'
import { ItemIcon } from '@/components/ItemIcon'
import { IntInput } from '@/components/config/fields'
import { useItemNames } from '@/components/config/ItemSelect'
import { usePins } from '@/components/config/ShareInput'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { itemName } from '@/lib/constants'
import { mutate } from '@/pages/drops/BandsEditor'
import type { CharmStep, Currency, SmithRules } from '@/types'
import { CharmLockCell } from './CharmLock'
import { CharmMaxInput, CharmRatesCell } from './CharmRates'
import { CHARM_MIN, charmCost, charmEach, charmGroups, charmMax, charmRates, commonWords } from './smithMath'

const FEE_MAX = 1_000_000_000
const FEE_CURRENCIES: { value: Currency; label: string }[] = [
  { value: 0, label: 'Xu' },
  { value: 1, label: 'Xu khóa' },
  { value: 2, label: 'Kim' },
]

type Row = { step: CharmStep; i: number }

const cost = (n: number) => n.toLocaleString('vi-VN', { maximumFractionDigits: 1 })
const capital = (s: string) => s.charAt(0).toUpperCase() + s.slice(1)

/** Tên cột kèm dấu hỏi giải thích. */
const Head = ({ text, tip }: { text: string; tip: string }) => (
  <Tooltip title={tip}>
    <span style={{ whiteSpace: 'nowrap' }}>
      {text} <QuestionCircleOutlined style={{ opacity: 0.55 }} />
    </span>
  </Tooltip>
)

/**
 * Ghép bùa: mỗi loại bùa (Bùa bảo vệ, Chuyển hoá) một khối, mỗi bậc một dòng: bật / tắt, % mỗi bùa, số bùa tối đa, số
 * bùa trả lại, phí, bùa ra khoá hay không.
 */
export function CharmRows({ cfg, s }: { cfg: ConfigDraft<SmithRules>; s: SmithRules }) {
  const steps = s.charm_steps ?? []
  const pins = usePins()
  const names = useItemNames(steps.flatMap((c) => [c.from, c.to]))
  const name = (id: number) => itemName(id, names.get(id)?.name)
  const all = (fn: (c: CharmStep) => void, rows: number[]) =>
    mutate(cfg, (d) => {
      for (const i of rows) if (d.charm_steps) fn(d.charm_steps[i])
    })
  const set = (i: number, fn: (c: CharmStep) => void) => all(fn, [i])
  // Bớt số bùa tối đa thì số bùa trả lại không được bằng cả lần đặt.
  const setRates = (i: number, rates: number[]) =>
    set(i, (x) => {
      x.rates = rates
      x.keep = Math.min(x.keep, rates.length)
    })

  const columns = (prefix: string): TableColumnsType<Row> => {
    const short = (id: number) => capital(name(id).slice(prefix.length).trim()) || name(id)
    return [
      {
        title: 'Mở',
        width: 54,
        render: (_, { step, i }) => (
          <Switch size="small" aria-label={`Mở ghép ${name(step.from)}`} checked={step.open} onChange={(v) => set(i, (x) => void (x.open = v))} />
        ),
      },
      {
        title: 'Bậc ghép',
        render: (_, { step }) => (
          <Space size={10} align="center" style={{ opacity: step.open ? 1 : 0.5, whiteSpace: 'nowrap' }}>
            <ItemIcon id={step.from} name={name(step.from)} size={34} />
            <span style={{ minWidth: 64, display: 'inline-block' }}>{short(step.from)}</span>
            <ArrowRightOutlined style={{ opacity: 0.6 }} />
            <ItemIcon id={step.to} name={name(step.to)} size={34} />
            <Typography.Text strong style={{ minWidth: 64, display: 'inline-block' }}>
              {short(step.to)}
            </Typography.Text>
          </Space>
        ),
      },
      {
        title: 'Tỉ lệ thành công',
        children: [
          {
            title: <Head text="Mỗi bùa" tip="Mỗi bùa đặt vào góp bấy nhiêu %: 20% thì 2, 3, 4, 5 bùa được 40, 60, 80, 100%. Để trống là các tỉ lệ đang chỉnh riêng." />,
            width: 100,
            render: (_, { step, i }) => (
              <InputNumber<number>
                aria-label={`${name(step.from)}: tỉ lệ mỗi bùa`}
                variant="filled"
                controls={false}
                min={1}
                max={50}
                precision={0}
                suffix="%"
                placeholder="riêng"
                style={{ width: 84 }}
                value={charmEach(step.rates)}
                onChange={(v) => v != null && setRates(i, charmRates(v))}
              />
            ),
          },
          {
            title: <Head text="Tối đa" tip="Số bùa nhiều nhất đặt được mỗi lần ghép (2–20). Đủ 100% là dừng, để người chơi không mất thừa bùa." />,
            width: 100,
            render: (_, { step, i }) => <CharmMaxInput rates={step.rates} name={name(step.from)} onChange={(rates) => setRates(i, rates)} />,
          },
          {
            title: <Head text="Theo số bùa" tip="Tỉ lệ thành công khi đặt từng số bùa. Bấm vào để chỉnh riêng từng số." />,
            width: 230,
            render: (_, { step, i }) => <CharmRatesCell rates={step.rates} name={name(step.from)} onChange={(rates) => setRates(i, rates)} />,
          },
        ],
      },
      {
        title: <Head text="Tốn TB" tip="Số bùa trung bình mất để ra 1 bùa cấp kế, tính cả những lần thất bại. Rê chuột vào từng dòng để xem theo số bùa đặt." />,
        width: 124,
        render: (_, { step }) => {
          const counts = Array.from({ length: charmMax(step.rates) - CHARM_MIN + 1 }, (_, k) => k + CHARM_MIN)
          const each = counts.map((n, k) => charmCost(n, step.rates[k], step.keep))
          const [lo, hi] = [cost(Math.min(...each)), cost(Math.max(...each))]
          return (
            <Tooltip title={counts.map((n, k) => `Đặt ${n}: ${cost(each[k])} bùa`).join(' · ')}>
              <Typography.Text className="num" style={{ whiteSpace: 'nowrap' }}>
                {lo === hi ? lo : `${lo} – ${hi}`} bùa
              </Typography.Text>
            </Tooltip>
          )
        },
      },
      {
        title: <Head text="Trả lại" tip="Số bùa trả lại khi ghép thất bại; luôn mất ít nhất 1 bùa." />,
        width: 98,
        render: (_, { step, i }) => (
          <IntInput
            aria-label={`${name(step.from)}: trả lại khi thất bại`}
            controls={false}
            min={0}
            max={step.rates.length}
            width={82}
            suffix="bùa"
            value={step.keep}
            onChange={(v) => set(i, (x) => void (x.keep = v))}
          />
        ),
      },
      {
        title: <Head text="Phí mỗi lần" tip="0 là miễn phí. Mất cả khi thất bại. Chọn Xu khóa mà thiếu thì lấy thêm Xu." />,
        width: 220,
        render: (_, { step, i }) => (
          <Space.Compact>
            <IntInput
              aria-label={`${name(step.from)}: phí`}
              controls={false}
              min={0}
              max={FEE_MAX}
              width={104}
              value={step.fee}
              onChange={(v) => set(i, (x) => void (x.fee = v))}
            />
            <Select<Currency>
              aria-label={`${name(step.from)}: loại tiền của phí`}
              options={FEE_CURRENCIES}
              style={{ width: 96 }}
              value={step.fee_currency ?? 1}
              onChange={(v) =>
                set(i, (x) => {
                  if (v === 1) delete x.fee_currency
                  else x.fee_currency = v
                })
              }
            />
          </Space.Compact>
        ),
      },
      {
        title: <Head text="Bùa ra khóa" tip="Bấm vào thẻ để chọn: theo bùa đặt vào, hay kéo tỉ lệ Khóa / Không khóa." />,
        width: 160,
        render: (_, { step, i }) => (
          <CharmLockCell
            step={step}
            name={name(step.from)}
            pins={pins}
            onChange={(fn) => set(i, fn)}
            onAll={() =>
              all(
                (x) => {
                  if (step.lock_rate == null) delete x.lock_rate
                  else x.lock_rate = step.lock_rate
                },
                steps.map((_, k) => k),
              )
            }
          />
        ),
      },
    ]
  }

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      {charmGroups(steps).map((rows) => {
        const prefix = commonWords([...rows.map((i) => name(steps[i].from)), ...rows.map((i) => name(steps[i].to))])
        const title = prefix || name(steps[rows[0]].from)
        const open = rows.filter((i) => steps[i].open).length
        return (
          <Card
            key={steps[rows[0]].from}
            size="small"
            title={title}
            extra={
              <Space size={8}>
                <Typography.Text type="secondary">
                  Đang mở {open}/{rows.length} bậc
                </Typography.Text>
                <Switch
                  size="small"
                  aria-label={`Mở hoặc tắt mọi bậc ${title}`}
                  checked={open === rows.length}
                  onChange={(v) => all((x) => void (x.open = v), rows)}
                />
              </Space>
            }
          >
            <Table<Row>
              rowKey={(r) => r.step.from}
              size="middle"
              pagination={false}
              scroll={{ x: 'max-content' }}
              dataSource={rows.map((i) => ({ step: steps[i], i }))}
              columns={columns(prefix)}
            />
          </Card>
        )
      })}
    </Space>
  )
}
