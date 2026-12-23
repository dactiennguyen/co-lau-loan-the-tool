import { Button, Popover, Select, Space, Typography } from 'antd'
import { ShareWheel } from './ShareDonut'
import type { Pins } from './ShareInput'
import { LOCK_SCALE, lockText, type LockMode } from '@/lib/lock'
import { BRAND } from '@/theme'

/** Màu hai miếng của vòng khoá: khoá vàng kim, không khoá ngọc bích (như tab Chế tạo). */
const LOCK_COLORS = [BRAND.primary, BRAND.success]

/**
 * Ô "Khóa" của một dòng (Cửa hàng, Mở hộp, Lật hình may mắn): bốn kiểu; Ngẫu nhiên mở vòng tròn kéo % (Khóa / Không khóa). `rate`: tỉ lệ thật
 * (phần vạn, gồm cả mặc định); `autoLabel`: tên kiểu mặc định ("Theo tiền trả", "Mặc định"); `warning`: câu cảnh báo dưới ô.
 * Lật hình may mắn chỉ dùng ba kiểu (`modes`), bốc một lần cho cả ô (`note`).
 */
export function LockCell({
  mode,
  rate,
  autoLabel,
  onMode,
  onRate,
  pins,
  pinKey,
  label,
  warning,
  modes = ['auto', 'locked', 'free', 'random'],
  note = 'Nhận nhiều món một lần thì mỗi món bốc riêng.',
}: {
  mode: LockMode
  rate: number
  autoLabel: string
  onMode: (m: LockMode) => void
  onRate: (rate: number) => void
  pins: Pins
  pinKey: string
  label: string
  warning?: string | null
  /** Các kiểu hiện trong ô (bỏ 'auto' khi không có kiểu mặc định riêng, như Lật hình). */
  modes?: LockMode[]
  /** Câu dưới vòng tròn: món bốc khoá thế nào. */
  note?: string
}) {
  const text = lockText(rate)
  return (
    <Space orientation="vertical" size={2}>
      <Select<LockMode>
        value={mode}
        onChange={onMode}
        options={(
          [
            { value: 'auto', label: autoLabel },
            { value: 'locked', label: 'Luôn khóa' },
            { value: 'free', label: 'Không khóa' },
            { value: 'random', label: 'Ngẫu nhiên' },
          ] as const
        ).filter((o) => modes.includes(o.value))}
        style={{ width: 138 }}
        popupMatchSelectWidth={false}
        status={warning ? 'warning' : undefined}
        aria-label={label}
      />
      {mode === 'random' ? (
        <Popover
          trigger="click"
          title="Món nhận được: Khóa / Không khóa"
          content={
            <Space orientation="vertical" size={6}>
              <ShareWheel
                names={['Khóa', 'Không khóa']}
                colors={LOCK_COLORS}
                weights={[rate, LOCK_SCALE - rate]}
                onChange={(w) => {
                  const t = w[0] + w[1]
                  onRate(t ? (w[0] * LOCK_SCALE) / t : 0)
                }}
                pins={pins}
                pinKey={pinKey}
                label="Món nhận được"
                center={text.replace('Khóa ', '')}
                caption="khóa"
                size={112}
                nameWidth={80}
              />
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                {note}
              </Typography.Text>
            </Space>
          }
        >
          <Button size="small" style={{ width: 138 }}>
            {text} · sửa %
          </Button>
        </Popover>
      ) : (
        <Typography.Text type="secondary" style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
          {mode === 'auto' ? `→ ${text.toLowerCase()}` : text}
        </Typography.Text>
      )}
      {warning && (
        <Typography.Text type="warning" style={{ fontSize: 12, maxWidth: 170, display: 'block' }}>
          {warning}
        </Typography.Text>
      )}
    </Space>
  )
}
