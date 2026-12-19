import { Link } from 'react-router-dom'
import { Card, Col, Descriptions, Form, Row, Select, Space, Switch, Typography } from 'antd'
import { Explain } from '@/components/config/Explain'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { formatDay } from '@/lib/format'
import { GOLD_BAR_LIMITS, GOLD_BAR_PERIODS, goldBarErrors, goldToFill, periodStart, type GoldBarPeriod } from '@/lib/goldBar'
import { mutate } from '@/pages/drops/BandsEditor'
import { CURRENCIES } from '@/pages/open/openMath'
import { RulesShell } from '@/pages/rules/parts'
import type { GoldBarReward, GoldBarRules } from '@/types/rules'

const CURRENCY_OPTIONS = CURRENCIES.map((label, value) => ({ value, label }))
const PERIOD_OPTIONS = (Object.keys(GOLD_BAR_PERIODS) as GoldBarPeriod[]).map((value) => ({
  value,
  label: `${GOLD_BAR_PERIODS[value].label}: từ ${GOLD_BAR_PERIODS[value].starts}`,
}))

const rewardText = (r: GoldBarReward) => `${fmt(r.amount)} ${CURRENCIES[r.currency] ?? '?'}`

/** Thưởng của `times` lần đổi trong một kỳ: lần đầu `first`, còn lại `next`; cùng loại tiền thì cộng lại. */
function periodTotal(r: GoldBarRules, times: number): string {
  if (times <= 1) return rewardText(r.first)
  const rest = { currency: r.next.currency, amount: r.next.amount * (times - 1) }
  return r.first.currency === r.next.currency
    ? rewardText({ currency: r.first.currency, amount: r.first.amount + rest.amount })
    : `${rewardText(r.first)} + ${rewardText(rest)}`
}

/** Ô thưởng: số và loại tiền. */
function RewardInput({ value, error, onChange }: { value: GoldBarReward; error?: string; onChange: (fn: (r: GoldBarReward) => void) => void }) {
  return (
    <Space.Compact>
      <IntInput
        aria-label="Số"
        min={GOLD_BAR_LIMITS.amountMin}
        max={GOLD_BAR_LIMITS.amountMax}
        width={160}
        status={error ? 'error' : undefined}
        value={value.amount}
        onChange={(v) => onChange((r) => void (r.amount = v))}
      />
      <Select
        aria-label="Loại tiền"
        value={value.currency}
        options={CURRENCY_OPTIONS}
        status={error ? 'error' : undefined}
        onChange={(v) => onChange((r) => void (r.currency = v))}
        style={{ width: 120 }}
      />
    </Space.Compact>
  )
}

/**
 * Thanh vàng › Cài đặt (khoá `gold_bar`, `[gold_bar]` của world.toml): điểm mỗi thỏi vàng, mức đầy, kỳ, thưởng lần đầu
 * trong kỳ và các lần sau, gửi qua thư hay cộng thẳng. Các lần đã đổi xem ở tab Lịch sử đổi.
 */
export function GoldBarRulesPage() {
  const cfg = useConfigDraft<GoldBarRules>('gold_bar')
  const set = (fn: (d: GoldBarRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Thỏi vàng ăn được trong trận đánh quái không cho Xu: thắng trận thì cộng điểm vào Thanh vàng của nhân vật, thanh đầy thì
          server tự đổi thưởng. Mỗi lần đổi ghi lại ở tab <Link to="/gold-bar/history">Lịch sử đổi</Link>. Số mới có tác dụng <b>từ trận thắng sau</b>.
        </>
      }
    >
      {(g) => {
        const err = goldBarErrors(g)
        const period = GOLD_BAR_PERIODS[g.period] ?? GOLD_BAR_PERIODS.week
        const fill = goldToFill(g)
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              {g.points_per_gold > 0 ? (
                <>Mỗi thỏi vàng ăn được trong trận thắng quái cộng {fmt(g.points_per_gold)} điểm vào Thanh vàng của nhân vật.</>
              ) : (
                <>Thỏi vàng đang không cộng điểm (0 điểm mỗi thỏi): Thanh vàng không tăng.</>
              )}{' '}
              Đủ {fmt(g.cap)} điểm: server tự đổi thưởng và trừ {fmt(g.cap)} điểm, còn đủ thì đổi tiếp. Lần đổi đầu tiên của tài khoản
              trong {period.word}: {rewardText(g.first)}; các lần sau trong {period.word} đó: {rewardText(g.next)}. Sang {period.word} mới
              ({period.starts}, giờ Việt Nam) chỉ tính lại lần đầu, điểm trên thanh giữ nguyên. Quái Luyện Ngục: điểm nhân % Xu của
              Luyện Ngục.
            </Explain>
            <Row gutter={[16, 16]}>
              <Col xs={24} xl={12}>
                <Card size="small" title="Thanh">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))', columnGap: 16 }}>
                    <Form.Item
                      label="Điểm mỗi thỏi vàng"
                      validateStatus={err.points_per_gold ? 'error' : undefined}
                      help={err.points_per_gold}
                      extra={err.points_per_gold ? undefined : '0 là thỏi vàng không cộng điểm'}
                    >
                      <IntInput max={GOLD_BAR_LIMITS.pointsMax} width={110} suffix="điểm" value={g.points_per_gold} onChange={(v) => set((d) => void (d.points_per_gold = v))} />
                    </Form.Item>
                    <Form.Item
                      label="Mức đầy"
                      validateStatus={err.cap ? 'error' : undefined}
                      help={err.cap}
                      extra={err.cap ? undefined : `${fmt(GOLD_BAR_LIMITS.capMin)}–${fmt(GOLD_BAR_LIMITS.capMax)} điểm`}
                    >
                      <IntInput min={GOLD_BAR_LIMITS.capMin} max={GOLD_BAR_LIMITS.capMax} width={170} suffix="điểm" value={g.cap} onChange={(v) => set((d) => void (d.cap = v))} />
                    </Form.Item>
                    <Form.Item label="Kỳ" validateStatus={err.period ? 'error' : undefined} help={err.period} extra={err.period ? undefined : 'Giờ Việt Nam'} style={{ marginBottom: 0 }}>
                      <Select value={g.period} options={PERIOD_OPTIONS} onChange={(v) => set((d) => void (d.period = v))} style={{ width: 230 }} />
                    </Form.Item>
                  </Form>
                </Card>
              </Col>
              <Col xs={24} xl={12}>
                <Card size="small" title="Thưởng mỗi lần đổi">
                  <Form layout="vertical">
                    <Form.Item
                      label={`Lần đầu trong ${period.word}`}
                      validateStatus={err.first ? 'error' : undefined}
                      help={err.first}
                      extra={err.first ? undefined : 'Tính theo tài khoản, không theo nhân vật'}
                    >
                      <RewardInput value={g.first} error={err.first} onChange={(fn) => set((d) => fn(d.first))} />
                    </Form.Item>
                    <Form.Item label="Các lần sau" validateStatus={err.next ? 'error' : undefined} help={err.next}>
                      <RewardInput value={g.next} error={err.next} onChange={(fn) => set((d) => fn(d.next))} />
                    </Form.Item>
                    <Form.Item
                      label="Gửi thưởng qua thư"
                      extra={
                        g.via_mail
                          ? 'Ai đầy thanh cũng có thư "Thưởng Thanh vàng", tự nhận ở Hòm thư, không hết hạn. Tiền vào lịch sử đồ lúc nhận, nguồn Nhận thư.'
                          : 'Tiền vào ví ngay sau trận, không có thư. Ví đầy thì chưa đổi, điểm giữ trên thanh. Lịch sử đồ ghi nguồn Thanh vàng.'
                      }
                      style={{ marginBottom: 0 }}
                    >
                      <Space size={8}>
                        <Switch aria-label="Gửi thưởng qua thư" checked={!!g.via_mail} onChange={(v) => set((d) => void (d.via_mail = v))} />
                        <Typography.Text strong>{g.via_mail ? 'Bật: gửi vào Hòm thư' : 'Tắt: cộng thẳng vào ví'}</Typography.Text>
                      </Space>
                    </Form.Item>
                  </Form>
                </Card>
              </Col>
            </Row>
            <Descriptions size="small" bordered column={1} title="Người chơi thấy">
              <Descriptions.Item label="Thanh trống lên đầy">
                {fill == null ? <Hint danger>không bao giờ đầy (thỏi vàng không cộng điểm)</Hint> : `${fmt(fill)} thỏi vàng ăn được trong các trận thắng`}
              </Descriptions.Item>
              <Descriptions.Item label={`Đổi 1 / 2 / 5 lần trong một ${period.word}`}>
                {[1, 2, 5].map((n) => periodTotal(g, n)).join(' · ')}
              </Descriptions.Item>
              <Descriptions.Item label={`${period.label} đang chạy`}>
                từ {period.starts} ngày {formatDay(periodStart(g.period === 'month' ? 'month' : 'week', Date.now()))}
              </Descriptions.Item>
            </Descriptions>
          </Space>
        )
      }}
    </RulesShell>
  )
}
