import { Alert, Card, Col, Form, Row, Space, Table, Tooltip, Typography } from 'antd'
import { Explain, Rate } from '@/components/config/Explain'
import { IntInput, fmt } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import type { SmithRules } from '@/types'
import { BRAND } from '@/theme'
import { FUSE_SLOTS, GEAR_KINDS, PLUS_MAX, STONE_MAX, fuseFee, plusMaxOf, splitTable, splitValue, stoneValue, stonesFor, stonesText } from './smithMath'
import { CharmRows } from './CharmRows'
import { ReelementRows, RingRows, SpiritJobs, SplitRows } from './SmithParts'

/** Tab Luyện đá: số viên mỗi lần, tỉ lệ tối thiểu, bảng phí và tỉ lệ theo đá ra. */
export function FuseTab({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const s = cfg.draft
  if (!s) return null
  const set = (fn: (d: SmithRules) => void) => mutate(cfg, fn)
  const bad = s.fuse_min > s.fuse_max
  const rows = Array.from({ length: STONE_MAX - 1 }, (_, i) => i + 2)
  const cell = (t: number, n: number) => {
    const r = Math.min(100, Math.floor((n * stoneValue(t - 1) * 100) / stoneValue(t)))
    const count = n < s.fuse_min || n > s.fuse_max
    return count || r <= s.fuse_min_rate ? (
      <Typography.Text type="secondary" delete>
        {r}%
      </Typography.Text>
    ) : (
      <Rate pct={r} />
    )
  }
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Luyện đá tính thế nào">
        Gộp {s.fuse_min}–{s.fuse_max} viên (khác cấp được) thành 1 viên cấp cao hơn. Đá ra là cấp nhỏ nhất đủ chứa tổng giá trị;
        tỉ lệ = tổng giá trị ÷ giá trị viên ra. Ví dụ 4 Đá cấp 5 → 1 Đá cấp 6 <Rate pct={100} />, 3 viên <Rate pct={75} />, 2 viên{' '}
        <Rate pct={50} />. Tỉ lệ phải <b>trên {s.fuse_min_rate}%</b> mới cho luyện. Thất bại: mất phí và mọi viên, trả lại 1 viên
        cấp cao nhất đã đặt. Phí ⌈0,4 × giá trị viên ra⌉ Xu khóa, cố định trong code.
      </Explain>
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={8}>
          <Card size="small" title="Giới hạn">
            <Form layout="vertical">
              <Form.Item
                label="Số viên mỗi lần"
                validateStatus={bad ? 'error' : undefined}
                help={bad ? 'Tối thiểu không được lớn hơn tối đa' : `từ 2 tới ${FUSE_SLOTS} (ô đá của game)`}
                style={{ marginBottom: 12 }}
              >
                <Space size={4}>
                  <IntInput aria-label="Luyện đá tối thiểu" min={2} max={FUSE_SLOTS} width={76} value={s.fuse_min} onChange={(v) => set((d) => void (d.fuse_min = v))} />
                  <Typography.Text type="secondary">–</Typography.Text>
                  <IntInput aria-label="Luyện đá tối đa" min={2} max={FUSE_SLOTS} width={76} value={s.fuse_max} onChange={(v) => set((d) => void (d.fuse_max = v))} />
                </Space>
              </Form.Item>
              <Form.Item label="Tỉ lệ phải trên" extra="Thấp hơn hoặc bằng thì game báo không luyện được" style={{ marginBottom: 0 }}>
                <IntInput min={0} max={99} width={90} suffix="%" value={s.fuse_min_rate} onChange={(v) => set((d) => void (d.fuse_min_rate = v))} />
              </Form.Item>
            </Form>
          </Card>
        </Col>
        <Col xs={24} xl={16}>
          <Card size="small" title="Luyện từ đá cấp dưới (gạch ngang: không được luyện, vì tỉ lệ thấp hay số viên ngoài giới hạn)">
            <Table
              rowKey="t"
              size="small"
              pagination={false}
              dataSource={rows.map((t) => ({ t }))}
              columns={[
                { title: 'Ra', render: (_, { t }) => <b>Đá cấp {t}</b> },
                { title: 'Phí (Xu khóa)', render: (_, { t }) => <span className="num">{fmt(fuseFee(t))}</span> },
                ...[2, 3, 4].map((n) => ({ title: `${n} viên cấp dưới`, render: (_: unknown, { t }: { t: number }) => cell(t, n) })),
              ]}
            />
          </Card>
        </Col>
      </Row>
    </Space>
  )
}

/** Tab Tách đá: bảng giá trị nhận lại theo loại món, và số đá thực nhận từ +1 tới +20 (cánh, cải trang tới +16). */
export function SplitTab({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const s = cfg.draft
  if (!s) return null
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Tách đá tính thế nào">
        Món đã nâng về +0, trả đá <b>đã khoá</b>, không tốn tiền. Số đá chỉ theo loại món và cấp + (không ngẫu nhiên, không tính lần
        thất bại). Ô nhập là giá trị tính bằng Đá cấp 1; game đổi ra ít viên nhất, cấp cao trước. Quá số cấp trong bảng thì mỗi cấp
        cộng nửa độ khó của lần nâng đó.
      </Explain>
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={10}>
          <Card size="small" title="Giá trị nhận lại (Đá cấp 1)">
            <SplitRows cfg={cfg} s={s} />
          </Card>
        </Col>
        <Col xs={24} xl={14}>
          <Card size="small" title="Người chơi nhận được">
            <Table
              rowKey="p"
              size="small"
              pagination={false}
              tableLayout="fixed"
              dataSource={Array.from({ length: PLUS_MAX }, (_, i) => ({ p: i + 1 }))}
              columns={[
                { title: 'Tách món', width: 80, render: (_, { p }) => <b style={{ color: BRAND.goldSoft }}>+{p}</b> },
                ...GEAR_KINDS.map(({ kind, label }) => ({
                  title: label,
                  render: (_: unknown, { p }: { p: number }) => {
                    if (p > plusMaxOf(kind)) return '—'
                    const v = splitValue(s, kind, p)
                    const measured = p <= splitTable(s, kind).length
                    return (
                      <Tooltip title={`${fmt(v)} Đá cấp 1 = ${stonesText(v)}`}>
                        <Typography.Text type={measured ? undefined : 'secondary'} className="num" style={{ fontSize: 12 }}>
                          {stonesFor(v)
                            .map(([k, n]) => `${n}×Đ${k}`)
                            .join(' · ') || '—'}
                        </Typography.Text>
                      </Tooltip>
                    )
                  },
                })),
              ]}
            />
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              “2×Đ5” = 2 Đá cấp 5. Chữ xám: cấp ngoài bảng, tính theo nửa độ khó. Rê chuột xem đủ.
            </Typography.Text>
          </Card>
        </Col>
      </Row>
    </Space>
  )
}

export function ReelementTab({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const s = cfg.draft
  if (!s) return null
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Đổi hệ trang bị">
        Đặt 1 trang bị và Linh Châu của hệ muốn đổi vào ô Chế tạo của Pháp sư. Luôn thành công (100%), không tốn Xu, giữ cấp + và chỉ
        số. Món cấp càng cao càng cần nhiều Linh Châu (bảng dưới). Không đổi được món chỉ số cố định (Luyện Ngục, Băng Kiếm), cánh,
        thú.
      </Explain>
      <Card size="small">
        <ReelementRows cfg={cfg} s={s} />
      </Card>
    </Space>
  )
}

export function RingTab({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const s = cfg.draft
  if (!s) return null
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Ghép Nhẫn Luyện Ngục">
        2 nhẫn Luyện Ngục cùng tầng, còn nguyên độ bền, ghép thành 1 nhẫn tầng kế, miễn phí. Thành công <Rate pct={s.ring_rate} />:
        mất cả 2, nhận nhẫn tầng kế đầy độ bền. Thất bại: mất 1 nhẫn (nhẫn khoá mất trước), nhẫn kia còn. Tầng cuối không ghép tiếp.
      </Explain>
      <Card size="small">
        <RingRows cfg={cfg} s={s} />
      </Card>
    </Space>
  )
}

export function CharmTab({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const s = cfg.draft
  if (!s) return null
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Ghép bùa">
        Đặt từ 2 bùa giống nhau để ghép ra 1 bùa cấp kế, đặt càng nhiều tỉ lệ càng cao, tới số bùa tối đa của từng bậc. Thành công mất
        hết bùa đã đặt; thất bại được trả lại một phần, bùa khóa mất trước. Rê chuột vào dấu hỏi ở tên cột để xem giải thích.
      </Explain>
      <CharmRows cfg={cfg} s={s} />
    </Space>
  )
}

export function SpiritTab({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const s = cfg.draft
  if (!s) return null
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Linh thú: Khai Linh, Tẩy Linh, Phóng sinh">
        Khai Linh luôn thành công: thú +1 và được thêm % một chỉ số bốc theo bảng dưới (trùng chỉ số thì cộng dồn). % mỗi lần tuỳ phẩm
        chất của thú. Tẩy Linh đưa thú về +0. Phóng sinh trả lại Khai Linh Đan theo cấp +.
      </Explain>
      <SpiritJobs cfg={cfg} s={s} />
    </Space>
  )
}

const WASH_KINDS = [
  { key: 'wing', label: 'Cánh', extra: 'Tổng số lần cộng của cấp + giữ nguyên, chia lại ngẫu nhiên vào các dòng' },
  { key: 'costume', label: 'Cải trang', extra: 'Mỗi cấp + cộng theo số gốc của dòng mới' },
] as const

/** Tab Tẩy chỉ số: phù và số phù mỗi lần của cánh, của cải trang. */
export function WashTab({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const w = cfg.draft?.gear_wash
  const names = useItemNames(w ? [w.wing.item, w.costume.item] : [])
  if (!cfg.draft) return null
  if (!w) return <Alert type="warning" showIcon title="Server đang chạy chưa có tính năng tẩy cánh, cải trang: cập nhật server trước." />
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Tẩy cánh, cải trang: bốc lại chỉ số">
        Luôn thành công: mọi dòng chỉ số của món bốc lại từ đầu. Cấp +, khoá và hạn dùng giữ nguyên, phần cộng của cấp + tính trên các
        dòng mới. Dùng phù khoá thì món thành khoá. Khoảng số của từng dòng chỉnh ở Trang bị.
      </Explain>
      <Row gutter={[16, 16]}>
        {WASH_KINDS.map(({ key, label, extra }) => (
          <Col key={key} xs={24} lg={12}>
            <Card size="small" title={label}>
              <Form layout="vertical">
                <Form.Item label="Phù tẩy" extra="Đổi sang món khác thì cần bản game mới, không thì tab Hành trang của cửa sổ không hiện món đó" style={{ marginBottom: 12 }}>
                  <ItemSelect
                    aria-label={`Tẩy ${label}: vật phẩm`}
                    names={names}
                    value={w[key].item || null}
                    onChange={(item) => mutate(cfg, (d) => void (d.gear_wash![key].item = item))}
                    style={{ width: '100%', maxWidth: 320 }}
                  />
                </Form.Item>
                <Form.Item label="Tốn mỗi lần" extra={extra} style={{ marginBottom: 0 }}>
                  <IntInput
                    aria-label={`Tẩy ${label}: số phù mỗi lần`}
                    min={1}
                    max={99}
                    width={100}
                    suffix="cái"
                    value={w[key].cost}
                    onChange={(v) => mutate(cfg, (d) => void (d.gear_wash![key].cost = v))}
                  />
                </Form.Item>
              </Form>
            </Card>
          </Col>
        ))}
      </Row>
    </Space>
  )
}
