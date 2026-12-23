import { useState } from 'react'
import { Button, Card, Col, Descriptions, Form, InputNumber, Row, Select, Space, Switch, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain, Rate, RateLegend } from '@/components/config/Explain'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { searchLabel, useWorldRefs } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import type { SmithRules } from '@/types'
import { BRAND } from '@/theme'
import { GEAR_KINDS, feeFor, PLUS_MAX, plusMaxOf, UPGRADE_SLOTS, failLevel, needFor, rateFor, stoneValue, type GearKind } from './smithMath'
import { STONE_OPTIONS, SmithStepsTable, StepsToolbar } from './SmithStepsTable'
import { PlusCapTable, RatioInput } from './SmithParts'
import { ClimbCard } from './ClimbCard'

const ratioText = ([a, b]: [number, number]) => (a / Math.max(1, b)).toLocaleString('vi-VN', { maximumFractionDigits: 3 })

/** Thử một lần nâng: loại món, cấp +, các viên đá, Cẩn thận → tỉ lệ, phí, thất bại về đâu. */
function Calculator({ s }: { s: SmithRules }) {
  const [kind, setKind] = useState<GearKind>('ring')
  const [plus, setPlus] = useState(6)
  const [stones, setStones] = useState<{ level: number; count: number }[]>([{ level: 5, count: 2 }])
  const [careful, setCareful] = useState(false)
  const st = s.steps[plus]
  if (!st) return null
  const value = stones.reduce((a, x) => a + stoneValue(x.level) * x.count, 0)
  const count = stones.reduce((a, x) => a + x.count, 0)
  const rate = rateFor(s, st, kind, value, careful)
  const need = needFor(s, st, kind)
  const fee = feeFor(st, kind)
  return (
    <Card size="small" title="Thử nâng">
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        <Space wrap size={8}>
          <Select<GearKind> size="small" aria-label="Thử: loại món" value={kind} onChange={(k) => {
              setKind(k)
              setPlus((p) => Math.min(p, plusMaxOf(k) - 1))
            }} options={GEAR_KINDS.map((g) => ({ value: g.kind, label: g.label }))} style={{ width: 160 }} />
          <Select<number>
            size="small"
            aria-label="Thử: lần nâng"
            value={plus}
            onChange={setPlus}
            options={Array.from({ length: plusMaxOf(kind) }, (_, i) => ({ value: i, label: `+${i} → +${i + 1}` }))}
            style={{ width: 120 }}
          />
          <Space size={6}>
            <Switch size="small" checked={careful} onChange={setCareful} aria-label="Thử: Cẩn thận" />
            <Typography.Text type="secondary">Cẩn thận</Typography.Text>
          </Space>
        </Space>
        {stones.map((x, i) => (
          <Space key={i} size={6}>
            <InputNumber
              size="small"
              aria-label={`Thử: số viên dòng ${i + 1}`}
              min={1}
              max={UPGRADE_SLOTS}
              precision={0}
              value={x.count}
              onChange={(v) => setStones((a) => a.map((y, j) => (j === i ? { ...y, count: Number(v ?? 1) } : y)))}
              style={{ width: 64 }}
            />
            <Typography.Text type="secondary">viên</Typography.Text>
            <Select
              size="small"
              aria-label={`Thử: cấp đá dòng ${i + 1}`}
              value={x.level}
              options={STONE_OPTIONS}
              onChange={(v) => setStones((a) => a.map((y, j) => (j === i ? { ...y, level: v } : y)))}
              style={{ width: 118 }}
            />
            <Button size="small" type="text" icon={<DeleteOutlined />} aria-label="Bỏ dòng đá" disabled={stones.length <= 1} onClick={() => setStones((a) => a.filter((_, j) => j !== i))} />
          </Space>
        ))}
        <Button size="small" icon={<PlusOutlined />} onClick={() => setStones((a) => [...a, { level: 4, count: 1 }])}>
          Thêm loại đá
        </Button>
        <Descriptions size="small" column={1} bordered>
          <Descriptions.Item label="Tỉ lệ thành công">
            <Rate pct={rate} />
            <Typography.Text type="secondary" style={{ fontSize: 12, marginLeft: 8 }}>
              (giá trị đá {fmt(value)} ÷ độ khó {fmt(need)}, tối đa {careful ? `${st.cap}% × ${ratioText(s.careful)}` : `${st.cap}%`})
            </Typography.Text>
          </Descriptions.Item>
          <Descriptions.Item label="Tốn">
            {fmt(fee)} Xu khóa{careful ? ` + ${fmt(st.kim)} Kim` : ''} + {count} viên đá
          </Descriptions.Item>
          <Descriptions.Item label="Thành công">
            <span style={{ color: BRAND.success }}>Lên +{plus + 1}</span>, món bị khoá giao dịch
          </Descriptions.Item>
          <Descriptions.Item label="Thất bại">
            <span style={{ color: BRAND.error }}>Mất đá và phí, về +{failLevel(plus)}</span>
            {failLevel(plus) === plus ? ' (giữ nguyên)' : ''}; có bùa bảo vệ thì giữ +{plus}
          </Descriptions.Item>
        </Descriptions>
        {count > s.upgrade_stones && (
          <Typography.Text type="danger">
            {count} viên: quá {s.upgrade_stones} viên được bỏ một lần
          </Typography.Text>
        )}
      </Space>
    </Card>
  )
}

/** Tab Nâng cấp của Pháp sư. */
export function UpgradeTab({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const refs = useWorldRefs()
  const [kind, setKind] = useState<GearKind>('ring')
  const [stone, setStone] = useState(5)
  const [advanced, setAdvanced] = useState(false)
  const s = cfg.draft
  if (!s) return null
  const set = (fn: (d: SmithRules) => void) => mutate(cfg, fn)
  const ex = s.steps[6]
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Nâng cấp tính thế nào">
        Mỗi lần nâng, người chơi bỏ tối đa {s.upgrade_stones} viên đá. Đá càng nhiều, cấp càng cao thì tỉ lệ càng cao, nhưng không
        vượt <b>tỉ lệ tối đa</b> của lần nâng đó. 1 Đá cấp k bằng 4 viên cấp k−1 (1 Đá cấp 5 = 4 Đá cấp 4 = 256 Đá cấp 1).
        {ex && (
          <>
            {' '}
            Ví dụ nhẫn +6 → +7 lúc này: 1 Đá cấp 5 = <Rate pct={rateFor(s, ex, 'ring', stoneValue(5))} />, 2 viên ={' '}
            <Rate pct={rateFor(s, ex, 'ring', 2 * stoneValue(5))} />.
          </>
        )}
        <br />
        <b>Cẩn thận</b>: tỉ lệ × {ratioText(s.careful)} (tối đa 100%), tốn thêm Kim. Thất bại: mất đá và phí, món về +4/+8/+12/+14/+16/+18
        (dưới +4 giữ nguyên); có bùa bảo vệ thì giữ cấp. Bảng dưới: sửa cột <b>“1 viên Đá cấp …”</b> để chỉnh độ khó bằng %, đổi loại
        món và cấp đá ở thanh chọn.
      </Explain>
      <Card size="small" title={`Bảng ${plusMaxOf(kind)} lần nâng${plusMaxOf(kind) === PLUS_MAX ? ' (quá +16 chỉ trang bị cấp 151)' : ''}`} extra={<StepsToolbar kind={kind} setKind={setKind} stone={stone} setStone={setStone} advanced={advanced} setAdvanced={setAdvanced} />}>
        <SmithStepsTable cfg={cfg} kind={kind} stone={stone} advanced={advanced} />
        <div style={{ marginTop: 8 }}>
          <RateLegend />
        </div>
      </Card>
      <ClimbCard s={s} kind={kind} stone={stone} />
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={12}>
          <Calculator s={s} />
        </Col>
        <Col xs={24} xl={12}>
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Card size="small" title="Giới hạn">
              <Form layout="vertical">
                <Form.Item label="NPC Pháp sư" extra="Áp cho mọi việc của Pháp sư. Không có (tắt) thì không nâng, luyện, tách được." style={{ marginBottom: 12 }}>
                  <Select
                    showSearch={searchLabel}
                    value={s.npc}
                    onChange={(v) => set((d) => void (d.npc = v))}
                    options={[{ value: 0, label: 'Không có (tắt)' }, ...refs.npcOptions]}
                    style={{ maxWidth: 360 }}
                  />
                </Form.Item>
                <Space wrap size={16} align="start">
                  <Form.Item label="Đá tối đa mỗi lần nâng" extra={`Cửa sổ game có ${UPGRADE_SLOTS} ô`} style={{ marginBottom: 12 }}>
                    <IntInput min={1} max={UPGRADE_SLOTS} suffix="viên" value={s.upgrade_stones} onChange={(v) => set((d) => void (d.upgrade_stones = v))} />
                  </Form.Item>
                  <Form.Item label="Cẩn thận nhân tỉ lệ" extra="Ví dụ 3 / 2 = × 1,5" style={{ marginBottom: 12 }}>
                    <RatioInput label="Cẩn thận" value={s.careful} onChange={(v) => set((d) => void (d.careful = v))} />
                  </Form.Item>
                </Space>
                {advanced && (
                  <>
                    <Form.Item label="Độ khó áo, nón, giày so với nhẫn" extra="Dùng ở lần nâng bật “Theo loại” mà chưa đặt R riêng" style={{ marginBottom: 12 }}>
                      <RatioInput label="R áo" value={s.typed_armor} onChange={(v) => set((d) => void (d.typed_armor = v))} />
                    </Form.Item>
                    <Form.Item label="Độ khó vũ khí so với nhẫn" style={{ marginBottom: 12 }}>
                      <RatioInput label="R vũ khí" value={s.typed_weapon} onChange={(v) => set((d) => void (d.typed_weapon = v))} />
                    </Form.Item>
                  </>
                )}
              </Form>
              {!advanced && <Hint>Bật “Nâng cao” ở bảng trên để sửa độ khó R và hệ số áo, vũ khí so với nhẫn.</Hint>}
            </Card>
            <Card size="small" title="Cấp + tối đa theo cấp món">
              <PlusCapTable cfg={cfg} rows={s.plus_cap} of="plus_cap" />
            </Card>
            <Card size="small" title="Riêng vũ khí: cấp + tối đa theo cấp món">
              <PlusCapTable cfg={cfg} rows={s.weapon_plus_cap ?? []} of="weapon_plus_cap" />
              <Hint>Để trống thì vũ khí theo bảng trên. Từ +17 giữ cấp bằng Bùa bảo vệ thần cấp (tới +{PLUS_MAX}); +16, +18 là mốc, thất bại không tụt.</Hint>
            </Card>
          </Space>
        </Col>
      </Row>
    </Space>
  )
}
