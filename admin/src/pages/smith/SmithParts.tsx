import { Button, Card, Form, Select, Space, Table, Typography } from 'antd'
import { DeleteOutlined, MinusOutlined, PlusOutlined } from '@ant-design/icons'
import { Hint, IntInput } from '@/components/config/fields'
import { ShareInput, usePins } from '@/components/config/ShareInput'
import { addRow, removeRow } from '@/lib/rebalance'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { OneIn, RateLegend, ShareBar, barColor, rateInput } from '@/components/config/Explain'
import { mutate } from '@/pages/drops/BandsEditor'
import type { PlusCap, Ratio, SmithRules, StatKey } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { useAllItems, useItemNames } from '@/components/config/ItemSelect'
import { itemName } from '@/lib/constants'
import { GEAR_KINDS, GEAR_PLUS_MAX, LEVEL_ANY, plusMaxOf, PLUS_MAX, splitTable, stonesText } from './smithMath'

const NEED_MAX = 2 ** 40

export function RatioInput({ value, onChange, label }: { value: Ratio; onChange: (v: Ratio) => void; label: string }) {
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

/** Trần cấp + theo cấp món: `plus_cap` của mọi món, hay `weapon_plus_cap` của vũ khí (chỉ vũ khí được quá +16). */
export function PlusCapTable({ cfg, rows, of }: { cfg: ConfigDraft<SmithRules>; rows: PlusCap[]; of: 'plus_cap' | 'weapon_plus_cap' }) {
  const set = (fn: (d: PlusCap[]) => void) => mutate(cfg, (d) => fn((d[of] ??= [])))
  const top = of === 'weapon_plus_cap' ? PLUS_MAX : GEAR_PLUS_MAX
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
                max={top}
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

export function SplitRows({ cfg, s }: { cfg: ConfigDraft<SmithRules>; s: SmithRules }) {
  const set = (fn: (d: SmithRules['split']) => void) => mutate(cfg, (d) => fn(d.split))
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      {GEAR_KINDS.map(({ kind, label }) => {
        const list = s.split[kind] ?? []
        // Cánh, cải trang: bảng trống thì tách như áo, như cánh; nút thêm đầu tiên chép bảng đó làm điểm bắt đầu.
        const asOther = !list.length && (kind === 'wing' ? 'áo, nón, giày' : kind === 'costume' ? 'cánh' : undefined)
        return (
          <div key={kind}>
            <Typography.Text strong>{label}</Typography.Text>
            {asOther && (
              <Typography.Text type="secondary" style={{ marginLeft: 8 }}>
                đang tách như {asOther}
              </Typography.Text>
            )}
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
                  onChange={(x) => set((d) => void ((d[kind] ??= [])[i] = x))}
                />
              ))}
              <Button
                size="small"
                icon={<PlusOutlined />}
                aria-label={asOther ? `Đặt bảng tách đá riêng cho ${label.toLowerCase()} (chép bảng ${asOther})` : `Thêm cấp tách đá ${label}`}
                disabled={list.length >= plusMaxOf(kind)}
                onClick={() =>
                  set((d) => {
                    const t = (d[kind] ??= [])
                    if (asOther) t.push(...splitTable(s, kind))
                    else t.push(t[t.length - 1] ?? 0)
                  })
                }
              />
              <Button
                size="small"
                icon={<MinusOutlined />}
                aria-label={`Bỏ cấp cuối tách đá ${label}`}
                disabled={!list.length}
                onClick={() => set((d) => void d[kind]?.pop())}
              />
            </div>
          </div>
        )
      })}
      <Hint>
        Giá trị (Đá cấp 1) nhận lại khi tách món +1, +2, … theo loại; không giảm. Quá số cấp trong bảng thì mỗi cấp cộng ⌈R ÷ 2⌉ của
        lần nâng đó. Cánh để trống thì tách như áo, nón, giày; bỏ hết số của cánh để quay lại như áo.
      </Hint>
    </Space>
  )
}

const ELEMENT_NAMES: Record<number, string> = { 1: 'Hỏa', 2: 'Lôi', 4: 'Thủy' }

/** Chế tạo → Đổi hệ trang bị (docs/rules/smith.md#đổi-hệ-trang-bị). */
export function ReelementRows({ cfg, s }: { cfg: ConfigDraft<SmithRules>; s: SmithRules }) {
  const set = (fn: (d: SmithRules) => void) => mutate(cfg, fn)
  const names = useItemNames((s.linh_chau ?? []).map((l) => l.item))
  const rows = s.reelement ?? []
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Typography.Text strong>Số Linh Châu theo cấp món</Typography.Text>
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
        Linh Châu: {(s.linh_chau ?? []).map((l) => `${itemName(l.item, names.get(l.item)?.name)} → hệ ${ELEMENT_NAMES[l.element] ?? l.element}`).join(', ')}. Đổi hệ 100%, không tốn
        Xu, giữ cấp + và chỉ số; Linh Châu khoá thì món ra khoá (project đặt).
      </Hint>
    </Space>
  )
}

/** Chế tạo → Ghép Nhẫn Luyện Ngục (docs/rules/smith.md#ghép-nhẫn-luyện-ngục). */
export function RingRows({ cfg, s }: { cfg: ConfigDraft<SmithRules>; s: SmithRules }) {
  const set = (fn: (d: SmithRules) => void) => mutate(cfg, fn)
  const names = useItemNames(s.ring_tiers ?? [])
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Space size={6} align="center">
        <Typography.Text type="secondary">Tỉ lệ thành công</Typography.Text>
        <IntInput
          aria-label="Ghép Nhẫn Luyện Ngục: tỉ lệ"
          min={1}
          max={100}
          width={90}
          suffix="%"
          {...rateInput(s.ring_rate)}
          value={s.ring_rate}
          onChange={(v) => set((d) => void (d.ring_rate = v))}
        />
      </Space>
      <Hint>
        Tầng: {(s.ring_tiers ?? []).map((id) => itemName(id, names.get(id)?.name)).join(' → ')}. Miễn phí; 2 nhẫn cùng tầng còn nguyên độ bền; thất bại mất 1 nhẫn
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
const SPIRIT_POOL_MAX = 14

/** Linh thú: Khai Linh nâng thú +1, % mỗi lần, bộ chỉ số, Phóng sinh trả lại. */
export function SpiritJobs({ cfg, s }: { cfg: ConfigDraft<SmithRules>; s: SmithRules }) {
  const set = (fn: (d: SmithRules) => void) => mutate(cfg, fn)
  const sp = s.spirit
  const pins = usePins()
  const names = useItemNames(sp ? [sp.pill, sp.wash, sp.keep] : [])
  // Mọi món ô thú cưng của server (món mới thêm vào world.toml tự có), không ghi sẵn danh sách.
  const all = useAllItems()
  const pets = (all.data ?? []).filter((d) => d.slot === 'pet').map((d) => ({ value: d.id, label: `${d.name} (#${d.id})` }))
  if (!sp) return null
  const weights = sp.pool.map((p) => p.weight)
  const total = weights.reduce((a, w) => a + w, 0)
  const pinned = pins.get('spirit')
  const setWeights = (d: SmithRules, w: number[]) => d.spirit.pool.forEach((p, j) => void (p.weight = w[j]))
  const pill = itemName(sp.pill, names.get(sp.pill)?.name)
  const wash = itemName(sp.wash, names.get(sp.wash)?.name)
  const keep = itemName(sp.keep, names.get(sp.keep)?.name)
  const statLabel = (k: StatKey) => STATS.find((x) => x.value === k)?.label ?? k
  type PoolRow = SmithRules['spirit']['pool'][number]
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card size="small" title="Khai Linh">
        <Form layout="vertical">
          <Space wrap size={[32, 0]} align="start">
            <Form.Item label={`Tốn mỗi lần (${pill})`} extra="Khai Linh luôn thành công" style={{ marginBottom: 12 }}>
              <IntInput aria-label="Khai Linh: số Khai Linh Đan mỗi lần" min={1} max={999} width={100} suffix="viên" value={sp.cost} onChange={(v) => set((d) => void (d.spirit.cost = v))} />
            </Form.Item>
            <Form.Item label="Cấp + tối đa" extra="Thú tới mốc này thì không Khai Linh tiếp" style={{ marginBottom: 12 }}>
              <IntInput aria-label="Khai Linh: cấp + tối đa" min={1} max={8} width={80} prefix="+" value={sp.max_level} onChange={(v) => set((d) => void (d.spirit.max_level = v))} />
            </Form.Item>
            <Form.Item label="Tối đa mỗi dòng" extra={`${sp.line_max * sp.step}% một dòng; dòng đủ thì lần sau vào dòng khác. 3 dòng phải chứa đủ +${sp.max_level}`} style={{ marginBottom: 12 }}>
              <IntInput aria-label="Khai Linh: số lần tối đa mỗi dòng" min={1} max={8} width={100} suffix="lần" value={sp.line_max} onChange={(v) => set((d) => void (d.spirit.line_max = v))} />
            </Form.Item>
            <Form.Item label={`Phóng sinh trả lại (${pill})`} extra={`Mỗi cấp + của thú; thú +${sp.max_level} trả ${sp.release_refund * sp.max_level} viên`} style={{ marginBottom: 12 }}>
              <IntInput aria-label="Phóng sinh: Khai Linh Đan trả lại mỗi cấp +" min={0} max={99} width={100} suffix="viên" value={sp.release_refund} onChange={(v) => set((d) => void (d.spirit.release_refund = v))} />
            </Form.Item>
            <Form.Item label="% chỉ số thêm mỗi lần" extra={`Mọi thú như nhau; tới +${sp.max_level}: tổng +${sp.step * sp.max_level}%`} style={{ marginBottom: 12 }}>
              <IntInput aria-label="Khai Linh: % mỗi lần" min={1} max={100} width={80} suffix="%" value={sp.step} onChange={(v) => set((d) => void (d.spirit.step = v))} />
            </Form.Item>
          </Space>
        </Form>
      </Card>
      <Card size="small" title="Chỉ số được cộng (bốc một dòng mỗi lần Khai Linh)">
        <Space orientation="vertical" size={8} style={{ width: '100%' }}>
          <Hint>
            Các dòng luôn cộng đủ 100%. Dòng chỉ cho vài thú thì với thú khác % chia lại trên các dòng còn lại. Kéo thanh hay gõ % một dòng thì các
            dòng chưa ghim (đinh ghim) tăng giảm theo tỉ lệ; “w” là trọng số lưu lên server (100% = 10.000). Trùng chỉ số thì cộng dồn.
          </Hint>
          <RateLegend />
          <ShareBar parts={sp.pool.map((p, i) => ({ key: i, label: statLabel(p.stat), value: p.weight, color: barColor(i) }))} />
          <Table<Keyed<PoolRow>>
            rowKey="_key"
            size="small"
            pagination={false}
            dataSource={keyed(sp.pool)}
            scroll={{ x: 'max-content' }}
            columns={[
              {
                title: 'Chỉ số',
                key: 'stat',
                render: (_, p, i) => (
                  <Select<StatKey> aria-label={`Chỉ số Khai Linh ${i + 1}`} size="small" style={{ width: 250 }} value={p.stat} options={STATS} onChange={(v) => set((d) => void (d.spirit.pool[i].stat = v))} />
                ),
              },
              {
                title: '% ra mỗi lần',
                key: 'share',
                render: (_, p, i) => (
                  <Space orientation="vertical" size={0}>
                    <ShareInput label={`Chỉ số Khai Linh ${i + 1}`} weights={weights} index={i} pinned={pinned} onPin={() => pins.toggle('spirit', i)} onChange={(w) => set((d) => setWeights(d, w))} />
                    {/* Có dòng chỉ cho vài thú thì % thật của từng thú khác nhau: số ở đây là của thú có mọi dòng. */}
                    {total > 0 && <OneIn p={p.weight / total} unit={sp.pool.some((x) => x.pets?.length) ? 'lần (thú có mọi dòng)' : 'lần'} />}
                  </Space>
                ),
              },
              {
                title: 'Chỉ cho thú',
                key: 'pets',
                render: (_, p, i) => (
                  <Select<number[]>
                    aria-label={`Chỉ số Khai Linh ${i + 1}: chỉ cho thú`}
                    mode="multiple"
                    size="small"
                    allowClear
                    placeholder="Mọi thú"
                    style={{ minWidth: 220 }}
                    value={p.pets ?? []}
                    options={pets}
                    onChange={(v) =>
                      set((d) => {
                        if (v.length) d.spirit.pool[i].pets = v
                        else delete d.spirit.pool[i].pets
                      })
                    }
                  />
                ),
              },
              {
                title: '',
                key: 'del',
                width: 44,
                render: (_, __, i) => (
                  <Button
                    type="text"
                    danger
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
                ),
              },
            ]}
          />
          <Button
            size="small"
            type="dashed"
            icon={<PlusOutlined />}
            disabled={sp.pool.length >= SPIRIT_POOL_MAX}
            style={{ alignSelf: 'flex-start' }}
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
        </Space>
      </Card>
      <Hint>
        Vật phẩm: {pill}, {wash}, {keep}. Mỗi thú đúng 3 dòng Khai Linh: lần đầu bốc 3 chỉ số khác nhau, mỗi lần cộng vào một dòng
        theo trọng số. Tẩy Linh dùng 1 {wash} đưa thú về +0; thêm 1 {keep} thì người chơi chọn một dòng giữ lại, thú về cấp của dòng
        đó và tốn 1 {wash} mỗi cấp (giữ 9% = +3 = 3 {wash}). Bản gốc: thú Thường 3% mỗi cấp, tối đa +8 (đo từ ảnh); % của phẩm chất khác, 3 dòng và trọng số là project đặt. Đổi thứ
        tự hay xoá chỉ số thì dòng của thú đã Khai Linh đổi theo.
      </Hint>
    </Space>
  )
}
