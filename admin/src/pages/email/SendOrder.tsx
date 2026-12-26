import { useState, type CSSProperties } from 'react'
import { Button, Space, Tag, Tooltip, Typography } from 'antd'
import { DisconnectOutlined, HolderOutlined, LinkOutlined } from '@ant-design/icons'
import { DndContext, KeyboardSensor, PointerSensor, closestCenter, useSensor, useSensors, type DragEndEvent } from '@dnd-kit/core'
import { restrictToVerticalAxis } from '@dnd-kit/modifiers'
import { SortableContext, sortableKeyboardCoordinates, useSortable, verticalListSortingStrategy } from '@dnd-kit/sortable'
import { CSS } from '@dnd-kit/utilities'
import { moveRow, orderPriorities, orderRows, type OrderRow } from '@/lib/email'
import { formatCount } from '@/lib/format'
import type { EmailProvider, MailProvider, ProviderStateCode } from '@/types/email'

/** Một dịch vụ sau khi áp bản nháp (công tắc, key, ưu tiên chưa lưu). */
export type OrderProvider = Pick<EmailProvider, 'provider' | 'name' | 'enabled' | 'hasKey' | 'priority' | 'state' | 'sentToday' | 'sentMonth' | 'dayLimit' | 'monthLimit'>

/** Trạng thái theo bản nháp: bật / tắt, có key chưa lưu thì tính như đã lưu; đủ giới hạn, vừa lỗi lấy theo server. */
export function draftState(p: OrderProvider): ProviderStateCode {
  if (!p.enabled) return 'off'
  if (!p.hasKey) return 'noKey'
  return p.state === 'off' || p.state === 'noKey' ? 'ready' : p.state
}

const SKIP: Partial<Record<ProviderStateCode, string>> = {
  off: 'bỏ qua: đang tắt',
  noKey: 'bỏ qua: chưa có key',
  dayFull: 'bỏ qua tới 7 giờ sáng mai: hết lượt hôm nay',
  monthFull: 'bỏ qua tới tháng sau: hết lượt tháng này',
}

function StateTag({ state }: { state: ProviderStateCode }) {
  switch (state) {
    case 'ready':
      return <Tag color="success">Đang gửi được</Tag>
    case 'paused':
      return <Tag color="warning">Vừa lỗi, tạm xếp sau</Tag>
    case 'dayFull':
    case 'monthFull':
      return <Tag color="error">Hết lượt</Tag>
    case 'noKey':
      return <Tag color="warning">Chưa có key</Tag>
    default:
      return <Tag>Tắt</Tag>
  }
}

function usage(sent: number, limit: number): string {
  return limit > 0 ? `${formatCount(sent)}/${formatCount(limit)}` : formatCount(sent)
}

function Row({
  p,
  row,
  index,
  level,
  canEdit,
  onTie,
}: {
  p: OrderProvider
  row: OrderRow
  index: number
  level: number
  canEdit: boolean
  onTie: (tied: boolean) => void
}) {
  const { attributes, listeners, setNodeRef, setActivatorNodeRef, transform, transition, isDragging } = useSortable({
    id: p.provider,
    disabled: !canEdit,
  })
  const state = draftState(p)
  const skip = SKIP[state]
  const style: CSSProperties = {
    transform: CSS.Translate.toString(transform),
    transition,
    display: 'flex',
    alignItems: 'center',
    gap: 10,
    padding: '8px 10px',
    marginTop: index === 0 ? 0 : row.tied ? 2 : 10,
    border: '1px solid var(--ant-color-border, rgba(255,255,255,.15))',
    borderLeft: `4px solid ${skip ? 'var(--ant-color-text-quaternary, #666)' : state === 'paused' ? 'var(--ant-color-warning, #faad14)' : 'var(--ant-color-success, #52c41a)'}`,
    borderRadius: 8,
    background: 'var(--ant-color-bg-container, transparent)',
    position: 'relative',
    zIndex: isDragging ? 9 : undefined,
    boxShadow: isDragging ? '0 6px 18px rgba(0,0,0,.35)' : undefined,
  }
  return (
    <div ref={setNodeRef} style={style}>
      <Button
        type="text"
        size="small"
        icon={<HolderOutlined />}
        disabled={!canEdit}
        ref={setActivatorNodeRef}
        style={{ cursor: canEdit ? 'grab' : 'not-allowed', touchAction: 'none' }}
        aria-label={`Kéo để đổi thứ tự của ${p.name}`}
        title={canEdit ? 'Kéo để đổi thứ tự (hay Space rồi mũi tên lên, xuống)' : undefined}
        {...attributes}
        {...listeners}
      />
      <div
        className="num"
        style={{
          width: 28,
          height: 28,
          borderRadius: 14,
          flex: 'none',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          fontWeight: 600,
          background: 'var(--ant-color-primary-bg, rgba(22,119,255,.15))',
          color: 'var(--ant-color-primary, #1677ff)',
        }}
        title={`Lượt ${level}`}
      >
        {level}
      </div>
      <div style={{ flex: 1, minWidth: 0, opacity: skip ? 0.55 : 1 }}>
        <Space size={8} wrap>
          <Typography.Text strong>{p.name}</Typography.Text>
          <StateTag state={state} />
        </Space>
        <div>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {skip ?? 'Hôm nay'}
            {!skip && (
              <>
                {' '}
                <span className="num">{usage(p.sentToday, p.dayLimit)}</span> · tháng này <span className="num">{usage(p.sentMonth, p.monthLimit)}</span>
              </>
            )}
          </Typography.Text>
        </div>
      </div>
      {index > 0 && (
        <Tooltip title={row.tied ? 'Đang chia thư lần lượt với dòng trên. Bấm để tách ra lượt sau.' : 'Gộp vào lượt của dòng trên: hai bên chia thư lần lượt.'}>
          <Button
            size="small"
            type={row.tied ? 'primary' : 'default'}
            ghost={row.tied}
            icon={row.tied ? <DisconnectOutlined /> : <LinkOutlined />}
            disabled={!canEdit}
            onClick={() => onTie(!row.tied)}
          >
            {row.tied ? 'Cùng lượt với trên' : 'Gộp với dòng trên'}
          </Button>
        </Tooltip>
      )}
    </div>
  )
}

/**
 * Thứ tự gửi kéo thả: dòng trên gửi trước; nút "Gộp với dòng trên" gộp hai dòng vào một lượt (chia thư lần lượt). Đổi xong gọi
 * `onChange` với độ ưu tiên mới của mọi dịch vụ (1, 2, 3…). Dòng mờ là dịch vụ server đang bỏ qua (tắt, chưa có key, hết lượt).
 */
export function SendOrder({
  providers,
  canEdit,
  onChange,
}: {
  providers: OrderProvider[]
  canEdit: boolean
  onChange: (priorities: Record<MailProvider, number>) => void
}) {
  // Thứ tự đang hiện: dòng cùng lượt giữ chỗ của mình thay vì xếp lại theo thứ tự của server.
  const [shown, setShown] = useState<MailProvider[]>([])
  const rows = orderRows(providers, shown)
  const apply = (next: OrderRow[]) => {
    setShown(next.map((r) => r.provider))
    onChange(orderPriorities(next))
  }
  const levels = orderPriorities(rows)
  const byId = new Map(providers.map((p) => [p.provider, p]))
  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 4 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }),
  )
  const onDragEnd = ({ active, over }: DragEndEvent) => {
    if (!over || active.id === over.id) return
    const from = rows.findIndex((r) => r.provider === active.id)
    const to = rows.findIndex((r) => r.provider === over.id)
    if (from >= 0 && to >= 0) apply(moveRow(rows, from, to))
  }
  const tie = (i: number, tied: boolean) => apply(rows.map((r, j) => (j === i ? { ...r, tied } : r)))
  return (
    <DndContext sensors={sensors} collisionDetection={closestCenter} modifiers={[restrictToVerticalAxis]} onDragEnd={onDragEnd}>
      <SortableContext items={rows.map((r) => r.provider)} strategy={verticalListSortingStrategy} disabled={!canEdit}>
        {rows.map((r, i) => {
          const p = byId.get(r.provider)
          return p ? <Row key={r.provider} p={p} row={r} index={i} level={levels[r.provider]} canEdit={canEdit} onTie={(t) => tie(i, t)} /> : null
        })}
      </SortableContext>
    </DndContext>
  )
}
