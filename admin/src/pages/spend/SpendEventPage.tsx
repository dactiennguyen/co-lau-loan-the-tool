import { useMemo } from 'react'
import { Alert, Card, Space, Switch, Typography } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, fmt } from '@/components/config/fields'
import { useItemNames } from '@/components/config/ItemSelect'
import { EventRange, EventTag, MilestoneTable } from '@/components/config/MilestoneTable'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { SPEND_KIND, eventError, isMoney, milestonesValue } from '@/lib/luckyMilestones'
import { mutate } from '@/pages/drops/BandsEditor'
import { unitValue } from '@/pages/open/openMath'
import { usePrices } from '@/pages/open/usePrices'
import type { SpendRules } from '@/types'
import { SpendStatsCard } from './SpendStatsCard'

type SourceKey = 'shop' | 'smith' | 'open' | 'craft' | 'exchange' | 'snow'

/** Việc được tính (`spend::Source`), theo thứ tự ghi chú trong game. */
const SOURCES: { key: SourceKey; label: string }[] = [
  { key: 'shop', label: 'Cửa hàng' },
  { key: 'smith', label: 'Pháp sư' },
  { key: 'open', label: 'Mở hộp' },
  { key: 'craft', label: 'Chế tạo' },
  { key: 'exchange', label: 'Đổi Kim lấy Xu' },
  { key: 'snow', label: 'Sự kiện Noel' },
]

/** Mốc tiêu Kim (khoá `spend_event`): đợt, việc được tính, bảng mốc và quà; dưới cùng là thống kê đợt. */
export function SpendEventPage() {
  const cfg = useConfigDraft<SpendRules>('spend_event')
  useLeaveGuard(cfg.dirty)
  const r = cfg.draft
  const milestones = useMemo(() => r?.milestones ?? [], [r])
  const names = useItemNames(milestones.flatMap((m) => m.items.map((it) => it.item)))
  const { prices, kim } = usePrices()
  const price = (id: number) => unitValue(id, names, prices)
  const set = (fn: (d: SpendRules) => void) => mutate(cfg, fn)
  const evError = r ? eventError(r.event_start, r.event_end) : null
  const top = milestones.reduce((a, m) => Math.max(a, m.need), 0)
  const all = milestonesValue(milestones, top, price)
  const xu = (v: number) => Math.round(v).toLocaleString('vi-VN')
  const withKim = milestones.filter((m) => m.items.some((it) => it.item === 42))
  const free = milestones.filter((m) => m.items.some((it) => !isMoney(it.item) && !it.locked))

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
            Trong đợt, người chơi tiêu đủ số Kim của một mốc thì vào Phúc lợi › Quà tri ân bấm Nhận quà. Hết đợt, quà đã đạt mà chưa nhận
            được gửi vào Hòm thư. Không đặt giờ hay không có mốc thì tab Quà tri ân ẩn trong game.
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
                Nên đặt 7–14 ngày. Sửa giờ, mốc hay quà khi đợt chưa hết vẫn là đợt đó: người chơi giữ số Kim đã tiêu và mốc đã nhận. Xoá giờ
                là kết thúc ngay, quà chưa nhận gửi qua thư. Đợt đặt sau khi đợt cũ hết thì mọi người đếm lại từ 0.
              </Hint>
              {evError && <Alert type="error" showIcon title={evError} />}
              {!evError && r.event_start === 0 && <Alert type="info" showIcon title="Chưa đặt giờ: tính năng đang tắt, Kim tiêu không được đếm" />}

              <Typography.Title level={5} style={{ margin: 0 }}>
                Kim tiêu ở đâu được tính
              </Typography.Title>
              <Space size={[24, 8]} wrap>
                {SOURCES.map((s) => (
                  <Space key={s.key} size={8}>
                    <Switch size="small" aria-label={s.label} checked={r[s.key]} onChange={(v) => set((d) => void (d[s.key] = v))} />
                    <span>{s.label}</span>
                  </Space>
                ))}
                <Space size={8}>
                  <Switch size="small" aria-label="Chợ trời" checked={false} disabled />
                  <Typography.Text type="secondary">Chợ trời: không bao giờ tính (hai nick mua qua bán lại là lên mốc)</Typography.Text>
                </Space>
              </Space>
              {!SOURCES.some((s) => r[s.key]) && <Alert type="warning" showIcon title="Không việc nào được tính: không ai lên được mốc" />}

              <Typography.Title level={5} style={{ margin: 0 }}>
                Mốc và quà
              </Typography.Title>
              {milestones.length > 0 && (
                <Alert
                  type="info"
                  showIcon
                  title={
                    <span>
                      Nhận hết các mốc (tiêu {fmt(top)} Kim{kim ? `, đổi ra ${xu(kim * top)} Xu` : ''}): quà ≈ {all.rough ? 'ước ' : ''}
                      <b>{xu(all.xu)} Xu</b>
                    </span>
                  }
                  description="Giá như Mở hộp; món chưa có giá tính 0."
                />
              )}
              {withKim.length > 0 && (
                <Alert
                  type="warning"
                  showIcon
                  title={`Quà có Kim ở mốc ${withKim.map((m) => fmt(m.need)).join(', ')}: người chơi tiêu tiếp số Kim đó để lên mốc sau`}
                />
              )}
              {free.length > 0 && (
                <Alert type="warning" showIcon title={`Quà không khoá ở mốc ${free.map((m) => fmt(m.need)).join(', ')}: người chơi bán được ở Chợ trời`} />
              )}
              <MilestoneTable
                r={r}
                set={(fn) => set(fn)}
                kind={SPEND_KIND}
                names={names}
                value={price}
                itemsTitle="Quà (bấm Nhận trong game)"
                emptyText="Chưa có mốc: tính năng đang tắt"
              />
            </>
          )}
        </Space>
      </Card>
      <SpendStatsCard />
    </Space>
  )
}
