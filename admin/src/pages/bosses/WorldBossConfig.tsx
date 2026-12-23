import { useEffect, useState } from 'react'
import { Alert, Button, Card, Col, Form, Input, Row, Space, Switch, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, PrizeFields, XU_MAX } from '@/components/config/fields'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { PrizeDraws } from './PrizeDraws'
import { PRIZE_KINDS_MAX } from '@/lib/bossPrize'
import { errorMessage } from '@/lib/apiError'
import type { Boss, BossPrize, BossTier, WorldBossDef } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'

/** `u16::MAX`: bậc không giới hạn cấp trên. */
const LEVEL_ANY = 65535
const HP_MAX = 4_294_967_295
const HHMM = /^([01]\d|2[0-3]):[0-5]\d$/
const emptyPrize = (): BossPrize => ({ xu: 0, xu_khoa: 5000, items: [] })

/** Một quà của boss: phần cố định (Xu, Xu khóa, vật phẩm) và các ô ngẫu nhiên bên dưới. */
function PrizeEditor({ title, value, onChange }: { title: string; value: BossPrize; onChange: (v: BossPrize) => void }) {
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      <PrizeFields withXu value={value} itemsMax={PRIZE_KINDS_MAX - (value.random?.length ?? 0)} onChange={onChange} />
      <PrizeDraws title={title} value={value} onChange={onChange} />
    </Space>
  )
}

/** Giờ "HH:MM" sửa dạng chữ: chỉ ghi vào nháp khi đúng dạng, để không gửi giờ dở dang. */
function DailyInput({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  const [text, setText] = useState(value)
  useEffect(() => setText(value), [value])
  const ok = HHMM.test(text)
  return (
    <Space orientation="vertical" size={2}>
      <Input
        aria-label="Giờ mở hằng ngày"
        value={text}
        maxLength={5}
        placeholder="21:00"
        status={ok ? undefined : 'error'}
        onChange={(e) => {
          setText(e.target.value)
          if (HHMM.test(e.target.value)) onChange(e.target.value)
        }}
        // Giờ dở dang không vào nháp: rời ô thì về lại giờ đang có, để Áp dụng không lặng lẽ giữ giờ cũ.
        onBlur={() => !HHMM.test(text) && setText(value)}
        style={{ width: 90 }}
      />
      {!ok && <Hint danger>Dạng HH:MM, ví dụ 21:00</Hint>}
    </Space>
  )
}

function TiersTable({ tiers, onChange }: { tiers: BossTier[]; onChange: (fn: (t: BossTier[]) => void) => void }) {
  const overlap = (i: number) => i > 0 && tiers[i - 1].max_level >= tiers[i].min_level
  const columns: TableColumnsType<Keyed<BossTier>> = [
    { title: 'Bậc', key: 'n', width: 50, render: (_, __, i) => <span className="num">{i + 1}</span> },
    {
      title: 'Cấp',
      key: 'lv',
      width: 200,
      render: (_, t, i) => {
        const bad = t.min_level < 1 || t.min_level > t.max_level || overlap(i)
        const open = t.max_level === LEVEL_ANY
        return (
          <Space orientation="vertical" size={2}>
            <Space size={4}>
              <IntInput size="small" aria-label="Cấp từ" min={1} max={LEVEL_ANY} width={72} value={t.min_level} status={bad ? 'error' : undefined} onChange={(v) => onChange((d) => void (d[i].min_level = v))} />
              <Typography.Text type="secondary">–</Typography.Text>
              {open ? (
                <Typography.Text type="secondary">trở lên</Typography.Text>
              ) : (
                <IntInput size="small" aria-label="Cấp tới" min={1} max={LEVEL_ANY - 1} width={72} value={t.max_level} status={bad ? 'error' : undefined} onChange={(v) => onChange((d) => void (d[i].max_level = v))} />
              )}
            </Space>
            <Space size={4}>
              <Switch size="small" aria-label="Không giới hạn cấp trên" checked={open} onChange={(v) => onChange((d) => void (d[i].max_level = v ? LEVEL_ANY : Math.max(d[i].min_level, 1) + 49))} />
              <Hint danger={bad}>{bad ? 'tăng dần, không chồng nhau' : 'không giới hạn trên'}</Hint>
            </Space>
          </Space>
        )
      },
    },
    {
      title: <Tooltip title="Tổng sát thương ít nhất trong phiên để nhận quà tham gia của bậc">Sát thương cần</Tooltip>,
      key: 'th',
      width: 130,
      render: (_, t, i) => (
        <IntInput size="small" aria-label="Sát thương cần để nhận quà" max={XU_MAX} width={116} value={t.threshold} onChange={(v) => onChange((d) => void (d[i].threshold = v))} />
      ),
    },
    {
      title: <Tooltip title="Chỉ số của boss khi người chơi bậc này vào đánh; boss đánh như cùng cấp với người chơi">Boss Tấn công / P.Thủ</Tooltip>,
      key: 'stats',
      width: 170,
      render: (_, t, i) => (
        <Space size={4}>
          <IntInput size="small" aria-label="Tấn công của boss" min={0} width={76} value={t.attack} onChange={(v) => onChange((d) => void (d[i].attack = v))} />
          <IntInput size="small" aria-label="P.Thủ của boss" min={0} width={76} value={t.defense} onChange={(v) => onChange((d) => void (d[i].defense = v))} />
        </Space>
      ),
    },
    {
      title: <Tooltip title="Sát thương (trận mặc Băng Kiếm, mang Bình Huyết Linh rỗng trong túi) để làm đầy một bình; 0: bậc này không làm đầy bình">Sát thương / bình</Tooltip>,
      key: 'vial',
      width: 130,
      render: (_, t, i) => (
        <IntInput size="small" aria-label="Sát thương làm đầy một Bình Huyết Linh" min={0} max={XU_MAX} width={116} value={t.vial_damage} onChange={(v) => onChange((d) => void (d[i].vial_damage = v))} />
      ),
    },
    {
      title: 'Quà tham gia',
      key: 'reward',
      render: (_, t, i) => <PrizeEditor title={`Quà tham gia bậc ${i + 1}`} value={t.reward} onChange={(v) => onChange((d) => void (d[i].reward = v))} />,
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => (
        <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ bậc" disabled={tiers.length <= 1} onClick={() => onChange((d) => void d.splice(i, 1))} />
      ),
    },
  ]
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Table<Keyed<BossTier>> rowKey="_key" size="small" pagination={false} dataSource={keyed(tiers)} columns={columns} scroll={{ x: 'max-content' }} />
      <Button
        size="small"
        icon={<PlusOutlined />}
        onClick={() =>
          onChange((d) => {
            const last = d[d.length - 1]
            const from = last ? (last.max_level === LEVEL_ANY ? last.min_level + 50 : last.max_level + 1) : 1
            if (last && last.max_level === LEVEL_ANY) last.max_level = from - 1
            d.push({ min_level: from, max_level: LEVEL_ANY, threshold: last?.threshold ?? 0, reward: last ? structuredClone(last.reward) : emptyPrize(), attack: last?.attack ?? 250, defense: last?.defense ?? 100, vial_damage: last?.vial_damage ?? last?.threshold ?? 0 })
          })
        }
      >
        Thêm bậc
      </Button>
    </Space>
  )
}

/** Quà top của mỗi bậc: từng hạng có quà riêng (từ hạng 1), các hạng còn lại chung một quà. */
function TopPrizes({ boss: b, set }: { boss: WorldBossDef; set: (fn: (x: WorldBossDef) => void) => void }) {
  const own = b.rank_rewards ?? []
  const next = own.length + 1
  const rest = next === b.top ? `Hạng ${b.top}` : `Hạng ${next}–${b.top}`
  return (
    <>
      <Typography.Text strong>Quà top {b.top} mỗi bậc (cộng thêm vào quà tham gia)</Typography.Text>
      <Space orientation="vertical" size={10} style={{ width: '100%', marginTop: 6 }}>
        {own.map((p, i) => (
          <div key={i}>
            <Space size={4} style={{ display: 'flex', marginBottom: 4 }}>
              <Typography.Text type={i < b.top ? undefined : 'danger'}>Hạng {i + 1}</Typography.Text>
              {i === own.length - 1 && (
                <Tooltip title="Bỏ quà riêng của hạng này: nhận quà chung như các hạng còn lại">
                  <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label={`Bỏ quà riêng hạng ${i + 1}`} onClick={() => set((x) => void x.rank_rewards?.pop())} />
                </Tooltip>
              )}
            </Space>
            <PrizeEditor title={`Quà hạng ${i + 1}`} value={p} onChange={(v) => set((x) => void (x.rank_rewards![i] = v))} />
          </div>
        ))}
        {own.length > b.top && <Hint danger>Có quà riêng cho {own.length} hạng nhưng chỉ {b.top} người top: tăng Số người top hoặc bỏ bớt hạng.</Hint>}
        <Button
          size="small"
          icon={<PlusOutlined />}
          disabled={next > b.top}
          onClick={() => set((x) => void (x.rank_rewards = [...(x.rank_rewards ?? []), structuredClone(b.top_reward)]))}
        >
          Quà riêng cho hạng {next}
        </Button>
        {next <= b.top && (
          <div>
            <Typography.Text style={{ display: 'block', marginBottom: 4 }}>{rest}</Typography.Text>
            <PrizeEditor title={`Quà ${rest.toLowerCase()}`} value={b.top_reward} onChange={(v) => set((x) => void (x.top_reward = v))} />
          </div>
        )}
      </Space>
    </>
  )
}

function BossCard({ b, live, set }: { b: WorldBossDef; live?: Boss; set: (fn: (x: WorldBossDef) => void) => void }) {
  return (
    <Card
      size="small"
      title={
        <Space size={8} wrap>
          <span>{live?.name ?? `Spawn ${b.spawn}`}</span>
          <Typography.Text type="secondary" style={{ fontWeight: 400 }}>
            {live?.mapName ?? '—'} · spawn #{b.spawn}
          </Typography.Text>
          {live?.phase === 'open' && <Tag color="green">Đang mở phiên</Tag>}
        </Space>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        {live?.phase === 'open' && (
          <Alert type="warning" showIcon title="Boss đang mở phiên: server từ chối áp dụng bảng boss tới khi phiên kết thúc." />
        )}
        <Form layout="inline" style={{ rowGap: 12 }}>
          <Form.Item label="Máu chung">
            <IntInput min={1} max={HP_MAX} width={150} value={b.hp} onChange={(v) => set((x) => void (x.hp = v))} />
          </Form.Item>
          <Form.Item label="Mở hằng ngày" tooltip="Tắt: boss luôn mở và xuất hiện lại theo thời gian hồi sinh của spawn sau khi chết">
            <Space size={8} align="start">
              <Switch aria-label="Mở theo giờ hằng ngày" checked={b.daily != null} onChange={(v) => set((x) => void (x.daily = v ? '21:00' : null))} />
              {b.daily != null && <DailyInput value={b.daily} onChange={(v) => set((x) => void (x.daily = v))} />}
            </Space>
          </Form.Item>
          {b.daily != null && (
            <Form.Item label="Mở trong (phút)">
              <IntInput min={1} max={1440} width={90} value={b.open_mins} onChange={(v) => set((x) => void (x.open_mins = v))} />
            </Form.Item>
          )}
          <Form.Item label="Số người top" tooltip="Bấy nhiêu người gây sát thương nhiều nhất nhận quà top">
            <IntInput min={0} max={255} width={80} value={b.top} onChange={(v) => set((x) => void (x.top = v))} />
          </Form.Item>
          <Form.Item label="Bình Huyết Linh tối đa" tooltip="Mỗi người làm đầy tối đa bấy nhiêu bình mỗi lần boss xuất hiện (mặc Băng Kiếm, mang bình rỗng); 0: tắt">
            <IntInput min={0} max={255} width={80} value={b.vial_max} onChange={(v) => set((x) => void (x.vial_max = v))} />
          </Form.Item>
        </Form>
        <div>
          <Typography.Text strong>Bậc theo cấp và quà tham gia</Typography.Text>
          <div style={{ marginTop: 6 }}>
            <TiersTable tiers={b.tier} onChange={(fn) => set((x) => fn(x.tier))} />
          </div>
        </div>
        <Row gutter={[24, 12]}>
          <Col xs={24} xl={12}>
            <TopPrizes boss={b} set={set} />
          </Col>
          <Col xs={24} xl={12}>
            <Typography.Text strong>Quà người kết liễu (cộng thêm)</Typography.Text>
            <div style={{ marginTop: 6 }}>
              <PrizeEditor title="Quà kết liễu" value={b.killer_reward} onChange={(v) => set((x) => void (x.killer_reward = v))} />
            </div>
          </Col>
        </Row>
        <Hint>Quà gửi vào thư; mỗi vật phẩm chọn Khóa (mặc định) hay Không khóa. Quà tham gia ai đủ sát thương cũng nhận, để Không khóa thì nick phụ nhận rồi bán được. Ô ngẫu nhiên: mỗi người nhận được thêm đúng một món của ô, bốc riêng từng người lúc boss chết (số lượng từ–đến, % ra và khóa đặt cho từng món). Máu mặc định là ước lượng; bậc và quà mặc định đo trên game gốc.</Hint>
      </Space>
    </Card>
  )
}

/** Tab cấu hình Boss thế giới (khoá `world_bosses`): sửa máu, giờ, bậc, quà; không thêm, bớt boss hay đổi spawn. */
export function WorldBossConfig({ cfg, live }: { cfg: ConfigDraft<WorldBossDef[]>; live?: Boss[] }) {
  const rows = cfg.draft ?? []
  const set = (spawn: number) => (fn: (x: WorldBossDef) => void) =>
    mutate(cfg, (d) => {
      const b = d.find((x) => x.spawn === spawn)
      if (b) fn(b)
    })
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Sửa máu, giờ mở, bậc và quà của từng boss rồi bấm Áp dụng: có hiệu lực ngay (máu về máu mới, lần mở tới tính lại theo
        giờ mới). Lúc boss đang mở phiên, server từ chối áp dụng. Không thêm, bớt boss hay đổi spawn ở đây (sửa world.toml).
      </Typography.Paragraph>
      <ConfigBar cfg={cfg} extra={<Typography.Text type="secondary">{rows.length} boss</Typography.Text>} />
      {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
      {rows.map((b) => (
        <BossCard key={b.spawn} b={b} live={live?.find((x) => x.spawn === b.spawn)} set={set(b.spawn)} />
      ))}
      {!rows.length && !cfg.query.isLoading && <Typography.Text type="secondary">world.toml chưa khai [[world_boss]] nào</Typography.Text>}
    </Space>
  )
}
