import { Form, Space } from 'antd'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { PIN_LOCK_HOURS_MAX, pinLockHoursError } from '@/lib/pinLock'
import { mutate } from '@/pages/drops/BandsEditor'
import type { PinLockRules } from '@/types/rules'
import { RulesShell } from './parts'

/** Khoá đồ bằng mã 4 số (khoá `pin_lock`, `[pin_lock]` của world.toml): đồ mở khoá bao lâu sau khi nhập đúng mã. */
export function PinLockRulesPage() {
  const cfg = useConfigDraft<PinLockRules>('pin_lock')
  return (
    <RulesShell
      cfg={cfg}
      intro="Người chơi tự đặt mã 4 số để khoá Hành trang, Kho đồ và tiền của nhân vật, không bắt buộc. Số mới tính từ lần nhập mã sau, với người chưa tự chọn giờ."
    >
      {(s) => {
        const error = pinLockHoursError(s)
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Khi đồ đang khoá">
              Không làm được: bán, vứt, mua ở cửa hàng, mua bán ở Chợ trời, gửi thư, nâng cấp và các việc khác ở Pháp sư, chế tạo, mở
              rương, lật hình, đổi Kim, đổi điểm năng động, lấy đồ khỏi kho, đắp Người Tuyết, lập sứ quân, góp quân lương, khiêu chiến có
              phần thưởng. Vẫn làm được: đánh quái, tự động, sửa đồ bằng búa, uống bình, mặc và tháo đồ, nhặt đồ, cất vào kho, nhận quà.
            </Explain>
            <Explain title="Mở và khoá lại">
              Nhập đúng mã thì đồ mở khoá {s.open_hours} giờ trên máy đó, tính cả lúc thoát game, rồi tự khoá lại. Mỗi người chơi
              tự chọn được giờ khác (15 phút tới 1 ngày) hay tắt tự khoá trong game. Sang máy khác là khoá ngay. Sai 5 lần liền thì chặn nhập 15 phút, lần sau 1 giờ, rồi 24 giờ. Quên mã thì nhận mã qua Gmail đã xác minh trước khi
              đặt mã; không có thì gỡ khoá ở tab Túi và trang bị của trang người chơi.
            </Explain>
            <Form layout="vertical">
              <Form.Item
                label="Tự khoá sau khi nhập đúng mã (người chơi chưa tự chọn)"
                validateStatus={error ? 'error' : undefined}
                help={error}
                extra={error ? undefined : `1–${PIN_LOCK_HOURS_MAX} giờ`}
              >
                <IntInput min={1} max={PIN_LOCK_HOURS_MAX} width={130} suffix="giờ" value={s.open_hours} onChange={(v) => mutate(cfg, (d) => void (d.open_hours = v))} />
              </Form.Item>
            </Form>
          </Space>
        )
      }}
    </RulesShell>
  )
}
