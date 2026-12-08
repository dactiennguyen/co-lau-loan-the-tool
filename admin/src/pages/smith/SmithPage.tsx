import { useLocation } from 'react-router-dom'
import { Alert, Space, Tag } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PageTabs, activeTab } from '@/components/PageTabs'
import { MENU } from '@/config/pages'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import type { CraftDef, SmithRules } from '@/types'
import { CraftsTab } from '@/pages/crafts/CraftsPage'
import { PLUS_MAX } from './smithMath'
import { UpgradeTab } from './UpgradeTab'
import { FuseTab, ReelementTab, RingTab, SplitTab, SpiritTab } from './OtherTabs'

const BASE = '/smith'
// Đọc lúc vẽ, không lúc nạp module: config/pages.ts nạp trang này trước khi MENU có giá trị.
const page = () => MENU.flatMap((g) => g.pages).find((p) => p.path === BASE)!

const TABS = {
  '/smith': UpgradeTab,
  '/smith/fuse': FuseTab,
  '/smith/split': SplitTab,
  '/smith/reelement': ReelementTab,
  '/smith/ring': RingTab,
  '/smith/spirit': SpiritTab,
} as const

/**
 * Pháp sư (khoá `smith`): mỗi việc một tab (Nâng cấp, Luyện đá, Tách đá, Đổi hệ, Ghép Nhẫn, Linh thú). Sáu tab này sửa chung
 * một bản nháp nên chuyển tab không mất chỗ đang sửa; thanh cấu hình (Áp dụng, Xuất TOML…) ở các tab đó là của cả khoá.
 * Tab Chế tạo là khoá riêng `crafts`, có thanh cấu hình riêng.
 */
export function SmithPage() {
  const { pathname } = useLocation()
  const PAGE = page()
  const tab = activeTab(PAGE, pathname) as keyof typeof TABS
  const cfg = useConfigDraft<SmithRules>('smith')
  // Chế tạo là khoá riêng (`crafts`) nhưng ở chung trang: giữ cả hai bản nháp ở đây để chuyển tab không mất.
  const crafts = useConfigDraft<CraftDef[]>('crafts')
  useLeaveGuard(cfg.dirty || crafts.dirty, BASE)
  const s = cfg.draft
  const draftTag = (d: boolean) => (d ? <Tag color="blue">nháp</Tag> : null)
  // Hai khoá: thẻ "nháp" cho biết khoá nào đang có bản sửa chưa áp dụng khi đang ở tab của khoá kia.
  const labels = { '/smith': <span>Nâng cấp {draftTag(cfg.dirty)}</span>, '/smith/crafts': <span>Chế tạo {draftTag(crafts.dirty)}</span> }
  if (pathname.startsWith(`${BASE}/crafts`))
    return (
      <>
        <PageTabs page={PAGE} labels={labels} />
        <CraftsTab cfg={crafts} />
      </>
    )
  const Body = TABS[tab] ?? UpgradeTab
  return (
    <>
      <PageTabs page={PAGE} labels={labels} />
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {s && s.steps.length !== PLUS_MAX && <Alert type="error" showIcon title={`Bảng nâng cấp cần đúng ${PLUS_MAX} dòng, đang có ${s.steps.length}`} />}
        <Body cfg={cfg} />
      </Space>
    </>
  )
}
