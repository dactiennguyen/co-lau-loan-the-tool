import { useMemo, type ReactNode } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Alert, Badge, Card, Col, DatePicker, Form, Input, Row, Space, Switch, Tabs, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import {
  COUNTDOWN_SLOTS,
  countdownAtOk,
  countdownOf,
  countdownProblems,
  noticeTextProblem,
  noticeTitleProblem,
  shownNotice,
  SITE_CACHE_SECS,
  SITE_COUNTDOWN_TITLE_MAX,
  SITE_NOTICE_MAX,
  SITE_NOTICE_TITLE_MAX,
  SITE_URL_MAX,
  siteTabProblems,
  urlProblem,
  type CountdownSlot,
  type SiteTab,
  type SiteUrlKey,
} from '@/lib/site'
import { mutate } from '@/pages/drops/BandsEditor'
import { RulesShell } from '@/pages/rules/parts'
import type { SiteRules } from '@/types/site'

/** Bốn nền tảng của mục Tải game trên web. */
const PLATFORMS: { key: SiteUrlKey; show: 'android_show' | 'ios_show' | 'pc_show' | 'mac_show'; label: string; placeholder: string }[] = [
  { key: 'android_url', show: 'android_show', label: 'Android', placeholder: 'https://play.google.com/store/apps/details?id=…' },
  { key: 'ios_url', show: 'ios_show', label: 'iOS', placeholder: 'https://testflight.apple.com/join/…' },
  { key: 'pc_url', show: 'pc_show', label: 'Windows', placeholder: 'https://…/ThapNhiSuQuan-Windows-Setup.exe' },
  { key: 'mac_url', show: 'mac_show', label: 'macOS', placeholder: 'https://…/ThapNhiSuQuan-macOS.zip' },
]

/** Màu của hộp thông báo trên web (`.notice-box` trong web/src/app/globals.css). */
const WEB_NOTICE = { box: '#0e282b', gold: '#fbcd62', title: '#ffe9a8', text: '#fff6dc', ink: '#132526', edge: 'rgba(255, 233, 168, 0.55)' }

/** Bốn kênh của thanh Cộng đồng ghim trên đầu trang web, theo thứ tự hiện. */
const CHANNELS: { show: 'zalo_show' | 'facebook_show' | 'telegram_show' | 'tiktok_show'; url: SiteUrlKey; title: string; name: string; placeholder: string }[] = [
  { show: 'zalo_show', url: 'zalo_url', title: 'Zalo', name: 'nhóm Zalo', placeholder: 'https://zalo.me/g/…' },
  { show: 'facebook_show', url: 'facebook_url', title: 'Facebook', name: 'trang Facebook', placeholder: 'https://www.facebook.com/…' },
  { show: 'telegram_show', url: 'telegram_url', title: 'Telegram', name: 'kênh Telegram', placeholder: 'https://t.me/…' },
  { show: 'tiktok_show', url: 'tiktok_url', title: 'TikTok', name: 'kênh TikTok', placeholder: 'https://www.tiktok.com/@…' },
]

/** Năm tab của trang, theo thứ tự. */
const TABS: { key: SiteTab; label: string }[] = [
  { key: 'account', label: 'Tài khoản' },
  { key: 'downloads', label: 'Tải game' },
  { key: 'community', label: 'Cộng đồng' },
  { key: 'notice', label: 'Thông báo' },
  { key: 'countdown', label: 'Đếm ngược' },
]

/** Hai mốc đếm ngược: tên khung và chữ gợi ý ở ô tên. */
const COUNTDOWN_LABEL: Record<CountdownSlot, { title: string; placeholder: string }> = {
  countdown1: { title: 'Mốc thứ nhất', placeholder: 'Open Test' },
  countdown2: { title: 'Mốc thứ hai', placeholder: 'Open Alpha' },
}
/** Dạng giờ mở lưu trong cấu hình (như ô `datetime-local`), giờ Việt Nam. */
const AT_FORMAT = 'YYYY-MM-DDTHH:mm'
const isTab = (v: string | null): v is SiteTab => TABS.some((t) => t.key === v)

/** Lời dưới ô link tải, link cộng đồng: ô trống thì trang web làm gì. */
const SOON = 'Đang trống: nút này trên web ghi "Sắp ra mắt", không bấm được'
const PLATFORM_OFF = 'Đang tắt: nút này trên web ghi "Sắp ra mắt". Link vẫn giữ, bật lại là mở'
const CHANNEL_SOON = 'Đang trống: kênh này trên web ghi "Sắp ra mắt", không bấm được'

/** Một khung trong tab: tiêu đề (có thể kèm công tắc) và các ô. */
function Part({ title, extra, children }: { title: ReactNode; extra?: ReactNode; children: ReactNode }) {
  return (
    <Card size="small" title={title} extra={extra} styles={{ body: { paddingBottom: 0 } }}>
      {children}
    </Card>
  )
}

/** Dòng tóm tắt đầu mỗi tab: trang web đang làm gì với phần này. */
function Lead({ children }: { children: ReactNode }) {
  return (
    <Typography.Paragraph type="secondary" style={{ marginBottom: 12 }}>
      {children}
    </Typography.Paragraph>
  )
}

/** Ô link: báo lỗi ngay dưới ô, như kiểm tra của server. */
function UrlField({
  label,
  name,
  value,
  onChange,
  placeholder,
  extra,
  disabled,
}: {
  label: ReactNode
  /** Tên đọc cho trình đọc màn hình khi `label` không phải chữ. */
  name?: string
  value: string | undefined
  onChange: (v: string) => void
  placeholder: string
  /** Lời dưới ô khi link hợp lệ (ô có lỗi thì hiện lỗi). */
  extra?: string
  disabled?: boolean
}) {
  const why = urlProblem(value)
  return (
    <Form.Item label={label} validateStatus={why ? 'error' : undefined} help={why ? `Link ${why}` : undefined} extra={why ? undefined : extra}>
      <Input
        value={value ?? ''}
        onChange={(e) => onChange(e.target.value.trim())}
        placeholder={placeholder}
        maxLength={SITE_URL_MAX}
        allowClear
        disabled={disabled}
        inputMode="url"
        spellCheck={false}
        aria-label={name ?? (typeof label === 'string' ? label : undefined)}
      />
    </Form.Item>
  )
}

/** Hộp thông báo thu nhỏ, như trang web vẽ khi người chơi vào trang chủ (`NoticeModal` của web). */
function NoticePreview({ r }: { r: SiteRules }) {
  const notice = shownNotice(r)
  if (!notice) return <Typography.Text type="secondary">Trang web đang không hiện thông báo.</Typography.Text>
  // Như web: có link thì Xem chi tiết; không thì dẫn vào nhóm Zalo khi nhóm đang hiện và có link.
  const zalo = r.zalo_show && !!r.zalo_url && !urlProblem(r.zalo_url)
  const button = r.notice_url && !urlProblem(r.notice_url) ? 'Xem chi tiết' : zalo ? 'Vào nhóm Zalo' : undefined
  return (
    <div
      style={{
        width: 'min(340px, 100%)',
        padding: '22px 20px 18px',
        borderRadius: 16,
        background: WEB_NOTICE.box,
        border: `2px solid ${WEB_NOTICE.gold}`,
        textAlign: 'center',
        overflowWrap: 'anywhere',
      }}
    >
      <div style={{ color: WEB_NOTICE.gold, fontSize: 12, fontWeight: 800, letterSpacing: '0.14em' }}>THÔNG BÁO</div>
      <div style={{ marginTop: 6, color: WEB_NOTICE.title, fontSize: 28, fontWeight: 900, lineHeight: 1.1 }}>{notice.title}</div>
      {notice.text && <div style={{ marginTop: 8, color: WEB_NOTICE.text, fontWeight: 600 }}>{notice.text}</div>}
      {button && (
        <div style={{ marginTop: 16, padding: '9px 12px', borderRadius: 10, background: WEB_NOTICE.gold, color: WEB_NOTICE.ink, fontWeight: 700 }}>{button}</div>
      )}
      <div style={{ marginTop: 10, padding: '8px 12px', borderRadius: 10, border: `2px solid ${WEB_NOTICE.edge}`, color: WEB_NOTICE.text, fontWeight: 700 }}>Đóng</div>
    </div>
  )
}

/**
 * Hệ thống › Trang web (khoá `site`), chia năm tab: Tài khoản (đăng nhập, đăng ký trên web), Tải game (công tắc và link bốn
 * nền tảng), Cộng đồng (Zalo, Facebook, Telegram, TikTok), Thông báo (hộp nổi ở trang chủ, có xem trước), Đếm ngược (hai mốc
 * mở game ở đầu trang chủ). Một bản nháp và một nút Áp dụng cho cả năm tab; tab có ô lỗi hiện số lỗi; tab đang mở nằm trong
 * link (`?tab=`).
 */
export function SitePage() {
  const cfg = useConfigDraft<SiteRules>('site')
  const [sp, setSp] = useSearchParams()
  const raw = sp.get('tab')
  const tab: SiteTab = isTab(raw) ? raw : 'account'
  const byTab = useMemo(() => (cfg.draft ? siteTabProblems(cfg.draft) : null), [cfg.draft])
  const pick = (k: string) =>
    setSp(
      (prev) => {
        const n = new URLSearchParams(prev)
        n.set('tab', k)
        return n
      },
      { replace: true },
    )
  return (
    <RulesShell
      cfg={cfg}
      intro={`Những gì người chơi thấy trên trang web của game. Bấm Áp dụng xong, trang web nhận thay đổi sau khoảng ${SITE_CACHE_SECS} giây; ai đang mở sẵn trang thì thấy khi tải lại.`}
    >
      {(r) => {
        const set = (fn: (d: SiteRules) => void) => mutate(cfg, fn)
        const shown = CHANNELS.filter((c) => r[c.show])
        return (
          <Form layout="vertical">
            <Tabs
              activeKey={tab}
              onChange={pick}
              items={TABS.map((t) => ({
                key: t.key,
                label: (
                  <Badge count={byTab?.[t.key] ?? 0} size="small" offset={[8, -2]}>
                    <span>{t.label}</span>
                  </Badge>
                ),
                children: body(t.key),
              }))}
            />
          </Form>
        )

        function body(key: SiteTab) {
          switch (key) {
            case 'account':
              return (
                <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                  <Lead>Đăng nhập trên web để xem tài khoản, đổi mật khẩu; đăng ký để lập tài khoản ngay trên web.</Lead>
                  <Row gutter={[16, 16]}>
                    <Col xs={24} lg={12}>
                      <Part title="Đăng nhập trên web">
                        <Form.Item
                          extra={r.login ? 'Người chơi đăng nhập để xem tài khoản, đổi mật khẩu' : 'Trang web ẩn Đăng nhập; ai đang đăng nhập vẫn dùng tiếp tới khi hết phiên'}
                        >
                          <Switch checked={r.login} onChange={(v) => set((d) => void (d.login = v))} checkedChildren="Mở" unCheckedChildren="Đóng" aria-label="Đăng nhập trên web" />
                        </Form.Item>
                      </Part>
                    </Col>
                    <Col xs={24} lg={12}>
                      <Part title="Đăng ký trên web">
                        <Form.Item extra={r.register ? 'Người chơi lập tài khoản ngay trên web' : 'Trang web ẩn Đăng ký. Đăng ký trong game không theo công tắc này'}>
                          <Switch checked={r.register} onChange={(v) => set((d) => void (d.register = v))} checkedChildren="Mở" unCheckedChildren="Đóng" aria-label="Đăng ký trên web" />
                        </Form.Item>
                      </Part>
                    </Col>
                  </Row>
                  {!r.login && !r.register && <Alert type="warning" showIcon title="Đăng nhập và Đăng ký đều đang đóng: trang web chỉ còn phần giới thiệu." />}
                </Space>
              )
            case 'downloads':
              return (
                <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                  <Lead>Nút tải ở trang chủ và mục Tải game cuối trang. Công tắc bên phải mở hay ẩn cả mục; công tắc cạnh từng nền tảng mở riêng nền tảng đó. Nền tảng đang tắt hay chưa có link thì nút ghi "Sắp ra mắt".</Lead>
                  <Part
                    title="Link tải từng nền tảng"
                    extra={<Switch checked={r.downloads} onChange={(v) => set((d) => void (d.downloads = v))} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label="Hiện mục tải game" />}
                  >
                    {!r.downloads && <Alert type="info" showIcon title="Đang ẩn: trang web không có nút tải nào. Link vẫn giữ, bật lại là hiện." style={{ marginBottom: 16 }} />}
                    <Row gutter={[24, 0]}>
                      {PLATFORMS.map((p) => {
                        const on = r[p.show] !== false
                        return (
                          <Col key={p.key} xs={24} lg={12}>
                            <UrlField
                              label={
                                <Space size={8}>
                                  {p.label}
                                  <Switch
                                    size="small"
                                    checked={on}
                                    onChange={(v) => set((d) => void (d[p.show] = v))}
                                    checkedChildren="Mở"
                                    unCheckedChildren="Tắt"
                                    disabled={!r.downloads}
                                    aria-label={`Mở nút tải ${p.label}`}
                                  />
                                </Space>
                              }
                              name={p.label}
                              value={r[p.key]}
                              onChange={(v) => set((d) => void (d[p.key] = v))}
                              placeholder={p.placeholder}
                              extra={!on ? PLATFORM_OFF : r[p.key] ? undefined : SOON}
                              disabled={!r.downloads}
                            />
                          </Col>
                        )
                      })}
                    </Row>
                  </Part>
                </Space>
              )
            case 'community':
              return (
                <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                  <Lead>
                    Các kênh nằm ở thanh Cộng đồng ghim trên đầu trang web (cuộn trang vẫn thấy) và ở chân trang.{' '}
                    {shown.length === 0 ? 'Đang ẩn cả bốn kênh: trang web không có thanh Cộng đồng.' : `Đang hiện: ${shown.map((c) => c.title).join(', ')}.`}
                  </Lead>
                  <Row gutter={[16, 16]}>
                    {CHANNELS.map((c) => (
                      <Col key={c.url} xs={24} lg={12}>
                        <Part
                          title={c.title}
                          extra={<Switch checked={!!r[c.show]} onChange={(v) => set((d) => void (d[c.show] = v))} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label={`Hiện ${c.name}`} />}
                        >
                          <UrlField
                            label={`Link ${c.name}`}
                            value={r[c.url]}
                            onChange={(v) => set((d) => void (d[c.url] = v))}
                            placeholder={c.placeholder}
                            extra={!r[c.show] ? 'Đang ẩn: trang web không có kênh này' : r[c.url] ? undefined : CHANNEL_SOON}
                            disabled={!r[c.show]}
                          />
                        </Part>
                      </Col>
                    ))}
                  </Row>
                </Space>
              )
            case 'notice':
              return <NoticeTab r={r} set={set} />
            case 'countdown':
              return <CountdownTab r={r} set={set} />
          }
        }
      }}
    </RulesShell>
  )
}

/** Tab Thông báo: hộp nổi giữa màn hình khi người chơi vào trang chủ, có xem trước. */
function NoticeTab({ r, set }: { r: SiteRules; set: (fn: (d: SiteRules) => void) => void }) {
  const titleWhy = noticeTitleProblem(r)
  const textWhy = noticeTextProblem(r)
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Lead>Hộp nổi giữa màn hình mỗi lần người chơi vào trang chủ, kể cả khi tải lại trang.</Lead>
      <Part
        title="Hộp thông báo"
        extra={<Switch checked={r.notice_show} onChange={(v) => set((d) => void (d.notice_show = v))} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label="Hiện hộp thông báo" />}
      >
        <Row gutter={[24, 0]}>
          <Col xs={24} lg={12}>
            <Form.Item label="Tiêu đề" validateStatus={titleWhy ? 'error' : undefined} help={titleWhy ? `Tiêu đề ${titleWhy}` : undefined}>
              <Input
                value={r.notice_title}
                onChange={(e) => set((d) => void (d.notice_title = e.target.value))}
                placeholder="OPEN BETA"
                maxLength={SITE_NOTICE_TITLE_MAX}
                showCount
                aria-label="Tiêu đề thông báo"
              />
            </Form.Item>
            <Form.Item label="Lời thông báo" validateStatus={textWhy ? 'error' : undefined} help={textWhy ? `Lời thông báo ${textWhy}` : undefined} extra={textWhy ? undefined : 'Một đoạn dưới tiêu đề; để trống cũng được'}>
              <Input.TextArea
                value={r.notice_text}
                // Một đoạn: bỏ dấu xuống dòng khi gõ hay dán.
                onChange={(e) => set((d) => void (d.notice_text = e.target.value.replace(/[\r\n]+/g, ' ')))}
                placeholder="Mở cửa lúc 12h ngày 27/12"
                maxLength={SITE_NOTICE_MAX}
                showCount
                autoSize={{ minRows: 2, maxRows: 5 }}
                aria-label="Lời thông báo"
              />
            </Form.Item>
            <UrlField
              label="Nút chính mở link"
              value={r.notice_url}
              onChange={(v) => set((d) => void (d.notice_url = v))}
              placeholder="https://…"
              extra="Có link thì nút ghi Xem chi tiết. Để trống thì nút dẫn vào nhóm Zalo; nhóm Zalo đang ẩn hay chưa có link thì hộp chỉ có nút Đóng"
            />
          </Col>
          <Col xs={24} lg={12}>
            <Form.Item label="Xem trước">
              <NoticePreview r={r} />
            </Form.Item>
          </Col>
        </Row>
      </Part>
    </Space>
  )
}

/** Tab Đếm ngược: hai mốc mở game (tên, giờ mở theo giờ Việt Nam) ở đầu trang chủ; bật một hay cả hai. */
function CountdownTab({ r, set }: { r: SiteRules; set: (fn: (d: SiteRules) => void) => void }) {
  const now = Date.now()
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Lead>
        Đồng hồ đếm ngược ở đầu trang chủ, dưới tên game. Mốc gần nhất hiện to, mốc sau nhỏ hơn. Tới giờ mở thì trang web tự ẩn mốc đó; không còn mốc nào
        thì không có khối đếm ngược.
      </Lead>
      <Row gutter={[16, 16]}>
        {COUNTDOWN_SLOTS.map((slot) => {
          const c = countdownOf(r, slot)
          const why = countdownProblems(r, slot)
          const at = c.at && countdownAtOk(c.at) ? dayjs(c.at) : null
          // Giờ mở là giờ Việt Nam (UTC+7): đổi ra mốc thật để biết đã qua chưa, dù máy quản trị ở múi giờ nào.
          const passed = at ? Date.parse(`${c.at}:00+07:00`) <= now : false
          const label = COUNTDOWN_LABEL[slot]
          return (
            <Col key={slot} xs={24} lg={12}>
              <Part
                title={label.title}
                extra={
                  <Space size={8}>
                    {c.show && passed && <Tag color="orange">Đã qua giờ: web đang ẩn</Tag>}
                    <Switch checked={c.show} onChange={(v) => set((d) => void (d[`${slot}_show`] = v))} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label={`Hiện ${label.title.toLowerCase()}`} />
                  </Space>
                }
              >
                <Form.Item label="Tên mốc" validateStatus={why.title ? 'error' : undefined} help={why.title}>
                  <Input
                    value={c.title}
                    onChange={(e) => set((d) => void (d[`${slot}_title`] = e.target.value))}
                    placeholder={label.placeholder}
                    maxLength={SITE_COUNTDOWN_TITLE_MAX}
                    showCount
                    aria-label={`Tên ${label.title.toLowerCase()}`}
                  />
                </Form.Item>
                <Form.Item
                  label="Giờ mở (giờ Việt Nam)"
                  validateStatus={why.at ? 'error' : undefined}
                  help={why.at}
                  extra={why.at ? undefined : c.show ? undefined : 'Đang ẩn: trang web không đếm mốc này'}
                >
                  <DatePicker
                    showTime={{ format: 'HH:mm' }}
                    format="HH:mm DD/MM/YYYY"
                    value={at}
                    onChange={(v) => set((d) => void (d[`${slot}_at`] = v ? v.format(AT_FORMAT) : ''))}
                    status={why.at ? 'error' : undefined}
                    style={{ width: '100%' }}
                    aria-label={`Giờ mở ${label.title.toLowerCase()}`}
                  />
                </Form.Item>
              </Part>
            </Col>
          )
        })}
      </Row>
    </Space>
  )
}
