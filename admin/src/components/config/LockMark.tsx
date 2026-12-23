import { Tooltip, theme } from 'antd'
import { LockOutlined, UnlockOutlined } from '@ant-design/icons'
import { formatPercent } from '@/lib/format'

/**
 * Icon khoá giao dịch của món: ổ khoá vàng là món vào túi đã khoá (không bán ở Chợ trời, không gửi thư), ổ mở xanh là
 * bán được. `share` (0..1, đồ rơi): phần số lần ra không khoá; 0 là khoá, trên 0 hiện ổ mở kèm %.
 */
export function LockMark({ locked, share, title }: { locked?: boolean; share?: number; title?: string }) {
  const { token } = theme.useToken()
  const open = share != null ? share > 0 : !locked
  const tip =
    title ??
    (share != null && share > 0 && share < 1
      ? `${formatPercent(share)} số lần ra không khoá (bán được ở Chợ trời), còn lại khoá`
      : open
        ? 'Không khoá: bán được ở Chợ trời, gửi thư được'
        : 'Khoá giao dịch: không bán ở Chợ trời, không gửi thư')
  const Icon = open ? UnlockOutlined : LockOutlined
  return (
    <Tooltip title={tip}>
      <Icon
        aria-label={open ? 'Không khoá' : 'Khoá giao dịch'}
        style={{ color: open ? token.colorSuccess : token.colorWarning, fontSize: 15 }}
      />
    </Tooltip>
  )
}
