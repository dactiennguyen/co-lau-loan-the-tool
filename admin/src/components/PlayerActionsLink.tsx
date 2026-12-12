import { Button, Dropdown } from 'antd'
import { DownOutlined, HistoryOutlined } from '@ant-design/icons'
import { useNavigate } from 'react-router-dom'
import { useCan } from '@/hooks/usePerms'

/** Mã việc của Lịch sử › Pháp sư, mở hộp (`ActionKind::code` ở server, crates/core/src/history/action.rs). */
export type ActionKindCode =
  | 'upgrade'
  | 'fuse'
  | 'split'
  | 'transmute'
  | 'reelement'
  | 'ring_merge'
  | 'spirit_open'
  | 'spirit_wash'
  | 'spirit_release'
  | 'open'
  | 'craft'
  | 'lucky'

const LABEL = 'Lịch sử người chơi'
const TIP = 'Người chơi đã làm việc này ra sao (Nhật ký › Lịch sử › Pháp sư, mở hộp)'

/**
 * Nút sang Lịch sử › Pháp sư, mở hộp đã lọc sẵn theo việc (`/history?kind=…`). Nhiều việc thì là menu chọn việc. Không
 * có quyền `logs.view` thì ẩn. Khác nút "Lịch sử" của thanh cấu hình (các bản sửa cấu hình).
 */
export function PlayerActionsLink({ kinds }: { kinds: readonly { kind: ActionKindCode; label: string }[] }) {
  const can = useCan('logs.view')
  const navigate = useNavigate()
  if (!can || kinds.length === 0) return null
  const go = (kind: string) => navigate(`/history?kind=${kind}`)
  if (kinds.length === 1)
    return (
      <Button type="link" size="small" icon={<HistoryOutlined />} title={TIP} style={{ paddingInline: 0 }} onClick={() => go(kinds[0].kind)}>
        {LABEL}
      </Button>
    )
  return (
    <Dropdown menu={{ items: kinds.map((k) => ({ key: k.kind, label: k.label })), onClick: ({ key }) => go(key) }}>
      <Button type="link" size="small" icon={<HistoryOutlined />} title={TIP} style={{ paddingInline: 0 }}>
        {LABEL} <DownOutlined />
      </Button>
    </Dropdown>
  )
}
