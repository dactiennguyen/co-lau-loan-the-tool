import { Button, Card, Col, Descriptions, Form, Row, Space, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { Hint, IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import type { ActivityRules } from '@/types/rules'
import { PinnedFields, RulesShell } from './parts'

/** Giới hạn kiểm của server (`activity/config.rs`). */
const NEED_MAX = 10_000
const STEPS_MAX = 10
const WINS_MAX = 1_000
const POINTS_MAX = 1_000
const SLOTS_MAX = 1_000_000
const PERCENT_MAX = 1_000
const U8_MAX = 255

/** Điểm năng động (khoá `activity`, `[activity]` của world.toml): điểm cần, suất, cách cộng điểm, hạn mức đổi Xu. */
export function ActivityRulesPage() {
  const cfg = useConfigDraft<ActivityRules>('activity')
  const set = (fn: (d: ActivityRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Điểm năng động của Hương Lão: hộp thoại là NpcSay của server, lời và Cách tính điểm ghép từ các số dưới (trừ câu Bảo Điển),
          nên client không cần bản mới. Số mới áp dụng ngay cho lần cộng điểm và lần mở menu sau; điểm đã cộng trong tuần giữ nguyên.
        </>
      }
    >
      {(a) => {
        const badSteps = a.win_steps.some((s, i) => s < 1 || s > WINS_MAX || (i > 0 && s <= a.win_steps[i - 1]))
        const perDay = a.quest_points * a.quest_max + a.win_points * a.win_steps.length + a.boss_points
        const limit = (lv: number) => Math.floor(lv / 10) * a.xu_per_10_levels
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              Tuần bắt đầu 00:00 thứ Hai. Mỗi lần nhận thưởng nhiệm vụ ngày +{a.quest_points} (tối đa {a.quest_max} lần/ngày); thắng{' '}
              {a.win_steps.join(' / ') || '—'} trận quái trong ngày +{a.win_points} mỗi mốc; vào trận Bạch Hổ từ cấp {a.boss_level} +{a.boss_points}{' '}
              một lần/ngày. Đủ {a.need} điểm thì đổi Xu khóa lấy Xu một lần mỗi tuần, {fmt(a.slots)} người đầu tiên mỗi tuần. Điểm không quá{' '}
              {a.need} và không bị trừ khi đổi.
            </Explain>
            <Row gutter={[16, 16]}>
              <Col xs={24} xl={12}>
                <Card size="small" title="Cộng điểm">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(180px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Nhiệm vụ ngày: điểm mỗi lần">
                      <IntInput max={POINTS_MAX} width={100} value={a.quest_points} onChange={(v) => set((d) => void (d.quest_points = v))} />
                    </Form.Item>
                    <Form.Item label="Tối đa mỗi ngày (lần)">
                      <IntInput max={U8_MAX} width={100} value={a.quest_max} onChange={(v) => set((d) => void (d.quest_max = v))} />
                    </Form.Item>
                    <Form.Item label="Bạch Hổ: điểm mỗi ngày">
                      <IntInput max={POINTS_MAX} width={100} value={a.boss_points} onChange={(v) => set((d) => void (d.boss_points = v))} />
                    </Form.Item>
                    <Form.Item label="Bạch Hổ: từ cấp">
                      <IntInput max={65535} width={100} value={a.boss_level} onChange={(v) => set((d) => void (d.boss_level = v))} />
                    </Form.Item>
                    <Form.Item label="Trận thắng: điểm mỗi mốc">
                      <IntInput max={POINTS_MAX} width={100} value={a.win_points} onChange={(v) => set((d) => void (d.win_points = v))} />
                    </Form.Item>
                  </Form>
                  <Typography.Text strong>Mốc trận thắng quái trong ngày</Typography.Text>
                  <Space wrap size={[8, 8]} style={{ display: 'flex', marginTop: 6 }}>
                    {a.win_steps.map((s, i) => (
                      <Space key={i} size={2}>
                        <IntInput size="small" aria-label={`Mốc ${i + 1}`} min={1} max={WINS_MAX} width={80} value={s} status={badSteps ? 'error' : undefined} onChange={(v) => set((d) => void (d.win_steps[i] = v))} />
                        <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ mốc" onClick={() => set((d) => void d.win_steps.splice(i, 1))} />
                      </Space>
                    ))}
                    <Button size="small" icon={<PlusOutlined />} disabled={a.win_steps.length >= STEPS_MAX} onClick={() => set((d) => void d.win_steps.push(Math.min(WINS_MAX, (d.win_steps[d.win_steps.length - 1] ?? 0) + 10)))}>
                      Thêm mốc
                    </Button>
                  </Space>
                  {badSteps && <Hint danger>Tăng dần, mỗi mốc 1–{fmt(WINS_MAX)}</Hint>}
                </Card>
              </Col>
              <Col xs={24} xl={12}>
                <Card size="small" title="Đổi Xu">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(180px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Điểm cần để đổi">
                      <IntInput min={1} max={NEED_MAX} width={110} value={a.need} onChange={(v) => set((d) => void (d.need = v))} />
                    </Form.Item>
                    <Form.Item label="Suất mỗi tuần (cả server)">
                      <IntInput min={1} max={SLOTS_MAX} width={130} value={a.slots} onChange={(v) => set((d) => void (d.slots = v))} />
                    </Form.Item>
                    <Form.Item label="Hạn mức mỗi 10 cấp (Xu)" tooltip="Hạn mức = ⌊cấp / 10⌋ × số này">
                      <IntInput min={1} max={XU_MAX / 1000} width={130} value={a.xu_per_10_levels} onChange={(v) => set((d) => void (d.xu_per_10_levels = v))} />
                    </Form.Item>
                    <Form.Item label="Xu khóa cần (% hạn mức)" style={{ marginBottom: 0 }}>
                      <IntInput min={1} max={PERCENT_MAX} width={110} suffix="%" value={a.cost_percent} onChange={(v) => set((d) => void (d.cost_percent = v))} />
                    </Form.Item>
                  </Form>
                </Card>
              </Col>
            </Row>
            <Descriptions size="small" bordered column={1} title="Người chơi thấy">
              <Descriptions.Item label="Điểm tối đa mỗi ngày">
                {perDay} điểm (chưa tính Bảo Điển) · đủ {a.need} điểm sau ít nhất {perDay > 0 ? Math.ceil(a.need / perDay) : '∞'} ngày
                {perDay > 0 && Math.ceil(a.need / perDay) > 7 && <Hint danger> (hơn một tuần: không ai đổi được)</Hint>}
              </Descriptions.Item>
              <Descriptions.Item label="Lời mở menu (cấp 79)">
                “Điểm năng động tuần này: 54/{a.need}. Hạn mức đổi (cấp 79): {fmt(limit(79))} Xu, cần{' '}
                {fmt(Math.floor((limit(79) * a.cost_percent) / 100))} Xu khóa. Tuần này còn {fmt(a.slots)}/{fmt(a.slots)} suất.”
              </Descriptions.Item>
              <Descriptions.Item label="Hạn mức theo cấp">
                {[31, 50, 79, 105, 150].map((lv) => `cấp ${lv}: ${fmt(limit(lv))} Xu`).join(' · ')}
              </Descriptions.Item>
            </Descriptions>
            <PinnedFields
              rows={[
                { label: 'NPC có dòng', value: a.npc === 0 ? 'tắt' : `NPC ${a.npc}`, why: 'đổi NPC phải sửa menu NPC cùng lúc' },
                { label: 'Chữ dòng menu', value: a.label, why: 'server so dòng người chơi chọn với chữ này để mở Điểm năng động' },
              ]}
            />
          </Space>
        )
      }}
    </RulesShell>
  )
}
