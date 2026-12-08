import { Card, Col, Descriptions, Form, Row, Space } from 'antd'
import { Explain } from '@/components/config/Explain'
import { IntInput, fmt } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import type { CharacterRules } from '@/types/rules'
import { DecimalInput, RulesShell, num } from './parts'

/** Giới hạn của ô (server kiểm thêm ở `data/check.rs`): điểm mỗi cấp, thanh nội lực. */
const POINTS_MAX = 100
const MP_MAX = 10_000

/** Ví dụ một nhân vật có cùng số ở cả bốn tiềm năng. */
const SAMPLE = [50, 100, 300]

/** Chỉ số nhân vật (khoá `character`, `[character]` của world.toml): điểm mỗi cấp và công thức từ tiềm năng. */
export function CharacterRulesPage() {
  const cfg = useConfigDraft<CharacterRules>('character')
  const set = (fn: (d: CharacterRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Server tính chỉ số nhân vật từ tiềm năng mỗi lần đọc nhân vật; client chỉ vẽ số trong CharacterInfo. Lưu xong mọi người online
          nhận lại CharacterInfo. Điểm tiềm năng, điểm kỹ năng mỗi cấp chỉ cộng cho <b>lần lên cấp sau</b>: nhân vật đã lên cấp giữ số
          điểm cũ (kể cả khi Tẩy điểm). Thể Lực tự cộng mỗi cấp thì tính lại theo cấp nên đổi là đổi cả nhân vật cũ. Hệ số tấn công,
          HP, chính xác, né tránh theo hệ (Hỏa, Lôi, Thủy) chỉ sửa trong world.toml (<code>[[element]]</code>).
        </>
      }
    >
      {(c) => (
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Explain title="Cách tính">
            Mỗi cấp: +{c.points_per_level} điểm tiềm năng, +{c.skill_points_per_level} điểm kỹ năng, Thể Lực tự +{c.vitality_per_level}. P.Thủ ={' '}
            ⌊Thân Pháp × {num(c.defense_per_agility, 4)}⌋ + đồ. Chí mạng = ⌊min({num(c.crit_base)} + Thân Pháp / hệ số của hệ,{' '}
            {num(c.crit_base_max)})⌋% + đồ. Trong trận: mỗi viên tim hồi {num(c.heart_per_vitality, 6)} × Thể Lực HP, mỗi viên âm dương
            thêm {num(c.yin_per_sqrt_inner, 6)} × √Nội Lực nội lực (tới {c.mp_max}), mỗi viên đào thêm {num(c.peach_base, 6)} +{' '}
            {num(c.peach_per_power, 6)} × Cường Lực nộ.
          </Explain>
          <Row gutter={[16, 16]}>
            <Col xs={24} xl={8}>
              <Card size="small" title="Mỗi lần lên cấp">
                <Form layout="vertical">
                  <Form.Item label="Điểm tiềm năng" extra="Chỉ cho lần lên cấp sau khi lưu">
                    <IntInput max={POINTS_MAX} width={100} value={c.points_per_level} onChange={(v) => set((d) => void (d.points_per_level = v))} />
                  </Form.Item>
                  <Form.Item label="Điểm kỹ năng" extra="Chỉ cho lần lên cấp sau khi lưu">
                    <IntInput max={POINTS_MAX} width={100} value={c.skill_points_per_level} onChange={(v) => set((d) => void (d.skill_points_per_level = v))} />
                  </Form.Item>
                  <Form.Item label="Thể Lực tự cộng" extra="Tính theo cấp: đổi là đổi cả nhân vật đã có" style={{ marginBottom: 0 }}>
                    <IntInput max={POINTS_MAX} width={100} value={c.vitality_per_level} onChange={(v) => set((d) => void (d.vitality_per_level = v))} />
                  </Form.Item>
                </Form>
              </Card>
            </Col>
            <Col xs={24} xl={8}>
              <Card size="small" title="Từ Thân Pháp">
                <Form layout="vertical">
                  <Form.Item label="P.Thủ mỗi Thân Pháp">
                    <DecimalInput step={0.05} max={100} value={c.defense_per_agility} onChange={(v) => set((d) => void (d.defense_per_agility = v))} />
                  </Form.Item>
                  <Form.Item label="Chí mạng gốc" extra="% cộng trước Thân Pháp">
                    <DecimalInput step={0.5} max={100} suffix="%" value={c.crit_base} onChange={(v) => set((d) => void (d.crit_base = v))} />
                  </Form.Item>
                  <Form.Item label="Chí mạng từ Thân Pháp tối đa" extra="Trước khi cộng đồ; ≥ chí mạng gốc, tối đa 100" validateStatus={c.crit_base_max < c.crit_base ? 'error' : undefined} style={{ marginBottom: 0 }}>
                    <DecimalInput step={1} max={100} suffix="%" value={c.crit_base_max} onChange={(v) => set((d) => void (d.crit_base_max = v))} />
                  </Form.Item>
                </Form>
              </Card>
            </Col>
            <Col xs={24} xl={8}>
              <Card size="small" title="Trong trận">
                <Form layout="vertical">
                  <Form.Item label="HP mỗi viên tim, mỗi Thể Lực">
                    <DecimalInput step={0.01} max={100} value={c.heart_per_vitality} onChange={(v) => set((d) => void (d.heart_per_vitality = v))} />
                  </Form.Item>
                  <Form.Item label="Nội lực mỗi viên âm dương, mỗi √Nội Lực">
                    <DecimalInput step={0.01} max={100} value={c.yin_per_sqrt_inner} onChange={(v) => set((d) => void (d.yin_per_sqrt_inner = v))} />
                  </Form.Item>
                  <Form.Item label="Nộ mỗi viên đào: gốc">
                    <DecimalInput step={0.1} max={100} value={c.peach_base} onChange={(v) => set((d) => void (d.peach_base = v))} />
                  </Form.Item>
                  <Form.Item label="Nộ mỗi viên đào: mỗi Cường Lực">
                    <DecimalInput step={0.001} max={100} value={c.peach_per_power} onChange={(v) => set((d) => void (d.peach_per_power = v))} />
                  </Form.Item>
                  <Form.Item
                    label="Thanh nội lực"
                    extra="Vào trận là 0. Gửi trong gói trận (nội lực tối đa) nên client vẽ theo; nhỏ hơn nội lực cần của kỹ năng thì kỹ năng đó không dùng được (server cảnh báo)"
                    style={{ marginBottom: 0 }}
                  >
                    <IntInput min={1} max={MP_MAX} width={100} value={c.mp_max} onChange={(v) => set((d) => void (d.mp_max = v))} />
                  </Form.Item>
                </Form>
              </Card>
            </Col>
          </Row>
          <Descriptions size="small" bordered column={1} title="Người chơi thấy (bốn tiềm năng cùng số, chưa tính đồ, hệ số chí mạng 8)">
            {SAMPLE.map((p) => (
              <Descriptions.Item key={p} label={`Tiềm năng ${p}`}>
                P.Thủ {fmt(Math.floor(p * c.defense_per_agility))} · Chí mạng {Math.floor(Math.min(c.crit_base + p / 8, c.crit_base_max))}% · tim{' '}
                {num(c.heart_per_vitality * p, 1)} HP · âm dương {num(c.yin_per_sqrt_inner * Math.sqrt(p), 1)} nội lực · đào{' '}
                {num(c.peach_base + c.peach_per_power * p, 1)} nộ mỗi viên
              </Descriptions.Item>
            ))}
            <Descriptions.Item label="Lên tới cấp 100">
              {fmt(99 * c.points_per_level)} điểm tiềm năng, {fmt(99 * c.skill_points_per_level)} điểm kỹ năng (nếu cả 99 lần lên cấp
              đều sau khi lưu)
            </Descriptions.Item>
          </Descriptions>
        </Space>
      )}
    </RulesShell>
  )
}
