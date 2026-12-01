import { theme as antdTheme, type ThemeConfig } from 'antd'

// Kiểu "Data-Dense Dashboard" nền tối (ui-ux-pro-max): nền slate, thẻ tách bằng viền mảnh, xanh lá cho hành động
// chính và trạng thái tốt; chữ Fira Sans, số và mã Fira Code. Mọi màu trong trang lấy từ đây, không viết mã màu
// trong component.
export const BRAND = {
  primary: '#22C55E',
  primaryHover: '#4ADE80',
  primaryDark: '#16A34A',
  /** Chữ trên nền xanh lá (tương phản 7:1; chữ trắng chỉ 2,3:1). */
  onPrimary: '#0F172A',
  info: '#38BDF8',
  warning: '#F59E0B',
  error: '#EF4444',
  bg: '#0F172A',
  sider: '#0B1222',
  surface: '#1B2336',
  surfaceAlt: '#151D2E',
  muted: '#272F42',
  text: '#F8FAFC',
  textSoft: '#CBD5E1',
  textMuted: '#94A3B8',
  border: '#2A3448',
  borderStrong: '#475569',
} as const

/** Màu dữ liệu cho biểu đồ, theo thứ tự dùng (phân biệt được cả khi mù màu đỏ-lục nhờ độ sáng khác nhau). */
export const CHART = {
  series: ['#22C55E', '#38BDF8', '#F59E0B', '#A78BFA', '#F43F5E'],
  grid: '#26304A',
  axis: '#94A3B8',
  tooltipBg: '#111A2C',
} as const

export const FONT_STACK =
  "'Fira Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif"
export const MONO_STACK = "'Fira Code', ui-monospace, SFMono-Regular, Menlo, Consolas, monospace"

export const theme: ThemeConfig = {
  algorithm: antdTheme.darkAlgorithm,
  token: {
    colorPrimary: BRAND.primary,
    colorInfo: BRAND.info,
    colorSuccess: BRAND.primary,
    colorWarning: BRAND.warning,
    colorError: BRAND.error,
    colorLink: BRAND.info,
    colorLinkHover: '#7DD3FC',
    colorTextBase: BRAND.text,
    colorTextLightSolid: BRAND.onPrimary,
    colorBgBase: BRAND.bg,
    colorBgLayout: BRAND.bg,
    colorBgContainer: BRAND.surface,
    colorBgElevated: '#202A40',
    colorBorder: BRAND.borderStrong,
    colorBorderSecondary: BRAND.border,
    colorFillAlter: BRAND.surfaceAlt,
    colorBgContainerDisabled: 'rgba(148,163,184,0.06)',
    colorTextDisabled: '#64748B',
    fontFamily: FONT_STACK,
    fontFamilyCode: MONO_STACK,
    fontSize: 14,
    borderRadius: 6,
    borderRadiusLG: 8,
    controlHeight: 32,
    motionDurationMid: '0.18s',
    wireframe: false,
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
      darkItemSelectedBg: 'rgba(34,197,94,0.14)',
      darkItemSelectedColor: BRAND.primaryHover,
      darkGroupTitleColor: '#64748B',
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
      defaultBg: BRAND.surfaceAlt,
      defaultBorderColor: BRAND.borderStrong,
      defaultBgDisabled: 'rgba(148,163,184,0.06)',
      borderColorDisabled: BRAND.border,
    },
    Card: {
      headerBg: 'transparent',
      headerFontSize: 15,
      headerHeight: 48,
      bodyPadding: 16,
      boxShadowTertiary: 'none',
    },
    Table: {
      headerBg: BRAND.surfaceAlt,
      headerColor: BRAND.textMuted,
      headerSplitColor: 'transparent',
      rowHoverBg: 'rgba(148,163,184,0.06)',
      rowSelectedBg: 'rgba(34,197,94,0.10)',
      rowSelectedHoverBg: 'rgba(34,197,94,0.14)',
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
    Tabs: { itemSelectedColor: BRAND.primaryHover, inkBarColor: BRAND.primary, itemHoverColor: BRAND.text },
    Tag: { defaultBg: BRAND.muted, defaultColor: BRAND.textSoft },
    Input: { activeShadow: '0 0 0 2px rgba(34,197,94,0.25)' },
    Select: { optionSelectedBg: 'rgba(34,197,94,0.14)' },
    Modal: { contentBg: BRAND.surface, headerBg: BRAND.surface, footerBg: BRAND.surface },
    Tooltip: { colorBgSpotlight: '#111A2C' },
    Segmented: { itemSelectedBg: BRAND.muted, trackBg: BRAND.surfaceAlt },
    Alert: { withDescriptionPadding: '10px 14px' },
    Descriptions: { labelBg: BRAND.surfaceAlt },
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
