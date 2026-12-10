import { createContext, useContext, useMemo, type CSSProperties, type HTMLAttributes, type ReactNode } from 'react'
import { Button } from 'antd'
import { HolderOutlined } from '@ant-design/icons'
import { DndContext, KeyboardSensor, PointerSensor, closestCenter, useSensor, useSensors, type DragEndEvent } from '@dnd-kit/core'
import { restrictToVerticalAxis } from '@dnd-kit/modifiers'
import { SortableContext, sortableKeyboardCoordinates, useSortable, verticalListSortingStrategy } from '@dnd-kit/sortable'
import { CSS } from '@dnd-kit/utilities'

/**
 * Kéo thả dòng của bảng antd bằng dnd-kit: bọc `<Table>` trong `SortableRows`, đưa `SortableRow` vào `components.body.row` và đặt
 * `<DragHandle>` vào một cột. Chỉ tay nắm kéo được (ô nhập trong dòng vẫn bấm, gõ bình thường); bàn phím: Tab tới tay nắm, Space
 * nhấc lên, mũi tên lên/xuống, Space thả, Esc huỷ.
 */

type HandleCtx = Pick<ReturnType<typeof useSortable>, 'setActivatorNodeRef' | 'listeners' | 'attributes'> & { disabled: boolean }

const RowContext = createContext<HandleCtx | null>(null)
const DisabledContext = createContext(false)

/** Tay nắm kéo của một dòng; `label` cho đọc màn hình. */
export function DragHandle({ label }: { label: string }) {
  const ctx = useContext(RowContext)
  return (
    <Button
      type="text"
      size="small"
      icon={<HolderOutlined />}
      disabled={!ctx || ctx.disabled}
      ref={ctx?.setActivatorNodeRef}
      style={{
        cursor: ctx?.disabled ? 'not-allowed' : 'grab',
        touchAction: 'none',
      }}
      aria-label={label}
      title={ctx?.disabled ? undefined : 'Kéo để đổi thứ tự (hay Space rồi mũi tên lên, xuống)'}
      {...ctx?.attributes}
      {...ctx?.listeners}
    />
  )
}

/** Dòng `<tr>` kéo được; antd truyền `data-row-key` = `rowKey` của dòng. */
export function SortableRow(props: HTMLAttributes<HTMLTableRowElement> & { 'data-row-key'?: string }) {
  const id = props['data-row-key'] ?? ''
  const disabled = useContext(DisabledContext)
  const { attributes, listeners, setNodeRef, setActivatorNodeRef, transform, transition, isDragging } = useSortable({ id, disabled })
  const style: CSSProperties = {
    ...props.style,
    transform: CSS.Translate.toString(transform),
    transition,
    ...(isDragging
      ? {
          position: 'relative',
          zIndex: 9,
          background: 'var(--ant-color-bg-elevated, #2a2f45)',
          boxShadow: '0 6px 18px rgba(0,0,0,.35)',
        }
      : {}),
  }
  const ctx = useMemo(
    () => ({ setActivatorNodeRef, listeners, attributes, disabled }),
    [setActivatorNodeRef, listeners, attributes, disabled],
  )
  return (
    <RowContext.Provider value={ctx}>
      <tr {...props} ref={setNodeRef} style={style} />
    </RowContext.Provider>
  )
}

/** Vùng kéo thả của các dòng có khoá `ids` (cùng thứ tự với bảng); thả xong gọi `onMove(từ, tới)` theo chỉ số. */
export function SortableRows({
  ids,
  onMove,
  disabled = false,
  children,
}: {
  ids: string[]
  onMove: (from: number, to: number) => void
  disabled?: boolean
  children: ReactNode
}) {
  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 4 } }),
    useSensor(KeyboardSensor, {
      coordinateGetter: sortableKeyboardCoordinates,
    }),
  )
  const onDragEnd = ({ active, over }: DragEndEvent) => {
    if (!over || active.id === over.id) return
    const from = ids.indexOf(String(active.id))
    const to = ids.indexOf(String(over.id))
    if (from >= 0 && to >= 0) onMove(from, to)
  }
  return (
    <DndContext sensors={sensors} collisionDetection={closestCenter} modifiers={[restrictToVerticalAxis]} onDragEnd={onDragEnd}>
      <SortableContext items={ids} strategy={verticalListSortingStrategy} disabled={disabled}>
        <DisabledContext.Provider value={disabled}>{children}</DisabledContext.Provider>
      </SortableContext>
    </DndContext>
  )
}
