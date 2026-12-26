import { Card, Col, Form, Input, Row, Space, Switch, Typography } from 'antd'
import { Explain } from '@/components/config/Explain'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import {
  LOGIN_NOTICE_LINES_MAX,
  LOGIN_NOTICE_TEXT_MAX,
  LOGIN_NOTICE_TITLE_MAX,
  loginNoticeShown,
  loginNoticeTextError,
  loginNoticeTitleError,
} from '@/lib/loginNotice'
import { mutate } from '@/pages/drops/BandsEditor'
import { RulesShell } from '@/pages/rules/parts'
import type { LoginNoticeRules } from '@/types/rules'

/** Hộp như trong game (nền sáng, màu cố định cả khi trang quản trị đang ở theme tối): tiêu đề xanh đậm (trống thì "Thông báo"),
 * lời căn giữa, nút Đóng. */
function Preview({ r }: { r: LoginNoticeRules }) {
  if (!loginNoticeShown(r)) {
    return <Typography.Text type="secondary">{r.show ? 'Chưa có lời: game không hiện hộp.' : 'Đang tắt: game không hiện hộp.'}</Typography.Text>
  }
  return (
    <Card size="small" style={{ maxWidth: 420, margin: '0 auto', textAlign: 'center', background: '#eef6fb', borderColor: '#9aa6b2', borderWidth: 2, borderRadius: 14 }}>
      <Typography.Title level={5} style={{ color: '#0b1b59', marginTop: 0 }}>
        {r.title.trim() || 'Thông báo'}
      </Typography.Title>
      <Typography.Paragraph style={{ whiteSpace: 'pre-wrap', marginBottom: 12, color: '#111' }}>{r.text.replace(/\r\n/g, '\n').trim()}</Typography.Paragraph>
      <span style={{ display: 'inline-block', padding: '4px 24px', borderRadius: 6, background: '#8c8c8c', color: '#fff', fontWeight: 600 }}>Đóng</span>
    </Card>
  )
}

/** Thông báo ở màn Đăng nhập của game (khoá `login_notice`, `[login_notice]` của world.toml). */
export function LoginNoticePage() {
  const cfg = useConfigDraft<LoginNoticeRules>('login_notice')
  return (
    <RulesShell cfg={cfg} intro="Hộp thông báo hiện trong game khi người chơi vào màn Đăng nhập, ví dụ giờ mở cửa, lịch bảo trì, sự kiện sắp tới.">
      {(r) => {
        const set = (fn: (d: LoginNoticeRules) => void) => mutate(cfg, fn)
        const titleWhy = loginNoticeTitleError(r)
        const textWhy = loginNoticeTextError(r)
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Khi nào hiện">
              Mỗi lần mở app, lúc tới màn Đăng nhập thì hiện một lần; đóng hộp rồi, đăng xuất về hay rớt mạng nối lại cũng không hiện nữa.
              Sửa tiêu đề hay lời thì người đang ở màn Đăng nhập thấy bản mới khi game nối lại server, người mở app sau thấy ngay. Chỉ bản
              game mới có hộp này; bản cũ hơn bỏ qua, vẫn vào game bình thường.
            </Explain>
            <Card
              size="small"
              title="Hộp thông báo"
              extra={<Switch checked={r.show} onChange={(v) => set((d) => void (d.show = v))} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label="Hiện thông báo trong game" />}
            >
              <Row gutter={[24, 0]}>
                <Col xs={24} lg={12}>
                  <Form layout="vertical">
                    <Form.Item
                      label="Tiêu đề"
                      validateStatus={titleWhy ? 'error' : undefined}
                      help={titleWhy ? `Tiêu đề ${titleWhy}` : undefined}
                      extra={titleWhy ? undefined : 'Để trống thì hộp ghi "Thông báo"'}
                    >
                      <Input
                        value={r.title}
                        onChange={(e) => set((d) => void (d.title = e.target.value.replace(/[\r\n]+/g, ' ')))}
                        placeholder="OPEN TEST"
                        maxLength={LOGIN_NOTICE_TITLE_MAX}
                        showCount
                        aria-label="Tiêu đề thông báo trong game"
                      />
                    </Form.Item>
                    <Form.Item
                      label="Lời thông báo"
                      validateStatus={textWhy ? 'error' : undefined}
                      help={textWhy ? `Lời thông báo ${textWhy}` : undefined}
                      extra={textWhy ? undefined : `Xuống dòng được, tối đa ${LOGIN_NOTICE_LINES_MAX} dòng`}
                    >
                      <Input.TextArea
                        value={r.text}
                        onChange={(e) => set((d) => void (d.text = e.target.value))}
                        placeholder={'Server mở cửa lúc 8h ngày 27/12.\nHẹn gặp các bạn trong game!'}
                        maxLength={LOGIN_NOTICE_TEXT_MAX}
                        showCount
                        autoSize={{ minRows: 3, maxRows: LOGIN_NOTICE_LINES_MAX + 1 }}
                        aria-label="Lời thông báo trong game"
                      />
                    </Form.Item>
                  </Form>
                </Col>
                <Col xs={24} lg={12}>
                  <Form layout="vertical">
                    <Form.Item label="Xem trước">
                      <Preview r={r} />
                    </Form.Item>
                  </Form>
                </Col>
              </Row>
            </Card>
          </Space>
        )
      }}
    </RulesShell>
  )
}
