import { useMemo } from 'react'
import { Alert, Card, Space, Typography } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, fmt } from '@/components/config/fields'
import { useItemNames } from '@/components/config/ItemSelect'
import { EventRange, EventTag, MilestoneTable } from '@/components/config/MilestoneTable'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { TOPUP_KIND, eventError, isMoney, milestonesValue } from '@/lib/luckyMilestones'
import { mutate } from '@/pages/drops/BandsEditor'
import { unitValue } from '@/pages/open/openMath'
import { usePrices } from '@/pages/open/usePrices'
import type { TopupRules } from '@/types'

/** Mốc nạp (khoá `topup_event`): đợt, bảng mốc tiền nạp và quà. */
export function TopupEventPage() {
  const cfg = useConfigDraft<TopupRules>('topup_event')
  useLeaveGuard(cfg.dirty)
  const r = cfg.draft
  const milestones = useMemo(() => r?.milestones ?? [], [r])
  const names = useItemNames(milestones.flatMap((m) => m.items.map((it) => it.item)))
  const { prices } = usePrices()
  const price = (id: number) => unitValue(id, names, prices)
  const set = (fn: (d: TopupRules) => void) => mutate(cfg, fn)
  const evError = r ? eventError(r.event_start, r.event_end) : null
  const top = milestones.reduce((a, m) => Math.max(a, m.need), 0)
  const all = milestonesValue(milestones, top, price)
  const xu = (v: number) => Math.round(v).toLocaleString('vi-VN')
  const free = milestones.filter((m) => m.items.some((it) => !isMoney(it.item) && !it.locked))

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Trong đợt, tổng tiền người chơi Nạp Kim (chỉ giao dịch đã gửi quà, tính theo giờ giao dịch) đủ một mốc thì vào Phúc lợi ›
          Mốc nạp bấm Nhận quà. Hết đợt, quà đã đạt mà chưa nhận được gửi vào Hòm thư. Không đặt giờ hay không có mốc thì tab Mốc nạp
          ẩn trong game.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {r && (
          <>
            <Space size={8} align="center" wrap>
              <Typography.Title level={5} style={{ margin: 0 }}>
                Đợt
              </Typography.Title>
              <EventTag r={r} />
            </Space>
            <EventRange r={r} set={(fn) => set(fn)} />
            <Hint>
              Sửa giờ, mốc hay quà khi đợt chưa hết vẫn là đợt đó: người chơi giữ số tiền đã nạp và mốc đã nhận. Xoá giờ là kết thúc
              ngay, quà chưa nhận gửi qua thư. Đợt đặt sau khi đợt cũ hết thì mọi người đếm lại từ 0.
            </Hint>
            {evError && <Alert type="error" showIcon title={evError} />}
            {!evError && r.event_start === 0 && <Alert type="info" showIcon title="Chưa đặt giờ: tính năng đang tắt, tiền nạp không được đếm" />}

            <Typography.Title level={5} style={{ margin: 0 }}>
              Mốc và quà
            </Typography.Title>
            {milestones.length > 0 && (
              <Alert
                type="info"
                showIcon
                title={
                  <span>
                    Nhận hết các mốc (nạp {fmt(top)} đ): quà ≈ {all.rough ? 'ước ' : ''}
                    <b>{xu(all.xu)} Xu</b>
                  </span>
                }
                description="Giá như Mở hộp; món chưa có giá tính 0. Kim nạp được tính riêng ở Nạp Kim › Cài đặt."
              />
            )}
            {free.length > 0 && (
              <Alert type="warning" showIcon title={`Quà không khoá ở mốc ${free.map((m) => `${fmt(m.need)} đ`).join(', ')}: người chơi bán được ở Chợ trời`} />
            )}
            <MilestoneTable
              r={r}
              set={(fn) => set(fn)}
              kind={TOPUP_KIND}
              names={names}
              value={price}
              itemsTitle="Quà (bấm Nhận trong game)"
              emptyText="Chưa có mốc: tính năng đang tắt"
            />
          </>
        )}
      </Space>
    </Card>
  )
}
