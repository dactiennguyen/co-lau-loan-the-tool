import { useCallback, useEffect, useState } from 'react'
import { Button, InputNumber, Space, Tooltip, Typography } from 'antd'
import { PushpinFilled, PushpinOutlined } from '@ant-design/icons'
import { shares, setShare } from '@/lib/rebalance'
import { fmt } from './fields'
import { rateInput } from './Explain'

/**
 * Ghim của các bảng chọn theo trọng số (chỉ trong trình duyệt, không lưu): mỗi bảng một nhóm, mỗi dòng một ô.
 * Bỏ, thêm dòng thì gọi `remove`, `add` để ghim đi theo dòng.
 */
export function usePins() {
  const [all, setAll] = useState<Record<string, boolean[]>>({})
  const get = useCallback((group: string) => all[group] ?? [], [all])
  const toggle = useCallback(
    (group: string, i: number) =>
      setAll((a) => {
        const next = [...(a[group] ?? [])]
        next[i] = !next[i]
        return { ...a, [group]: next }
      }),
    [],
  )
  const remove = useCallback(
    (group: string, i: number) => setAll((a) => ({ ...a, [group]: (a[group] ?? []).filter((_, j) => j !== i) })),
    [],
  )
  /** Bỏ mọi ghim (khi bỏ cả một bảng, các nhóm sau đổi chỗ). */
  const reset = useCallback(() => setAll({}), [])
  return { get, toggle, remove, reset }
}

export type Pins = ReturnType<typeof usePins>

const pct2 = (v: number) => Math.round(v * 100) / 100

/**
 * Ô % của một dòng trong bảng chọn theo trọng số (ra đúng một dòng). Sửa xong (Enter, rời ô, bấm mũi tên) thì các dòng
 * không ghim co giãn theo tỉ lệ để tổng vẫn 100% (`lib/rebalance.ts`), trọng số lưu theo điểm phần vạn (100% = 10 000).
 * Ổ khoá ghim dòng; số nhỏ bên cạnh là trọng số gốc gửi lên server.
 */
export function ShareInput({
  weights,
  index,
  pinned,
  onPin,
  onChange,
  min = 1,
  showRaw = true,
  label,
}: {
  weights: number[]
  index: number
  pinned: boolean[]
  onPin: () => void
  onChange: (weights: number[]) => void
  /** Trọng số nhỏ nhất mỗi dòng (1 = 0,01%; 0 khi server cho weight 0). */
  min?: number
  showRaw?: boolean
  label?: string
}) {
  const share = pct2(shares(weights)[index] ?? 0)
  const [text, setText] = useState<number | null>(share)
  useEffect(() => setText(share), [share])
  const free = weights.some((_, j) => j !== index && !pinned[j])
  const locked = !!pinned[index]
  const commit = (v: number | null) => {
    if (v == null || pct2(v) === share) {
      setText(share)
      return
    }
    onChange(setShare(weights, index, v, pinned, min))
  }
  return (
    <Space size={2} align="center" style={{ whiteSpace: 'nowrap' }}>
      <Tooltip title={locked ? 'Đang ghim: bỏ ghim để sửa' : !free ? 'Không còn dòng nào chưa ghim để bù phần chênh' : undefined}>
        <InputNumber<number>
          size="small"
          aria-label={label ? `${label}: %` : '%'}
          min={min ? 0.01 : 0}
          max={100}
          step={1}
          precision={2}
          value={text}
          disabled={locked || !free}
          onChange={setText}
          onBlur={() => commit(text)}
          onPressEnter={() => commit(text)}
          onStep={(v) => commit(v)}
          suffix="%"
          {...rateInput(share, { width: 96 })}
        />
      </Tooltip>
      <Tooltip title={locked ? 'Bỏ ghim' : 'Ghim: giữ % dòng này khi sửa dòng khác, thêm hay bỏ dòng'}>
        <Button
          type="text"
          size="small"
          aria-label={locked ? 'Bỏ ghim' : 'Ghim'}
          aria-pressed={locked}
          icon={locked ? <PushpinFilled /> : <PushpinOutlined />}
          onClick={onPin}
          style={{ opacity: locked ? 1 : 0.55 }}
        />
      </Tooltip>
      {showRaw && (
        <Typography.Text type="secondary" className="num" style={{ fontSize: 11 }} title="Trọng số gửi lên server">
          w {fmt(weights[index] ?? 0)}
        </Typography.Text>
      )}
    </Space>
  )
}

/** Dòng giải thích cho bảng chọn theo trọng số (dùng chung). */
export function ShareHint() {
  return (
    <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
      Ra đúng một dòng: % các dòng luôn cộng đủ 100%. Sửa % một dòng thì các dòng chưa ghim (đinh ghim) tăng giảm theo tỉ lệ; thêm
      dòng lấy phần từ các dòng chưa ghim, bỏ dòng trả phần lại cho chúng. Lưu thành trọng số (100% = 10.000, “w”).
    </Typography.Text>
  )
}

/** Dòng giải thích cho bảng tỉ lệ độc lập (mỗi dòng bốc riêng). */
export function IndependentHint({ children }: { children?: React.ReactNode }) {
  return (
    <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
      {children ?? 'Mỗi dòng bốc riêng theo tỉ lệ của nó (có thể ra nhiều dòng một lúc hoặc không dòng nào), nên các tỉ lệ không cần cộng thành 100%.'}
    </Typography.Text>
  )
}
