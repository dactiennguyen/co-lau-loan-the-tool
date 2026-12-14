import { useMemo } from 'react'
import { Alert, Button, Card, Divider, Form, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PlayerActionsLink } from '@/components/PlayerActionsLink'
import { ActionStatsCard } from '@/pages/stats/actionStats'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { ShareHint, ShareInput, usePins } from '@/components/config/ShareInput'
import { addRow, removeRow } from '@/lib/rebalance'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { LuckyPrize, LuckyRules } from '@/types'
import { OneIn, RateLegend, barColor } from '@/components/config/Explain'
import { GiftWheel } from '@/components/config/GiftWheel'
import { LockCell } from '@/components/config/LockCell'
import { luckyLock, luckyLockMode, setLockRate, setLuckyLockMode } from '@/lib/lock'
import { itemName } from '@/lib/constants'
import { unitValue } from '@/pages/open/openMath'
import { usePrices } from '@/pages/open/usePrices'
import { keyed, type Keyed } from '@/lib/keyed'
import { eventOn, milestonesValue } from '@/lib/luckyMilestones'
import { LuckyMilestones } from './LuckyMilestones'

/** Mã tiền (`wallet::Currency::of_item`): 40 Xu, 41 Xu khóa, 42 Ken; số lượng tới `MONEY_MAX`, bỏ qua khoá. */
const MONEY = new Set([40, 41, 42])
const MONEY_MAX = 1_000_000
const QTY_MAX = 999
const BATCH_MAX = 10
const PRIZES_MAX = 100

/** Lật hình may mắn (khoá `lucky_flip`): vé, Lật x10, giới hạn ngày, bảng quà theo weight, đợt sự kiện và thưởng mốc lượt lật. */
export function LuckyFlipPage() {
  const cfg = useConfigDraft<LuckyRules>('lucky_flip')
  useLeaveGuard(cfg.dirty)
  const r = cfg.draft
  const prizes = useMemo(() => r?.prizes ?? [], [r])
  // Cấu hình từ server cũ có thể thiếu ba trường của thưởng mốc: coi như không đặt.
  const rules = useMemo(
    () => (r ? { ...r, event_start: r.event_start ?? 0, event_end: r.event_end ?? 0, milestones: r.milestones ?? [] } : null),
    [r],
  )
  const milestones = useMemo(() => rules?.milestones ?? [], [rules])
  const names = useItemNames([
    ...prizes.map((p) => p.item),
    ...(r ? [r.ticket] : []),
    ...milestones.flatMap((m) => m.items.map((it) => it.item)),
  ])
  const total = prizes.reduce((s, p) => s + p.weight, 0)
  const set = (fn: (d: LuckyRules) => void) =>
    mutate(cfg, (d) => {
      d.event_start ??= 0
      d.event_end ??= 0
      d.milestones ??= []
      fn(d)
    })
  const setPrize = (i: number, fn: (p: LuckyPrize) => void) => set((d) => fn(d.prizes[i]))
  const pins = usePins()
  const pinned = pins.get('prizes')
  const weights = prizes.map((p) => p.weight)
  const setWeights = (d: LuckyRules, w: number[]) => d.prizes.forEach((p, j) => void (p.weight = w[j]))
  const { prices, luong, missing } = usePrices()
  const name = (id: number) => itemName(id, names.get(id)?.name)
  // Kỳ vọng mỗi lượt (Xu), như Mở hộp: Σ % ra × số lượng trung bình × giá một cái; món chưa có giá tính 0 ("ước").
  const values = prizes.map((p) => unitValue(p.item, names, prices))
  const ev = total > 0 ? prizes.reduce((a, p, i) => a + (p.weight / total) * ((p.min + p.max) / 2) * (values[i] ?? 0), 0) : 0
  const rough = values.some((v) => v == null)
  const ticketValue = r ? unitValue(r.ticket, names, prices) : null
  const xu = (v: number) => Math.round(v).toLocaleString('vi-VN')
  const price = (id: number) => unitValue(id, names, prices)
  // Quà mốc khi lật đủ mốc cao nhất của đợt (chỉ khi đợt bật).
  const topNeed = milestones.reduce((a, m) => Math.max(a, m.need), 0)
  const bonus = rules && eventOn(rules) ? milestonesValue(milestones, topNeed, price) : null

  const columns: TableColumnsType<Keyed<LuckyPrize>> = [
    {
      title: '% ra',
      key: 'pct',
      width: 360,
      render: (_, p, i) => (
        <Space orientation="vertical" size={0}>
          <ShareInput
            label={`Quà ${i + 1}`}
            weights={weights}
            index={i}
            pinned={pinned}
            onPin={() => pins.toggle('prizes', i)}
            onChange={(w) => set((d) => setWeights(d, w))}
          />
          <OneIn p={total > 0 ? p.weight / total : 0} unit="lượt" />
        </Space>
      ),
    },
    {
      title: 'Quà',
      key: 'item',
      render: (_, p, i) => <ItemSelect money names={names} value={p.item} onChange={(v) =>
            setPrize(i, (x) => {
              x.item = v
              // Tiền vào ví, không có khoá: bỏ tỉ lệ khoá (server từ chối tiền có lock_rate, ô Khóa cũng ẩn).
              if (MONEY.has(v)) delete x.lock_rate
            })
          } style={{ width: 280 }} />,
    },
    {
      title: 'Số lượng (bốc đều)',
      key: 'qty',
      render: (_, p, i) => {
        const most = MONEY.has(p.item) ? MONEY_MAX : QTY_MAX
        const bad = p.min < 1 || p.min > p.max || p.max > most
        return (
          <Space orientation="vertical" size={2}>
            <Space size={4}>
              <IntInput size="small" aria-label="Ít nhất" min={1} max={most} width={96} value={p.min} status={bad ? 'error' : undefined} onChange={(v) => setPrize(i, (x) => void (x.min = v))} />
              <Typography.Text type="secondary">–</Typography.Text>
              <IntInput size="small" aria-label="Nhiều nhất" min={1} max={most} width={96} value={p.max} status={bad ? 'error' : undefined} onChange={(v) => setPrize(i, (x) => void (x.max = v))} />
            </Space>
            {bad && <Hint danger>cần 1 ≤ ít nhất ≤ nhiều nhất ≤ {fmt(most)}</Hint>}
          </Space>
        )
      },
    },
    {
      title: 'Khóa',
      key: 'locked',
      width: 160,
      render: (_, p, i) =>
        MONEY.has(p.item) ? (
          <Hint>tiền vào ví</Hint>
        ) : (
          <LockCell
            mode={luckyLockMode(p)}
            rate={luckyLock(p)}
            autoLabel="Mặc định"
            modes={['locked', 'free', 'random']}
            note="Mỗi lượt lật bốc một lần cho cả ô: ô hiện đúng khoá của món nhận."
            label={`Khóa giao dịch quà ${i + 1}`}
            pins={pins}
            pinKey={`lucky-lock-${i}`}
            onMode={(m) => setPrize(i, (x) => setLuckyLockMode(x, m))}
            onRate={(v) => setPrize(i, (x) => setLockRate(x, v))}
          />
        ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => (
        <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ quà" onClick={() => {
            set((d) => {
              const w = removeRow(d.prizes.map((p) => p.weight), i, pinned)
              d.prizes.splice(i, 1)
              setWeights(d, w)
            })
            pins.remove('prizes', i)
          }} />
      ),
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Nút Sự kiện của game: mỗi lượt lật tốn một vé, ra một quà chọn theo weight (số lượng bốc đều trong khoảng). Bảng quà
          trống thì trò chơi tắt. Cột Khóa: món vào túi khoá giao dịch hay không, hay ngẫu nhiên theo % (bốc một lần cho cả ô). Bảng quà mặc định là số đặt tạm của project, chưa đo trên game gốc.
        </Typography.Paragraph>
        <ConfigBar
          cfg={cfg}
          extra={
            <>
              <Typography.Text type="secondary">{prizes.length} quà · tổng weight {fmt(total)}</Typography.Text>
              <PlayerActionsLink kinds={[{ kind: 'lucky', label: 'Lật hình' }]} />
            </>
          }
        />
        <ActionStatsCard kinds={['lucky']} title="Lật hình" />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {r && (
          <Form layout="inline" style={{ rowGap: 12 }}>
            <Form.Item label="Vé mỗi lượt">
              <ItemSelect names={names} value={r.ticket} onChange={(v) => set((d) => void (d.ticket = v))} style={{ width: 260 }} />
            </Form.Item>
            <Form.Item label="Số lượt của Lật x10">
              <IntInput min={1} max={BATCH_MAX} width={80} value={r.batch} onChange={(v) => set((d) => void (d.batch = v))} />
            </Form.Item>
            <Form.Item label="Tối đa mỗi ngày" tooltip="Số lượt mỗi ngày (giờ Việt Nam); 0 là không giới hạn">
              <Space size={6} align="center">
                <IntInput width={110} max={1_000_000} suffix="lượt" value={r.daily_max} onChange={(v) => set((d) => void (d.daily_max = v))} />
                {r.daily_max === 0 && <Tag color="blue">không giới hạn</Tag>}
              </Space>
            </Form.Item>
          </Form>
        )}
        {prizes.length > 0 && total === 0 && <Alert type="error" showIcon title="Tổng weight phải lớn hơn 0" />}
        {r && total > 0 && (
          <Alert
            type={ticketValue != null && ev > ticketValue ? 'warning' : 'info'}
            showIcon
            title={
              <span>
                Kỳ vọng mỗi lượt: {rough || missing ? 'ước ' : ''}
                <b>{xu(ev)} Xu</b> · Lật x{r.batch}: <b>{xu(ev * r.batch)} Xu</b>
                {r.daily_max > 0 ? (
                  <>
                    {' '}
                    · tối đa mỗi ngày ({r.daily_max} lượt): <b>{xu(ev * r.daily_max)} Xu</b>
                  </>
                ) : null}
                {ticketValue != null ? ` · vé ${name(r.ticket)} giá ${xu(ticketValue)} Xu` : ''}
                {ticketValue != null && ev > ticketValue ? ': trung bình người chơi lời' : ''}
                {bonus && bonus.count > 0 ? (
                  <>
                    {' '}
                    · lật đủ {fmt(topNeed)} lượt (mốc cao nhất): thêm ~{bonus.rough ? 'ước ' : ''}
                    <b>{xu(bonus.xu)} Xu</b> từ quà mốc (~{xu(ev + bonus.xu / topNeed)} Xu mỗi lượt)
                  </>
                ) : null}
              </span>
            }
            description={`Giá như Mở hộp: giá cửa hàng mua lại, không có thì giá rẻ nhất ở cửa hàng NPC, không có nữa thì trung vị Chợ trời 30 ngày; Xu, Xu khóa tính thẳng${luong ? `, 1 Ken = ${xu(luong)} Xu` : ''}.${rough ? ' Ước: món chưa có giá nào tính 0, nên số thật cao hơn.' : ''}${missing ? ' Thiếu quyền xem Cửa hàng/Đổi Ken/Chợ trời: Ken, giá cửa hàng NPC hay giá Chợ trời tính 0.' : ''}`}
          />
        )}
        <ShareHint />
        <RateLegend />
        <GiftWheel parts={prizes.map((p, i) => ({ label: `${name(p.item)}${p.min === p.max ? ` ×${fmt(p.min)}` : ` ×${fmt(p.min)}–${fmt(p.max)}`}`, value: p.weight, color: barColor(i) }))} />
        <Table<Keyed<LuckyPrize>>
          rowKey="_key"
          size="small"
          columns={columns}
          dataSource={keyed(prizes)}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Bảng quà trống: trò lật hình đang tắt' }}
        />
        <Button
          icon={<PlusOutlined />}
          disabled={prizes.length >= PRIZES_MAX}
          onClick={() =>
            set((d) => {
              const w = addRow(d.prizes.map((p) => p.weight), pinned)
              d.prizes.push({ weight: 0, item: 1, min: 1, max: 1, locked: true })
              setWeights(d, w)
            })
          }
        >
          Thêm quà
        </Button>
        <Divider style={{ margin: '4px 0' }} />
        {rules && <LuckyMilestones r={rules} set={set} names={names} value={price} />}
      </Space>
    </Card>
  )
}
