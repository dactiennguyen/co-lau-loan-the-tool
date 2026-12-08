import { Card, DatePicker, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import { formatCount, VN_TZ } from '@/lib/format'
import { vnd } from '@/lib/donate'
import { BRAND, GAME, tint } from '@/theme'
import type { DonationStatus, DonationTotals } from '@/types/donate'

/** Màu trạng thái: đã gửi xanh, cần xem cam, dở xanh dương, lỗi đỏ, còn lại xám. */
export const STATUS_TONE: Record<DonationStatus, string> = {
  processing: BRAND.info,
  credited: BRAND.success,
  no_match: BRAND.warning,
  no_character: BRAND.warning,
  below_min: BRAND.goldSoft,
  disabled: BRAND.textMuted,
  outgoing: BRAND.textMuted,
  failed: BRAND.error,
  ignored: BRAND.textMuted,
}

export function StatusTag({ status, name }: { status: DonationStatus; name: string }) {
  const c = STATUS_TONE[status] ?? BRAND.textMuted
  return <Tag style={{ color: c, background: tint(c, 0.14), borderColor: tint(c, 0.4), marginInlineEnd: 0 }}>{name}</Tag>
}

/** Lượng, tô màu Lượng như các trang khác. */
export function Luong({ v, bonus }: { v: number; bonus?: number }) {
  return (
    <span className="num">
      <span style={{ color: GAME.currency.luong }}>{formatCount(v)}</span>
      {bonus ? <Typography.Text type="secondary"> (+{bonus}%)</Typography.Text> : null}
    </span>
  )
}

/** Thẻ tổng: tiền to, dưới là số giao dịch và Lượng. */
export function TotalsCard({ label, t, tone, hint }: { label: string; t?: DonationTotals; tone?: string; hint?: string }) {
  return (
    <Card size="small" style={{ height: '100%' }}>
      <div className="kpi">
        <span className="kpi-label">{label}</span>
        <span className="kpi-value" style={tone ? { color: tone } : undefined}>
          {t ? vnd(t.amount) : '—'}
        </span>
        <span className="num" style={{ fontSize: 12, color: BRAND.textSoft }}>
          {t ? `${formatCount(t.count)} giao dịch · ` : ''}
          {t ? (
            <>
              <span style={{ color: GAME.currency.luong }}>{formatCount(t.luong)}</span> Lượng
            </>
          ) : null}
        </span>
        {hint && (
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {hint}
          </Typography.Text>
        )}
      </div>
    </Card>
  )
}

/** Khoảng ngày theo giờ Việt Nam: từ 00:00 ngày đầu tới hết ngày cuối (như Lịch sử thao tác). */
export function DayRange({
  from,
  to,
  onChange,
  allowClear = true,
}: {
  from?: number
  to?: number
  onChange: (from?: number, to?: number) => void
  allowClear?: boolean
}) {
  return (
    <DatePicker.RangePicker
      format="DD/MM/YYYY"
      allowClear={allowClear}
      value={[
        from != null ? dayjs(dayjs(from).tz(VN_TZ).format('YYYY-MM-DD')) : null,
        to != null ? dayjs(dayjs(to - 1).tz(VN_TZ).format('YYYY-MM-DD')) : null,
      ]}
      onChange={(r) =>
        onChange(
          r?.[0] ? dayjs.tz(r[0].format('YYYY-MM-DD'), VN_TZ).valueOf() : undefined,
          r?.[1] ? dayjs.tz(r[1].format('YYYY-MM-DD'), VN_TZ).add(1, 'day').valueOf() : undefined,
        )
      }
    />
  )
}

/** 00:00 hôm nay + 1 ngày (giờ Việt Nam) và `days` ngày trước đó: khoảng mặc định của Thống kê. */
export function lastDays(days: number): { from: number; to: number } {
  const end = dayjs.tz(dayjs().tz(VN_TZ).format('YYYY-MM-DD'), VN_TZ).add(1, 'day')
  return { from: end.subtract(days, 'day').valueOf(), to: end.valueOf() }
}
