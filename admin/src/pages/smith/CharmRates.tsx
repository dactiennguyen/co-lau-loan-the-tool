import { useState } from 'react'
import { InputNumber, Popover, Space, Tag, Typography } from 'antd'
import { rateInput } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { CHARM_LIMIT, CHARM_MIN, charmEach, charmFull, charmMax, charmResize } from './smithMath'

/** Số thẻ hiện trong bảng; nhiều hơn thì gộp phần giữa thành "…". */
const SHOWN = 4

type RatesProps = { rates: number[]; name: string; onChange: (rates: number[]) => void }

/** Số bùa tối đa của một bậc. Chỉ nhận khi gõ xong (rời ô hay Enter): gõ "20" qua số 2 không cắt mất các tỉ lệ chỉnh riêng. */
export function CharmMaxInput({ rates, name, onChange }: RatesProps) {
  const [typed, setTyped] = useState<number | null>(null)
  const each = charmEach(rates)
  const max = charmMax(rates)
  const commit = () => {
    if (typed != null && typed !== max) onChange(charmResize(rates, typed))
    setTyped(null)
  }
  return (
    <InputNumber<number>
      aria-label={`${name}: số bùa tối đa`}
      controls={false}
      min={CHARM_MIN}
      max={each != null ? charmFull(each) : rates.some((r) => r >= 100) ? max : CHARM_LIMIT}
      precision={0}
      suffix="bùa"
      style={{ width: 84 }}
      value={typed ?? max}
      onChange={setTyped}
      onBlur={commit}
      onPressEnter={commit}
    />
  )
}

/** % theo số bùa đặt của một bậc: hàng thẻ "2 bùa 40%", bấm vào mở bảng chỉnh riêng từng số bùa. */
export function CharmRatesCell({ rates, name, onChange }: RatesProps) {
  const used = rates.slice(0, charmMax(rates) - CHARM_MIN + 1)
  const low = (k: number) => k > 0 && used[k] < used[k - 1]
  const tag = (k: number) => (
    <Tag key={k} color={low(k) ? 'error' : used[k] >= 100 ? 'success' : undefined} style={{ marginInlineEnd: 0 }}>
      {k + CHARM_MIN}: <b className="num">{used[k]}%</b>
    </Tag>
  )
  const last = used.length - 1
  const head = used.length > SHOWN ? SHOWN - 1 : last
  const editor = (
    <Space orientation="vertical" size={8} style={{ maxWidth: 380 }}>
      <Typography.Text type="secondary">Tỉ lệ theo số bùa đặt. Ô 100% đầu tiên là số bùa tối đa.</Typography.Text>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, auto)', gap: '8px 16px', justifyContent: 'start' }}>
        {used.map((r, k) => (
          <Space key={k} size={6} style={{ justifyContent: 'space-between' }}>
            <span style={{ whiteSpace: 'nowrap' }}>{k + CHARM_MIN} bùa</span>
            <IntInput
              aria-label={`${name}: tỉ lệ khi đặt ${k + CHARM_MIN} bùa`}
              controls={false}
              min={1}
              max={100}
              width={74}
              suffix="%"
              status={low(k) ? 'error' : undefined}
              {...rateInput(r)}
              value={r}
              onChange={(v) => onChange(used.map((x, j) => (j === k ? v : x)))}
            />
          </Space>
        ))}
      </div>
      {used.some((_, k) => low(k)) && <Typography.Text type="danger">Thêm bùa thì tỉ lệ không được giảm.</Typography.Text>}
    </Space>
  )
  return (
    <Popover trigger="click" placement="bottom" destroyOnHidden title={name} content={editor}>
      <button type="button" aria-label={`${name}: chỉnh tỉ lệ theo số bùa`} style={{ all: 'unset', cursor: 'pointer', display: 'inline-flex', gap: 4, alignItems: 'center' }}>
        {used.slice(0, head).map((_, k) => tag(k))}
        {used.length > SHOWN && <Typography.Text type="secondary">…</Typography.Text>}
        {tag(last)}
      </button>
    </Popover>
  )
}
