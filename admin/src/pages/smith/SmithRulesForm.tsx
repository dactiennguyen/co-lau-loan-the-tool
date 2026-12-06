import { Button, Card, Col, Form, Row, Select, Space, Table, Typography } from 'antd'
import { DeleteOutlined, MinusOutlined, PlusOutlined } from '@ant-design/icons'
import { Hint, IntInput } from '@/components/config/fields'
import { ShareInput, usePins } from '@/components/config/ShareInput'
import { addRow, removeRow } from '@/lib/rebalance'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { searchLabel, useWorldRefs } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import type { PlusCap, Ratio, SmithRules, StatKey } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { FUSE_SLOTS, GEAR_KINDS, LEVEL_ANY, PLUS_MAX, stonesText, UPGRADE_SLOTS } from './smithMath'

const NEED_MAX = 2 ** 40

function RatioInput({ value, onChange, label }: { value: Ratio; onChange: (v: Ratio) => void; label: string }) {
  return (
    <Space size={4} align="center">
      <IntInput aria-label={`${label}: tử`} min={1} max={1000} width={76} value={value[0]} onChange={(v) => onChange([v, value[1]])} />
      <Typography.Text type="secondary">/</Typography.Text>
      <IntInput aria-label={`${label}: mẫu`} min={1} max={1000} width={76} value={value[1]} onChange={(v) => onChange([value[0], v])} />
      <Typography.Text type="secondary" className="num">
        = ×{(value[0] / Math.max(1, value[1])).toLocaleString('vi-VN', { maximumFractionDigits: 3 })}
      </Typography.Text>
    </Space>
  )
}

function PlusCapTable({ cfg, rows }: { cfg: ConfigDraft<SmithRules>; rows: PlusCap[] }) {
  const set = (fn: (d: PlusCap[]) => void) => mutate(cfg, (d) => fn(d.plus_cap))
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      <Table<Keyed<PlusCap>>
        rowKey="_key"
        size="small"
        pagination={false}
        dataSource={keyed(rows)}
        columns={[
          {
            title: 'Món cấp tới',
            render: (_, r, i) =>
              i === rows.length - 1 && r.max_level === LEVEL_ANY ? (
                <Typography.Text type="secondary">mọi cấp cao hơn</Typography.Text>
              ) : (
                <IntInput
                  size="small"
                  min={1}
                  max={LEVEL_ANY}
                  width={90}
                  value={r.max_level}
                  status={i > 0 && r.max_level <= rows[i - 1].max_level ? 'error' : undefined}
                  onChange={(v) => set((d) => void (d[i].max_level = v))}
                />
              ),
          },
          {
            title: 'Nâng tới',
            render: (_, r, i) => (
              <IntInput
                size="small"
                min={0}
                max={PLUS_MAX}
                width={80}
                prefix="+"
                value={r.plus}
                status={i > 0 && r.plus < rows[i - 1].plus ? 'error' : undefined}
                onChange={(v) => set((d) => void (d[i].plus = v))}
              />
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
                aria-label="Bỏ dòng"
                disabled={rows.length <= 1}
                onClick={() => set((d) => void d.splice(i, 1))}
              />
            ),
          },
        ]}
      />
      <Button
        size="small"
        icon={<PlusOutlined />}
        onClick={() =>
          set((d) => {
            // Chèn trước dòng "mọi cấp cao hơn" nếu có.
            const last = d[d.length - 1]
            const at = last?.max_level === LEVEL_ANY ? d.length - 1 : d.length
            const prev = d[at - 1]
            d.splice(at, 0, { max_level: (prev?.max_level ?? 0) + 50, plus: prev?.plus ?? 0 })
          })
        }
      >
        Thêm mốc
      </Button>
      <Hint>Món cấp ≤ mốc chỉ nâng tới cấp + đó; dòng cuối áp cho mọi cấp cao hơn. Mốc tăng dần, cấp + không giảm.</Hint>
    </Space>
  )
}

function SplitRows({ cfg, s }: { cfg: ConfigDraft<SmithRules>; s: SmithRules }) {
  const set = (fn: (d: SmithRules['split']) => void) => mutate(cfg, (d) => fn(d.split))
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      {GEAR_KINDS.map(({ kind, label }) => {
        const list = s.split[kind]
        return (
          <div key={kind}>
            <Typography.Text strong>{label}</Typography.Text>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, marginTop: 6 }}>
              {list.map((v, i) => (
                <IntInput
                  key={i}
                  size="small"
                  aria-label={`Tách đá ${label} +${i + 1}`}
                  prefix={<Typography.Text type="secondary">+{i + 1}</Typography.Text>}
                  min={0}
                  max={NEED_MAX}
                  width={112}
                  value={v}
                  title={stonesText(v)}
                  status={i > 0 && v < list[i - 1] ? 'error' : undefined}
                  onChange={(x) => set((d) => void (d[kind][i] = x))}
                />
              ))}
              <Button
                size="small"
                icon={<PlusOutlined />}
                aria-label={`Thêm cấp tách đá ${label}`}
                disabled={list.length >= PLUS_MAX}
                onClick={() => set((d) => void d[kind].push(d[kind][d[kind].length - 1] ?? 0))}
              />
              <Button
                size="small"
                icon={<MinusOutlined />}
                aria-label={`Bỏ cấp cuối tách đá ${label}`}
                disabled={!list.length}
                onClick={() => set((d) => void d[kind].pop())}
              />
            </div>
          </div>
        )
      })}
      <Hint>
        Giá trị (Đá cấp 1) nhận lại khi tách món +1, +2, … theo loại; không giảm. Quá số cấp trong bảng thì mỗi cấp cộng ⌈R ÷ 2⌉ của
        lần nâng đó.
      </Hint>
    </Space>
  )
}

const ELEMENT_NAMES: Record<number, string> = { 1: 'Hỏa', 2: 'Lôi', 4: 'Thủy' }

/** Chế tạo → Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục (docs/rules/smith.md#đổi-hệ-trang-bị). */
function PairJobs({ cfg, s }: { cfg: ConfigDraft<SmithRules>; s: SmithRules }) {
  const set = (fn: (d: SmithRules) => void) => mutate(cfg, fn)
  const rows = s.reelement ?? []
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Typography.Text strong>Đổi hệ trang bị: số Linh Châu theo cấp món</Typography.Text>
      {rows.map((r, i) => (
        <Space key={i} size={6} align="center">
          <Typography.Text type="secondary">Món cấp từ</Typography.Text>
          <IntInput
            aria-label={`Đổi hệ dòng ${i + 1}: cấp từ`}
            size="small"
            min={0}
            max={LEVEL_ANY}
            width={80}
            disabled={i === 0}
            status={i > 0 && r.min_level <= rows[i - 1].min_level ? 'error' : undefined}
            value={r.min_level}
            onChange={(v) => set((d) => void (d.reelement[i].min_level = v))}
          />
          <Typography.Text type="secondary">cần</Typography.Text>
          <IntInput
            aria-label={`Đổi hệ dòng ${i + 1}: số Linh Châu`}
            size="small"
            min={1}
            max={999}
            width={80}
            value={r.stones}
            onChange={(v) => set((d) => void (d.reelement[i].stones = v))}
          />
          <Typography.Text type="secondary">Linh Châu</Typography.Text>
        </Space>
      ))}
      <Hint>
        Linh Châu: {(s.linh_chau ?? []).map((l) => `#${l.item} → hệ ${ELEMENT_NAMES[l.element] ?? l.element}`).join(', ')}. Đổi hệ 100%, không tốn
        Xu, giữ cấp + và chỉ số; Linh Châu khoá thì món ra khoá (project đặt).
      </Hint>
      <Typography.Text strong>Ghép Nhẫn Luyện Ngục</Typography.Text>
      <Space size={6} align="center">
        <Typography.Text type="secondary">Tỉ lệ thành công</Typography.Text>
        <IntInput
          aria-label="Ghép Nhẫn Luyện Ngục: tỉ lệ"
          min={1}
          max={100}
          width={90}
          suffix="%"
          value={s.ring_rate}
          onChange={(v) => set((d) => void (d.ring_rate = v))}
        />
      </Space>
      <Hint>
        Tầng: {(s.ring_tiers ?? []).map((id) => `#${id}`).join(' → ')}. Miễn phí; 2 nhẫn cùng tầng còn nguyên độ bền; thất bại mất 1 nhẫn
        (nhẫn khoá mất trước).
      </Hint>
    </Space>
  )
}

const STATS: { value: StatKey; label: string }[] = [
  { value: 'power', label: 'Cường lực' },
  { value: 'inner', label: 'Nội lực' },
  { value: 'agility', label: 'Thân pháp' },
  { value: 'vitality', label: 'Thể lực' },
  { value: 'attack', label: 'Tấn công' },
  { value: 'defense', label: 'Phòng thủ' },
  { value: 'hp', label: 'Sinh lực' },
  { value: 'accuracy', label: 'Chính xác' },
  { value: 'evasion', label: 'Né tránh' },
  { value: 'crit', label: '% Chí mạng' },
  { value: 'absorb', label: '% Hấp thu sát thương' },
  { value: 'pierce', label: '% Đánh xuyên giáp' },
  { value: 'block', label: '% Cản đòn' },
  { value: 'attack_pct', label: '% Sức tấn công' },
  { value: 'hp_pct', label: '% Sinh lực' },
  { value: 'exp_pct', label: '% Kinh nghiệm' },
  { value: 'defense_pct', label: '% Phòng thủ' },
  { value: 'normal_vs_mob', label: '% Sát thương đánh thường lên quái' },
  { value: 'skill_vs_mob', label: '% Sát thương kỹ năng lên quái' },
]
const PETS = [
  { value: 423, label: 'Slime (#423)' },
  { value: 424, label: 'Chồn nhỏ (#424)' },
  { value: 425, label: 'Dơi nhỏ (#425)' },
]
const QUALITIES = ['Thường', 'Hiếm', 'Quý', 'Sử Thi']
const SPIRIT_POOL_MAX = 15

/** Linh thú: Khai Linh nâng thú +1, % mỗi lần theo phẩm chất, bộ chỉ số, Phóng sinh trả lại. */
function SpiritJobs({ cfg, s }: { cfg: ConfigDraft<SmithRules>; s: SmithRules }) {
  const set = (fn: (d: SmithRules) => void) => mutate(cfg, fn)
  const sp = s.spirit
  const pins = usePins()
  if (!sp) return null
  const weights = sp.pool.map((p) => p.weight)
  const pinned = pins.get('spirit')
  const setWeights = (d: SmithRules, w: number[]) => d.spirit.pool.forEach((p, j) => void (p.weight = w[j]))
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space size={6} align="center" wrap>
        <Typography.Text type="secondary">Mỗi lần Khai Linh tốn</Typography.Text>
        <IntInput
          aria-label="Khai Linh: số Khai Linh Đan mỗi lần"
          size="small"
          min={1}
          max={999}
          width={70}
          value={sp.cost}
          onChange={(v) => set((d) => void (d.spirit.cost = v))}
        />
        <Typography.Text type="secondary">Khai Linh Đan, tối đa +</Typography.Text>
        <IntInput
          aria-label="Khai Linh: cấp + tối đa"
          size="small"
          min={1}
          max={8}
          width={60}
          value={sp.max_level}
          onChange={(v) => set((d) => void (d.spirit.max_level = v))}
        />
      </Space>
      <Typography.Text strong>% mỗi lần Khai Linh theo phẩm chất của thú</Typography.Text>
      <Space size={6} align="center" wrap>
        {QUALITIES.map((q, i) => (
          <Space key={q} size={4} align="center">
            <Typography.Text type="secondary">{q}</Typography.Text>
            <IntInput
              aria-label={`Khai Linh: % mỗi lần, phẩm chất ${q}`}
              size="small"
              min={1}
              max={100}
              width={60}
              value={sp.step[i]}
              onChange={(v) => set((d) => void (d.spirit.step[i] = v))}
            />
          </Space>
        ))}
      </Space>
      <Typography.Text strong>Bộ chỉ số của Khai Linh</Typography.Text>
      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
        Mỗi lần Khai Linh ra đúng một chỉ số theo %: các dòng luôn cộng đủ 100% (dòng chỉ cho vài thú thì với thú khác % chia lại
        trên các dòng còn lại). Sửa % một dòng thì các dòng chưa ghim (đinh ghim) tăng giảm theo tỉ lệ; “w” là trọng số lưu lên
        server (100% = 10.000).
      </Typography.Text>
      {sp.pool.map((p, i) => (
        <Space key={i} size={6} align="center" wrap>
          <Select<StatKey>
            aria-label={`Chỉ số Khai Linh ${i + 1}`}
            size="small"
            style={{ width: 250 }}
            value={p.stat}
            options={STATS}
            onChange={(v) => set((d) => void (d.spirit.pool[i].stat = v))}
          />
          <ShareInput
            label={`Chỉ số Khai Linh ${i + 1}`}
            weights={weights}
            index={i}
            pinned={pinned}
            onPin={() => pins.toggle('spirit', i)}
            onChange={(w) => set((d) => setWeights(d, w))}
          />
          <Select<number[]>
            aria-label={`Chỉ số Khai Linh ${i + 1}: chỉ cho thú`}
            mode="multiple"
            size="small"
            allowClear
            placeholder="Mọi thú"
            style={{ minWidth: 200 }}
            value={p.pets ?? []}
            options={PETS}
            onChange={(v) =>
              set((d) => {
                if (v.length) d.spirit.pool[i].pets = v
                else delete d.spirit.pool[i].pets
              })
            }
          />
          <Button
            size="small"
            aria-label={`Xoá chỉ số Khai Linh ${i + 1}`}
            icon={<DeleteOutlined />}
            disabled={sp.pool.length <= 1}
            onClick={() => {
              set((d) => {
                const w = removeRow(d.spirit.pool.map((x) => x.weight), i, pinned)
                d.spirit.pool.splice(i, 1)
                setWeights(d, w)
              })
              pins.remove('spirit', i)
            }}
          />
        </Space>
      ))}
      <Button
        size="small"
        icon={<PlusOutlined />}
        disabled={sp.pool.length >= SPIRIT_POOL_MAX}
        onClick={() =>
          set((d) => {
            const w = addRow(d.spirit.pool.map((x) => x.weight), pinned)
            d.spirit.pool.push({ stat: 'defense_pct', weight: 0 })
            setWeights(d, w)
          })
        }
      >
        Thêm chỉ số
      </Button>
      <Space size={6} align="center">
        <Typography.Text type="secondary">Phóng sinh trả lại</Typography.Text>
        <IntInput
          aria-label="Phóng sinh: Khai Linh Đan trả lại mỗi cấp +"
          min={0}
          max={99}
          width={80}
          value={sp.release_refund}
          onChange={(v) => set((d) => void (d.spirit.release_refund = v))}
        />
        <Typography.Text type="secondary">Khai Linh Đan mỗi cấp +</Typography.Text>
      </Space>
      <Hint>
        Vật phẩm: Khai Linh Đan #{sp.pill}, Tẩy Linh Phù #{sp.wash}. Khai Linh 100%: thú +1, thêm % một chỉ số bốc theo trọng số, trùng chỉ
        số thì cộng dồn. Tẩy Linh dùng 1 Tẩy Linh Phù đưa thú về +0. Bản gốc: thú Thường 3% mỗi cấp, tối đa +8 (đo từ ảnh); % của
        phẩm chất khác và trọng số là project đặt. Đổi thứ tự hay xoá chỉ số thì dòng của thú đã Khai Linh đổi theo.
      </Hint>
    </Space>
  )
}

/** Hệ số theo loại, Cẩn thận, giới hạn đá và luyện đá, mốc cấp + tối đa, bảng tách đá, Đổi hệ, Ghép Nhẫn. */
export function SmithRulesForm({ cfg }: { cfg: ConfigDraft<SmithRules> }) {
  const refs = useWorldRefs()
  const s = cfg.draft
  if (!s) return null
  const set = (fn: (d: SmithRules) => void) => mutate(cfg, fn)
  const fuseBad = s.fuse_min > s.fuse_max
  return (
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={12}>
        <Card size="small" title="Hệ số và giới hạn">
          <Form layout="vertical">
            <Form.Item label="NPC Pháp sư" extra="0 là không có Pháp sư (tắt nâng cấp, luyện, tách đá)" style={{ marginBottom: 12 }}>
              <Select
                showSearch={searchLabel}
                value={s.npc}
                onChange={(v) => set((d) => void (d.npc = v))}
                options={[{ value: 0, label: 'Không có (tắt)' }, ...refs.npcOptions]}
                style={{ maxWidth: 360 }}
              />
            </Form.Item>
            <Form.Item label="R vũ khí ở dòng theo loại" extra="R vũ khí = R × tử ÷ mẫu" style={{ marginBottom: 12 }}>
              <RatioInput label="R vũ khí" value={s.typed_weapon} onChange={(v) => set((d) => void (d.typed_weapon = v))} />
            </Form.Item>
            <Form.Item label="R áo, nón, giày ở dòng theo loại" style={{ marginBottom: 12 }}>
              <RatioInput label="R áo" value={s.typed_armor} onChange={(v) => set((d) => void (d.typed_armor = v))} />
            </Form.Item>
            <Form.Item label="Cẩn thận nhân tỉ lệ" extra="Tử ≥ mẫu; tỉ lệ sau khi nhân tối đa 100%" style={{ marginBottom: 12 }}>
              <RatioInput label="Cẩn thận" value={s.careful} onChange={(v) => set((d) => void (d.careful = v))} />
            </Form.Item>
            <Space wrap size={16} align="start">
              <Form.Item label="Đá tối đa mỗi lần nâng" style={{ marginBottom: 12 }}>
                <IntInput min={1} max={UPGRADE_SLOTS} value={s.upgrade_stones} onChange={(v) => set((d) => void (d.upgrade_stones = v))} />
              </Form.Item>
              <Form.Item
                label="Luyện đá: số viên"
                validateStatus={fuseBad ? 'error' : undefined}
                help={fuseBad ? 'Tối thiểu không được lớn hơn tối đa' : `từ 2 tới ${FUSE_SLOTS} (ô đá của client)`}
                style={{ marginBottom: 12 }}
              >
                <Space size={4}>
                  <IntInput aria-label="Luyện đá tối thiểu" min={2} max={FUSE_SLOTS} width={76} value={s.fuse_min} onChange={(v) => set((d) => void (d.fuse_min = v))} />
                  <Typography.Text type="secondary">–</Typography.Text>
                  <IntInput aria-label="Luyện đá tối đa" min={2} max={FUSE_SLOTS} width={76} value={s.fuse_max} onChange={(v) => set((d) => void (d.fuse_max = v))} />
                </Space>
              </Form.Item>
              <Form.Item label="Luyện cần tỉ lệ trên" style={{ marginBottom: 12 }}>
                <IntInput min={0} max={99} width={90} suffix="%" value={s.fuse_min_rate} onChange={(v) => set((d) => void (d.fuse_min_rate = v))} />
              </Form.Item>
            </Space>
          </Form>
        </Card>
      </Col>
      <Col xs={24} xl={12}>
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Card size="small" title="Cấp + tối đa theo cấp món">
            <PlusCapTable cfg={cfg} rows={s.plus_cap} />
          </Card>
          <Card size="small" title="Tách đá">
            <SplitRows cfg={cfg} s={s} />
          </Card>
          <Card size="small" title="Đổi hệ, Ghép Nhẫn Luyện Ngục">
            <PairJobs cfg={cfg} s={s} />
          </Card>
          <Card size="small" title="Linh thú (Khai Linh, Tẩy Linh, Phóng sinh)">
            <SpiritJobs cfg={cfg} s={s} />
          </Card>
        </Space>
      </Col>
    </Row>
  )
}
