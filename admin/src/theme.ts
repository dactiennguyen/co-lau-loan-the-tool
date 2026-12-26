import { theme as antdTheme, type ThemeConfig } from 'antd'

// Kiểu "Data-Dense Dashboard" nền tối (ui-ux-pro-max), tông Thập Nhị Sứ Quân: nền mực xanh đêm, vàng kim cho thương
// hiệu và hành động chính, ngọc bích cho trạng thái tốt, đỏ son cho lỗi; thẻ tách bằng viền mảnh. Chữ Fira Sans, số và
// mã Fira Code. Mọi màu trong trang lấy từ đây (BRAND, GAME, MENU_TONES), không viết mã màu trong component.
// Mọi màu chữ trên nền surface/bg đạt WCAG AA (≥ 4,5:1).
export const BRAND = {
  /** Vàng kim: nút chính, mục menu đang chọn, logo. */
  primary: '#F2B13B',
  primaryHover: '#F7C664',
  primaryDark: '#D4931C',
  /** Chữ trên nền vàng (tương phản 9:1; chữ trắng chỉ 1,9:1). */
  onPrimary: '#1C1403',
  /** Vàng nhạt cho tiêu đề bảng, tên nhóm. */
  goldSoft: '#E9CB85',
  /** Ngọc bích: trạng thái tốt, số tăng, online. */
  success: '#34D399',
  info: '#60A5FA',
  warning: '#FB923C',
  /** Đỏ son (chữ lỗi 6:1 trên nền thẻ; nút nguy hiểm dùng chữ onPrimary). */
  error: '#F87171',
  // Ba lớp nền tách nhau rõ (08/12: bản cũ thẻ/trang 1,12:1, ô nhập/thẻ 1,04:1 nên trang nhìn xỉn): trang tối nhất,
  // thẻ sáng hơn hẳn, ô nhập lõm xuống (tối hơn thẻ), đầu thẻ/đầu bảng và nút nổi lên (sáng hơn thẻ).
  bg: '#060913',
  sider: '#05070F',
  surface: '#1C2644',
  /** Lõm: ô nhập, thanh lọc, rãnh thanh %. */
  surfaceAlt: '#0E1529',
  /** Thẻ nằm trong một thẻ khác (index.css `--surface-nested`): sáng hơn thẻ ngoài một bậc. */
  surfaceNested: '#212C4D',
  /** Nổi: đầu thẻ, đầu bảng, nhãn Descriptions. */
  head: '#253154',
  /** Nút thường. */
  raised: '#2A365C',
  elevated: '#222D4F',
  muted: '#2C3859',
  text: '#F8FAFC',
  textSoft: '#CBD5E1',
  textMuted: '#94A3B8',
  border: '#34416A',
  borderStrong: '#4F5F90',
} as const

/** Nền mờ của một màu (thẻ, ô icon): `tint('#F2B13B', 0.14)`. */
export function tint(hex: string, alpha: number): string {
  const n = parseInt(hex.slice(1), 16)
  return `rgba(${(n >> 16) & 255},${(n >> 8) & 255},${n & 255},${alpha})`
}

/** Màu của dữ liệu game, dùng chung mọi trang (components/GameCells.tsx). */
export const GAME = {
  /** Hệ theo mã của world.toml `[[element]]`; 0 là không hệ. */
  element: { 0: '#94A3B8', 1: '#F87171', 2: '#FACC15', 4: '#38BDF8' } as Record<number, string>,
  /** Phẩm chất 0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi: tô cả tên món như trong game. */
  quality: ['#E2E8F0', '#60A5FA', '#C084FC', '#FB923C'],
  /** Hai loại tiền (`wallet::Currency`). */
  currency: { xu: '#FBBF24', kim: '#F0ABFC' },
  /** Thẻ "Khoá" của món khoá giao dịch. */
  locked: '#2DD4BF',
  /** Tên dòng chỉ số theo nhóm: đánh, thủ, sinh lực, còn lại. */
  stat: { attack: '#FCA5A5', defense: '#93C5FD', hp: '#86EFAC', other: '#C4B5FD' },
  /** Số cường hoá (+N), Khai Linh. */
  plus: '#4ADE80',
  spirit: '#F0ABFC',
  /** Bảo thạch trên món (lỗ, viên đá, phần đá + sao của dòng chỉ số) và sao. */
  gem: '#67E8F9',
  star: '#FCD34D',
  /** Danh vọng, danh hiệu Đấu Trường. */
  fame: '#FCD34D',
  title: '#FDA4AF',
  /** Điểm Thanh vàng của nhân vật. */
  goldBar: '#F59E0B',
  /** Cúp hạng 1, 2, 3 của Bảng xếp hạng: vàng, bạc, đồng. */
  medal: ['#D4A017', '#9E9E9E', '#B06D3B'],
} as const

/** Màu icon của từng nhóm menu (theo `MenuGroupId` của config/pages.ts): icon nhóm và icon các mục trong nhóm. */
export const MENU_TONES: Record<string, string> = {
  watch: '#38BDF8',
  commands: '#F2B13B',
  config: '#A78BFA',
  world: '#34D399',
  economy: '#FBBF24',
  rewards: '#F472B6',
  seasons: '#4ADE80',
  events: '#F87171',
  logs: '#22D3EE',
  system: '#818CF8',
}

/** Màu dữ liệu cho biểu đồ, theo thứ tự dùng (phân biệt được cả khi mù màu đỏ-lục nhờ độ sáng khác nhau). */
export const CHART = {
  series: ['#F2B13B', '#38BDF8', '#34D399', '#A78BFA', '#F87171'],
  grid: '#34416A',
  axis: '#94A3B8',
  tooltipBg: '#10172B',
} as const

export const FONT_STACK =
  "'Fira Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif"
export const MONO_STACK = "'Fira Code', ui-monospace, SFMono-Regular, Menlo, Consolas, monospace"

export const theme: ThemeConfig = {
  algorithm: antdTheme.darkAlgorithm,
  token: {
    colorPrimary: BRAND.primary,
    colorInfo: BRAND.info,
    colorSuccess: BRAND.success,
    colorWarning: BRAND.warning,
    colorError: BRAND.error,
    colorLink: BRAND.primary,
    colorLinkHover: BRAND.primaryHover,
    colorTextBase: BRAND.text,
    colorTextLightSolid: BRAND.onPrimary,
    colorBgBase: BRAND.bg,
    colorBgLayout: BRAND.bg,
    colorBgContainer: BRAND.surface,
    colorBgElevated: BRAND.elevated,
    colorBorder: BRAND.borderStrong,
    colorBorderSecondary: BRAND.border,
    colorFillAlter: BRAND.surfaceAlt,
    colorBgContainerDisabled: 'rgba(148,163,184,0.06)',
    colorTextDisabled: '#6B7894',
    fontFamily: FONT_STACK,
    fontFamilyCode: MONO_STACK,
    fontSize: 14,
    borderRadius: 6,
    borderRadiusLG: 8,
    controlHeight: 32,
    motionDurationMid: '0.18s',
    wireframe: false,
    // Khung nổi (danh sách của ô chọn, menu thả, lịch, popover): nền tối nên bóng đen không thấy; vòng 1 px viền đậm làm
    // khung rõ, thêm bóng tối mờ để tách khỏi trang.
    boxShadowSecondary: `0 0 0 1px ${BRAND.borderStrong}, 0 10px 28px rgba(0,0,0,0.6), 0 2px 6px rgba(0,0,0,0.4)`,
  },
  components: {
    Layout: {
      headerBg: BRAND.bg,
      headerHeight: 56,
      headerPadding: '0 20px',
      siderBg: BRAND.sider,
      triggerBg: BRAND.sider,
      triggerColor: BRAND.textMuted,
      bodyBg: BRAND.bg,
    },
    Menu: {
      darkItemBg: BRAND.sider,
      darkSubMenuItemBg: BRAND.sider,
      darkPopupBg: BRAND.surface,
      darkItemColor: BRAND.textMuted,
      darkItemHoverColor: BRAND.text,
      darkItemHoverBg: 'rgba(148,163,184,0.08)',
      darkItemSelectedBg: tint(BRAND.primary, 0.14),
      darkItemSelectedColor: BRAND.primaryHover,
      darkGroupTitleColor: '#8391B0',
      itemBorderRadius: 6,
      itemMarginInline: 8,
      itemHeight: 36,
      groupTitleFontSize: 11,
    },
    Button: {
      fontWeight: 500,
      primaryShadow: 'none',
      defaultShadow: 'none',
      dangerShadow: 'none',
      defaultBg: BRAND.raised,
      defaultHoverBg: BRAND.muted,
      defaultBorderColor: BRAND.borderStrong,
      defaultBgDisabled: 'rgba(148,163,184,0.06)',
      borderColorDisabled: BRAND.border,
    },
    Card: {
      // Đầu thẻ nổi trên thân thẻ, tiêu đề vàng nhạt như đầu bảng.
      headerBg: BRAND.head,
      colorTextHeading: BRAND.goldSoft,
      headerFontSize: 15,
      headerHeight: 48,
      bodyPadding: 16,
      boxShadowTertiary: 'none',
    },
    Table: {
      headerBg: BRAND.head,
      headerColor: BRAND.goldSoft,
      headerSplitColor: 'transparent',
      rowHoverBg: 'rgba(148,163,184,0.06)',
      rowSelectedBg: tint(BRAND.primary, 0.1),
      rowSelectedHoverBg: tint(BRAND.primary, 0.14),
      borderColor: BRAND.border,
      cellPaddingBlock: 8,
      cellPaddingInline: 12,
      cellPaddingBlockSM: 6,
      footerBg: BRAND.surfaceAlt,
      bodySortBg: 'rgba(148,163,184,0.04)',
      headerSortActiveBg: BRAND.muted,
      headerSortHoverBg: BRAND.muted,
    },
    Statistic: { titleFontSize: 12, contentFontSize: 22 },
    Progress: { defaultColor: BRAND.primary },
    Tabs: { itemSelectedColor: BRAND.primaryHover, inkBarColor: BRAND.primary, itemHoverColor: BRAND.text },
    Tag: { defaultBg: BRAND.muted, defaultColor: BRAND.textSoft },
    Select: {
      selectorBg: BRAND.surfaceAlt,
      optionSelectedBg: tint(BRAND.primary, 0.14),
      optionActiveBg: 'rgba(148,163,184,0.1)',
      // Ô đang mở (đang gõ tìm): viền vàng như ô nhập.
      activeBorderColor: BRAND.primary,
      activeOutlineColor: tint(BRAND.primary, 0.25),
    },
    Modal: { contentBg: BRAND.surface, headerBg: BRAND.surface, footerBg: BRAND.surface },
    // colorTextLightSolid chung là chữ tối trên nút vàng: chú thích nền tối cần chữ sáng.
    Tooltip: { colorBgSpotlight: CHART.tooltipBg, colorTextLightSolid: BRAND.text },
    Segmented: { itemSelectedBg: BRAND.muted, trackBg: BRAND.surfaceAlt },
    Alert: { withDescriptionPadding: '10px 14px' },
    Descriptions: { labelBg: BRAND.head, labelColor: BRAND.goldSoft },
    // Ô nhập lõm xuống: nền tối hơn thẻ để thấy ngay chỗ gõ được.
    Input: { colorBgContainer: BRAND.surfaceAlt, activeBg: BRAND.surfaceAlt, hoverBg: BRAND.surfaceAlt, activeShadow: `0 0 0 2px ${tint(BRAND.primary, 0.25)}` },
    InputNumber: { colorBgContainer: BRAND.surfaceAlt, activeBg: BRAND.surfaceAlt, hoverBg: BRAND.surfaceAlt },
    DatePicker: { colorBgContainer: BRAND.surfaceAlt },
  },
}

/** Props dùng chung cho `Tooltip`, `CartesianGrid`, trục của recharts trên nền tối. */
export const chartProps = {
  grid: { strokeDasharray: '3 3', stroke: CHART.grid, vertical: false },
  axis: { stroke: CHART.axis, tick: { fill: CHART.axis, fontSize: 12 }, tickLine: false, axisLine: { stroke: CHART.grid } },
  tooltip: {
    contentStyle: {
      background: CHART.tooltipBg,
      border: `1px solid ${BRAND.border}`,
      borderRadius: 6,
      color: BRAND.text,
      fontSize: 12,
    },
    labelStyle: { color: BRAND.textSoft },
    cursor: { fill: 'rgba(148,163,184,0.08)' },
  },
} as const

/** Màu của một tỉ lệ % (0–100) trong các bảng cấu hình: cao ngọc bích, vừa vàng chanh (khác hẳn cam), thấp cam, rất thấp đỏ son. */
export function rateTone(pct: number): string {
  if (pct >= 50) return BRAND.success
  if (pct >= 20) return '#FDE047'
  if (pct >= 5) return BRAND.warning
  return BRAND.error
}

/** Màu thẻ trang bị theo bậc cấp (1, 21, 51, 101, 151+), như màu phẩm chất trong game. */
const GEAR_TIERS: [number, string][] = [
  [151, '#F472B6'],
  [101, '#FB923C'],
  [51, '#C084FC'],
  [21, '#60A5FA'],
  [0, '#CBD5E1'],
]
export const gearTierTone = (level: number) => GEAR_TIERS.find(([min]) => level >= min)![1]

/** Màu các đoạn của thanh chia phần (Mở hộp, Lật hình, quái rơi một món): 10 màu khác hẳn nhau, lặp lại khi nhiều hơn. */
export const BAR_COLORS = ['#F2B13B', '#38BDF8', '#34D399', '#A78BFA', '#F87171', '#F472B6', '#2DD4BF', '#FB923C', '#818CF8', '#A3E635']
