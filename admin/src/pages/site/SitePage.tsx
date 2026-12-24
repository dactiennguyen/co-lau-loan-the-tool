import type { ReactNode } from 'react'
import { Alert, Card, Col, Form, Input, Row, Space, Switch, Typography } from 'antd'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import {
  noticeTextProblem,
  noticeTitleProblem,
  shownNotice,
  SITE_CACHE_SECS,
  SITE_NOTICE_MAX,
  SITE_NOTICE_TITLE_MAX,
  SITE_URL_MAX,
  urlProblem,
  type SiteUrlKey,
} from '@/lib/site'
import { mutate } from '@/pages/drops/BandsEditor'
import { RulesShell } from '@/pages/rules/parts'
import type { SiteRules } from '@/types/site'

/** Bốn nền tảng của mục Tải game trên web. */
const PLATFORMS: { key: SiteUrlKey; label: string; placeholder: string }[] = [
  { key: 'android_url', label: 'Android', placeholder: 'https://play.google.com/store/apps/details?id=…' },
  { key: 'ios_url', label: 'iOS', placeholder: 'https://testflight.apple.com/join/…' },
  { key: 'pc_url', label: 'Windows', placeholder: 'https://…/ThapNhiSuQuan-Windows-Setup.exe' },
  { key: 'mac_url', label: 'macOS', placeholder: 'https://…/ThapNhiSuQuan-macOS.zip' },
]

/** Màu của hộp thông báo trên web (`.notice-box` trong web/src/app/globals.css). */
const WEB_NOTICE = { box: '#0e282b', gold: '#fbcd62', title: '#ffe9a8', text: '#fff6dc', ink: '#132526', edge: 'rgba(255, 233, 168, 0.55)' }

/** Lời dưới ô link tải, link cộng đồng: ô trống thì trang web làm gì. */
const SOON = 'Đang trống: nút này trên web ghi "Sắp ra mắt", không bấm được'
const HIDDEN = 'Đang trống: trang web không hiện kênh này'

/** Một phần của trang: tiêu đề và các ô. */
function Part({ title, children }: { title: string; children: ReactNode }) {
  return (
    <Card size="small" title={title} styles={{ body: { paddingBottom: 0 } }}>
      {children}
    </Card>
  )
}

/** Ô link: báo lỗi ngay dưới ô, như kiểm tra của server. */
function UrlField({
  label,
  value,
  onChange,
  placeholder,
  extra,
  disabled,
}: {
  label: string
  value: string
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
        value={value}
        onChange={(e) => onChange(e.target.value.trim())}
        placeholder={placeholder}
        maxLength={SITE_URL_MAX}
        allowClear
        disabled={disabled}
        inputMode="url"
        spellCheck={false}
        aria-label={label}
      />
    </Form.Item>
  )
}

/** Hộp thông báo thu nhỏ, như trang web vẽ khi người chơi vào trang chủ (`NoticeModal` của web). */
function NoticePreview({ r }: { r: SiteRules }) {
  const notice = shownNotice(r)
  if (!notice) return <Typography.Text type="secondary">Trang web đang không hiện thông báo.</Typography.Text>
  // Như web: có link thì Xem chi tiết; không thì dẫn vào nhóm Zalo khi nhóm đang hiện và có link.
  const zalo = r.zalo_show && r.zalo_url !== '' && !urlProblem(r.zalo_url)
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

/** Hệ thống › Trang web: bật tắt đăng nhập, đăng ký, tải game; link tải, Zalo, Facebook; hộp thông báo (khoá `site`). */
export function SitePage() {
  const cfg = useConfigDraft<SiteRules>('site')
  return (
    <RulesShell
      cfg={cfg}
      intro={`Những gì người chơi thấy trên trang web của game. Bấm Áp dụng xong, trang web nhận thay đổi sau khoảng ${SITE_CACHE_SECS} giây; ai đang mở sẵn trang thì thấy khi tải lại.`}
    >
      {(r) => {
        const set = (fn: (d: SiteRules) => void) => mutate(cfg, fn)
        const titleWhy = noticeTitleProblem(r)
        const textWhy = noticeTextProblem(r)
        return (
          <Form layout="vertical">
            <Space orientation="vertical" size={16} style={{ width: '100%' }}>
              <Part title="Tài khoản trên web">
                <Row gutter={[48, 0]}>
                  <Col>
                    <Form.Item
                      label="Đăng nhập trên web"
                      extra={r.login ? 'Người chơi đăng nhập để xem tài khoản, đổi mật khẩu' : 'Trang web ẩn Đăng nhập; ai đang đăng nhập vẫn dùng tiếp tới khi hết phiên'}
                    >
                      <Switch checked={r.login} onChange={(v) => set((d) => void (d.login = v))} checkedChildren="Mở" unCheckedChildren="Đóng" aria-label="Đăng nhập trên web" />
                    </Form.Item>
                  </Col>
                  <Col>
                    <Form.Item
                      label="Đăng ký trên web"
                      extra={r.register ? 'Người chơi lập tài khoản ngay trên web' : 'Trang web ẩn Đăng ký. Đăng ký trong game không theo công tắc này'}
                    >
                      <Switch checked={r.register} onChange={(v) => set((d) => void (d.register = v))} checkedChildren="Mở" unCheckedChildren="Đóng" aria-label="Đăng ký trên web" />
                    </Form.Item>
                  </Col>
                </Row>
              </Part>

              <Part title="Tải game">
                <Form.Item label="Hiện mục tải game" extra={r.downloads ? 'Trang web hiện các nút tải bên dưới' : 'Trang web ẩn mọi nút tải và mục Tải game'}>
                  <Switch checked={r.downloads} onChange={(v) => set((d) => void (d.downloads = v))} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label="Hiện mục tải game" />
                </Form.Item>
                <Row gutter={[24, 0]}>
                  {PLATFORMS.map((p) => (
                    <Col key={p.key} xs={24} lg={12}>
                      <UrlField
                        label={`Link tải ${p.label}`}
                        value={r[p.key]}
                        onChange={(v) => set((d) => void (d[p.key] = v))}
                        placeholder={p.placeholder}
                        extra={r[p.key] ? undefined : SOON}
                        disabled={!r.downloads}
                      />
                    </Col>
                  ))}
                </Row>
              </Part>

              <Part title="Cộng đồng">
                <Row gutter={[24, 0]}>
                  <Col xs={24} lg={12}>
                    <Form.Item label="Hiện nhóm Zalo">
                      <Switch checked={r.zalo_show} onChange={(v) => set((d) => void (d.zalo_show = v))} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label="Hiện nhóm Zalo" />
                    </Form.Item>
                    <UrlField
                      label="Link nhóm Zalo"
                      value={r.zalo_url}
                      onChange={(v) => set((d) => void (d.zalo_url = v))}
                      placeholder="https://zalo.me/g/…"
                      extra={r.zalo_url ? undefined : HIDDEN}
                      disabled={!r.zalo_show}
                    />
                  </Col>
                  <Col xs={24} lg={12}>
                    <Form.Item label="Hiện trang Facebook">
                      <Switch
                        checked={r.facebook_show}
                        onChange={(v) => set((d) => void (d.facebook_show = v))}
                        checkedChildren="Hiện"
                        unCheckedChildren="Ẩn"
                        aria-label="Hiện trang Facebook"
                      />
                    </Form.Item>
                    <UrlField
                      label="Link trang Facebook"
                      value={r.facebook_url}
                      onChange={(v) => set((d) => void (d.facebook_url = v))}
                      placeholder="https://www.facebook.com/…"
                      extra={r.facebook_url ? undefined : HIDDEN}
                      disabled={!r.facebook_show}
                    />
                  </Col>
                </Row>
              </Part>

              <Part title="Hộp thông báo">
                <Form.Item label="Hiện hộp thông báo" extra="Hộp nổi giữa màn hình khi người chơi vào trang chủ, mỗi lần mở trang một lần; đổi nội dung thì hộp hiện lại">
                  <Switch checked={r.notice_show} onChange={(v) => set((d) => void (d.notice_show = v))} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label="Hiện hộp thông báo" />
                </Form.Item>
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

              {!r.login && !r.register && <Alert type="warning" showIcon title="Đăng nhập và Đăng ký đều đang đóng: trang web chỉ còn phần giới thiệu." />}
            </Space>
          </Form>
        )
      }}
    </RulesShell>
  )
}
