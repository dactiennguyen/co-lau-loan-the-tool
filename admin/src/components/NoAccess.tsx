import { Button, Result } from 'antd'
import { useNavigate } from 'react-router-dom'
import { firstAllowedPath } from '@/config/pages'
import { usePerms } from '@/hooks/usePerms'
import { needName, type Need } from '@/lib/perms'

/** Trang thay cho màn mà tài khoản không có quyền xem (mở thẳng đường dẫn, link cũ, quyền vừa bị bỏ). */
export function NoAccess({ need }: { need: Need }) {
  const navigate = useNavigate()
  const perms = usePerms()
  const home = firstAllowedPath(perms)
  return (
    <Result
      status="403"
      title="Không có quyền"
      subTitle={
        <>
          Tài khoản của bạn chưa có quyền <b>{needName(need)}</b> để xem trang này. Nhờ Super admin tích thêm quyền ở Hệ
          thống › Tài khoản quản trị.
        </>
      }
      extra={
        home ? (
          <Button type="primary" onClick={() => navigate(home, { replace: true })}>
            Về trang được xem
          </Button>
        ) : null
      }
    />
  )
}
