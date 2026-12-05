import type { ComponentType } from 'react'
import {
  AimOutlined,
  AlertOutlined,
  BuildOutlined,
  CalendarOutlined,
  CrownOutlined,
  EnvironmentOutlined,
  FireOutlined,
  GoldOutlined,
  LineChartOutlined,
  ShopOutlined,
  GiftOutlined,
  HeartOutlined,
  ProfileOutlined,
  RiseOutlined,
  ScheduleOutlined,
  ShoppingCartOutlined,
  SkinOutlined,
  TagsOutlined,
  ThunderboltOutlined,
  ToolOutlined,
} from '@ant-design/icons'
import type { ConfigKey } from '@/types'
import { MapsPage } from '@/pages/world/MapsPage'
import { MobsPage } from '@/pages/mobs/MobsPage'
import { QuestsPage } from '@/pages/world/QuestsPage'
import { ShopsPage } from '@/pages/shops/ShopsPage'
import { SmithPage } from '@/pages/smith/SmithPage'
import { CraftsPage } from '@/pages/crafts/CraftsPage'
import { OpenPage } from '@/pages/open/OpenPage'
import { GearPage } from '@/pages/gear/GearPage'
import { LevelMailPage } from '@/pages/level-mail/LevelMailPage'
import { LevelExpPage } from '@/pages/level-exp/LevelExpPage'
import { MarketRulesPage } from '@/pages/market-rules/MarketRulesPage'
import { DropsPage } from '@/pages/drops/DropsPage'
import { WelfarePage } from '@/pages/welfare/WelfarePage'
import { DailyPage } from '@/pages/daily/DailyPage'
import { LuckyFlipPage } from '@/pages/lucky/LuckyFlipPage'
import { GiftCodesPage } from '@/pages/gift-codes/GiftCodesPage'
import { EventsPage } from '@/pages/events/EventsPage'
import { BossesPage } from '@/pages/bosses/BossesPage'
import { MapBossesPage } from '@/pages/bosses/MapBossesPage'
import { AlertRulesPage } from '@/pages/alerts/AlertRulesPage'

/**
 * Danh sách mọi màn cấu hình game (docs/rules/admin.md#cấu-hình, admin/README.md). Menu bên trái, màn "Tổng quan cấu
 * hình" (/config) và routes/router.tsx cùng đọc từ đây: thêm một màn mới là thêm **một dòng** vào `CONFIG_PAGES`.
 *
 * Nhóm theo phần của game:
 * - Thế giới: bản đồ, NPC, cổng, chỗ quái đứng, chỉ số quái, nhiệm vụ;
 * - Kinh tế: những gì người chơi tiêu tiền vào hay làm ra đồ (cửa hàng, Đổi Lượng, Pháp sư, Chế tạo, Mở hộp, chỉ số trang bị,
 *   Chợ trời);
 * - Phần thưởng: những gì người chơi nhận (đồ rơi, Phúc lợi, nhiệm vụ ngày, Lật hình, mã quà tặng, quà lên cấp, bảng EXP lên
 *   cấp);
 * - Sự kiện & Boss: sự kiện có giờ, boss thế giới, boss bản đồ.
 */
export type ConfigGroup = 'world' | 'economy' | 'rewards' | 'events'

export const CONFIG_GROUPS: { id: ConfigGroup; label: string }[] = [
  { id: 'world', label: 'Thế giới' },
  { id: 'economy', label: 'Kinh tế' },
  { id: 'rewards', label: 'Phần thưởng' },
  { id: 'events', label: 'Sự kiện & Boss' },
]

export interface ConfigPageDef {
  /** Đường dẫn của màn (router dựng route từ đây). */
  path: string
  /** Tên trong menu. */
  label: string
  /** Tiêu đề trên thanh đầu trang (mặc định = `label`). */
  title?: string
  icon: ComponentType
  /** Thành phần trang. */
  page: ComponentType
  group: ConfigGroup
  /**
   * Các khoá `game_core::tuning::KEYS` màn này sửa. Mỗi khoá thuộc đúng một màn (màn Tổng quan dẫn tới đó). Rỗng: màn
   * cấu hình không lưu trong `config_versions` theo world.toml (Sự kiện lưu riêng).
   */
  keys: ConfigKey[]
}

export const CONFIG_PAGES: ConfigPageDef[] = [
  // Thế giới
  { path: '/maps', label: 'Bản đồ', title: 'Bản đồ, NPC, cổng và quái', icon: EnvironmentOutlined, page: MapsPage, group: 'world', keys: ['maps', 'npcs', 'portals', 'spawns'] },
  { path: '/mobs', label: 'Quái', title: 'Chỉ số quái', icon: ThunderboltOutlined, page: MobsPage, group: 'world', keys: ['mobs'] },
  { path: '/quests', label: 'Nhiệm vụ', icon: ProfileOutlined, page: QuestsPage, group: 'world', keys: ['quests'] },
  // Kinh tế
  { path: '/shops', label: 'Cửa hàng & Đổi Lượng', icon: ShoppingCartOutlined, page: ShopsPage, group: 'economy', keys: ['shops', 'luong_exchange'] },
  { path: '/smith', label: 'Pháp sư', title: 'Pháp sư: nâng cấp, luyện đá, tách đá', icon: ToolOutlined, page: SmithPage, group: 'economy', keys: ['smith'] },
  { path: '/crafts', label: 'Chế tạo', icon: BuildOutlined, page: CraftsPage, group: 'economy', keys: ['crafts'] },
  { path: '/open', label: 'Mở hộp', title: 'Mở hộp: trứng, rương', icon: GoldOutlined, page: OpenPage, group: 'economy', keys: ['open'] },
  { path: '/gear', label: 'Trang bị', title: 'Trang bị: chỉ số, cường hoá', icon: SkinOutlined, page: GearPage, group: 'economy', keys: ['gear'] },
  { path: '/market-rules', label: 'Luật Chợ trời', title: 'Chợ trời: phí, thời gian bán, khoảng giá', icon: ShopOutlined, page: MarketRulesPage, group: 'economy', keys: ['market'] },
  { path: '/alert-rules', label: 'Ngưỡng cảnh báo', title: 'Ngưỡng cảnh báo bất thường', icon: AlertOutlined, page: AlertRulesPage, group: 'economy', keys: ['alerts'] },
  // Phần thưởng
  { path: '/drops', label: 'Đồ rơi', icon: GiftOutlined, page: DropsPage, group: 'rewards', keys: ['drop_bands', 'mob_drops', 'drop_quality'] },
  { path: '/welfare', label: 'Phúc lợi', icon: HeartOutlined, page: WelfarePage, group: 'rewards', keys: ['welfare'] },
  { path: '/daily', label: 'Nhiệm vụ hằng ngày', icon: ScheduleOutlined, page: DailyPage, group: 'rewards', keys: ['daily'] },
  { path: '/lucky-flip', label: 'Lật hình may mắn', icon: CrownOutlined, page: LuckyFlipPage, group: 'rewards', keys: ['lucky_flip'] },
  { path: '/gift-codes', label: 'Mã quà tặng', icon: TagsOutlined, page: GiftCodesPage, group: 'rewards', keys: ['gift_codes'] },
  { path: '/level-mail', label: 'Quà lên cấp', icon: RiseOutlined, page: LevelMailPage, group: 'rewards', keys: ['level_mail'] },
  { path: '/level-exp', label: 'Bảng EXP lên cấp', title: 'Bảng EXP lên cấp, cấp tối đa', icon: LineChartOutlined, page: LevelExpPage, group: 'rewards', keys: ['level_exp'] },
  // Sự kiện & Boss
  { path: '/events', label: 'Sự kiện', title: 'Sự kiện: Xu khóa, EXP, tỉ lệ rơi', icon: CalendarOutlined, page: EventsPage, group: 'events', keys: [] },
  { path: '/bosses', label: 'Boss thế giới', icon: FireOutlined, page: BossesPage, group: 'events', keys: ['world_bosses'] },
  { path: '/map-bosses', label: 'Boss bản đồ', icon: AimOutlined, page: MapBossesPage, group: 'events', keys: ['map_bosses'] },
]

/** Màn sửa khoá `key`; khoá server có mà chưa có màn thì `undefined`. */
export function pageOfKey(key: string): ConfigPageDef | undefined {
  return CONFIG_PAGES.find((p) => (p.keys as string[]).includes(key))
}
