import { Alert, Button, Card, Col, Form, Row, Space, Switch, Table, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain, Rate, barColor } from '@/components/config/Explain'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { PercentSlider } from '@/components/config/PercentSlider'
import { ShareWheel } from '@/components/config/ShareDonut'
import { usePins } from '@/components/config/ShareInput'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { GEM_KINDS, GEM_LIMITS, gemDefault, gemOf, gemProblems, setMaxLevel, starPercent } from '@/lib/gems'
import { mutate } from '@/pages/drops/BandsEditor'
import type { GemItems, GemRules, SmithRules } from '@/types'

type Cfg = ConfigDraft<SmithRules>
type SetGem = (fn: (g: GemRules) => void) => void

const FEE_MAX = GEM_LIMITS.feeMax
const KIND_NAMES = GEM_KINDS.map((k) => k.name)
const KIND_COLORS = GEM_KINDS.map((_, i) => barColor(i))
const levels = (g: GemRules) => Array.from({ length: g.max_level }, (_, i) => i)

/**
 * Tab Bảo thạch (`smith.gem`, docs/remake/bao-thach-impl.md mục 2): chung, chỉ số đá, Chế Tạo, Đục lỗ, Khảm / Tháo, Nâng
 * sao, Dung hợp, vật phẩm. Bản đang chạy không có `gem` thì hiện mặc định của server; sửa một ô là chép cả bảng vào nháp.
 */
export function GemTab({ cfg }: { cfg: Cfg }) {
  const s = cfg.draft
  const pins = usePins()
  const g = s ? gemOf(s) : null
  const names = useItemNames(g ? [...Object.values(g.items), ...g.holes.map((h) => h.item)] : [])
  if (!s || !g) return null
  const set: SetGem = (fn) =>
    mutate(cfg, (d) => {
      d.gem ??= gemDefault()
      fn(d.gem)
    })
  const problems = gemProblems(g)
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Explain title="Bảo thạch tính thế nào">
        Món (6 ô trang bị và cánh) đục lỗ rồi khảm bảo thạch vào; mỗi viên cộng thẳng chỉ số theo loại và cấp (bảng dưới). Nâng sao
        cộng thêm % cho <b>mọi</b> dòng của món (gốc, +N, đá), làm tròn xuống. Đục lỗ, Nâng sao, Khảm luôn thành công và làm món bị
        khoá giao dịch; tháo đá tốn Kim theo bảng (0 là miễn phí), viên tháo ra luôn khoá. Chế Tạo Bảo Thạch ra 1 viên, loại theo tỉ lệ; Dung hợp
        2–4 viên cùng loại cùng cấp ra 1 viên cấp kế, thất bại còn 1 viên, miễn phí. Lưu xong người online nhận luật mới ngay.
      </Explain>
      {!s.gem && (
        <Alert
          type="info"
          showIcon
          title="Bản đang chạy chưa có bảng Bảo thạch: đang hiện mặc định của server. Sửa một ô thì cả bảng vào bản nháp, Áp dụng mới lưu."
        />
      )}
      {problems.length > 0 && <Alert type="error" showIcon title="Server sẽ không nhận" description={problems.join('; ')} />}
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={8}>
          <GeneralCard g={g} set={set} />
        </Col>
        <Col xs={24} xl={16}>
          <FuseCard g={g} set={set} />
        </Col>
      </Row>
      <StatsCard g={g} set={set} />
      <Card size="small" title="Chế Tạo Bảo Thạch">
        <Row gutter={[24, 16]}>
          <Col xs={24} xl={10}>
            <CraftTable g={g} set={set} />
          </Col>
          <Col xs={24} xl={14}>
            <Typography.Text strong>Tỉ lệ ra từng loại</Typography.Text>
            <div style={{ marginTop: 8 }}>
              <ShareWheel
                names={KIND_NAMES}
                colors={KIND_COLORS}
                weights={g.craft_weights}
                onChange={(w) => set((d) => void (d.craft_weights = w))}
                pins={pins}
                pinKey="gem-craft"
                label="Chế Tạo Bảo Thạch"
                caption="10 loại"
                nameWidth={84}
                sliderWidth={110}
              />
            </div>
          </Col>
        </Row>
      </Card>
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={12}>
          <HolesCard g={g} set={set} names={names} />
        </Col>
        <Col xs={24} xl={12}>
          <InlayCard g={g} set={set} />
        </Col>
      </Row>
      <StarsCard g={g} set={set} />
      <ItemsCard g={g} set={set} names={names} />
    </Space>
  )
}

function GeneralCard({ g, set }: { g: GemRules; set: SetGem }) {
  return (
    <Card size="small" title="Chung" style={{ height: '100%' }}>
      <Form layout="vertical">
        <Form.Item
          label="Cấp đá tối đa"
          extra="Đổi số cấp thì mọi bảng theo cấp thêm hay bớt cột (cột thêm chép số cột cuối). Hạ cấp: đá đã có cao hơn vẫn giữ, chỉ số tính như cấp cuối, tháo theo giá cấp cuối, nhưng tháo ra rồi không khảm lại hay dung hợp được. Nên chỉ tăng, không hạ khi đã mở."
          style={{ marginBottom: 12 }}
        >
          <IntInput
            aria-label="Cấp đá tối đa"
            min={1}
            max={GEM_LIMITS.levelMax}
            width={90}
            value={g.max_level}
            onChange={(v) => set((d) => Object.assign(d, setMaxLevel(d, v)))}
          />
        </Form.Item>
        <Form.Item label="Khảm trùng loại" extra="Bật: một món khảm được nhiều viên cùng loại" style={{ marginBottom: 0 }}>
          <Switch
            aria-label="Khảm trùng loại"
            checked={g.allow_same_kind}
            checkedChildren="Cho"
            unCheckedChildren="Không"
            onChange={(v) => set((d) => void (d.allow_same_kind = v))}
          />
        </Form.Item>
      </Form>
    </Card>
  )
}

function FuseCard({ g, set }: { g: GemRules; set: SetGem }) {
  return (
    <Card size="small" title="Dung hợp: tỉ lệ thành công" style={{ height: '100%' }}>
      <Space orientation="vertical" size={8}>
        {[2, 3, 4].map((n, i) => (
          <Space key={n} size={12} align="center">
            <Typography.Text style={{ display: 'inline-block', width: 56 }}>{n} viên</Typography.Text>
            <PercentSlider
              label={`Dung hợp ${n} viên`}
              digits={0}
              floor={0.01}
              value={g.fuse_rates[i] / 100}
              onChange={(v) => set((d) => void (d.fuse_rates[i] = Math.max(1, Math.min(100, Math.round(v * 100)))))}
            />
          </Space>
        ))}
        <Hint>Miễn phí. Thất bại: mất hết, còn lại 1 viên cùng cấp. Đá cấp tối đa không dung hợp được.</Hint>
      </Space>
    </Card>
  )
}

function StatsCard({ g, set }: { g: GemRules; set: SetGem }) {
  return (
    <Card size="small" title="Chỉ số một viên (cộng thẳng, mọi bậc đồ như nhau)">
      <Table
        rowKey="id"
        size="small"
        pagination={false}
        scroll={{ x: 'max-content' }}
        dataSource={GEM_KINDS.map((k, i) => ({ ...k, i }))}
        columns={[
          {
            title: 'Loại',
            fixed: 'left',
            render: (_, k) => (
              <span>
                <b style={{ color: KIND_COLORS[k.i] }}>{k.name}</b>
                <Typography.Text type="secondary" style={{ fontSize: 12, marginLeft: 6 }}>
                  +{k.stat}
                </Typography.Text>
              </span>
            ),
          },
          ...levels(g).map((l) => ({
            title: `Cấp ${l + 1}`,
            render: (_: unknown, k: { i: number; name: string }) => {
              const row = g.stats[k.i] ?? []
              return (
                <IntInput
                  size="small"
                  aria-label={`${k.name} cấp ${l + 1}`}
                  min={0}
                  max={GEM_LIMITS.statMax}
                  width={84}
                  value={row[l] ?? 0}
                  status={l > 0 && (row[l] ?? 0) < (row[l - 1] ?? 0) ? 'warning' : undefined}
                  onChange={(v) => set((d) => void ((d.stats[k.i] ??= [])[l] = v))}
                />
              )
            },
          })),
        ]}
      />
      <Hint>Ô vàng: cấp cao nhỏ hơn cấp dưới (server vẫn nhận). Chỉ số món có sao thì cả phần đá cũng được nhân % sao.</Hint>
    </Card>
  )
}

function CraftTable({ g, set }: { g: GemRules; set: SetGem }) {
  return (
    <Table
      rowKey={(l) => l}
      size="small"
      pagination={false}
      dataSource={levels(g)}
      columns={[
        { title: 'Ra', render: (_, l) => <b>Cấp {l + 1}</b> },
        ...(['blood', 'gold'] as const).map((key) => ({
          title: key === 'blood' ? 'Huyết Thạch' : 'Kim Thạch',
          render: (_: unknown, l: number) => (
            <IntInput
              size="small"
              aria-label={`Chế cấp ${l + 1}: ${key === 'blood' ? 'Huyết Thạch' : 'Kim Thạch'}`}
              min={1}
              max={65535}
              width={90}
              value={g.craft[l]?.[key] ?? 1}
              onChange={(v) => set((d) => void (d.craft[l][key] = v))}
            />
          ),
        })),
        {
          title: 'Xu',
          render: (_, l) => (
            <IntInput
              size="small"
              aria-label={`Chế cấp ${l + 1}: Xu`}
              min={0}
              max={FEE_MAX}
              width={120}
              value={g.craft[l]?.fee ?? 0}
              onChange={(v) => set((d) => void (d.craft[l].fee = v))}
            />
          ),
        },
      ]}
    />
  )
}

function HolesCard({ g, set, names }: { g: GemRules; set: SetGem; names: ReturnType<typeof useItemNames> }) {
  const total = g.holes.reduce((a, h) => a + h.fee, 0)
  return (
    <Card size="small" title="Đục lỗ" style={{ height: '100%' }}>
      <Space orientation="vertical" size={6} style={{ width: '100%' }}>
        <Table
          rowKey={(_, i) => String(i)}
          size="small"
          pagination={false}
          dataSource={g.holes}
          columns={[
            { title: 'Lỗ', width: 50, render: (_, __, i) => <b>{i + 1}</b> },
            {
              title: 'Búa',
              render: (_, h, i) => (
                <ItemSelect
                  aria-label={`Lỗ ${i + 1}: búa`}
                  names={names}
                  value={h.item || null}
                  onChange={(v) => set((d) => void (d.holes[i].item = v))}
                  style={{ width: '100%', minWidth: 180 }}
                />
              ),
            },
            {
              title: 'Số búa',
              width: 100,
              render: (_, h, i) => (
                <IntInput size="small" aria-label={`Lỗ ${i + 1}: số búa`} min={1} max={GEM_LIMITS.stepCountMax} width={80} value={h.count} onChange={(v) => set((d) => void (d.holes[i].count = v))} />
              ),
            },
            {
              title: 'Xu',
              width: 140,
              render: (_, h, i) => (
                <IntInput size="small" aria-label={`Lỗ ${i + 1}: Xu`} min={0} max={FEE_MAX} width={120} value={h.fee} onChange={(v) => set((d) => void (d.holes[i].fee = v))} />
              ),
            },
            {
              title: '',
              width: 44,
              render: (_, __, i) => (
                <Button
                  type="text"
                  danger
                  size="small"
                  icon={<DeleteOutlined />}
                  aria-label={`Bỏ lỗ ${i + 1}`}
                  disabled={g.holes.length <= 1 || i !== g.holes.length - 1}
                  onClick={() => set((d) => void d.holes.pop())}
                />
              ),
            },
          ]}
        />
        <Space wrap>
          <Button
            size="small"
            icon={<PlusOutlined />}
            disabled={g.holes.length >= GEM_LIMITS.holesMax}
            onClick={() => set((d) => void d.holes.push({ ...(d.holes[d.holes.length - 1] ?? { item: d.items.hammer, count: 1, fee: 0 }) }))}
          >
            Thêm lỗ
          </Button>
          <Hint>
            Số dòng là số lỗ tối đa (1–{GEM_LIMITS.holesMax}); bỏ được dòng cuối. Đủ {g.holes.length} lỗ tốn {fmt(total)} Xu.
          </Hint>
        </Space>
      </Space>
    </Card>
  )
}

function InlayCard({ g, set }: { g: GemRules; set: SetGem }) {
  return (
    <Card size="small" title="Khảm và tháo (theo cấp đá)" style={{ height: '100%' }}>
      <Table
        rowKey={(l) => l}
        size="small"
        pagination={false}
        dataSource={levels(g)}
        columns={[
          { title: 'Cấp đá', render: (_, l) => <b>Cấp {l + 1}</b> },
          {
            title: 'Khảm (Xu)',
            render: (_, l) => (
              <IntInput
                size="small"
                aria-label={`Khảm đá cấp ${l + 1}: Xu`}
                min={0}
                max={FEE_MAX}
                width={120}
                value={g.inlay_fee[l] ?? 0}
                onChange={(v) => set((d) => void (d.inlay_fee[l] = v))}
              />
            ),
          },
          {
            title: 'Tháo (Kim)',
            render: (_, l) => (
              <IntInput
                size="small"
                aria-label={`Tháo đá cấp ${l + 1}: Kim`}
                min={0}
                max={FEE_MAX}
                width={100}
                value={g.unsocket_kim[l] ?? 0}
                onChange={(v) => set((d) => void (d.unsocket_kim[l] = v))}
              />
            ),
          },
        ]}
      />
      <Hint>Khảm vào lỗ trống đầu tiên. Viên tháo ra luôn khoá.</Hint>
    </Card>
  )
}

function StarsCard({ g, set }: { g: GemRules; set: SetGem }) {
  const fee = g.stars.reduce((a, s) => a + s.fee, 0)
  const stones = g.stars.reduce((a, s) => a + s.count, 0)
  return (
    <Card size="small" title="Nâng sao">
      <Space orientation="vertical" size={6} style={{ width: '100%' }}>
        <Table
          rowKey={(_, i) => String(i)}
          size="small"
          pagination={false}
          dataSource={g.stars}
          columns={[
            { title: 'Sao', width: 60, render: (_, __, i) => <b>★{i + 1}</b> },
            {
              title: 'Đá Tăng Sao',
              render: (_, st, i) => (
                <IntInput size="small" aria-label={`Sao ${i + 1}: Đá Tăng Sao`} min={1} max={GEM_LIMITS.stepCountMax} width={90} value={st.count} onChange={(v) => set((d) => void (d.stars[i].count = v))} />
              ),
            },
            {
              title: 'Xu',
              render: (_, st, i) => (
                <IntInput size="small" aria-label={`Sao ${i + 1}: Xu`} min={0} max={FEE_MAX} width={120} value={st.fee} onChange={(v) => set((d) => void (d.stars[i].fee = v))} />
              ),
            },
            {
              title: 'Chỉ số món thêm',
              render: (_, st, i) => (
                <IntInput size="small" aria-label={`Sao ${i + 1}: % chỉ số`} min={0} max={100} width={90} suffix="%" value={st.pct} onChange={(v) => set((d) => void (d.stars[i].pct = v))} />
              ),
            },
            {
              title: 'Cộng dồn',
              render: (_, __, i) => (
                <Typography.Text className="num" type="secondary">
                  +{starPercent(g, i + 1)}%
                </Typography.Text>
              ),
            },
            {
              title: '',
              width: 44,
              render: (_, __, i) => (
                <Button
                  type="text"
                  danger
                  size="small"
                  icon={<DeleteOutlined />}
                  aria-label={`Bỏ sao ${i + 1}`}
                  disabled={g.stars.length <= 1 || i !== g.stars.length - 1}
                  onClick={() => set((d) => void d.stars.pop())}
                />
              ),
            },
          ]}
        />
        <Space wrap>
          <Button
            size="small"
            icon={<PlusOutlined />}
            disabled={g.stars.length >= GEM_LIMITS.starsMax}
            onClick={() => set((d) => void d.stars.push({ ...(d.stars[d.stars.length - 1] ?? { count: 1, fee: 0, pct: 1 }) }))}
          >
            Thêm sao
          </Button>
          <Hint>
            Luôn thành công. Số dòng là số sao tối đa (1–{GEM_LIMITS.starsMax}). Đủ {g.stars.length} sao tốn {fmt(stones)} Đá Tăng Sao,{' '}
            {fmt(fee)} Xu, chỉ số món <Rate pct={100 + starPercent(g, g.stars.length)} text={`×${((100 + starPercent(g, g.stars.length)) / 100).toLocaleString("vi-VN")}`} />.
          </Hint>
        </Space>
      </Space>
    </Card>
  )
}

const ITEM_FIELDS: { key: keyof GemItems; label: string; extra?: string }[] = [
  { key: 'gem_first', label: 'Bảo thạch loại 1', extra: 'Loại k là mã này + k − 1 (10 mã liền nhau)' },
  { key: 'hammer', label: 'Búa Đục Lỗ' },
  { key: 'hammer_top', label: 'Búa Đục Lỗ Đặc Biệt' },
  { key: 'star_stone', label: 'Đá Tăng Sao' },
  { key: 'blood', label: 'Huyết Thạch' },
  { key: 'gold', label: 'Kim Thạch' },
]

function ItemsCard({ g, set, names }: { g: GemRules; set: SetGem; names: ReturnType<typeof useItemNames> }) {
  return (
    <Card size="small" title="Vật phẩm">
      <Alert
        type="warning"
        showIcon
        style={{ marginBottom: 12 }}
        title="Mã cố định: app nhận bảo thạch, búa, Đá Tăng Sao, Huyết / Kim Thạch theo các mã này, đổi mã sẽ làm lệch loại đá người chơi đang có. Server từ chối khi lưu mã khác."
      />
      <Row gutter={[16, 8]}>
        {ITEM_FIELDS.map(({ key, label, extra }) => (
          <Col key={key} xs={24} md={12} xl={8}>
            <Form layout="vertical">
              <Form.Item label={label} extra={extra} style={{ marginBottom: 8 }}>
                <ItemSelect
                  aria-label={`Bảo thạch: ${label}`}
                  names={names}
                  value={g.items[key] || null}
                  disabled
                  onChange={(v) => set((d) => void (d.items[key] = v))}
                  style={{ width: '100%' }}
                />
              </Form.Item>
            </Form>
          </Col>
        ))}
      </Row>
    </Card>
  )
}
