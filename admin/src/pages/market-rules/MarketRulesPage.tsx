import { Alert, Card, Descriptions, Divider, Form, Space, Switch, Typography } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { MarketRules } from '@/types'

/** Giới hạn của server (`core::market::config`): 1–720 giờ, phí chợ 0–100%, 1 ≤ giá thấp ≤ giá cao ≤ `XU_MAX`, 1–255 món. */
const HOURS_MAX = 720
const PERCENT_MAX = 100
const LISTINGS_MAX = 255
/** Giá ví dụ cho phần "Một lần bán". */
const SAMPLE_PRICE = 20_000
/** Giá ví dụ của một lần bán bằng Kim. */
const SAMPLE_KIM = 200

/** Chợ trời (khoá `market`): phí đăng bán, thời gian bán, phí chợ, khoảng giá, số món mỗi người; bán bằng Kim (bật/tắt, khoảng giá, phí chợ). */
export function MarketRulesPage() {
  const cfg = useConfigDraft<MarketRules>('market')
  useLeaveGuard(cfg.dirty)
  const r = cfg.draft
  const set = (fn: (d: MarketRules) => void) => mutate(cfg, fn)
  const badPrice = r != null && (r.price_min < 1 || r.price_min > r.price_max || r.price_max > XU_MAX)
  const sample = r ? Math.min(Math.max(SAMPLE_PRICE, r.price_min), r.price_max) : SAMPLE_PRICE
  const fee = r ? Math.floor((sample * r.fee_percent) / 100) : 0
  // Bán bằng Kim (khác game gốc, chủ game chọn 13/12): cùng luật kiểm như `market::problems`.
  const badKimPrice = r != null && (r.kim_price_min < 1 || r.kim_price_min > r.kim_price_max || r.kim_price_max > XU_MAX)
  const kimSample = r ? Math.min(Math.max(SAMPLE_KIM, r.kim_price_min), r.kim_price_max) : SAMPLE_KIM
  const kimFee = r ? Math.floor((kimSample * r.kim_fee_percent) / 100) : 0

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Chợ trời của Ngọc Nga. Client Unity không tự tính số nào ở đây: phí, giờ, câu luật đi trong gói MarketInfo, giá và số món
          server kiểm khi đăng. Lưu xong mọi người online nhận lại MarketInfo. Món <b>đang bán</b> giữ hạn và giá đã đăng; phí chợ
          mới tính cả cho món đang bán khi bán được sau lúc lưu; lần đăng, gia hạn sau theo số mới.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {r && (
          <>
            <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(230px, 1fr))', columnGap: 24 }}>
              <Form.Item label="Phí đăng bán (Xu)" tooltip="Trừ mỗi lần đăng bán và mỗi lần gia hạn; không hoàn khi thu hồi">
                <IntInput width={180} max={XU_MAX} value={r.list_fee} onChange={(v) => set((d) => void (d.list_fee = v))} />
              </Form.Item>
              <Form.Item label="Thời gian bán (giờ)" tooltip="Mỗi lần đăng bán; mỗi lần gia hạn cộng thêm chừng này vào hạn cũ">
                <IntInput min={1} max={HOURS_MAX} width={120} value={r.list_hours} onChange={(v) => set((d) => void (d.list_hours = v))} />
              </Form.Item>
              <Form.Item label="Phí chợ (%)" tooltip="Trừ vào tiền người bán nhận khi bán được, làm tròn xuống">
                <IntInput max={PERCENT_MAX} width={120} value={r.fee_percent} onChange={(v) => set((d) => void (d.fee_percent = v))} />
              </Form.Item>
              <Form.Item label="Giá thấp nhất (Xu)" tooltip="Giá cả lần đăng (không phải giá mỗi cái)" validateStatus={badPrice ? 'error' : undefined}>
                <IntInput min={1} max={XU_MAX} width={180} value={r.price_min} onChange={(v) => set((d) => void (d.price_min = v))} />
              </Form.Item>
              <Form.Item label="Giá cao nhất (Xu)" tooltip="Ô giá của client nhập tối đa 13 chữ số" validateStatus={badPrice ? 'error' : undefined}>
                <IntInput min={1} max={XU_MAX} width={180} value={r.price_max} onChange={(v) => set((d) => void (d.price_max = v))} />
              </Form.Item>
              <Form.Item label="Món đang bán tối đa mỗi người" tooltip="Gồm cả món hết hạn chưa về hòm thư; người đang bán nhiều hơn giữ món, chỉ không đăng thêm">
                <IntInput min={1} max={LISTINGS_MAX} width={120} value={r.listings_max} onChange={(v) => set((d) => void (d.listings_max = v))} />
              </Form.Item>
            </Form>
            {badPrice && <Hint danger>Cần 1 ≤ giá thấp nhất ≤ giá cao nhất ≤ {fmt(XU_MAX)}</Hint>}
            <Divider titlePlacement="start" style={{ margin: '4px 0' }}>
              Bán bằng Kim
            </Divider>
            <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
              Khác game gốc (chủ game chọn 13/12). Người bán chọn Xu hay Kim khi đăng; phí đăng bán, gia hạn vẫn trừ Xu như trên, số món tối
              đa tính chung. Khi bán được, người bán nhận Kim qua hòm thư sau khi trừ phí chợ Kim. Tắt thì client ẩn ô chọn, server từ chối
              tin Kim mới; tin Kim đang bán vẫn mua được tới khi hết hạn.
            </Typography.Paragraph>
            <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(230px, 1fr))', columnGap: 24 }}>
              <Form.Item label="Cho bán bằng Kim" tooltip="Tắt: không đăng tin Kim mới được; tin Kim đang có vẫn mua được">
                <Switch checked={r.kim_enabled} onChange={(v) => set((d) => void (d.kim_enabled = v))} />
              </Form.Item>
              <Form.Item label="Phí chợ Kim (%)" tooltip="Trừ vào Kim người bán nhận khi bán được, làm tròn xuống">
                <IntInput max={PERCENT_MAX} width={120} value={r.kim_fee_percent} onChange={(v) => set((d) => void (d.kim_fee_percent = v))} />
              </Form.Item>
              <Form.Item label="Giá thấp nhất (Kim)" tooltip="Giá cả lần đăng (không phải giá mỗi cái)" validateStatus={badKimPrice ? 'error' : undefined}>
                <IntInput min={1} max={XU_MAX} width={180} value={r.kim_price_min} onChange={(v) => set((d) => void (d.kim_price_min = v))} />
              </Form.Item>
              <Form.Item label="Giá cao nhất (Kim)" tooltip="Ô giá của client nhập tối đa số chữ số của giá này" validateStatus={badKimPrice ? 'error' : undefined}>
                <IntInput min={1} max={XU_MAX} width={180} value={r.kim_price_max} onChange={(v) => set((d) => void (d.kim_price_max = v))} />
              </Form.Item>
            </Form>
            {badKimPrice && <Hint danger>Cần 1 ≤ giá Kim thấp nhất ≤ giá Kim cao nhất ≤ {fmt(XU_MAX)}</Hint>}
            <Descriptions size="small" bordered column={1} title="Người chơi thấy">
              <Descriptions.Item label="Câu luật (MarketInfo)">
                Phí đăng bán {fmt(r.list_fee)} Xu, bán trong {r.list_hours} giờ, phí chợ {r.fee_percent}% khi bán được. Tiền bán được
                và vật phẩm hết hạn gửi về hộp thư.
              </Descriptions.Item>
              <Descriptions.Item label={`Bán được ${fmt(sample)} Xu`}>
                phí chợ {fmt(fee)} Xu, người bán thực nhận {fmt(sample - fee)} Xu (thư Hệ Thống)
              </Descriptions.Item>
              <Descriptions.Item label="Giá sai">
                “Giá bán phải từ {fmt(r.price_min)} tới {fmt(r.price_max)} Xu”
              </Descriptions.Item>
              {r.kim_enabled ? (
                <>
                  <Descriptions.Item label={`Bán được ${fmt(kimSample)} Kim`}>
                    phí chợ {fmt(kimFee)} Kim, người bán thực nhận {fmt(kimSample - kimFee)} Kim (thư Hệ Thống)
                  </Descriptions.Item>
                  <Descriptions.Item label="Giá Kim sai">
                    “Giá bán phải từ {fmt(r.kim_price_min)} tới {fmt(r.kim_price_max)} Kim”
                  </Descriptions.Item>
                </>
              ) : (
                <Descriptions.Item label="Đăng bán bằng Kim">“Chợ trời đang tạm ngừng rao bán bằng Kim” (ô chọn Xu/Kim ẩn)</Descriptions.Item>
              )}
            </Descriptions>
          </>
        )}
      </Space>
    </Card>
  )
}
