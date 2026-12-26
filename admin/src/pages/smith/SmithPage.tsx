import { useLocation } from 'react-router-dom'
import { Alert, Space, Tag } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PlayerActionsLink, type ActionKindCode } from '@/components/PlayerActionsLink'
import { PageTabs, activeTab } from '@/components/PageTabs'
import { ActionStatsCard } from '@/pages/stats/actionStats'
import { MENU } from '@/config/pages'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import type { CraftDef, SmithRules } from '@/types'
import { CraftsTab } from '@/pages/crafts/CraftsPage'
import { PLUS_MAX } from './smithMath'
import { UpgradeTab } from './UpgradeTab'
import { CharmTab, FuseTab, ReelementTab, RingTab, SplitTab, SpiritTab, WashTab } from './OtherTabs'
import { GemTab } from './GemTab'

const BASE = '/smith'
// Đọc lúc vẽ, không lúc nạp module: config/pages.ts nạp trang này trước khi MENU có giá trị.
const page = () => MENU.flatMap((g) => g.pages).find((p) => p.path === BASE)!

const TABS = {
  '/smith': UpgradeTab,
  '/smith/fuse': FuseTab,
  '/smith/split': SplitTab,
  '/smith/reelement': ReelementTab,
  '/smith/ring': RingTab,
  '/smith/charm': CharmTab,
  '/smith/spirit': SpiritTab,
  '/smith/wash': WashTab,
  '/smith/gem': GemTab,
} as const

/** Việc người chơi của từng tab, cho nút Lịch sử người chơi (Nâng cấp gồm cả Chuyển hoá: dời cấp sang món khác). */
const ACTIONS: Record<keyof typeof TABS, readonly { kind: ActionKindCode; label: string }[]> = {
  '/smith': [
    { kind: 'upgrade', label: 'Nâng cấp' },
    { kind: 'transmute', label: 'Chuyển hoá' },
  ],
  '/smith/fuse': [{ kind: 'fuse', label: 'Luyện đá' }],
  '/smith/split': [{ kind: 'split', label: 'Tách đá' }],
  '/smith/reelement': [{ kind: 'reelement', label: 'Đổi hệ' }],
  '/smith/ring': [{ kind: 'ring_merge', label: 'Ghép Nhẫn' }],
  '/smith/charm': [{ kind: 'charm_merge', label: 'Ghép bùa' }],
  '/smith/spirit': [
    { kind: 'spirit_open', label: 'Khai Linh' },
    { kind: 'spirit_wash', label: 'Tẩy Linh' },
    { kind: 'spirit_release', label: 'Phóng sinh' },
  ],
  '/smith/wash': [{ kind: 'gear_wash', label: 'Tẩy cánh, cải trang' }],
  '/smith/gem': [
    { kind: 'drill', label: 'Đục lỗ' },
    { kind: 'star_up', label: 'Nâng sao' },
    { kind: 'inlay', label: 'Khảm bảo thạch' },
    { kind: 'unsocket', label: 'Tháo bảo thạch' },
    { kind: 'gem_craft', label: 'Chế Tạo Bảo Thạch' },
    { kind: 'gem_fuse', label: 'Dung hợp bảo thạch' },
  ],
}

/**
 * Pháp sư (khoá `smith`): mỗi việc một tab (Nâng cấp, Luyện đá, Tách đá, Đổi hệ, Ghép Nhẫn, Ghép bùa, Linh thú, Tẩy chỉ số, Bảo thạch). Chín tab này sửa chung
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
  const actions = ACTIONS[tab] ?? ACTIONS['/smith']
  return (
    <>
      <PageTabs page={PAGE} labels={labels} />
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        <ConfigBar cfg={cfg} extra={<PlayerActionsLink kinds={actions} />} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {s && s.steps.length !== PLUS_MAX && <Alert type="error" showIcon title={`Bảng nâng cấp cần đúng ${PLUS_MAX} dòng, đang có ${s.steps.length}`} />}
        <ActionStatsCard key={tab} kinds={actions.map((a) => a.kind)} title={actions.map((a) => a.label).join(', ')} />
        <Body cfg={cfg} />
      </Space>
    </>
  )
}
