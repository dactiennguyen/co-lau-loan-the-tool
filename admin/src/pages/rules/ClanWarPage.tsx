import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Col, Form, Row, Select, Space, Switch, Table, Tabs, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { MinuteInput } from '@/components/config/MinuteInput'
import { Hint, IntInput, PrizeFields, fmt } from '@/components/config/fields'
import { CONFIG_KEY, useConfigDraft } from '@/hooks/useConfigDraft'
import { useWorldRefs } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminConfigService } from '@/services/adminConfig.service'
import { FIRST_BY_LABEL, type FirstBy } from '@/lib/firstTurn'
import { keyed, type Keyed } from '@/lib/keyed'
import { DAYS, hhmm, overlaps } from '@/lib/weekTime'
import type { RankPrize, SiegeRules, StreakStep, WarRules, WarTier } from '@/types/rules'
import { PinnedFields, RulesShell } from './parts'

/** Giới hạn kiểm của server (`clan/war/config.rs` `problems`). */
const ZONES_MAX = 20
/** Máu boss là `u32` ở server (`WarRules.boss_hp`). */
const U32_MAX = 4_294_967_295
const RANK_MAX = 100
const POINTS_MAX = 10_000
const PROTECT_MAX_SECS = 600
const HOLD_MAX_SECS = 3_600
const RESPAWN_MAX_SECS = 3_600
const STAY_DAYS_MAX = 60
const SAME_DEVICE_DAYS_MAX = 365
/** `[clan_war] min_turns_for_points` tối đa (`clan::war::config::MIN_TURNS_MAX`). */
const MIN_TURNS_MAX = 100
const LEVEL_MAX = 1000
const STAT_MAX = 1_000_000
const REWARD_ITEMS_MAX = 20
/** Số chỗ tối đa mỗi danh sách (`clan::war::config::SPOTS_MAX`). */
const SPOTS_MAX = 20
/** `join_merit` tối đa (`clan::war::config::JOIN_MERIT_MAX`). */
const JOIN_MERIT_MAX = 1_000
/** Toạ độ là `u16` ở server. */
const COORD_MAX = 65_535

const FIRST_OPTIONS: FirstBy[] = ['challenger', 'agility', 'level', 'coin']

/** Điểm một trận thắng ở chuỗi `streak` (đã tính trận này), như `core::clan::war::score_win` (chưa tính thưởng Chấm Dứt). */
const winPoints = (r: WarRules, streak: number) => {
  const bonus = r.streak_bonus.filter((s) => streak >= s.from).at(-1)?.points ?? 0
  return r.win_points + bonus
}

type Spot = [number, number]

/**
 * Danh sách toạ độ (chân nhân vật / quái) trên bản đồ chiến trường: X, Y từng chỗ, thêm, bớt dòng. `size` (rộng, cao của bản
 * đồ) có thì tô đỏ chỗ nằm ngoài; `min` là số chỗ ít nhất.
 */
function SpotTable({ label, value, onChange, min, size, empty }: { label: string; value: Spot[]; onChange: (v: Spot[]) => void; min: number; size?: { width: number; height: number }; empty: string }) {
  const put = (i: number, at: 0 | 1, v: number) => onChange(value.map((s, j) => (j === i ? (at === 0 ? [v, s[1]] : [s[0], v]) : s)))
  const outside = (s: Spot) => !!size && (s[0] >= size.width || s[1] >= size.height)
  const columns: TableColumnsType<Keyed<{ spot: Spot }>> = [
    { title: '#', key: 'i', width: 40, render: (_, _s, i) => i + 1 },
    {
      title: 'X',
      key: 'x',
      render: (_, s, i) => <IntInput size="small" aria-label={`${label} ${i + 1}: X`} max={COORD_MAX} width={100} status={outside(s.spot) ? 'error' : undefined} value={s.spot[0]} onChange={(v) => put(i, 0, v)} />,
    },
    {
      title: 'Y',
      key: 'y',
      render: (_, s, i) => <IntInput size="small" aria-label={`${label} ${i + 1}: Y`} max={COORD_MAX} width={100} status={outside(s.spot) ? 'error' : undefined} value={s.spot[1]} onChange={(v) => put(i, 1, v)} />,
    },
    {
      key: 'del',
      width: 48,
      render: (_, _s, i) => (
        <Button size="small" type="text" danger aria-label={`Xoá ${label} ${i + 1}`} icon={<DeleteOutlined />} disabled={value.length <= min} onClick={() => onChange(value.filter((_, j) => j !== i))} />
      ),
    },
  ]
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      <Table<Keyed<{ spot: Spot }>> rowKey="_key" size="small" pagination={false} dataSource={keyed(value.map((spot) => ({ spot })))} columns={columns} locale={{ emptyText: empty }} />
      {value.some(outside) && size && (
        <Typography.Text type="danger">
          Có chỗ nằm ngoài bản đồ ({size.width} × {size.height}).
        </Typography.Text>
      )}
      <Button size="small" icon={<PlusOutlined />} disabled={value.length >= SPOTS_MAX} onClick={() => onChange([...value, value.at(-1) ?? ([0, 0] as Spot)])}>
        Thêm chỗ
      </Button>
    </Space>
  )
}

/** Bậc sức boss: cấp từ, tấn công, P.Thủ; thêm, bớt dòng. */
function TierTable({ r, set }: { r: WarRules; set: (fn: (d: WarRules) => void) => void }) {
  const columns: TableColumnsType<Keyed<WarTier>> = [
    {
      title: 'Người chơi từ cấp',
      key: 'level',
      render: (_, t, i) => <IntInput size="small" aria-label={`Bậc ${i + 1} từ cấp`} min={1} max={LEVEL_MAX} width={90} value={t.min_level} onChange={(v) => set((d) => void (d.boss_tiers[i].min_level = v))} />,
    },
    {
      title: 'Tấn công',
      key: 'attack',
      render: (_, t, i) => <IntInput size="small" aria-label={`Bậc ${i + 1} tấn công`} max={STAT_MAX} width={110} value={t.attack} onChange={(v) => set((d) => void (d.boss_tiers[i].attack = v))} />,
    },
    {
      title: 'P.Thủ',
      key: 'defense',
      render: (_, t, i) => <IntInput size="small" aria-label={`Bậc ${i + 1} P.Thủ`} max={STAT_MAX} width={110} value={t.defense} onChange={(v) => set((d) => void (d.boss_tiers[i].defense = v))} />,
    },
    {
      key: 'del',
      width: 48,
      render: (_, _t, i) => (
        <Button size="small" type="text" danger aria-label={`Xoá bậc ${i + 1}`} icon={<DeleteOutlined />} disabled={r.boss_tiers.length <= 1} onClick={() => set((d) => void d.boss_tiers.splice(i, 1))} />
      ),
    },
  ]
  const bad = r.boss_tiers.some((t, i) => i > 0 && t.min_level <= r.boss_tiers[i - 1].min_level)
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      <Table<Keyed<WarTier>> rowKey="_key" size="small" pagination={false} dataSource={keyed(r.boss_tiers)} columns={columns} />
      {bad && <Hint danger>“Từ cấp” phải tăng dần, không trùng</Hint>}
      <Button
        size="small"
        icon={<PlusOutlined />}
        onClick={() =>
          set((d) => {
            const last = d.boss_tiers.at(-1)
            d.boss_tiers.push({ min_level: (last?.min_level ?? 0) + 50, attack: last?.attack ?? 100, defense: last?.defense ?? 100 })
          })
        }
      >
        Thêm bậc
      </Button>
    </Space>
  )
}

/** Bậc Liên Trảm: từ trận thắng liên tiếp thứ mấy, cộng thêm bao nhiêu. */
function StreakTable({ r, set }: { r: WarRules; set: (fn: (d: WarRules) => void) => void }) {
  const columns: TableColumnsType<Keyed<StreakStep>> = [
    {
      title: 'Từ trận thắng liên tiếp thứ',
      key: 'from',
      render: (_, s, i) => <IntInput size="small" aria-label={`Liên Trảm bậc ${i + 1} từ`} min={2} max={1000} width={90} value={s.from} onChange={(v) => set((d) => void (d.streak_bonus[i].from = v))} />,
    },
    {
      title: 'Cộng thêm',
      key: 'points',
      render: (_, s, i) => <IntInput size="small" aria-label={`Liên Trảm bậc ${i + 1} điểm`} max={POINTS_MAX} width={100} suffix="điểm" value={s.points} onChange={(v) => set((d) => void (d.streak_bonus[i].points = v))} />,
    },
    {
      title: 'Một trận',
      key: 'total',
      render: (_, s) => <span className="num">{fmt(r.win_points + s.points)} điểm</span>,
    },
    {
      key: 'del',
      width: 48,
      render: (_, _s, i) => <Button size="small" type="text" danger aria-label={`Xoá Liên Trảm bậc ${i + 1}`} icon={<DeleteOutlined />} onClick={() => set((d) => void d.streak_bonus.splice(i, 1))} />,
    },
  ]
  const bad = r.streak_bonus.some((s, i) => i > 0 && s.from <= r.streak_bonus[i - 1].from)
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      <Table<Keyed<StreakStep>> rowKey="_key" size="small" pagination={false} dataSource={keyed(r.streak_bonus)} columns={columns} locale={{ emptyText: 'Không có Liên Trảm' }} />
      {bad && <Hint danger>“Từ trận thứ” phải tăng dần, không trùng</Hint>}
      <Button
        size="small"
        icon={<PlusOutlined />}
        onClick={() =>
          set((d) => {
            const last = d.streak_bonus.at(-1)
            d.streak_bonus.push({ from: (last?.from ?? 4) + 1, points: (last?.points ?? 0) + 2 })
          })
        }
      >
        Thêm bậc
      </Button>
    </Space>
  )
}

/** Quà theo hạng một bảng: mỗi dòng hạng từ…tới, mỗi thành viên đủ điều kiện một thư. */
function PrizeTable({ value, onChange, board }: { value: RankPrize[]; onChange: (v: RankPrize[]) => void; board: string }) {
  const set = (i: number, p: RankPrize) => onChange(value.map((x, j) => (j === i ? p : x)))
  const covered = (rank: number) => value.filter((p) => rank >= p.from && rank <= p.to).length
  const overlap = Array.from({ length: RANK_MAX }, (_, i) => i + 1).some((rank) => covered(rank) > 1)
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      {value.length === 0 && <Hint>Chưa có quà: hạng nào của bảng {board} cũng không có thư.</Hint>}
      {value.map((p, i) => (
        <Card
          key={i}
          size="small"
          type="inner"
          title={
            <Space wrap>
              <span>Hạng</span>
              <IntInput size="small" aria-label={`${board} dòng ${i + 1} từ hạng`} min={1} max={RANK_MAX} width={70} value={p.from} onChange={(v) => set(i, { ...p, from: v })} />
              <span>tới</span>
              <IntInput size="small" aria-label={`${board} dòng ${i + 1} tới hạng`} min={1} max={RANK_MAX} width={70} value={p.to} status={p.to < p.from ? 'error' : undefined} onChange={(v) => set(i, { ...p, to: v })} />
            </Space>
          }
          extra={<Button size="small" type="text" danger aria-label={`Xoá quà ${board} dòng ${i + 1}`} icon={<DeleteOutlined />} onClick={() => onChange(value.filter((_, j) => j !== i))} />}
        >
          <PrizeFields value={p} withXu itemsMax={REWARD_ITEMS_MAX} onChange={(v) => set(i, v)} />
        </Card>
      ))}
      {overlap && <Hint danger>Có hạng nằm trong hai dòng: mỗi hạng chỉ một dòng quà</Hint>}
      <Button
        size="small"
        icon={<PlusOutlined />}
        onClick={() => {
          const next = Math.min(RANK_MAX, (value.at(-1)?.to ?? 0) + 1)
          onChange([...value, { from: next, to: next, xu: 0, xu_khoa: 0, items: [] }])
        }}
      >
        Thêm hạng
      </Button>
    </Space>
  )
}

/**
 * Tranh Bá Sứ Quân (khoá `clan_war`, `[clan_war]` của world.toml): lịch, khu, Đại Thú Vương, điểm Tàn Sát, quà theo hạng.
 * Trùng giờ với 12 châu (`clan_siege`) chỉ cảnh báo, vẫn lưu được.
 */
export function ClanWarPage() {
  const cfg = useConfigDraft<WarRules>('clan_war')
  const siege = useQuery({ queryKey: [CONFIG_KEY, 'clan_siege'], queryFn: () => AdminConfigService.get<SiegeRules>('clan_siege') })
  const { maps, mapName, npcName } = useWorldRefs()
  const set = (fn: (d: WarRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Tranh Bá Sứ Quân mỗi tuần: nửa đầu các sứ quân săn Đại Thú Vương tích sát thương, nửa sau Tàn Sát (khiêu chiến người khác sứ
          quân). Hết giờ server chốt hai bảng xếp hạng sứ quân và gửi thư quà theo hạng. Lưu xong server theo số mới ở vòng kiểm sau, không
          cần khởi động lại: giờ cho tuần đang chạy, điểm cho trận sau, quà cho lần chốt sau. Điểm, sát thương đã có giữ nguyên. Theo dõi
          buổi đang chạy và kết quả các tuần ở tab Tranh Bá: trực tiếp.
        </>
      }
    >
      {(r) => {
        const timeBad = !(r.open_minute <= r.start_minute && r.start_minute < r.switch_minute && r.switch_minute < r.end_minute)
        const entryBad = r.entry_end_minute < r.open_minute || r.entry_end_minute > r.end_minute
        const zoneBad = r.clan_zone_max > r.zone_max
        const s = siege.data?.value
        const field = maps.find((m) => m.id === r.map)
        const clash = s && s.chau.length > 0 && overlaps(r.day, r.open_minute, r.end_minute, s.siege_day, s.start_minute, s.end_minute)
        const spotBad = !!field && [...r.spots, ...r.boss_spots].some(([x, y]) => x >= field.width || y >= field.height)
        // Mỗi nhóm số một tab; tab có ô đang sai (giờ, khu, chỗ ngoài bản đồ) có dấu ! ở tên.
        const tabs = [
          {
            key: 'schedule',
            label: `Lịch & khu${timeBad || entryBad || zoneBad ? ' !' : ''}`,
            children: (
              <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                <Card size="small" title="Lịch (giờ Việt Nam)" extra={<Switch aria-label="Bật Tranh Bá" checked={r.enabled} checkedChildren="Bật" unCheckedChildren="Tắt" onChange={(v) => set((d) => void (d.enabled = v))} />}>
                  <Form layout="vertical">
                    <Form.Item label="Ngày">
                      <Select aria-label="Ngày Tranh Bá" style={{ width: 130 }} value={r.day} options={DAYS.map((label, i) => ({ label, value: i }))} onChange={(v) => set((d) => void (d.day = v))} />
                    </Form.Item>
                    <Space size={24} wrap align="start" style={{ display: 'flex' }}>
                      <Form.Item label="Mở cửa" tooltip="Từ giờ này vào được bản đồ, chưa có boss">
                        <MinuteInput label="Giờ mở cửa" value={r.open_minute} onChange={(v) => set((d) => void (d.open_minute = v))} />
                      </Form.Item>
                      <Form.Item label="Boss ra">
                        <MinuteInput label="Giờ boss ra" value={r.start_minute} onChange={(v) => set((d) => void (d.start_minute = v))} />
                      </Form.Item>
                      <Form.Item label="Tàn Sát">
                        <MinuteInput label="Giờ Tàn Sát" value={r.switch_minute} onChange={(v) => set((d) => void (d.switch_minute = v))} />
                      </Form.Item>
                      <Form.Item label="Kết thúc">
                        <MinuteInput label="Giờ kết thúc" value={r.end_minute} onChange={(v) => set((d) => void (d.end_minute = v))} />
                      </Form.Item>
                      <Form.Item label="Hết giờ vào" validateStatus={entryBad ? 'error' : undefined} help={entryBad ? 'Từ giờ mở cửa tới giờ kết thúc' : undefined}>
                        <MinuteInput label="Giờ hết vào" value={r.entry_end_minute} onChange={(v) => set((d) => void (d.entry_end_minute = v))} />
                      </Form.Item>
                    </Space>
                    {timeBad && <Hint danger>Cần mở cửa ≤ boss ra &lt; Tàn Sát &lt; kết thúc</Hint>}
                  </Form>
                </Card>
                <Card size="small" title="Khu và người vào">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Số khu">
                      <IntInput min={1} max={ZONES_MAX} width={90} value={r.zones} onChange={(v) => set((d) => void (d.zones = v))} />
                    </Form.Item>
                    <Form.Item label="Người tối đa mỗi khu">
                      <IntInput min={1} max={255} width={90} value={r.zone_max} onChange={(v) => set((d) => void (d.zone_max = v))} />
                    </Form.Item>
                    <Form.Item label="Mỗi sứ quân tối đa mỗi khu" validateStatus={zoneBad ? 'error' : undefined} help={zoneBad ? 'Không quá người tối đa mỗi khu' : undefined}>
                      <IntInput min={1} max={255} width={90} value={r.clan_zone_max} onChange={(v) => set((d) => void (d.clan_zone_max = v))} />
                    </Form.Item>
                    <Form.Item label="Cấp tối thiểu">
                      <IntInput min={1} max={LEVEL_MAX} width={90} value={r.min_level} onChange={(v) => set((d) => void (d.min_level = v))} />
                    </Form.Item>
                    <Form.Item label="Giữ chỗ khi rời / rớt mạng" tooltip="Vào lại trong thời gian này thì về khu cũ">
                      <IntInput max={HOLD_MAX_SECS} width={110} suffix="giây" value={r.hold_secs} onChange={(v) => set((d) => void (d.hold_secs = v))} />
                    </Form.Item>
                  </Form>
                </Card>
              </Space>
            ),
          },
          {
            key: 'spots',
            label: `Chỗ đứng (${r.spots.length + r.boss_spots.length})${spotBad ? ' !' : ''}`,
            children: (
              <Card size="small" title={`Chỗ đứng ở ${mapName(r.map)}${field ? ` (${field.width} × ${field.height})` : ''}`}>
                <Row gutter={[24, 16]}>
                  <Col xs={24} xl={12}>
                    <div>
                      <Typography.Text strong>Chỗ xuất phát</Typography.Text>
                    </div>
                    <div style={{ marginBottom: 6 }}>
                      <Hint>Vào chiến trường hay thua trận thì về một chỗ bốc ngẫu nhiên. Cần ít nhất 1 chỗ.</Hint>
                    </div>
                    <SpotTable label="Chỗ xuất phát" value={r.spots} onChange={(v) => set((d) => void (d.spots = v))} min={1} size={field} empty="Chưa có chỗ nào" />
                  </Col>
                  <Col xs={24} xl={12}>
                    <div>
                      <Typography.Text strong>Chỗ Đại Thú Vương đứng</Typography.Text>
                    </div>
                    <div style={{ marginBottom: 6 }}>
                      <Hint>Mỗi lần ra bốc một chỗ. Để trống thì boss đứng ở chỗ của spawn.</Hint>
                    </div>
                    <SpotTable label="Chỗ boss" value={r.boss_spots} onChange={(v) => set((d) => void (d.boss_spots = v))} min={0} size={field} empty="Trống: đứng ở chỗ của spawn" />
                  </Col>
                </Row>
                <div style={{ marginTop: 8 }}>
                  <Hint>Toạ độ là chân nhân vật / quái, tính theo đơn vị bản đồ (X từ trái, Y từ trên xuống); đặt trên mặt nền đứng được.</Hint>
                </div>
              </Card>
            ),
          },
          {
            key: 'boss',
            label: 'Đại Thú Vương',
            children: (
              <Card size="small" title="Đại Thú Vương">
                <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                  <Form.Item label="Máu chung mỗi khu">
                    <IntInput min={1} max={U32_MAX} width={150} value={r.boss_hp} onChange={(v) => set((d) => void (d.boss_hp = v))} />
                  </Form.Item>
                  <Form.Item label="Chết thì ra con mới sau">
                    <IntInput min={1} max={RESPAWN_MAX_SECS} width={110} suffix="giây" value={r.boss_respawn_secs} onChange={(v) => set((d) => void (d.boss_respawn_secs = v))} />
                  </Form.Item>
                </Form>
                <Typography.Text strong>Sức boss theo cấp người đánh</Typography.Text>
                <div style={{ marginTop: 6 }}>
                  <TierTable r={r} set={set} />
                </div>
                <div style={{ marginTop: 8 }}>
                  <Hint>Boss không rơi đồ, không EXP; sát thương mỗi nhát cộng vào bảng Sát Thương Boss của sứ quân.</Hint>
                </div>
              </Card>
            ),
          },
          {
            key: 'slaughter',
            label: 'Tàn Sát',
            children: (
              <Card size="small" title="Tàn Sát">
                <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                  <Form.Item label="Điểm mỗi trận thắng">
                    <IntInput min={1} max={POINTS_MAX} width={100} value={r.win_points} onChange={(v) => set((d) => void (d.win_points = v))} />
                  </Form.Item>
                  <Form.Item label="Chấm Dứt Liên Trảm: chuỗi từ">
                    <IntInput min={1} max={1000} width={100} suffix="trận" value={r.end_streak_min} onChange={(v) => set((d) => void (d.end_streak_min = v))} />
                  </Form.Item>
                  <Form.Item label="Chấm Dứt Liên Trảm: cộng">
                    <IntInput max={POINTS_MAX} width={100} suffix="điểm" value={r.end_streak_points} onChange={(v) => set((d) => void (d.end_streak_points = v))} />
                  </Form.Item>
                  <Form.Item label="Người thua được bảo vệ">
                    <IntInput max={PROTECT_MAX_SECS} width={110} suffix="giây" value={r.protect_secs} onChange={(v) => set((d) => void (d.protect_secs = v))} />
                  </Form.Item>
                  <Form.Item label="Thắng cùng một người tính điểm tối đa" tooltip="Trận sau đó vẫn đánh, không cộng điểm">
                    <IntInput min={1} max={1000} width={100} suffix="trận" value={r.same_foe_max} onChange={(v) => set((d) => void (d.same_foe_max = v))} />
                  </Form.Item>
                  <Form.Item
                    label="Số lượt tối thiểu để tính điểm (chạy trốn / treo máy sớm không tính)"
                    tooltip="Người thua bỏ chạy, rớt mạng hay treo máy tới lỡ đủ lượt trước khi hai bên cùng đi đủ ngần này lượt: người thắng không điểm, không lên chuỗi; người thua vẫn thua, mất chuỗi và không được bảo vệ (bị khiêu chiến lại ngay được). Bị hạ trên bàn cờ thì luôn tính. 0 = trận nào cũng tính"
                  >
                    <IntInput max={MIN_TURNS_MAX} width={100} suffix="lượt" value={r.min_turns_for_points} onChange={(v) => set((d) => void (d.min_turns_for_points = v))} />
                  </Form.Item>
                  <Form.Item label="Báo kênh chiến trường mỗi" tooltip="Báo Liên Trảm khi chuỗi chia hết cho số này; 0 = không báo">
                    <IntInput max={1000} width={100} suffix="trận" value={r.announce_every} onChange={(v) => set((d) => void (d.announce_every = v))} />
                  </Form.Item>
                  <Form.Item label="Ai đi trước">
                    <Select<FirstBy> aria-label="Ai đi trước" style={{ width: '100%', maxWidth: 240 }} popupMatchSelectWidth={false} value={r.first} options={FIRST_OPTIONS.map((v) => ({ value: v, label: FIRST_BY_LABEL[v] }))} onChange={(v) => set((d) => void (d.first = v))} />
                  </Form.Item>
                  <Form.Item label="Hai người cùng máy vẫn tính điểm">
                    <Switch aria-label="Cùng máy tính điểm" checked={r.same_device_points} onChange={(v) => set((d) => void (d.same_device_points = v))} />
                  </Form.Item>
                  <Form.Item label="Cùng máy: xét lịch sử máy trong" extra="Đọc lúc vào chiến trường">
                    <IntInput min={1} max={SAME_DEVICE_DAYS_MAX} width={100} suffix="ngày" disabled={r.same_device_points} value={r.same_device_days} onChange={(v) => set((d) => void (d.same_device_days = v))} />
                  </Form.Item>
                </Form>
                <Typography.Text strong>Liên Trảm (thưởng thêm theo chuỗi thắng liên tiếp)</Typography.Text>
                <div style={{ marginTop: 6 }}>
                  <StreakTable r={r} set={set} />
                </div>
              </Card>
            ),
          },
          {
            key: 'prizes',
            label: `Quà theo hạng (${r.boss_prizes.length + r.pk_prizes.length})`,
            children: (
              <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                <Card size="small" title="Điều kiện nhận quà">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Vào sứ quân trước giờ kết thúc ít nhất">
                      <IntInput max={STAY_DAYS_MAX} width={100} suffix="ngày" value={r.stay_days} onChange={(v) => set((d) => void (d.stay_days = v))} />
                    </Form.Item>
                    <Form.Item label="Quân công tuần đó ít nhất" tooltip="Cống hiến hoạt động trong sứ quân; 0 = không cần">
                      <IntInput max={1_000_000} width={100} value={r.min_merit} onChange={(v) => set((d) => void (d.min_merit = v))} />
                    </Form.Item>
                    <Form.Item label="Quân công khi tham gia buổi" tooltip="Người đánh Đại Thú Vương (có sát thương) hay đánh xong một trận Tàn Sát được cộng ngần này quân công, mỗi tuần một lần; nhờ đó người chỉ đánh Tranh Bá cũng đủ điều kiện quà. 0 = không cộng">
                      <IntInput max={JOIN_MERIT_MAX} width={100} value={r.join_merit} onChange={(v) => set((d) => void (d.join_merit = v))} />
                    </Form.Item>
                  </Form>
                </Card>
                <Row gutter={[16, 16]}>
                  <Col xs={24} xl={12}>
                    <Card size="small" title="Quà bảng Sát Thương Boss">
                      <PrizeTable board="Sát Thương Boss" value={r.boss_prizes} onChange={(v) => set((d) => void (d.boss_prizes = v))} />
                    </Card>
                  </Col>
                  <Col xs={24} xl={12}>
                    <Card size="small" title="Quà bảng Chiến PK">
                      <PrizeTable board="Chiến PK" value={r.pk_prizes} onChange={(v) => set((d) => void (d.pk_prizes = v))} />
                    </Card>
                  </Col>
                </Row>
              </Space>
            ),
          },
          {
            key: 'server',
            label: 'Server & phần khoá',
            children: (
              <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                <Card size="small" title="Server">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Kiểm giờ mỗi" tooltip="Thông báo, đổi giai đoạn, chốt, đưa người về">
                      <IntInput min={1} max={60} width={100} suffix="giây" value={r.check_secs} onChange={(v) => set((d) => void (d.check_secs = v))} />
                    </Form.Item>
                    <Form.Item label="Ghi sát thương mỗi">
                      <IntInput min={1} max={300} width={100} suffix="giây" value={r.flush_secs} onChange={(v) => set((d) => void (d.flush_secs = v))} />
                    </Form.Item>
                    <Form.Item label="Chờ trận dở tối đa" tooltip="Hết giờ mà còn trận Tàn Sát: chờ tối đa bấy nhiêu rồi chốt">
                      <IntInput max={3_600} width={100} suffix="giây" value={r.settle_grace_secs} onChange={(v) => set((d) => void (d.settle_grace_secs = v))} />
                    </Form.Item>
                  </Form>
                </Card>
                <PinnedFields
                  rows={[
                    { label: 'Bản đồ chiến trường', value: `${mapName(r.map)} (M${r.map})`, why: 'client cần bản đồ này; chỗ xuất phát, chỗ boss theo bản đồ' },
                    { label: 'NPC vào, rời', value: `${npcName(r.enter_npc)} “${r.enter_label}”, ${npcName(r.leave_npc)} “${r.leave_label}”`, why: 'server so dòng người chơi chọn với chữ này' },
                    { label: 'Chỗ về', value: `${mapName(r.leave_map)} (${r.leave_x}, ${r.leave_y})`, why: 'phải nằm trong bản đồ' },
                    { label: 'Đại Thú Vương', value: `spawn ${r.boss_spawn}`, why: 'mã spawn ở world.toml, hình của client' },
                  ]}
                />
              </Space>
            ),
          },
        ]
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              {!r.enabled && <b>Đang tắt: NPC báo “Tranh Bá Sứ Quân chưa mở”, boss không ra. Buổi đã có điểm trước khi tắt thì tới giờ kết thúc vẫn chốt và gửi thư quà; muốn không gửi thì xoá bảng quà. </b>}
              {DAYS[r.day]} {hhmm(r.open_minute)} mở cửa (gặp {npcName(r.enter_npc)} ở {mapName(1)}), {hhmm(r.start_minute)}–
              {hhmm(r.switch_minute)} săn Đại Thú Vương ({fmt(r.boss_hp)} máu chung mỗi khu, chết thì {r.boss_respawn_secs} giây sau ra con
              mới), {hhmm(r.switch_minute)}–{hhmm(r.end_minute)} Tàn Sát; vào được tới {hhmm(r.entry_end_minute)}. {r.zones} khu, tối đa{' '}
              {r.zone_max} người/khu, mỗi sứ quân tối đa {r.clan_zone_max} người/khu. Thắng +{r.win_points} điểm, chuỗi thắng liên tiếp cộng
              thêm theo bảng Liên Trảm (ví dụ thắng liên tiếp 10 trận: {winPoints(r, 10)} điểm/trận); hạ người đang chuỗi từ{' '}
              {r.end_streak_min} +{r.end_streak_points}. Người thua được bảo vệ {r.protect_secs} giây; thắng cùng một người quá{' '}
              {r.same_foe_max} trận không tính điểm{r.same_device_points ? '' : ', hai người cùng máy không tính điểm'}
              {r.min_turns_for_points > 0 ? `, đối thủ bỏ chạy / treo máy trước ${r.min_turns_for_points} lượt không tính điểm (người bỏ sớm không được bảo vệ)` : ''}. Quà theo hạng gửi
              thư cho thành viên vào sứ quân từ {r.stay_days} ngày trước giờ kết thúc và có ít nhất {r.min_merit} quân công tuần đó
              {r.join_merit > 0 ? ` (tham gia buổi được +${r.join_merit} quân công, mỗi tuần một lần)` : ''}.
            </Explain>
            {clash && (
              <Alert
                type="warning"
                showIcon
                title="Trùng giờ với Công thành 12 châu"
                description={`12 châu ${DAYS[s.siege_day]} ${hhmm(s.start_minute)}–${hhmm(s.end_minute)} chồng lên Tranh Bá ${DAYS[r.day]} ${hhmm(r.open_minute)}–${hhmm(r.end_minute)}. Vẫn lưu được; người đang ở khu Công thành không vào Tranh Bá được.`}
              />
            )}
            <Tabs items={tabs} />
          </Space>
        )
      }}
    </RulesShell>
  )
}
