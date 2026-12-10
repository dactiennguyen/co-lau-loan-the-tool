import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Card, Checkbox, Col, Descriptions, Form, Input, Row, Select, Space, Table, Typography, type TableColumnsType } from 'antd'
import { LockOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { ItemQtyList } from '@/components/config/ItemQtyList'
import { Hint, IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft, type ConfigDraft } from '@/hooks/useConfigDraft'
import { useWorldRefs } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import { keyed, type Keyed } from '@/lib/keyed'
import type { ChauDef, SiegeRules } from '@/types/rules'
import { BRAND } from '@/theme'
import { DecimalInput, PinnedFields, RulesShell, num } from './parts'

/** Giới hạn kiểm của server (`clan/siege.rs` `problems`). */
const POINTS_MAX = 10_000
const PERCENT_MAX = 100
const TURNS_MAX = 10
const BASE_LEVEL_MAX = 1000
const STAY_DAYS_MAX = 60
const POW_MAX = 3
const REWARD_ITEMS_MAX = 20
const DAY_MINUTES = 24 * 60

/** 0 = thứ Hai … 6 = Chủ nhật (như server). */
const DAYS = ['Thứ Hai', 'Thứ Ba', 'Thứ Tư', 'Thứ Năm', 'Thứ Sáu', 'Thứ Bảy', 'Chủ nhật']

const hhmm = (m: number) => `${String(Math.floor(m / 60)).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`
/** "19:00" → 1140; sai dạng → null. Cho cả 24:00 (hết ngày). */
const parseHhmm = (s: string) => {
  const r = /^(\d{1,2}):([0-5]\d)$/.exec(s.trim())
  if (!r) return null
  const m = Number(r[1]) * 60 + Number(r[2])
  return m <= DAY_MINUTES ? m : null
}

/** Ô giờ HH:MM, lưu số phút trong ngày; gõ dở (sai dạng) thì giữ số cũ và tô đỏ. */
function MinuteInput({ value, onChange, label }: { value: number; onChange: (v: number) => void; label: string }) {
  const [text, setText] = useState(hhmm(value))
  const [shown, setShown] = useState(value)
  if (shown !== value) {
    // Số đổi từ ngoài (Hoàn tác, tải lại): hiện lại theo số.
    setShown(value)
    setText(hhmm(value))
  }
  const bad = parseHhmm(text) == null
  return (
    <Input
      aria-label={label}
      className="num"
      value={text}
      maxLength={5}
      status={bad ? 'error' : undefined}
      style={{ width: 90, fontSize: 16 }}
      onChange={(e) => {
        setText(e.target.value)
        const m = parseHhmm(e.target.value)
        if (m != null) {
          setShown(m)
          onChange(m)
        }
      }}
    />
  )
}

function ChauTable({ cfg, r }: { cfg: ConfigDraft<SiegeRules>; r: SiegeRules }) {
  const { mapName, npcName } = useWorldRefs()
  const set = (i: number, fn: (c: ChauDef) => void) => mutate(cfg, (d) => fn(d.chau[i]))
  const scale = (lv: number, p: number) => (lv / Math.max(1, r.base_level)) ** p
  const lock = <LockOutlined style={{ color: BRAND.textMuted, marginInlineEnd: 4 }} />
  const columns: TableColumnsType<Keyed<ChauDef>> = [
    {
      title: <span>{lock}Châu</span>,
      key: 'name',
      fixed: 'left',
      width: 150,
      render: (_, c) => (
        <Space orientation="vertical" size={0}>
          <Typography.Text strong>{c.name}</Typography.Text>
          <Hint>châu {c.id}</Hint>
        </Space>
      ),
    },
    {
      title: <span>{lock}Bản đồ, NPC châu</span>,
      key: 'where',
      render: (_, c) => (
        <Space orientation="vertical" size={0}>
          <span>
            {mapName(c.map)} <Hint>M{c.map}</Hint>
          </span>
          <Hint>
            {npcName(c.npc)} · #{c.npc}
          </Hint>
        </Space>
      ),
    },
    {
      title: 'Cấp map',
      key: 'level',
      render: (_, c, i) => <IntInput size="small" aria-label={`Cấp ${c.name}`} min={1} max={BASE_LEVEL_MAX} width={80} value={c.level} onChange={(v) => set(i, (x) => void (x.level = v))} />,
    },
    {
      title: 'Thuế mỗi tuần',
      key: 'tax',
      render: (_, c) => (
        <Space orientation="vertical" size={0}>
          <span className="num" style={{ fontSize: 15, fontWeight: 600 }}>
            {fmt(Math.min(XU_MAX, r.tax_xu + r.tax_xu_per_level * c.level))}
          </span>
          <Hint>quân lương, +{fmt(r.tax_prestige)} Thanh thế</Hint>
        </Space>
      ),
    },
    {
      title: 'Sức quái (× chỉ số khai)',
      key: 'power',
      render: (_, c) => (
        <Space orientation="vertical" size={0} className="num">
          <span>sinh lực ×{num(scale(c.level, r.hp_pow))}</span>
          <span>tấn công ×{num(scale(c.level, r.attack_pow))}</span>
          <span>phòng thủ ×{num(scale(c.level, r.defense_pow))}</span>
        </Space>
      ),
    },
    {
      title: '+ Xu khóa nhặt',
      key: 'xu',
      render: (_, c, i) => (
        <IntInput size="small" aria-label={`Xu khóa ${c.name}`} max={PERCENT_MAX} width={84} prefix="+" suffix="%" value={c.xu_khoa_percent} onChange={(v) => set(i, (x) => void (x.xu_khoa_percent = v))} />
      ),
    },
    {
      title: 'Tỉ lệ dòng Đá',
      key: 'stone',
      render: (_, c, i) => (
        <Space orientation="vertical" size={0}>
          <IntInput size="small" aria-label={`Đá ${c.name}`} max={PERCENT_MAX} width={84} suffix="%" value={c.stone_percent} onChange={(v) => set(i, (x) => void (x.stone_percent = v))} />
          {c.stone_percent === 0 && <Hint>0: như thường (20%)</Hint>}
        </Space>
      ),
    },
    {
      title: '+ Tiễu phỉ',
      key: 'raid',
      render: (_, c, i) => (
        <IntInput size="small" aria-label={`Lượt Tiễu phỉ ${c.name}`} max={TURNS_MAX} width={96} prefix="+" suffix="lượt" value={c.raid_turns} onChange={(v) => set(i, (x) => void (x.raid_turns = v))} />
      ),
    },
    {
      title: '+ Phỉ tướng',
      key: 'warlord',
      render: (_, c, i) => (
        <IntInput size="small" aria-label={`Lượt Phỉ tướng ${c.name}`} max={TURNS_MAX} width={96} prefix="+" suffix="lượt" value={c.warlord_turns} onChange={(v) => set(i, (x) => void (x.warlord_turns = v))} />
      ),
    },
  ]
  return <Table<Keyed<ChauDef>> rowKey="_key" size="small" pagination={false} dataSource={keyed(r.chau)} columns={columns} scroll={{ x: 'max-content' }} />
}

/** Tranh hùng 12 châu (khoá `clan_siege`, `[clan_siege]` của world.toml): lịch, điểm, sức quái thủ thành, thuế, quyền lợi từng châu. */
export function ClanSiegePage() {
  const cfg = useConfigDraft<SiegeRules>('clan_siege')
  const { mobs } = useWorldRefs()
  /** Tên quái kèm mã; chưa đọc được bảng quái thì chỉ mã. */
  const mobName = (id: number) => {
    const m = mobs.find((x) => x.id === id)
    return m ? `${m.name} #${id}` : `quái #${id}`
  }
  const set = (fn: (d: SiegeRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Công thành 12 châu của sứ quân: đánh quái thủ thành (Lính, Tướng) ở khu riêng của từng sứ quân, không đánh nhau. Server tính hết
          (lịch, điểm, chốt, thuế, quà); client vẽ số trong gói của server nên không cần bản mới. Lưu xong server theo số mới ở vòng kiểm
          sau (không cần khởi động lại): lịch, giờ cho tuần đang chạy; điểm, sức quái, EXP cho trận sau; thuế, quà Chủ soái, quân công
          cho lần chốt, lần trả sau. Châu đang giữ và điểm đã có giữ nguyên.
        </>
      }
    >
      {(r) => {
        const daysBad = r.declare_days.length === 0 || r.declare_days.some((d) => d >= r.siege_day)
        const timeBad = r.start_minute >= r.end_minute
        const declare = r.declare_days.map((d) => DAYS[d]).join(', ') || 'không ngày nào'
        const enabled = r.chau.length > 0 && r.soldier !== 0
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              {!enabled && <b>Đang tắt (không có châu hay không có quái thủ thành): NPC châu báo “chưa mở”. </b>}
              {declare}: Chủ soái khởi binh một trong {r.chau.length} châu. {DAYS[r.siege_day]} {hhmm(r.start_minute)}–{hhmm(r.end_minute)}{' '}
              mỗi sứ quân đã khởi binh vào khu riêng ở bản đồ châu đó, thắng Lính +{r.soldier_points} điểm, thắng Tướng +{r.general_points}{' '}
              điểm (quái mang cấp map của châu). {hhmm(r.end_minute)} chốt: sứ quân nhiều điểm nhất (ít nhất {r.min_points}; bằng điểm thì ai
              đạt trước) giữ châu một tuần, mỗi người có điểm +{r.win_merit} quân công; không ai đủ điểm thì chủ cũ giữ. Mỗi tuần giữ châu:
              quỹ nhận {fmt(r.tax_xu)} + {fmt(r.tax_xu_per_level)} × cấp map quân lương và +{fmt(r.tax_prestige)} Thanh thế, Chủ soái nhận
              thư quà. Thành viên ở sứ quân từ {r.stay_days} ngày (vào trước giờ chốt) có quyền lợi của châu: Xu khóa cộng các châu, tỉ lệ
              Đá lấy châu cao nhất, lượt Tiễu phỉ / Phỉ tướng thêm mỗi tuần.
            </Explain>
            <Row gutter={[16, 16]}>
              <Col xs={24} xl={12}>
                <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                  <Card size="small" title="Lịch (giờ Việt Nam)">
                    <Form layout="vertical">
                      <Form.Item
                        label="Ngày khởi binh"
                        validateStatus={daysBad ? 'error' : undefined}
                        help={daysBad ? `Chọn ít nhất một ngày, mọi ngày phải trước ngày Công thành (${DAYS[r.siege_day]})` : undefined}
                      >
                        <Checkbox.Group
                          value={r.declare_days}
                          options={DAYS.map((label, i) => ({ label, value: i, disabled: i >= r.siege_day && !r.declare_days.includes(i) }))}
                          onChange={(v) => set((d) => void (d.declare_days = [...(v as number[])].sort((x, y) => x - y)))}
                        />
                      </Form.Item>
                      <Space size={24} wrap align="start" style={{ display: 'flex' }}>
                        <Form.Item label="Ngày Công thành">
                          <Select
                            aria-label="Ngày Công thành"
                            style={{ width: 130 }}
                            value={r.siege_day}
                            options={DAYS.map((label, i) => ({ label, value: i }))}
                            onChange={(v) => set((d) => void (d.siege_day = v))}
                          />
                        </Form.Item>
                        <Form.Item label="Bắt đầu" extra={`phút ${r.start_minute}`}>
                          <MinuteInput label="Giờ bắt đầu" value={r.start_minute} onChange={(v) => set((d) => void (d.start_minute = v))} />
                        </Form.Item>
                        <Form.Item
                          label="Chốt"
                          validateStatus={timeBad ? 'error' : undefined}
                          help={timeBad ? 'Phải sau giờ bắt đầu' : undefined}
                          extra={timeBad ? undefined : `phút ${r.end_minute} · dài ${r.end_minute - r.start_minute} phút`}
                        >
                          <MinuteInput label="Giờ chốt" value={r.end_minute} onChange={(v) => set((d) => void (d.end_minute = v))} />
                        </Form.Item>
                      </Space>
                      <Form.Item label="Server kiểm giờ mỗi (giây)" tooltip="Báo bắt đầu, chốt, thuế, đưa người về" style={{ marginBottom: 0 }}>
                        <IntInput min={1} max={60} width={100} value={r.check_secs} onChange={(v) => set((d) => void (d.check_secs = v))} />
                      </Form.Item>
                    </Form>
                  </Card>
                  <Card size="small" title="Điểm và quyền lợi">
                    <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                      <Form.Item label="Điểm mỗi trận thắng Lính">
                        <IntInput min={1} max={POINTS_MAX} width={100} value={r.soldier_points} onChange={(v) => set((d) => void (d.soldier_points = v))} />
                      </Form.Item>
                      <Form.Item label="Điểm mỗi trận thắng Tướng">
                        <IntInput min={1} max={POINTS_MAX} width={100} value={r.general_points} onChange={(v) => set((d) => void (d.general_points = v))} />
                      </Form.Item>
                      <Form.Item label="Điểm tối thiểu để chiếm châu">
                        <IntInput max={POINTS_MAX} width={100} value={r.min_points} onChange={(v) => set((d) => void (d.min_points = v))} />
                      </Form.Item>
                      <Form.Item label="Chiếm (giữ) được: quân công mỗi người" tooltip="Người có điểm của sứ quân giữ châu">
                        <IntInput max={POINTS_MAX} width={100} value={r.win_merit} onChange={(v) => set((d) => void (d.win_merit = v))} />
                      </Form.Item>
                      <Form.Item label="Ngày ở sứ quân để có quyền lợi" tooltip="Và phải vào sứ quân trước giờ chốt">
                        <IntInput max={STAY_DAYS_MAX} width={100} suffix="ngày" value={r.stay_days} onChange={(v) => set((d) => void (d.stay_days = v))} />
                      </Form.Item>
                    </Form>
                  </Card>
                </Space>
              </Col>
              <Col xs={24} xl={12}>
                <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                  <Card size="small" title="Sức quái thủ thành theo cấp map của châu">
                    <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(140px, 1fr))', columnGap: 16 }}>
                      <Form.Item label="Cấp gốc của chỉ số" tooltip="Cấp của chỉ số khai ở bảng quái (Lính, Tướng)">
                        <IntInput min={1} max={BASE_LEVEL_MAX} width={100} value={r.base_level} onChange={(v) => set((d) => void (d.base_level = v))} />
                      </Form.Item>
                      <Form.Item label="Mũ sinh lực">
                        <DecimalInput max={POW_MAX} step={0.01} width={100} value={r.hp_pow} onChange={(v) => set((d) => void (d.hp_pow = v))} />
                      </Form.Item>
                      <Form.Item label="Mũ tấn công">
                        <DecimalInput max={POW_MAX} step={0.01} width={100} value={r.attack_pow} onChange={(v) => set((d) => void (d.attack_pow = v))} />
                      </Form.Item>
                      <Form.Item label="Mũ phòng thủ">
                        <DecimalInput max={POW_MAX} step={0.01} width={100} value={r.defense_pow} onChange={(v) => set((d) => void (d.defense_pow = v))} />
                      </Form.Item>
                      <Form.Item label="EXP trận thắng (‰ quái thường)" style={{ marginBottom: 0 }}>
                        <IntInput max={10_000} width={100} suffix="‰" value={r.exp_permille} onChange={(v) => set((d) => void (d.exp_permille = v))} />
                      </Form.Item>
                    </Form>
                    <div style={{ marginTop: 12 }}>
                      <Hint>
                        Chỉ số gốc (khai ở cấp {r.base_level}) của {mobName(r.soldier)} và {mobName(r.general)} sửa ở{' '}
                        <Link to="/mobs">Quái &amp; đồ rơi → Chỉ số quái</Link>; quái thủ thành không có Xu gốc, không rơi đồ.
                      </Hint>
                    </div>
                  </Card>
                  <Card size="small" title="Thuế châu và quà Chủ soái (mỗi tuần giữ châu)">
                    <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                      <Form.Item label="Quân lương gốc">
                        <IntInput max={XU_MAX} width={130} value={r.tax_xu} onChange={(v) => set((d) => void (d.tax_xu = v))} />
                      </Form.Item>
                      <Form.Item label="+ quân lương × cấp map">
                        <IntInput max={XU_MAX} width={130} value={r.tax_xu_per_level} onChange={(v) => set((d) => void (d.tax_xu_per_level = v))} />
                      </Form.Item>
                      <Form.Item label="Thanh thế">
                        <IntInput max={XU_MAX} width={130} value={r.tax_prestige} onChange={(v) => set((d) => void (d.tax_prestige = v))} />
                      </Form.Item>
                    </Form>
                    <Typography.Text strong>Quà trong thư “Thưởng giữ châu” cho Chủ soái (mỗi món chọn Khóa / Không khóa)</Typography.Text>
                    <div style={{ marginTop: 6 }}>
                      <ItemQtyList value={r.leader_reward} max={REWARD_ITEMS_MAX} qtyMax={65535} selectWidth={240} lockable onChange={(v) => set((d) => void (d.leader_reward = v))} />
                    </div>
                  </Card>
                </Space>
              </Col>
            </Row>
            <Card size="small" title={`Các châu (${r.chau.length})`}>
              <ChauTable cfg={cfg} r={r} />
            </Card>
            {r.chau.length > 0 && (
              <Descriptions size="small" bordered column={1} title="Sứ quân giữ châu được (mỗi tuần)">
                {r.chau.map((c) => {
                  const perks = [
                    c.xu_khoa_percent > 0 && `+${c.xu_khoa_percent}% Xu khóa nhặt`,
                    c.stone_percent > 0 && `dòng Đá ${c.stone_percent}%`,
                    c.raid_turns > 0 && `+${c.raid_turns} lượt Tiễu phỉ`,
                    c.warlord_turns > 0 && `+${c.warlord_turns} lượt Phỉ tướng`,
                  ].filter(Boolean)
                  return (
                    <Descriptions.Item key={c.id} label={`${c.name} (cấp ${c.level})`}>
                      {fmt(Math.min(XU_MAX, r.tax_xu + r.tax_xu_per_level * c.level))} quân lương · +{fmt(r.tax_prestige)} Thanh thế
                      {perks.length > 0 && ` · ${perks.join(' · ')}`}
                    </Descriptions.Item>
                  )
                })}
              </Descriptions>
            )}
            <PinnedFields
              rows={[
                { label: 'Dòng NPC châu', value: `“${r.enter_label}”, “${r.leave_label}”`, why: 'server so dòng người chơi chọn với chữ này' },
                {
                  label: 'Quái thủ thành',
                  value: r.soldier === 0 ? 'tắt' : `Lính ${mobName(r.soldier)}, Tướng ${mobName(r.general)}`,
                  why: 'mã quái theo bảng quái và hình của client; phải có chỗ đứng ở bản đồ mỗi châu',
                },
                {
                  label: 'Mã, tên, bản đồ, NPC châu',
                  value: `${r.chau.length} châu`,
                  why: 'sứ quân lưu châu đang giữ theo mã; server tìm châu theo bản đồ, NPC châu phải đứng ở bản đồ đó',
                },
              ]}
            />
          </Space>
        )
      }}
    </RulesShell>
  )
}
