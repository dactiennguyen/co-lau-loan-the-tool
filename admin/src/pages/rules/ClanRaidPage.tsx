import { Card, Col, Descriptions, Form, Row, Space, Typography } from 'antd'
import { Explain } from '@/components/config/Explain'
import { ItemQtyList } from '@/components/config/ItemQtyList'
import { IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import type { RaidRules } from '@/types/rules'
import { DecimalInput, PinnedFields, RulesShell, num } from './parts'

/** Giới hạn kiểm của server (`clan/raid.rs`). */
const BATTLES_MAX = 100
const MINUTES_MAX = 24 * 60
const BASE_LEVEL_MAX = 1000
const POW_MAX = 3
const CLAN_LEVEL_MAX = 10
const REWARD_ITEMS_MAX = 20
const U8_MAX = 255

const WARLORD_HITS_MAX = 100_000

/** Tiễu phỉ và Phỉ tướng (khoá `clan_raid`, `[clan_raid]` của world.toml): ải, sức quái, lượt, thưởng. */
export function ClanRaidPage() {
  const cfg = useConfigDraft<RaidRules>('clan_raid')
  const set = (fn: (d: RaidRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Tiễu phỉ và Phỉ tướng của sứ quân. Server tính hết (quái, lượt, thưởng); client vẽ số trong gói của server nên không cần bản mới. Lưu xong:
          phút mỗi lượt cho lượt <b>khởi binh sau</b> (lượt đang đánh giữ giờ hết đã định); số quái mỗi ải cho ải mở sau (ải đang đánh
          giữ số cũ); sức quái, EXP, quân công, Thanh thế, quà theo số mới từ trận, lần trả sau; giây kiểm hết giờ đổi ở vòng kiểm sau
          (không cần khởi động lại).
        </>
      }
    >
      {(r) => {
        const scale = (lv: number, p: number) => (lv / Math.max(1, r.base_level)) ** p
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              Chủ soái khởi binh, cả sứ quân đánh chung {r.stages.length} ải ({r.stages.join(' / ')} con) trong {r.minutes} phút, mỗi người{' '}
              {r.battles} trận mỗi lượt, {r.weekly} lượt mỗi tuần. Quái mang cấp người đánh: chỉ số của quái nhân (cấp / {r.base_level})^mũ.
              Mỗi ải phá được +{fmt(r.stage_prestige)} Thanh thế; hạ Thủ lĩnh +{fmt(r.chief_prestige)} Thanh thế, +{fmt(r.chief_fund)} quân lương.
              Hết lượt (phá được ít nhất một ải) mỗi người đã đánh +{r.end_merit} quân công và thư quà.
              {r.warlord !== 0 && (
                <>
                  {' '}
                  Phỉ tướng (sứ quân cấp {r.warlord_clan_level} trở lên, {r.warlord_weekly} lượt mỗi tuần, không chạy cùng lúc với Tiễu phỉ): cả
                  sứ quân trừ chung {fmt(r.warlord_hits)} khí lực trong {r.warlord_minutes} phút, mỗi trận thắng −1, mỗi người {r.warlord_battles}{' '}
                  trận. Hạ được: +{fmt(r.warlord_prestige)} Thanh thế, +{fmt(r.warlord_fund)} quân lương, mỗi người đã đánh +{r.warlord_merit} quân
                  công (Hiệu triệu thêm %) và thư quà; hết giờ chưa hạ thì không thưởng.
                </>
              )}
            </Explain>
            <Row gutter={[16, 16]}>
              <Col xs={24} xl={12}>
                <Card size="small" title="Ải và lượt">
                  <Typography.Text strong>Số quái mỗi ải</Typography.Text>
                  <Space wrap size={[8, 8]} style={{ display: 'flex', margin: '6px 0 12px' }}>
                    {r.stages.map((n, i) => (
                      <IntInput key={i} size="small" aria-label={`Ải ${i + 1}`} min={1} max={10_000} width={110} prefix={`Ải ${i + 1}`} value={n} onChange={(v) => set((d) => void (d.stages[i] = v))} />
                    ))}
                  </Space>
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Phút mỗi lượt" tooltip="Từ lúc khởi binh; lượt đang đánh giữ giờ hết cũ">
                      <IntInput min={1} max={MINUTES_MAX} width={100} value={r.minutes} onChange={(v) => set((d) => void (d.minutes = v))} />
                    </Form.Item>
                    <Form.Item label="Trận mỗi người mỗi lượt">
                      <IntInput min={1} max={BATTLES_MAX} width={100} value={r.battles} onChange={(v) => set((d) => void (d.battles = v))} />
                    </Form.Item>
                    <Form.Item label="Lượt mỗi tuần" tooltip="Cộng thêm của Binh pháp Tiếp tế">
                      <IntInput max={U8_MAX} width={100} value={r.weekly} onChange={(v) => set((d) => void (d.weekly = v))} />
                    </Form.Item>
                    <Form.Item label="Hết lượt: về trại sau (giây)">
                      <IntInput max={600} width={100} value={r.return_secs} onChange={(v) => set((d) => void (d.return_secs = v))} />
                    </Form.Item>
                    <Form.Item label="Server kiểm hết giờ mỗi (giây)">
                      <IntInput min={1} max={60} width={100} value={r.check_secs} onChange={(v) => set((d) => void (d.check_secs = v))} />
                    </Form.Item>
                  </Form>
                </Card>
                <Card size="small" title="Phỉ tướng" style={{ marginTop: 16 }}>
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Lượt mỗi tuần" tooltip="Cộng thêm lượt của Binh pháp Hiệu triệu">
                      <IntInput max={U8_MAX} width={100} value={r.warlord_weekly} onChange={(v) => set((d) => void (d.warlord_weekly = v))} />
                    </Form.Item>
                    <Form.Item label="Cấp sứ quân cần">
                      <IntInput min={1} max={CLAN_LEVEL_MAX} width={100} value={r.warlord_clan_level} onChange={(v) => set((d) => void (d.warlord_clan_level = v))} />
                    </Form.Item>
                    <Form.Item label="Khí lực (trận thắng cần)" tooltip="Cả sứ quân trừ chung; lượt đang đánh giữ số cũ">
                      <IntInput min={1} max={WARLORD_HITS_MAX} width={100} value={r.warlord_hits} onChange={(v) => set((d) => void (d.warlord_hits = v))} />
                    </Form.Item>
                    <Form.Item label="Phút mỗi lượt" tooltip="Từ lúc khởi binh; lượt đang đánh giữ giờ hết cũ">
                      <IntInput min={1} max={MINUTES_MAX} width={100} value={r.warlord_minutes} onChange={(v) => set((d) => void (d.warlord_minutes = v))} />
                    </Form.Item>
                    <Form.Item label="Trận mỗi người mỗi lượt">
                      <IntInput min={1} max={BATTLES_MAX} width={100} value={r.warlord_battles} onChange={(v) => set((d) => void (d.warlord_battles = v))} />
                    </Form.Item>
                    <Form.Item label="Hạ được: Thanh thế">
                      <IntInput max={XU_MAX} width={130} value={r.warlord_prestige} onChange={(v) => set((d) => void (d.warlord_prestige = v))} />
                    </Form.Item>
                    <Form.Item label="Hạ được: quân lương">
                      <IntInput max={XU_MAX} width={130} value={r.warlord_fund} onChange={(v) => set((d) => void (d.warlord_fund = v))} />
                    </Form.Item>
                    <Form.Item label="Hạ được: quân công mỗi người" tooltip="Binh pháp Hiệu triệu thêm %">
                      <IntInput max={1_000_000} width={100} value={r.warlord_merit} onChange={(v) => set((d) => void (d.warlord_merit = v))} />
                    </Form.Item>
                  </Form>
                  <Typography.Text strong>Quà trong thư “Thưởng Phỉ tướng” (mỗi món chọn Khóa / Không khóa)</Typography.Text>
                  <div style={{ marginTop: 6 }}>
                    <ItemQtyList value={r.warlord_reward} max={REWARD_ITEMS_MAX} qtyMax={65535} selectWidth={240} lockable onChange={(v) => set((d) => void (d.warlord_reward = v))} />
                  </div>
                </Card>
              </Col>
              <Col xs={24} xl={12}>
                <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                  <Card size="small" title="Sức quái theo cấp người đánh">
                    <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(140px, 1fr))', columnGap: 16 }}>
                      <Form.Item label="Cấp gốc của chỉ số" tooltip="Cấp của chỉ số khai ở bảng quái (Sơn Tặc, Thủ lĩnh)">
                        <IntInput min={1} max={BASE_LEVEL_MAX} width={100} value={r.base_level} onChange={(v) => set((d) => void (d.base_level = v))} />
                      </Form.Item>
                      <Form.Item label="Mũ sinh lực">
                        <DecimalInput max={POW_MAX} step={0.01} width={100} value={r.hp_pow} onChange={(v) => set((d) => void (d.hp_pow = v))} />
                      </Form.Item>
                      <Form.Item label="Mũ tấn công">
                        <DecimalInput max={POW_MAX} step={0.01} width={100} value={r.attack_pow} onChange={(v) => set((d) => void (d.attack_pow = v))} />
                      </Form.Item>
                      <Form.Item label="Mũ phòng thủ" style={{ marginBottom: 0 }}>
                        <DecimalInput max={POW_MAX} step={0.01} width={100} value={r.defense_pow} onChange={(v) => set((d) => void (d.defense_pow = v))} />
                      </Form.Item>
                    </Form>
                  </Card>
                  <Card size="small" title="Thưởng">
                    <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                      <Form.Item label="EXP trận thắng (‰ quái thường)">
                        <IntInput max={10_000} width={100} suffix="‰" value={r.exp_permille} onChange={(v) => set((d) => void (d.exp_permille = v))} />
                      </Form.Item>
                      <Form.Item label="Quân công cuối lượt">
                        <IntInput max={1_000_000} width={100} value={r.end_merit} onChange={(v) => set((d) => void (d.end_merit = v))} />
                      </Form.Item>
                      <Form.Item label="+1 quân công mỗi (trận thắng)" tooltip="0: không có">
                        <IntInput max={U8_MAX} width={100} value={r.merit_every} onChange={(v) => set((d) => void (d.merit_every = v))} />
                      </Form.Item>
                      <Form.Item label="Thanh thế mỗi ải">
                        <IntInput max={XU_MAX} width={130} value={r.stage_prestige} onChange={(v) => set((d) => void (d.stage_prestige = v))} />
                      </Form.Item>
                      <Form.Item label="Thủ lĩnh: Thanh thế">
                        <IntInput max={XU_MAX} width={130} value={r.chief_prestige} onChange={(v) => set((d) => void (d.chief_prestige = v))} />
                      </Form.Item>
                      <Form.Item label="Thủ lĩnh: quân lương">
                        <IntInput max={XU_MAX} width={130} value={r.chief_fund} onChange={(v) => set((d) => void (d.chief_fund = v))} />
                      </Form.Item>
                    </Form>
                    <Typography.Text strong>Quà trong thư “Thưởng Tiễu phỉ” (mỗi món chọn Khóa / Không khóa)</Typography.Text>
                    <div style={{ marginTop: 6 }}>
                      <ItemQtyList value={r.reward} max={REWARD_ITEMS_MAX} qtyMax={65535} selectWidth={240} lockable onChange={(v) => set((d) => void (d.reward = v))} />
                    </div>
                  </Card>
                </Space>
              </Col>
            </Row>
            <Descriptions size="small" bordered column={1} title={`Người chơi thấy (quái so với chỉ số khai ở cấp ${r.base_level})`}>
              {[50, 100, 150].map((lv) => (
                <Descriptions.Item key={lv} label={`Người cấp ${lv}`}>
                  sinh lực × {num(scale(lv, r.hp_pow))} · tấn công × {num(scale(lv, r.attack_pow))} · phòng thủ × {num(scale(lv, r.defense_pow))}
                </Descriptions.Item>
              ))}
            </Descriptions>
            <PinnedFields
              rows={[
                { label: 'Bản đồ ải', value: r.map === 0 ? 'tắt' : `M${r.map} (${r.enter_x}, ${r.enter_y})`, why: 'bản đồ, chỗ đứng theo dữ liệu bản đồ của client' },
                { label: 'Khởi binh', value: `NPC ${r.start_npc}: “${r.start_label}”`, why: 'server so dòng người chơi chọn với chữ này' },
                { label: 'Vào ải', value: `NPC ${r.gate_npc}: “${r.gate_label}”`, why: 'server so dòng người chơi chọn với chữ này' },
                { label: 'Quái, Thủ lĩnh', value: `${r.mob}, ${r.chief || 'không có'}`, why: 'mã quái theo bảng quái và hình của client' },
                { label: 'Số ải', value: r.stages.length, why: 'thêm, bớt ải phải sửa bản đồ ải; số quái mỗi ải sửa ở trên' },
                { label: 'Phỉ tướng', value: r.warlord === 0 ? 'tắt' : `quái ${r.warlord}, NPC ${r.start_npc}: “${r.warlord_label}”`, why: 'mã quái theo bảng quái; server so dòng người chơi chọn với chữ này' },
              ]}
            />
          </Space>
        )
      }}
    </RulesShell>
  )
}
