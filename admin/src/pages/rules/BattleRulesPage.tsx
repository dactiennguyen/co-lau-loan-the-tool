import { Link } from 'react-router-dom'
import { Card, Col, Descriptions, Form, Row, Select, Space, Switch, Typography } from 'antd'
import { Explain, Rate } from '@/components/config/Explain'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { critRate, skillCritRate, type CritMode } from '@/lib/crit'
import { missRate, type MissMode } from '@/lib/miss'
import type { BattleRules } from '@/types/rules'
import { DecimalInput, PctInput, PinnedFields, RulesShell, num } from './parts'
import { HitCalculator } from './HitCalculator'

/** Giới hạn kiểm của server (`data/mobs.rs` `check_battle`). */
const POW_MAX = 3
const MUL_MAX = 1000
const LEVEL_GAP_MAX = 1000
const U8_MAX = 255
const PER_ITEM_MAX = 1_000_000
const CRIT_MUL_MAX = 100
const SKILL_CRIT_RATE_MAX = 500

const mobExp = (b: BattleRules, lv: number) => Math.round(b.mob_exp_mul * lv ** b.mob_exp_pow)
const loseExp = (b: BattleRules, lv: number) => Math.round(b.lose_exp_mul * lv ** b.lose_exp_pow)
/** % đòn kiếm hụt khi Chính xác bên đánh `acc`, Né tránh bên bị đánh `eva` (như `battle::miss_rate` của server). */
const missPct = (b: BattleRules, acc: number, eva: number) => missRate(b, acc, eva) * 100
/** Cặp Chính xác / Né tránh để xem trước: số người chơi, quái thật trên production 11/12. */
const MISS_SAMPLES: [string, number, number][] = [
  ['bằng nhau (1.000 / 1.000)', 1000, 1000],
  ['Né tránh gấp đôi (1.000 / 2.000)', 1000, 2000],
  ['Chính xác 40 đánh quái Né tránh 1.365', 40, 1365],
  ['Chính xác 536 đánh Né tránh 1.803', 536, 1803],
  ['Chính xác 5.001 đánh Né tránh 1.365', 5001, 1365],
  ['quái Chính xác 3.796 đánh Né tránh 3.033', 3796, 3033],
]
/** % chí mạng đòn kiếm / kỹ năng của bên Chí mạng `crit` vào bên Chí mạng `foe` (như `battle::crit_chance`, `skill_crit_chance` của server). */
const swordCrit = (b: BattleRules, crit: number, foe = 0) => critRate(b, crit, foe)
const skillCrit = (b: BattleRules, crit: number, foe = 0) => skillCritRate(b, crit, foe)
/** Cặp Chí mạng bên đánh / bên bị đánh để xem trước (Hỏa 6%, Lôi 30%, Ngưu Ma Thống Lĩnh 50%, quái thường 0%). */
const CRIT_SAMPLES: [string, number, number][] = [
  ['100% đánh 100%', 100, 100],
  ['100% đánh 120%', 100, 120],
  ['100% đánh Hỏa 6%', 100, 6],
  ['Lôi 30% đánh Lôi 30%', 30, 30],
  ['Lôi 30% đánh Hỏa 6%', 30, 6],
  ['quái 50% đánh Lôi 30%', 50, 30],
  ['30% đánh quái thường (0%)', 30, 0],
]
const isCritRatio = (b: BattleRules) => (b.crit_mode ?? 'flat') === 'ratio'
/** % kỹ năng có K bị né khi Chính xác bên đánh `acc`, Né tránh bên bị đánh `eva` (như `battle::skill_miss_chance` của server). */
const skillMiss = (b: BattleRules, acc: number, eva: number) => (missPct(b, acc, eva) * b.skill_miss_rate) / 100
/** Thẻ cao bằng thẻ bên cạnh trong cùng hàng. */
const FULL = { height: '100%' } as const
/** Lưới hai cột của thẻ Hụt, Chí mạng (màn hẹp thì một cột). */
const GRID2 = { display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))', columnGap: 16 } as const
const isRatio = (b: BattleRules) => (b.miss_mode ?? 'logistic') === 'ratio'

/** Luật trận (khoá `battle`, `[battle]` của world.toml): lượt, sát thương, EXP và Xu thắng trận, thua trận, độ bền. */
export function BattleRulesPage() {
  const cfg = useConfigDraft<BattleRules>('battle')
  const set = (fn: (d: BattleRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Mọi trận (quái, boss, Bạch Hổ, Đấu Trường, Tiễu phỉ) do server tính; client chỉ vẽ kết quả. Server đọc luật mỗi lượt nên số mới áp dụng <b>ngay từ lượt
          sau, kể cả trận đang đánh</b>. Riêng giây mỗi lượt đi trong gói bắt đầu trận: trận mới theo ngay, không cần bản client
          mới; trận đang đánh giữ số cũ tới hết trận (cả server lẫn đồng hồ trên màn hình), nên không ai mất lượt sớm. Nộ đầy và cấp kỹ năng của quái client Unity cũng giữ cố định nên chỉ sửa trong world.toml.
        </>
      }
    >
      {(b) => (
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Explain title="Cách tính">
            Đòn 3 kiếm = Tấn công × (1 + {num(b.level_gap * 100)}% × chênh cấp) × {num(b.defense_k)} / ({num(b.defense_k)} + P.Thủ). Hụt{' '}
            {isRatio(b)
              ? `= ${b.miss_max ?? 100}% × Né tránh / (Né tránh + ${num(b.miss_k ?? 3)} × Chính xác), không dưới ${b.miss_min ?? 0}%`
              : `theo Né tránh − Chính xác (thang ${num(b.miss_scale)})${(b.miss_min ?? 0) > 0 || (b.miss_max ?? 100) < 100 ? `, trong ${b.miss_min ?? 0}–${b.miss_max ?? 100}%` : ''}`}
            {b.skill_miss_rate > 0 ? `; kỹ năng bị né ở ${num(b.skill_miss_rate)}% tỉ lệ hụt đó` : '; kỹ năng không bị né (như game gốc)'}. Đòn kiếm chí mạng × {num(b.crit_multiplier)}
            {b.skill_crit_rate > 0
              ? `; kỹ năng chí mạng ở ${num(b.skill_crit_rate)}% Chí mạng, × ${num(b.skill_crit_multiplier)} ${b.skill_crit_on_k ? 'cả phần kiếm và sát thương kỹ năng' : 'phần kiếm'}`
              : '; kỹ năng không chí mạng (như game gốc)'}
            {isCritRatio(b) ? `; tỉ lệ chí mạng = Chí mạng bên đánh × ${num(b.crit_k ?? 100)} / (${num(b.crit_k ?? 100)} + Chí mạng bên bị đánh)` : ''}
            {b.crit_cap < 100 ? `; chí mạng tối đa ${b.crit_cap}%` : ''}. Thắng quái: EXP gốc của quái
            (quái không khai EXP thì {num(b.mob_exp_mul, 3)} × cấp^{num(b.mob_exp_pow, 3)}), cao hơn quái mỗi cấp −
            {num(b.exp_gap_penalty * 100)}%, thấp hơn mỗi cấp +{num(b.exp_gap_bonus * 100)}% (tối đa {b.exp_bonus_levels} cấp); thêm{' '}
            {b.exp_per_drop} EXP mỗi giọt nước, {b.exp_per_star} EXP mỗi sao ăn được. Thỏi vàng không cho Xu: mỗi thỏi cộng điểm vào Thanh
            vàng của nhân vật (sửa ở <Link to="/gold-bar">Phần thưởng › Thanh vàng</Link>).
          </Explain>
          <Row gutter={[16, 16]}>
            <Col xs={24} xl={12}>
              <Card size="small" title="Lượt và quái" style={FULL}>
                <Form layout="vertical">
                  <Form.Item label="Giây mỗi lượt của người chơi" extra="Hết giờ mất lượt. Gửi trong gói bắt đầu trận: client đếm theo số này">
                    <IntInput min={1} max={U8_MAX} width={100} suffix="giây" value={b.turn_secs} onChange={(v) => set((d) => void (d.turn_secs = v))} />
                  </Form.Item>
                  <Form.Item label="Trận tính giờ: quái đánh mỗi" extra="Bạch Hổ, Sơn Tặc: bốc đều trong khoảng mỗi đòn" validateStatus={b.timed_blow_secs[0] > b.timed_blow_secs[1] ? 'error' : undefined}>
                    <Space size={4}>
                      <IntInput min={1} max={U8_MAX} width={80} value={b.timed_blow_secs[0]} onChange={(v) => set((d) => void (d.timed_blow_secs = [v, d.timed_blow_secs[1]]))} />
                      <Typography.Text type="secondary">–</Typography.Text>
                      <IntInput min={1} max={U8_MAX} width={80} value={b.timed_blow_secs[1]} onChange={(v) => set((d) => void (d.timed_blow_secs = [d.timed_blow_secs[0], v]))} />
                      <Typography.Text type="secondary">giây</Typography.Text>
                    </Space>
                  </Form.Item>
                  <Form.Item label="Quái dùng kỹ năng ở" extra="Phần lượt của quái có kỹ năng đủ nội lực (game gốc 50%, mọi cấp, cả boss)">
                    <PctInput value={b.mob_skill_chance} onChange={(v) => set((d) => void (d.mob_skill_chance = v))} />
                  </Form.Item>
                  <Form.Item label="Hồi sinh (dòng của cánh) về" extra="% HP tối đa khi dòng Hồi sinh trúng, một lần mỗi trận" style={{ marginBottom: 0 }}>
                    <IntInput min={1} max={100} width={100} suffix="%" value={b.revive_hp_percent} onChange={(v) => set((d) => void (d.revive_hp_percent = v))} />
                  </Form.Item>
                </Form>
              </Card>
            </Col>
            <Col xs={24} xl={12}>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
                <Card size="small" title="Sát thương">
                  <Form layout="vertical">
                    <Form.Item label="Mỗi cấp chênh đổi sát thương" extra="Đánh bên thấp cấp hơn thì tăng, cao hơn thì giảm (hệ số không dưới 0,1)">
                      <PctInput tone={false} value={b.level_gap} onChange={(v) => set((d) => void (d.level_gap = v))} />
                    </Form.Item>
                    <Form.Item label="Hằng số phòng thủ" style={{ marginBottom: 0 }} extra={`Sát thương × k / (k + P.Thủ): P.Thủ 100 còn ${num((b.defense_k / (b.defense_k + 100)) * 100)}%`}>
                      <DecimalInput min={1} step={10} value={b.defense_k} onChange={(v) => set((d) => void (d.defense_k = v))} />
                    </Form.Item>
                  </Form>
                </Card>
                <Card size="small" title="Độ bền trang bị">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(190px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Vũ khí mòn mỗi lần dùng kỹ năng" style={{ marginBottom: 0 }}>
                      <PctInput value={b.wear_skill_chance} onChange={(v) => set((d) => void (d.wear_skill_chance = v))} />
                    </Form.Item>
                    <Form.Item label="Món khác mòn mỗi lượt quái" style={{ marginBottom: 0 }}>
                      <PctInput value={b.wear_hit_chance} onChange={(v) => set((d) => void (d.wear_hit_chance = v))} />
                    </Form.Item>
                  </Form>
                </Card>
              </div>
            </Col>
          </Row>
          <Row gutter={[16, 16]}>
            <Col xs={24} xl={12}>
              <Card size="small" title="Hụt" style={FULL}>
                <Form layout="vertical" style={GRID2}>
                  <Form.Item
                    label="Công thức hụt"
                    extra={isRatio(b) ? 'Theo tỉ lệ Né tránh / Chính xác: cấp nào cũng như nhau, có trần' : 'Như game gốc: theo hiệu Né tránh − Chính xác, bằng nhau hụt 50%'}
                  >
                    <Select<MissMode>
                      style={{ width: '100%' }}
                      value={b.miss_mode ?? 'logistic'}
                      onChange={(v) => set((d) => void (d.miss_mode = v))}
                      options={[
                        { value: 'logistic', label: 'Như game gốc (theo hiệu số)' },
                        { value: 'ratio', label: 'Theo tỉ lệ (có trần)' },
                      ]}
                    />
                  </Form.Item>
                  {isRatio(b) ? (
                    <Form.Item label="Chính xác nặng gấp (k)" extra={`Hai bên bằng nhau hụt ${num(missPct(b, 1000, 1000))}%; Né tránh gấp đôi ${num(missPct(b, 1000, 2000))}%`}>
                      <DecimalInput min={0.1} step={0.5} value={b.miss_k ?? 3} onChange={(v) => set((d) => void (d.miss_k = v))} />
                    </Form.Item>
                  ) : (
                    <Form.Item label="Thang hụt" extra="Càng lớn thì chênh Né tránh − Chính xác càng ít đổi tỉ lệ hụt">
                      <DecimalInput min={1} step={10} value={b.miss_scale} onChange={(v) => set((d) => void (d.miss_scale = v))} />
                    </Form.Item>
                  )}
                  <Form.Item
                    label="Hụt tối thiểu – tối đa"
                    extra="Mọi đòn, người và quái. 0–100 = không chặn (game gốc)"
                    validateStatus={(b.miss_min ?? 0) > (b.miss_max ?? 100) ? 'error' : undefined}
                    style={{ marginBottom: 0 }}
                  >
                    <Space size={4}>
                      <IntInput min={0} max={100} width={90} suffix="%" value={b.miss_min ?? 0} onChange={(v) => set((d) => void (d.miss_min = v))} />
                      <Typography.Text type="secondary">–</Typography.Text>
                      <IntInput min={0} max={100} width={90} suffix="%" value={b.miss_max ?? 100} onChange={(v) => set((d) => void (d.miss_max = v))} />
                    </Space>
                  </Form.Item>
                  <Form.Item
                    label="Kỹ năng bị né theo"
                    extra={`% tỉ lệ hụt của đòn kiếm. 0 = luôn trúng (game gốc), 100 = như đòn kiếm. Hai bên bằng nhau: kỹ năng bị né ${num(skillMiss(b, 1000, 1000))}%`}
                    style={{ marginBottom: 0 }}
                  >
                    <IntInput min={0} max={100} width={100} suffix="%" value={b.skill_miss_rate} onChange={(v) => set((d) => void (d.skill_miss_rate = v))} />
                  </Form.Item>
                </Form>
              </Card>
            </Col>
            <Col xs={24} xl={12}>
              <Card size="small" title="Chí mạng" style={FULL}>
                <Form layout="vertical" style={GRID2}>
                  <Form.Item
                    label="Công thức chí mạng"
                    extra={isCritRatio(b) ? 'Hai bên cùng cao thì giảm bớt, không bao giờ về 0' : 'Như game gốc: chỉ nhìn Chí mạng bên đánh'}
                  >
                    <Select<CritMode>
                      style={{ width: '100%' }}
                      value={b.crit_mode ?? 'flat'}
                      onChange={(v) => set((d) => void (d.crit_mode = v))}
                      options={[
                        { value: 'flat', label: 'Như game gốc (bên đánh)' },
                        { value: 'ratio', label: 'Theo hai bên (chia)' },
                      ]}
                    />
                  </Form.Item>
                  {isCritRatio(b) && (
                    <Form.Item
                      label="Chí mạng đối thủ làm giảm một nửa (k)"
                      extra={`100% đánh 100%: ${num(swordCrit(b, 100, 100))}%; 100% đánh 6%: ${num(swordCrit(b, 100, 6))}%`}
                    >
                      <DecimalInput min={1} step={10} value={b.crit_k ?? 100} onChange={(v) => set((d) => void (d.crit_k = v))} />
                    </Form.Item>
                  )}
                  <Form.Item label="Chí mạng tối đa" extra="Mọi đòn, người và quái. 100 = không trần">
                    <IntInput min={0} max={100} width={100} suffix="%" value={b.crit_cap} onChange={(v) => set((d) => void (d.crit_cap = v))} />
                  </Form.Item>
                  <Form.Item label="Đòn kiếm chí mạng nhân" extra="Game gốc × 1,5">
                    <DecimalInput min={1} max={CRIT_MUL_MAX} step={0.1} value={b.crit_multiplier} onChange={(v) => set((d) => void (d.crit_multiplier = v))} />
                  </Form.Item>
                  <Form.Item label="Kỹ năng chí mạng theo" extra={`% tỉ lệ của đòn kiếm. 0 = không chí mạng (game gốc), 100 = như đòn kiếm. Chí mạng 40%: kỹ năng ${num(skillCrit(b, 40))}%`}>
                    <IntInput min={0} max={SKILL_CRIT_RATE_MAX} width={110} suffix="%" value={b.skill_crit_rate} onChange={(v) => set((d) => void (d.skill_crit_rate = v))} />
                  </Form.Item>
                  <Form.Item label="Kỹ năng chí mạng nhân" extra="Riêng của kỹ năng, không theo ô đòn kiếm">
                    <DecimalInput min={1} max={CRIT_MUL_MAX} step={0.1} value={b.skill_crit_multiplier} onChange={(v) => set((d) => void (d.skill_crit_multiplier = v))} />
                  </Form.Item>
                  <Form.Item label="Nhân cả sát thương kỹ năng" extra="Bật: cả phần kiếm và sát thương riêng K. Tắt: chỉ phần kiếm" style={{ marginBottom: 0 }}>
                    <Switch checked={b.skill_crit_on_k} onChange={(v) => set((d) => void (d.skill_crit_on_k = v))} />
                  </Form.Item>
                </Form>
              </Card>
            </Col>
          </Row>
          <HitCalculator draft={b} live={cfg.info?.value} origin={cfg.info?.default} />
          <Row gutter={[16, 16]}>
            <Col xs={24} xl={12}>
              <Card size="small" title="Thắng trận: EXP và Xu" style={FULL}>
                <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(190px, 1fr))', columnGap: 16 }}>
                  <Form.Item label="EXP mỗi giọt nước">
                    <IntInput max={PER_ITEM_MAX} width={110} value={b.exp_per_drop} onChange={(v) => set((d) => void (d.exp_per_drop = v))} />
                  </Form.Item>
                  <Form.Item label="EXP mỗi ngôi sao">
                    <IntInput max={PER_ITEM_MAX} width={110} value={b.exp_per_star} onChange={(v) => set((d) => void (d.exp_per_star = v))} />
                  </Form.Item>
                  <Form.Item label="EXP quái: hệ số" tooltip="Quái không khai exp: EXP gốc = hệ số × cấp^mũ">
                    <DecimalInput max={MUL_MAX} step={0.01} value={b.mob_exp_mul} onChange={(v) => set((d) => void (d.mob_exp_mul = v))} />
                  </Form.Item>
                  <Form.Item label="EXP quái: mũ">
                    <DecimalInput max={POW_MAX} step={0.01} value={b.mob_exp_pow} onChange={(v) => set((d) => void (d.mob_exp_pow = v))} />
                  </Form.Item>
                  <Form.Item label="Cao hơn quái: mỗi cấp bớt" tooltip="EXP gốc; sao, giọt nước giữ nguyên">
                    <PctInput tone={false} value={b.exp_gap_penalty} onChange={(v) => set((d) => void (d.exp_gap_penalty = v))} />
                  </Form.Item>
                  <Form.Item label="Thấp hơn quái: mỗi cấp thêm">
                    <PctInput tone={false} value={b.exp_gap_bonus} onChange={(v) => set((d) => void (d.exp_gap_bonus = v))} />
                  </Form.Item>
                  <Form.Item label="Thêm tối đa (cấp)">
                    <IntInput max={LEVEL_GAP_MAX} width={100} value={b.exp_bonus_levels} onChange={(v) => set((d) => void (d.exp_bonus_levels = v))} />
                  </Form.Item>
                  <Form.Item label="Cao hơn quái quá (cấp)" tooltip="Thắng không được EXP, Xu nào" style={{ marginBottom: 0 }}>
                    <IntInput max={LEVEL_GAP_MAX} width={100} value={b.reward_max_gap} onChange={(v) => set((d) => void (d.reward_max_gap = v))} />
                  </Form.Item>
                </Form>
              </Card>
            </Col>
            <Col xs={24} xl={12}>
              <Card size="small" title="Thua trận" style={FULL}>
                <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                  <Form.Item label="Hồi HP về" tooltip="% HP tối đa sau trận thua (game gốc: đầy)">
                    <IntInput min={1} max={100} width={100} suffix="%" value={b.lose_hp_percent} onChange={(v) => set((d) => void (d.lose_hp_percent = v))} />
                  </Form.Item>
                  <Form.Item label="Mất EXP: hệ số" tooltip="Mất round(hệ số × cấp^mũ) EXP, không xuống cấp">
                    <DecimalInput max={MUL_MAX} step={0.01} value={b.lose_exp_mul} onChange={(v) => set((d) => void (d.lose_exp_mul = v))} />
                  </Form.Item>
                  <Form.Item label="Mất EXP: mũ" style={{ marginBottom: 0 }}>
                    <DecimalInput max={POW_MAX} step={0.01} value={b.lose_exp_pow} onChange={(v) => set((d) => void (d.lose_exp_pow = v))} />
                  </Form.Item>
                </Form>
              </Card>
            </Col>
          </Row>
          <Descriptions size="small" bordered column={1} title="Người chơi thấy">
            <Descriptions.Item label="EXP gốc quái không khai exp">
              {[10, 30, 60, 100, 150].map((lv) => `cấp ${lv}: ${fmt(mobExp(b, lv))}`).join(' · ')}
            </Descriptions.Item>
            <Descriptions.Item label="Thua trận mất">
              {[15, 40, 80, 115, 150].map((lv) => `cấp ${lv}: ${fmt(loseExp(b, lv))} EXP`).join(' · ')}
            </Descriptions.Item>
            <Descriptions.Item label="Đòn kiếm hụt (Chính xác bên đánh / Né tránh bên bị đánh)">
              <Space size={[16, 2]} wrap>
                {MISS_SAMPLES.map(([label, acc, eva]) => (
                  <span key={label}>
                    {label}: <Rate pct={missPct(b, acc, eva)} />
                  </span>
                ))}
              </Space>
            </Descriptions.Item>
            <Descriptions.Item label="Đòn kiếm chí mạng (Chí mạng bên đánh / bên bị đánh)">
              <Space size={[16, 2]} wrap>
                {CRIT_SAMPLES.map(([label, atk, foe]) => (
                  <span key={label}>
                    {label}: <Rate pct={swordCrit(b, atk, foe)} />
                  </span>
                ))}
              </Space>
            </Descriptions.Item>
            <Descriptions.Item label="Đánh quái thấp hơn mình 10 cấp">
              sát thương × {num(Math.max(0.1, 1 + 10 * b.level_gap), 3)}, EXP gốc × {num(Math.max(0, 1 - 10 * b.exp_gap_penalty), 3)}
              {10 > b.reward_max_gap && <Hint danger> (quá {b.reward_max_gap} cấp: không được gì)</Hint>}
            </Descriptions.Item>
          </Descriptions>
          <PinnedFields
            rows={[
              { label: 'Nộ đầy', value: b.rage_full, why: 'client Unity giữ 100 (RemoteBattleSpec.RageFull) để vẽ thanh nộ' },
              { label: 'Cấp kỹ năng của quái', value: b.mob_skill_level, why: 'client Unity giữ 1 (RemoteBattleSpec.MobSkillLevel) để vẽ đòn kỹ năng của quái' },
            ]}
          />
        </Space>
      )}
    </RulesShell>
  )
}
