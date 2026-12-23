import { Alert, Card, Col, Form, Row, Select, Space, Switch, Typography } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { IntInput } from '@/components/config/fields'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { PROFILE_CURRENCIES, PROFILE_PRICE_MAX, priceError, priceText } from '@/lib/profile'
import { mutate } from '@/pages/drops/BandsEditor'
import type { Currency } from '@/types'
import type { ProfileRules } from '@/types/rules'

type Part = {
  title: string
  on: 'rename_enabled' | 'look_enabled'
  currency: 'rename_currency' | 'look_currency'
  price: 'rename_price' | 'look_price'
  explain: string
}

const PARTS: Part[] = [
  {
    title: 'Đổi tên',
    on: 'rename_enabled',
    currency: 'rename_currency',
    price: 'rename_price',
    explain:
      'Tên mới theo luật tạo nhân vật (5–15 chữ không dấu hay số), không trùng ai (không phân biệt hoa thường), khác tên đang dùng; đổi chữ hoa, thường vẫn tính là đổi. Không đổi được trong trận. Tên trùng thì không trừ tiền.',
  },
  {
    title: 'Ngoại hình',
    on: 'look_enabled',
    currency: 'look_currency',
    price: 'look_price',
    explain:
      'Chỉ đổi khuôn mặt, kiểu tóc, màu da, màu tóc; giới tính và hệ giữ nguyên. Ngoại hình như cũ thì không cho đổi. Không đổi được trong trận.',
  },
]

/**
 * Tab "Đổi tên & ngoại hình" của trang Cửa hàng & Đổi Kim (khoá `profile`, `[profile]` của world.toml): bật tắt, loại tiền và giá của
 * hai dòng nhóm "Nhân vật" ở menu ba gạch.
 */
export function ProfileTab({ cfg }: { cfg: ConfigDraft<ProfileRules> }) {
  const s = cfg.draft
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Hai dòng "Đổi tên" và "Ngoại hình" ở nhóm Nhân vật của menu ba gạch trong game. Lưu xong thì lần bấm sau trong game theo giá mới. Lịch sử: Nhật ký
        của trang người chơi (Đổi tên, Đổi ngoại hình).
      </Typography.Paragraph>
      <ConfigBar cfg={cfg} />
      {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
      {s && (
        <Row gutter={[16, 16]}>
          {PARTS.map((p) => {
            const error = priceError(s[p.price])
            return (
              <Col key={p.title} xs={24} lg={12}>
                <Card
                  size="small"
                  title={p.title}
                  extra={
                    <Space>
                      <Typography.Text type="secondary">{s[p.on] ? 'Đang bật' : 'Đang tắt'}</Typography.Text>
                      <Switch checked={s[p.on]} onChange={(v) => mutate(cfg, (d) => void (d[p.on] = v))} />
                    </Space>
                  }
                >
                  <Typography.Paragraph type="secondary">{p.explain}</Typography.Paragraph>
                  <Form layout="vertical">
                    <Space wrap size={16} align="start">
                      <Form.Item label="Trả bằng">
                        <Select<Currency>
                          value={s[p.currency]}
                          options={PROFILE_CURRENCIES}
                          onChange={(v) => mutate(cfg, (d) => void (d[p.currency] = v))}
                          style={{ width: 120 }}
                        />
                      </Form.Item>
                      <Form.Item
                        label="Giá"
                        validateStatus={error ? 'error' : undefined}
                        help={error}
                        extra={error ? undefined : `0 là miễn phí · hiện: ${priceText(s[p.price], s[p.currency])}`}
                      >
                        <IntInput
                          min={0}
                          max={PROFILE_PRICE_MAX}
                          width={170}
                          value={s[p.price]}
                          onChange={(v) => mutate(cfg, (d) => void (d[p.price] = v))}
                        />
                      </Form.Item>
                    </Space>
                  </Form>
                </Card>
              </Col>
            )
          })}
        </Row>
      )}
    </Space>
  )
}
