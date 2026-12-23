import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { Alert } from 'antd'
import { AdminConfigService } from '@/services/adminConfig.service'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import { useCan } from '@/hooks/usePerms'
import { pageOfKey } from '@/config/pages'
import { CONFIG_OVERVIEW_PATH, invalidConfigItems, invalidConfigProblems, invalidConfigTitle } from '@/lib/invalidConfig'

/**
 * Băng đỏ trên mọi trang (AdminLayout): bản sửa cấu hình đã lưu mà server không áp dụng được lúc khởi động (món bị xoá
 * khỏi world.toml, bố cục đổi…), nên server đang chạy giá trị mặc định của world.toml cho các mục đó. Không đóng được:
 * còn tới khi quản trị viên mở từng mục, sửa và Áp dụng lại (hay Về mặc định). Cùng dữ liệu với Tổng quan cấu hình
 * (`GET /config`), đọc lại mỗi phút và ngay sau mỗi lần Áp dụng. Tài khoản không xem được cấu hình thì không hỏi server.
 */
export function InvalidConfigBanner() {
  const enabled = useCan('config.view')
  const q = useQuery({
    queryKey: [CONFIG_KEY, 'list'],
    queryFn: AdminConfigService.list,
    refetchInterval: 60_000,
    staleTime: 30_000,
    enabled,
  })
  const items = invalidConfigItems(q.data, (key) => pageOfKey(key)?.path)
  if (!items.length) return null
  return (
    <Alert
      type="error"
      showIcon
      role="alert"
      style={{ marginBottom: 16 }}
      title={invalidConfigTitle(items.length)}
      description={
        <ul style={{ margin: 0, paddingInlineStart: 18 }}>
          {items.map((it) => (
            <li key={it.key}>
              <Link to={it.path ?? CONFIG_OVERVIEW_PATH}>
                {it.label} ({it.key})
              </Link>
              : {invalidConfigProblems(it.problems)}
            </li>
          ))}
        </ul>
      }
    />
  )
}
