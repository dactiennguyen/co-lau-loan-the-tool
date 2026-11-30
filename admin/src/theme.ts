import type { ThemeConfig } from 'antd'

// Tông "kiếm hiệp": vàng đồng trên nền giấy, thanh bên nâu mực (gần màu app/desktop, nhưng nền sáng cho bảng dày chữ).
export const BRAND = {
  primary: '#b07d2b',
  primaryDark: '#7a5418',
  primaryHover: '#c9963f',
  accent: '#8a3b2e',
  surface: '#ffffff',
  bg: '#f5f2ec',
  ink: '#1c1612',
  inkSoft: '#2a211b',
  text: '#2b2520',
  textMuted: '#7b7268',
  border: '#e8e1d6',
} as const

export const FONT_STACK =
  "'Be Vietnam Pro', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif"

export const theme: ThemeConfig = {
  token: {
    colorPrimary: BRAND.primary,
    colorInfo: BRAND.primary,
    colorLink: BRAND.primaryDark,
    colorError: '#c0392b',
    colorTextBase: BRAND.text,
    colorBgLayout: BRAND.bg,
    colorBorder: BRAND.border,
    colorBorderSecondary: BRAND.border,
    fontFamily: FONT_STACK,
    fontSize: 14,
    borderRadius: 8,
    controlHeight: 36,
    wireframe: false,
  },
  components: {
    Layout: {
      headerBg: BRAND.surface,
      headerHeight: 60,
      headerPadding: '0 24px',
      siderBg: BRAND.ink,
      triggerBg: BRAND.inkSoft,
      bodyBg: BRAND.bg,
    },
    Menu: {
      darkItemBg: BRAND.ink,
      darkSubMenuItemBg: '#15100d',
      darkItemSelectedBg: BRAND.primary,
      darkItemHoverBg: 'rgba(255,255,255,0.07)',
      darkGroupTitleColor: '#a8987f',
      itemBorderRadius: 8,
      itemMarginInline: 8,
    },
    Button: { fontWeight: 500, primaryShadow: 'none' },
    Card: {
      borderRadiusLG: 12,
      boxShadowTertiary: '0 1px 3px rgba(43,37,32,0.06), 0 1px 2px rgba(43,37,32,0.04)',
    },
    Table: {
      headerBg: '#faf7f2',
      headerColor: BRAND.textMuted,
      rowHoverBg: '#fbf6ec',
      cellPaddingBlock: 12,
    },
    Statistic: { titleFontSize: 13, contentFontSize: 22 },
    Tabs: { itemSelectedColor: BRAND.primaryDark, inkBarColor: BRAND.primary },
  },
}
