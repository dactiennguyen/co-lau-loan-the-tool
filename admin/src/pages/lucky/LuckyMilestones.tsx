import { Alert, Space, Typography } from 'antd'
import { Hint, fmt } from '@/components/config/fields'
import { EventRange, EventTag, MilestoneTable, type MilestoneFields } from '@/components/config/MilestoneTable'
import { LUCKY_KIND, eventError, unreachable } from '@/lib/luckyMilestones'
import type { ItemDef, LuckyRules } from '@/types'

/**
 * Khung "Đợt sự kiện & thưởng mốc" của trang Lật hình: giờ bắt đầu, kết thúc (giờ Việt Nam) và bảng mốc. Đạt mốc trong đợt
 * thì server gửi mọi món của mốc vào Hòm thư (không có nút Nhận).
 */
export function LuckyMilestones({
  r,
  set,
  names,
  value,
}: {
  r: LuckyRules
  set: (fn: (d: LuckyRules) => void) => void
  names: Map<number, ItemDef>
  /** Giá một cái (Xu), `null` khi chưa có giá. */
  value: (item: number) => number | null
}) {
  const evError = eventError(r.event_start, r.event_end)
  const far = unreachable(r)
  const setFields = (fn: (d: MilestoneFields) => void) => set(fn)

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space size={8} align="center" wrap>
        <Typography.Title level={5} style={{ margin: 0 }}>
          Đợt sự kiện &amp; thưởng mốc
        </Typography.Title>
        <EventTag r={r} />
      </Space>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Chỉ lượt lật trong đợt mới được đếm. Lần lật làm số lượt trong đợt vượt mốc thì server gửi ngay mọi món của mốc vào Hòm thư
        (không có nút Nhận). Mỗi mốc có mã cố định: sửa số lượt giữa đợt không gửi lại mốc đã gửi. Đợt mới (giờ bắt đầu khác) thì
        mọi người đếm lại từ 0.
      </Typography.Paragraph>
      <EventRange r={r} set={setFields} />
      <Hint>
        Sửa giờ của đợt chưa kết thúc, hay kéo dài đợt đã hết, vẫn là đợt đó: người chơi giữ số lượt và các mốc đã nhận. Đợt mới (đếm
        lại từ 0) là đợt đặt sau khi đợt cũ hết, bắt đầu từ giờ kết thúc cũ trở đi.
      </Hint>
      {evError && <Alert type="error" showIcon title={evError} />}
      {!evError && r.milestones.length > 0 && r.event_start === 0 && (
        <Alert type="info" showIcon title="Chưa đặt đợt sự kiện: các mốc đang tắt, lượt lật không được đếm" />
      )}
      {far && (
        <Alert
          type="warning"
          showIcon
          title={`Không đạt được trong đợt: ${far.list.map((m) => `mốc ${fmt(m.need)} lượt`).join(', ')}`}
          description={`Đợt ${far.days} ngày × tối đa ${fmt(r.daily_max)} lượt mỗi ngày = ${fmt(far.most)} lượt.`}
        />
      )}
      <MilestoneTable
        r={r}
        set={setFields}
        kind={LUCKY_KIND}
        names={names}
        value={value}
        itemsTitle="Quà (gửi vào Hòm thư)"
        emptyText="Chưa có mốc: thưởng mốc đang tắt"
      />
    </Space>
  )
}
