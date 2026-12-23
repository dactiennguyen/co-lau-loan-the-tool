import { Button, Popover, Space, Switch, Tag, Typography } from 'antd'
import { EditOutlined } from '@ant-design/icons'
import { ShareWheel } from '@/components/config/ShareDonut'
import type { Pins } from '@/components/config/ShareInput'
import { LOCK_SCALE, lockMode, lockOf, lockText, setLockMode, setLockRate } from '@/lib/lock'
import { BRAND } from '@/theme'
import type { CharmStep } from '@/types'

/** Khoá vàng kim, không khoá ngọc bích, như tab Chế tạo. */
const LOCK_COLORS = [BRAND.primary, BRAND.success]

/**
 * Ô "Bùa ra khóa" của một bậc Ghép bùa, cùng cách sửa với Chế tạo: thẻ tỉ lệ, bấm mở vòng tròn kéo Khóa / Không khóa. Thêm
 * công tắc "Theo bùa đặt vào" (không đặt `lock_rate`). `onAll`: chép kiểu khoá của bậc này sang mọi bậc.
 */
export function CharmLockCell({
  step,
  name,
  pins,
  onChange,
  onAll,
}: {
  step: CharmStep
  name: string
  pins: Pins
  onChange: (fn: (c: CharmStep) => void) => void
  onAll: () => void
}) {
  const auto = lockMode(step) === 'auto'
  const rate = lockOf(step, LOCK_SCALE)
  const text = lockText(rate)
  /** Bùa khóa (Cửa hàng bán khóa) ghép ra được bùa bán được. */
  const leak = !auto && rate < LOCK_SCALE
  return (
    <Space orientation="vertical" size={2}>
      <Popover
        trigger="click"
        placement="left"
        title={`${name}: khóa giao dịch bùa ra`}
        content={
          <Space orientation="vertical" size={10}>
            <Space size={8}>
              <Switch
                size="small"
                aria-label={`${name}: khóa theo bùa đặt vào`}
                checked={auto}
                onChange={(v) => onChange((c) => (v ? setLockMode(c, 'auto') : setLockRate(c, LOCK_SCALE)))}
              />
              <Typography.Text>Theo bùa đặt vào (có 1 bùa khóa là khóa)</Typography.Text>
            </Space>
            {!auto && (
              <>
                <ShareWheel
                  names={['Khóa', 'Không khóa']}
                  colors={LOCK_COLORS}
                  weights={[rate, LOCK_SCALE - rate]}
                  onChange={(w) => {
                    const t = w[0] + w[1]
                    onChange((c) => setLockRate(c, t ? (w[0] * LOCK_SCALE) / t : 0))
                  }}
                  pins={pins}
                  pinKey={`charm-lock-${step.from}`}
                  label="Tỉ lệ bùa ra"
                  center={`${(rate / 100).toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`}
                  caption="khóa"
                  nameWidth={80}
                />
                <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                  Mỗi lần ghép thành công bốc một lần, không xét bùa đặt vào khóa hay không.
                </Typography.Text>
              </>
            )}
            {leak && (
              <Typography.Text type="warning" style={{ fontSize: 12 }}>
                Dưới 100% thì bùa khóa mua ở Cửa hàng ghép ra được bùa không khóa, người chơi đem bán được.
              </Typography.Text>
            )}
            <Button size="small" onClick={onAll}>
              Áp dụng cho mọi bậc
            </Button>
          </Space>
        }
      >
        <Button type="text" size="small" style={{ paddingInline: 0 }} aria-label={`${name}: sửa khóa bùa ra`}>
          <Tag color={!auto && rate > 0 ? 'gold' : undefined} style={{ marginInlineEnd: 0 }}>
            {auto ? 'Theo bùa đặt vào' : text}
          </Tag>
          <EditOutlined style={{ opacity: 0.6 }} />
        </Button>
      </Popover>
      {leak && (
        <Typography.Text type="warning" style={{ fontSize: 12 }}>
          Lách được khóa
        </Typography.Text>
      )}
    </Space>
  )
}
