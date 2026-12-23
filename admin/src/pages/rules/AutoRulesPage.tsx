import { Descriptions, Form, Space, Switch } from 'antd'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import type { AutoRules } from '@/types/rules'
import { RulesShell } from './parts'

/** Giới hạn kiểm của server (`auto/config.rs`). */
const LEVEL_MAX = 1_000
const FREE_MAX = 24 * 60

const hours = (m: number) => (m % 60 === 0 ? `${m / 60} giờ` : `${Math.floor(m / 60)} giờ ${m % 60} phút`)

/** Giờ tự động (khoá `auto`, `[auto]` của world.toml): cấp mở, phút miễn phí mỗi ngày, không tính giờ. */
export function AutoRulesPage() {
  const cfg = useConfigDraft<AutoRules>('auto')
  const set = (fn: (d: AutoRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Tự động đánh quái. Cấp mở, giờ còn lại đi trong gói AutoStatus của server: client vẽ theo gói này (số 10 trong client chỉ là số
          tạm trước khi có gói), nên không cần bản client mới. Lưu xong người đang tự động theo luật mới ở lần server kiểm giờ sau (tắt Không tính giờ
          lúc họ đang chạy thì chỉ tính giờ từ lúc tắt); số trên cửa sổ đổi ở gói AutoStatus sau.
        </>
      }
    >
      {(a) => (
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Explain title="Cách tính">
            {a.unlimited ? (
              <>Không tính giờ: bắt đầu là chạy mãi, server không tự dừng vì giờ, giờ không bị trừ (Bùa vẫn cộng, để dành khi tắt lại).</>
            ) : (
              <>
                Mỗi ngày (0:00 giờ Việt Nam) có {a.free_minutes > 0 ? hours(a.free_minutes) : 'không phút nào'} miễn phí; dùng Bùa Tự Động để thêm
                giờ. Hết giờ thì server dừng tự động.
              </>
            )}{' '}
            Từ cấp {a.level} mới bật được.
          </Explain>
          <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(230px, 1fr))', columnGap: 24 }}>
            <Form.Item label="Mở từ cấp">
              <IntInput min={1} max={LEVEL_MAX} width={110} value={a.level} onChange={(v) => set((d) => void (d.level = v))} />
            </Form.Item>
            <Form.Item label="Phút miễn phí mỗi ngày" extra={`0 là không có; tối đa ${FREE_MAX} (cả ngày)`}>
              <IntInput max={FREE_MAX} width={110} suffix="phút" value={a.free_minutes} onChange={(v) => set((d) => void (d.free_minutes = v))} />
            </Form.Item>
            <Form.Item label="Không tính giờ" extra="Bật: ai đủ cấp cũng tự động không giới hạn">
              <Switch checked={a.unlimited} onChange={(v) => set((d) => void (d.unlimited = v))} />
            </Form.Item>
          </Form>
          <Descriptions size="small" bordered column={1} title="Người chơi thấy">
            <Descriptions.Item label="Cấp thấp hơn">“Đạt cấp {a.level} để dùng tự động.”</Descriptions.Item>
            <Descriptions.Item label="Giờ còn lại">
              {a.unlimited ? 'không giới hạn' : a.free_minutes > 0 ? `${hours(a.free_minutes)} đầu mỗi ngày, cộng giờ Bùa Tự Động` : 'chỉ giờ Bùa Tự Động (cửa sổ hiện “Mua thêm giờ”)'}
            </Descriptions.Item>
          </Descriptions>
        </Space>
      )}
    </RulesShell>
  )
}
