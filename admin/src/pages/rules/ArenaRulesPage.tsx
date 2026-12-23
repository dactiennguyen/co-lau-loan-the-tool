import { useState } from 'react'
import { Button, Card, Checkbox, Col, Descriptions, Form, Input, Row, Select, Space, Table, Tabs, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { ItemQtyList } from '@/components/config/ItemQtyList'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { Hint, IntInput, PrizeFields, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft, type ConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { FIRST_BY_LABEL, FIRST_CAP_MAX, FIRST_CAP_MIN, FIRST_DEFAULT, firstChance, type FirstBy, type FirstRules } from '@/lib/firstTurn'
import { PRIZE_DEFAULT } from '@/lib/duelPrize'
import { keyed, type Keyed } from '@/lib/keyed'
import type { ArenaRules, RankedRules, TitleCard, WeeklyTier } from '@/types/rules'
import { DuelPrizeTab } from './DuelPrizeTab'
import { PinnedFields, RulesShell } from './parts'

/** Bậc cấp của Đấu Trường xếp hạng (`arena::Bracket`): thưởng ngày, thưởng tuần theo thứ tự này. */
const BRACKETS = ['30-50', '51-100', '101-150', '151+']
const DAYS = ['Thứ Hai', 'Thứ Ba', 'Thứ Tư', 'Thứ Năm', 'Thứ Sáu', 'Thứ Bảy', 'Chủ nhật']
/** Giới hạn kiểm của server (`arena/ranked/config.rs`). */
const WEEKLY_TOP_MAX = 100
const REWARD_ITEMS_MAX = 20
/** Danh vọng một lần thưởng tối đa (`ranked/config.rs` FAME_GAIN_MAX), hạn thẻ danh hiệu tối đa (`titles::DAYS_MAX`). */
const FAME_GAIN_MAX = 1_000_000
const TITLE_DAYS_MAX = 3650
/** Số chấm "Hôm nay" client Unity vẽ (`ArenaRankedSpec.MaxPips`). */
const CLIENT_PIPS = 5

const startOk = (s: string) => /^([01]\d|2[0-3]):[0-5]\d$/.test(s)
const endOf = (r: RankedRules) => {
  if (!startOk(r.start)) return '?'
  const [h, m] = r.start.split(':').map(Number)
  const t = (h * 60 + m + r.minutes) % 1440
  return `${String(Math.floor(t / 60)).padStart(2, '0')}:${String(t % 60).padStart(2, '0')}`
}

function ScheduleTab({ cfg, a }: { cfg: ConfigDraft<ArenaRules>; a: ArenaRules }) {
  const set = (fn: (r: RankedRules) => void) => mutate(cfg, (d) => fn(d.ranked))
  const r = a.ranked
  return (
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={12}>
        <Card size="small" title="Lịch phiên">
          <Form layout="vertical">
            <Form.Item label="Các ngày có phiên" extra="Không chọn ngày nào là tắt xếp hạng (các dòng của Lôi Đài Quan báo “chưa mở”). Giờ Việt Nam">
              <Checkbox.Group
                value={r.days}
                options={DAYS.map((label, i) => ({ label, value: i + 1 }))}
                onChange={(v) => set((d) => void (d.days = [...(v as number[])].sort((x, y) => x - y)))}
              />
            </Form.Item>
            <Space size={24} wrap align="start" style={{ display: 'flex' }}>
              <Form.Item label="Giờ mở" validateStatus={startOk(r.start) ? undefined : 'error'} help={startOk(r.start) ? undefined : 'Dạng HH:MM'}>
                <Input value={r.start} maxLength={5} style={{ width: 90 }} onChange={(e) => set((d) => void (d.start = e.target.value))} />
              </Form.Item>
              <Form.Item label="Dài (phút)" extra={`đóng lúc ${endOf(r)}`}>
                <IntInput min={1} max={1439} width={100} value={r.minutes} onChange={(v) => set((d) => void (d.minutes = v))} />
              </Form.Item>
            </Space>
            <Typography.Text type="secondary" style={{ fontSize: 12.5, display: 'block' }}>
              Sửa lịch lúc đang có phiên: lịch mới vẫn phủ giờ này (cùng ngày) thì phiên đang chạy đóng theo giờ mới; không thì phiên
              đóng ngay. Thêm phiên sau khi tuần đã chốt thưởng thì thưởng tuần không trả thêm.
            </Typography.Text>
          </Form>
        </Card>
      </Col>
      <Col xs={24} xl={12}>
        <Card size="small" title="Điểm và ghép">
          <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
            <Form.Item label="Điểm đầu tuần" tooltip="Chỉ cho bảng điểm tuần mới (người đã có điểm tuần này giữ điểm)">
              <IntInput min={1} max={1_000_000} width={110} value={r.start_points} onChange={(v) => set((d) => void (d.start_points = v))} />
            </Form.Item>
            <Form.Item label="Hệ số Elo (K)" tooltip="Thắng người ngang điểm được khoảng K/2 điểm">
              <IntInput min={1} max={1000} width={100} value={r.k} onChange={(v) => set((d) => void (d.k = v))} />
            </Form.Item>
            <Form.Item label="Chênh điểm lúc vào hàng">
              <IntInput max={1_000_000} width={100} value={r.gap} onChange={(v) => set((d) => void (d.gap = v))} />
            </Form.Item>
            <Form.Item label="Thêm mỗi giây chờ">
              <IntInput max={1_000_000} width={100} value={r.gap_per_sec} onChange={(v) => set((d) => void (d.gap_per_sec = v))} />
            </Form.Item>
            <Form.Item label="Chênh tối đa" validateStatus={r.gap_max < r.gap ? 'error' : undefined} help={r.gap_max < r.gap ? '≥ chênh lúc vào hàng' : undefined}>
              <IntInput max={1_000_000} width={100} value={r.gap_max} onChange={(v) => set((d) => void (d.gap_max = v))} />
            </Form.Item>
            <Form.Item label="Tự vào lại hàng sau (giây)">
              <IntInput max={3600} width={100} value={r.requeue_secs} onChange={(v) => set((d) => void (d.requeue_secs = v))} />
            </Form.Item>
            <Form.Item label="Lỡ bấy nhiêu lượt là thua" tooltip="Lỡ ít hơn một lượt thì báo trước">
              <IntInput min={1} max={255} width={100} value={r.miss_limit} onChange={(v) => set((d) => void (d.miss_limit = v))} />
            </Form.Item>
          </Form>
        </Card>
      </Col>
      <Col xs={24} xl={12}>
        <Card size="small" title="Số trận">
          <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
            <Form.Item label="Trận mỗi phiên có thưởng ngày" validateStatus={r.daily_matches > CLIENT_PIPS ? 'warning' : undefined} help={r.daily_matches > CLIENT_PIPS ? `Client chỉ vẽ ${CLIENT_PIPS} chấm “Hôm nay”` : undefined}>
              <IntInput min={1} max={1000} width={100} value={r.daily_matches} onChange={(v) => set((d) => void (d.daily_matches = v))} />
            </Form.Item>
            <Form.Item label="Trận mỗi tuần để xếp hạng">
              <IntInput max={1000} width={100} value={r.week_matches} onChange={(v) => set((d) => void (d.week_matches = v))} />
            </Form.Item>
            <Form.Item label="Đối thủ khác nhau tối thiểu">
              <IntInput max={1000} width={100} value={r.week_opponents} onChange={(v) => set((d) => void (d.week_opponents = v))} />
            </Form.Item>
          </Form>
        </Card>
      </Col>
      <Col xs={24} xl={12}>
        <Card size="small" title="Khiêu chiến tự do">
          <Form layout="vertical">
            <Form.Item label="Mời lại cùng người phải cách (giây)" style={{ marginBottom: 0 }}>
              <IntInput max={86_400} width={110} value={a.cooldown_secs} onChange={(v) => mutate(cfg, (d) => void (d.cooldown_secs = v))} />
            </Form.Item>
          </Form>
        </Card>
      </Col>
    </Row>
  )
}

function DailyTab({ cfg, r }: { cfg: ConfigDraft<ArenaRules>; r: RankedRules }) {
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Đánh đủ {r.daily_matches} trận trong một phiên thì hết phiên nhận thư thưởng theo bậc cấp; mỗi món chọn Khóa (mặc định) hay Không khóa.
      </Typography.Text>
      <Card size="small" title="Danh vọng mỗi ngày (mọi bậc)">
        <Space size={12} align="center" wrap>
          <IntInput max={FAME_GAIN_MAX} width={120} aria-label="Danh vọng mỗi ngày" value={r.daily_fame} onChange={(v) => mutate(cfg, (d) => void (d.ranked.daily_fame = v))} />
          <Typography.Text type="secondary">
            cộng thẳng vào nhân vật khi gửi thư thưởng ngày (thư ghi thêm dòng “Danh vọng +{r.daily_fame}”); 0 là không cộng
          </Typography.Text>
        </Space>
      </Card>
      {BRACKETS.map((b, i) => (
        <Card key={b} size="small" title={`Bậc ${b}`}>
          {r.daily_rewards[i] ? (
            <PrizeFields itemsMax={REWARD_ITEMS_MAX} value={r.daily_rewards[i]} onChange={(v) => mutate(cfg, (d) => void (d.ranked.daily_rewards[i] = v))} />
          ) : (
            <Hint danger>Thiếu thưởng bậc này</Hint>
          )}
        </Card>
      ))}
    </Space>
  )
}

function WeeklyTab({ cfg, r }: { cfg: ConfigDraft<ArenaRules>; r: RankedRules }) {
  const set = (fn: (w: WeeklyTier[]) => void) => mutate(cfg, (d) => fn(d.ranked.weekly_rewards))
  const tiers = r.weekly_rewards
  const columns: TableColumnsType<Keyed<WeeklyTier>> = [
    {
      title: 'Hạng',
      key: 'to',
      width: 140,
      render: (_, t, i) => {
        const from = i === 0 ? 1 : tiers[i - 1].to + 1
        const bad = t.to < from || t.to > WEEKLY_TOP_MAX
        return (
          <Space orientation="vertical" size={2}>
            <Space size={4}>
              <Typography.Text type="secondary">{from} –</Typography.Text>
              <IntInput size="small" aria-label="Hạng cuối" min={1} max={WEEKLY_TOP_MAX} width={70} value={t.to} status={bad ? 'error' : undefined} onChange={(v) => set((d) => void (d[i].to = v))} />
            </Space>
            {bad && <Hint danger>tăng dần, tối đa {WEEKLY_TOP_MAX}</Hint>}
          </Space>
        )
      },
    },
    {
      title: 'Danh vọng',
      key: 'fame',
      width: 120,
      render: (_, t, i) => (
        <IntInput size="small" aria-label="Danh vọng" max={FAME_GAIN_MAX} width={100} value={t.fame ?? 0} onChange={(v) => set((d) => void (d[i].fame = v))} />
      ),
    },
    ...BRACKETS.map((b, bi) => ({
      title: `Bậc ${b}`,
      key: `b${bi}`,
      render: (_: unknown, t: WeeklyTier, i: number) => (
        <Space orientation="vertical" size={6}>
          <IntInput size="small" aria-label={`Xu bậc ${b}`} max={XU_MAX} width={140} prefix="Xu" value={t.xu[bi] ?? 0} onChange={(v) => set((d) => void (d[i].xu[bi] = v))} />
          <ItemQtyList value={t.items[bi] ?? []} max={REWARD_ITEMS_MAX} qtyMax={65535} selectWidth={180} lockable onChange={(items) => set((d) => void (d[i].items[bi] = items))} />
        </Space>
      ),
    })),
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ mốc" onClick={() => set((d) => void d.splice(i, 1))} />,
    },
  ]
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Chốt sau phiên cuối tuần: người đủ {r.week_matches} trận và gặp ít nhất {r.week_opponents} đối thủ khác nhau được xếp hạng. Hạng k nhận
        Xu khi bậc có từ 2k người được xếp hạng, ít hơn thì nhận cùng số bằng Xu khóa. Vật phẩm vào thư, khoá giao dịch (thẻ danh hiệu
        đặt ở đây như món thường, hạn của thẻ ở tab Danh hiệu). Danh vọng cộng thẳng vào nhân vật khi gửi thư. Không có mốc nào là không
        có thưởng tuần.
      </Typography.Text>
      <Table<Keyed<WeeklyTier>> rowKey="_key" size="small" pagination={false} dataSource={keyed(tiers)} columns={columns} scroll={{ x: 'max-content' }} />
      <Button
        icon={<PlusOutlined />}
        disabled={(tiers[tiers.length - 1]?.to ?? 0) >= WEEKLY_TOP_MAX}
        style={{ alignSelf: 'flex-start' }}
        onClick={() => set((d) => void d.push({ to: Math.min(WEEKLY_TOP_MAX, (d[d.length - 1]?.to ?? 0) + 5), fame: 0, xu: BRACKETS.map(() => 0), items: BRACKETS.map(() => []) }))}
      >
        Thêm mốc hạng
      </Button>
    </Space>
  )
}

const FIRST_OPTIONS = (Object.keys(FIRST_BY_LABEL) as FirstBy[]).map((value) => ({ value, label: FIRST_BY_LABEL[value] }))
/** Xếp hạng do server ghép, không có người bấm: server không nhận `challenger` (`arena::problems`). */
const RANKED_FIRST_OPTIONS = FIRST_OPTIONS.filter((o) => o.value !== 'challenger')
const pctText = (p: number) => `${Math.round(p * 1000) / 10}%`

/** Một câu tả cách chọn bên đi trước, cho "Cách tính". */
const firstText = (by: FirstBy, cap: number) =>
  by === 'agility'
    ? `bốc theo tỉ lệ Thân Pháp hai bên (một bên tối đa ${cap}%)`
    : by === 'level'
      ? 'bên cấp cao hơn đi trước, bằng cấp bốc 50/50'
      : by === 'challenger'
        ? 'người bấm khiêu chiến đi trước'
        : 'bốc 50/50'

function FirstTab({ cfg, f }: { cfg: ConfigDraft<ArenaRules>; f: FirstRules }) {
  const set = (fn: (r: FirstRules) => void) =>
    mutate(cfg, (d) => {
      d.first = { ...(d.first ?? FIRST_DEFAULT) }
      fn(d.first)
    })
  const [a, setA] = useState({ level: 120, agility: 300 })
  const [b, setB] = useState({ level: 105, agility: 100 })
  const usesAgility = f.duel === 'agility' || f.ranked === 'agility'
  const capBad = f.cap < FIRST_CAP_MIN || f.cap > FIRST_CAP_MAX
  return (
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={12}>
        <Card size="small" title="Ai đi trước">
          <Form layout="vertical">
            <Space size={24} wrap align="start" style={{ display: 'flex' }}>
              <Form.Item label="Khiêu chiến tự do" extra="Game gốc: cấp cao hơn đi trước">
                <Select<FirstBy> value={f.duel} options={FIRST_OPTIONS} style={{ width: 210 }} onChange={(v) => set((d) => void (d.duel = v))} />
              </Form.Item>
              <Form.Item label="Đấu Trường xếp hạng" extra="Game gốc: không theo cấp">
                <Select<FirstBy> value={f.ranked} options={RANKED_FIRST_OPTIONS} style={{ width: 210 }} onChange={(v) => set((d) => void (d.ranked = v))} />
              </Form.Item>
              <Form.Item
                label="Một bên đi trước tối đa"
                validateStatus={capBad ? 'error' : undefined}
                help={capBad ? `${FIRST_CAP_MIN}–${FIRST_CAP_MAX}` : undefined}
                extra={usesAgility ? `bên kia ít nhất ${100 - f.cap}%` : 'chỉ dùng khi bốc theo Thân Pháp'}
              >
                <IntInput min={FIRST_CAP_MIN} max={FIRST_CAP_MAX} width={100} suffix="%" disabled={!usesAgility} value={f.cap} onChange={(v) => set((d) => void (d.cap = v))} />
              </Form.Item>
            </Space>
            <Typography.Text type="secondary" style={{ fontSize: 12.5, display: 'block' }}>
              Bốc theo Thân Pháp: A đi trước với tỉ lệ Thân Pháp A / (Thân Pháp A + Thân Pháp B), Thân Pháp đã gồm đồ. Ví dụ 300 và 100:
              A 75%, B 25%. Chênh quá thì chặn ở {f.cap}% / {100 - f.cap}%. Cả hai 0 thì 50/50. Đổi xong áp dụng cho trận mở sau đó.
            </Typography.Text>
          </Form>
        </Card>
      </Col>
      <Col xs={24} xl={12}>
        <Card size="small" title="Tính thử">
          <Form layout="vertical">
            <Space size={24} wrap align="start" style={{ display: 'flex' }}>
              {([['Bên A', a, setA], ['Bên B', b, setB]] as const).map(([label, v, setV]) => (
                <Form.Item key={label} label={label}>
                  <Space>
                    <IntInput min={1} max={1000} width={100} prefix="Cấp" value={v.level} onChange={(level) => setV({ ...v, level })} />
                    <IntInput max={1_000_000} width={150} prefix="Thân Pháp" value={v.agility} onChange={(agility) => setV({ ...v, agility })} />
                  </Space>
                </Form.Item>
              ))}
            </Space>
            <Descriptions size="small" bordered column={1}>
              {([['Khiêu chiến tự do', f.duel], ['Xếp hạng', f.ranked]] as const).map(([label, by]) => {
                const p = firstChance(by, f.cap, a, b)
                return (
                  <Descriptions.Item key={label} label={label}>
                    A đi trước {pctText(p)}, B đi trước {pctText(1 - p)}
                  </Descriptions.Item>
                )
              })}
            </Descriptions>
          </Form>
        </Card>
      </Col>
    </Row>
  )
}

function TitlesTab({ cfg, a }: { cfg: ConfigDraft<ArenaRules>; a: ArenaRules }) {
  const cards = a.titles
  const set = (fn: (t: TitleCard[]) => void) => mutate(cfg, (d) => fn(d.titles))
  const names = useItemNames(cards.flatMap((c) => [c.item, c.title]))
  const dup = (c: TitleCard, i: number) => cards.some((o, j) => j < i && o.item === c.item)
  const columns: TableColumnsType<Keyed<TitleCard>> = [
    {
      title: 'Thẻ (món dùng)',
      key: 'item',
      render: (_, c, i) => (
        <Space orientation="vertical" size={2}>
          <ItemSelect names={names} aria-label="Thẻ" value={c.item || null} status={dup(c, i) ? 'error' : undefined} onChange={(v) => set((d) => void (d[i].item = v))} style={{ width: 280 }} />
          {dup(c, i) && <Hint danger>trùng thẻ</Hint>}
        </Space>
      ),
    },
    {
      title: 'Danh hiệu đeo',
      key: 'title',
      render: (_, c, i) => (
        <ItemSelect names={names} aria-label="Danh hiệu" value={c.title || null} onChange={(v) => set((d) => void (d[i].title = v))} style={{ width: 280 }} />
      ),
    },
    {
      title: 'Số ngày',
      key: 'days',
      width: 120,
      render: (_, c, i) => (
        <IntInput size="small" aria-label="Số ngày" min={1} max={TITLE_DAYS_MAX} width={90} value={c.days} onChange={(v) => set((d) => void (d[i].days = v))} />
      ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ thẻ" onClick={() => set((d) => void d.splice(i, 1))} />,
    },
  ]
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Dùng thẻ trong túi thì thẻ mất và nhân vật đeo danh hiệu (hình trên đầu, dòng 3 của hộp VS) trong số ngày của thẻ. Đang đeo cùng
        danh hiệu còn hạn thì cộng dồn ngày, danh hiệu khác thì thay. Mỗi nhân vật đeo một danh hiệu. Danh hiệu cần có hình trên đầu ở
        client (723–726 có sẵn); thẻ mới cần có trong bảng vật phẩm của client mới hiện tên, icon.
      </Typography.Text>
      <Table<Keyed<TitleCard>> rowKey="_key" size="small" pagination={false} dataSource={keyed(cards)} columns={columns} scroll={{ x: 'max-content' }} />
      <Button icon={<PlusOutlined />} style={{ alignSelf: 'flex-start' }} onClick={() => set((d) => void d.push({ item: 0, title: 0, days: 7 }))}>
        Thêm thẻ
      </Button>
    </Space>
  )
}

function TextsTab({ cfg, a }: { cfg: ConfigDraft<ArenaRules>; a: ArenaRules }) {
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Lời hai dòng “{a.rules_label}”, “{a.reward_label}” của Lôi Đài Quan là chữ viết tay, không tự theo số ở các tab khác: đổi lịch, số
        trận hay phần thưởng thì sửa lời ở đây cùng lúc (Kiểm tra sẽ nhắc nếu số đổi mà lời chưa đổi). Mỗi dòng một đoạn.
      </Typography.Text>
      <Form layout="vertical">
        <Form.Item label={`Lời “${a.rules_label}”`}>
          <Input.TextArea autoSize={{ minRows: 6, maxRows: 18 }} value={a.rules_text} onChange={(e) => mutate(cfg, (d) => void (d.rules_text = e.target.value))} />
        </Form.Item>
        <Form.Item label={`Lời “${a.reward_label}”`}>
          <Input.TextArea autoSize={{ minRows: 6, maxRows: 24 }} value={a.reward_text} onChange={(e) => mutate(cfg, (d) => void (d.reward_text = e.target.value))} />
        </Form.Item>
      </Form>
    </Space>
  )
}

/** Đấu Trường (khoá `arena`, `[arena]` và `[arena.ranked]` của world.toml): lịch, điểm, số trận, thưởng ngày, thưởng tuần, lời NPC. */
export function ArenaRulesPage() {
  const cfg = useConfigDraft<ArenaRules>('arena')
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Đấu Trường và Đấu Trường xếp hạng. Client Unity nhận lịch, điểm, số trận, bảng xếp hạng trong gói của server nên
          không cần bản client mới, trừ hai số client cũng giữ (cấp khiêu chiến, giây lời mời) và tối đa {CLIENT_PIPS} chấm “Hôm nay”.
          Lưu xong: lời mời, ghép, thưởng phiên sau theo số mới; điểm đầu tuần chỉ cho bảng điểm tuần mới.
        </>
      }
    >
      {(a) => {
        const r = a.ranked
        const first = a.first ?? FIRST_DEFAULT
        const prize = a.prize ?? PRIZE_DEFAULT
        const tabs = [
          { key: 'schedule', label: 'Lịch, điểm, số trận', children: <ScheduleTab cfg={cfg} a={a} /> },
          { key: 'daily', label: 'Thưởng ngày', children: <DailyTab cfg={cfg} r={r} /> },
          { key: 'weekly', label: `Thưởng tuần (${r.weekly_rewards.length} mốc)`, children: <WeeklyTab cfg={cfg} r={r} /> },
          { key: 'first', label: 'Ai đi trước', children: <FirstTab cfg={cfg} f={first} /> },
          { key: 'prize', label: `Phần thưởng khiêu chiến (${prize.enabled ? 'hiện' : 'ẩn'})`, children: <DuelPrizeTab cfg={cfg} p={prize} /> },
          { key: 'titles', label: `Danh hiệu (${a.titles.length} thẻ)`, children: <TitlesTab cfg={cfg} a={a} /> },
          { key: 'texts', label: 'Lời Luật, Thưởng', children: <TextsTab cfg={cfg} a={a} /> },
          {
            key: 'pinned',
            label: 'Bản đồ, NPC',
            children: (
              <PinnedFields
                rows={[
                  { label: 'Bản đồ Đấu Trường', value: a.map === 0 ? 'tắt' : `M${a.map} (${a.enter_x}, ${a.enter_y})`, why: 'bản đồ, chỗ đứng theo dữ liệu bản đồ của client' },
                  { label: 'Vào', value: `NPC ${a.enter_npc}: “${a.enter_label}”`, why: 'server so dòng người chơi chọn với chữ này' },
                  { label: 'Ra', value: `NPC ${a.leave_npc}: “${a.leave_label}” → M${a.leave_map} (${a.leave_x}, ${a.leave_y})`, why: 'server so dòng người chơi chọn với chữ này' },
                  { label: 'Lôi Đài Quan', value: `NPC ${a.judge_npc}: “${a.rules_label}”, “${a.reward_label}”, “${a.matches_label}”`, why: 'chữ dòng menu server định tuyến' },
                  { label: 'Dòng xếp hạng', value: `“${r.signup_label}”, “${r.leave_label}”, “${r.points_label}”, “${r.board_label}”`, why: 'chữ dòng menu server định tuyến' },
                  { label: 'Cấp khiêu chiến', value: a.duel_level, why: 'client Unity giữ 10 (ArenaSpec.DuelLevel): báo “Cần đạt cấp 10” trước khi gửi' },
                  { label: 'Lời mời còn hạn', value: `${a.invite_secs} giây`, why: 'client Unity tự từ chối sau 20 giây (ArenaSpec.InviteSeconds)' },
                ]}
              />
            ),
          },
        ]
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              {r.days.length === 0 ? (
                <>Xếp hạng đang tắt (không có ngày nào). </>
              ) : (
                <>
                  Phiên {r.days.map((d) => DAYS[d - 1]).join(', ')} lúc {r.start}–{endOf(r)}. Mỗi tuần bắt đầu {fmt(r.start_points)} điểm, thắng
                  cộng thua trừ theo Elo K = {r.k}. Ghép người cùng bậc, chênh {r.gap} điểm lúc vào hàng, mỗi giây chờ thêm {r.gap_per_sec}, tối
                  đa {r.gap_max}.{' '}
                </>
              )}
              Khiêu chiến tự do từ cấp {a.duel_level}, mời lại cùng người cách {a.cooldown_secs} giây. Ai đi trước: khiêu chiến{' '}
              {firstText(first.duel, first.cap)}; xếp hạng {firstText(first.ranked, first.cap)}.
            </Explain>
            <Tabs items={tabs} />
            <Descriptions size="small" bordered column={1} title="Người chơi thấy">
              <Descriptions.Item label="Thưởng ngày">
                đủ {r.daily_matches} trận một phiên:{' '}
                {r.daily_rewards.map((g, i) => `${BRACKETS[i]} ${fmt(g.xu_khoa)} Xu khóa${g.items.length ? ` + ${g.items.length} món` : ''}`).join(' · ')}
              </Descriptions.Item>
              <Descriptions.Item label="Thưởng tuần">
                {r.weekly_rewards.length === 0
                  ? 'không có'
                  : `top ${r.weekly_rewards[r.weekly_rewards.length - 1].to} mỗi bậc; hạng 1: ${r.weekly_rewards[0].xu.map((x, i) => `${BRACKETS[i]} ${fmt(x)} Xu`).join(' · ')}`}
              </Descriptions.Item>
              <Descriptions.Item label="Danh vọng">
                {fmt(r.daily_fame)} mỗi ngày đủ trận
                {r.weekly_rewards.length > 0 && (
                  <>
                    ; tuần:{' '}
                    {r.weekly_rewards
                      .map((t, i) => {
                        const from = i === 0 ? 1 : r.weekly_rewards[i - 1].to + 1
                        return `hạng ${from === t.to ? from : `${from}-${t.to}`} ${fmt(t.fame ?? 0)}`
                      })
                      .join(' · ')}
                  </>
                )}
              </Descriptions.Item>
              <Descriptions.Item label="Thẻ danh hiệu">
                {a.titles.length === 0 ? 'không có' : a.titles.map((t) => `${t.item} → ${t.title}: ${t.days} ngày`).join(' · ')}
              </Descriptions.Item>
            </Descriptions>
          </Space>
        )
      }}
    </RulesShell>
  )
}
