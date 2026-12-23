import type { ReactNode } from 'react'
import { Empty, Spin } from 'antd'

/** Cột chọn một dòng (bản đồ, nhiệm vụ): nút bấm được bằng bàn phím, dòng đang chọn tô màu. */
export function PickList<T>({
  items,
  rowKey,
  selected,
  onSelect,
  render,
  loading,
  empty = 'Không có gì',
  maxHeight = 640,
}: {
  items: T[]
  rowKey: (x: T) => number
  selected: number | null
  onSelect: (key: number) => void
  render: (x: T) => ReactNode
  loading?: boolean
  empty?: string
  maxHeight?: number
}) {
  return (
    <Spin spinning={!!loading}>
      <div className="pick-list" style={{ maxHeight }}>
        {items.length === 0 && <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={empty} />}
        {items.map((x) => {
          const key = rowKey(x)
          return (
            <button
              key={key}
              type="button"
              className={key === selected ? 'pick-row selected' : 'pick-row'}
              aria-pressed={key === selected}
              onClick={() => onSelect(key)}
            >
              {render(x)}
            </button>
          )
        })}
      </div>
    </Spin>
  )
}
