import { cloneElement, type ReactElement } from 'react'
import { Tooltip } from 'antd'
import { useCan } from '@/hooks/usePerms'
import { needName, type Need } from '@/lib/perms'

/**
 * Nút (hay ô) cần quyền `need`: đủ quyền thì vẽ nguyên; thiếu thì khoá kèm chú thích "Cần quyền …", hay ẩn hẳn (`hide`).
 * Chỉ cho đỡ bấm nhầm: server luôn kiểm lại và trả 403.
 */
export function Guarded({
  need,
  children,
  hide,
}: {
  need: Need | undefined
  children: ReactElement<{ disabled?: boolean }>
  hide?: boolean
}) {
  const can = useCan(need)
  if (can || !need) return children
  if (hide) return null
  return (
    <Tooltip title={`Cần quyền ${needName(need)}`}>
      {/* Nút đang khoá không nhận rê chuột: bọc để chú thích vẫn hiện. */}
      <span style={{ display: 'inline-block', cursor: 'not-allowed' }}>{cloneElement(children, { disabled: true })}</span>
    </Tooltip>
  )
}

/** Chú thích dùng ở chỗ tự khoá (`disabled={!can}`): "Cần quyền …" khi thiếu, không thì rỗng. */
export function needTip(can: boolean, need: Need): string | undefined {
  return can ? undefined : `Cần quyền ${needName(need)}`
}
