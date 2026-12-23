import { useMemo } from 'react'
import { Alert, Button, Card, Form, Select, Space, Table, Tabs, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput } from '@/components/config/fields'
import { ShareInput, usePins } from '@/components/config/ShareInput'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import { EQUIP_SLOTS, QUALITY_COLORS, QUALITY_NAMES, STAT_LABELS } from '@/lib/constants'
import type { GearKind, GearPlusRow, GearSetTier, GearTuning, StatKey, StatRange } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { inclusion } from '@/lib/odds'
import { formatPercent } from '@/lib/format'
import { BRAND, GAME } from '@/theme'

/** Giới hạn kiểm của server (`gear/config.rs`). */
const PERCENT_MAX = 1000
const STAT_VALUE_MAX = 1_000_000
const PLUS_MAX = 20
/** Trần số món của bậc bộ cùng hệ như server (`gear.sets need`): mọi ô trừ Cải trang (không hệ, không vào bộ). */
const SLOT_COUNT = EQUIP_SLOTS.length - 1
const QUALITY_OPTIONS = QUALITY_NAMES.map((label, value) => ({ value, label }))

/** Tên ô trang bị theo tên trường của server (`EquipSlot`, snake_case). */
const SLOT_LABELS: Record<string, string> = {
  weapon: 'Vũ khí',
  armor: 'Áo',
  hat: 'Nón',
  shoes: 'Giày',
  ring: 'Nhẫn',
  necklace: 'Dây chuyền',
  pet: 'Thú cưng',
  wing: 'Cánh',
  costume: 'Cải trang',
}

const statLabel = (s: StatKey) => STAT_LABELS[s] ?? s
const slotLabel = (s: string) => SLOT_LABELS[s] ?? s

/** Bốn ô số theo phẩm chất (Thường, Hiếm, Quý, Sử Thi). */
function QualityRow({ value, onChange, min, suffix }: { value: number[]; onChange: (i: number, v: number) => void; min: number; suffix: string }) {
  return (
    <Space wrap size={[12, 6]}>
      {QUALITY_NAMES.map((q, i) => (
        <Space key={q} size={4}>
          <Tag color={QUALITY_COLORS[i]} style={{ marginInlineEnd: 0 }}>
            {q}
          </Tag>
          <IntInput size="small" aria-label={q} min={min} max={PERCENT_MAX} width={88} suffix={suffix} value={value[i]} onChange={(v) => onChange(i, v)} />
        </Space>
      ))}
    </Space>
  )
}

/** Ví dụ một dòng Tấn công 100 trong bảng (ở Hiếm, +0) ra bao nhiêu theo phẩm chất, và khi mặc đúng hệ. */
function QualityExample({ quality, match }: { quality: number[]; match: number[] }) {
  const at = (q: number) => Math.round(quality[q])
  return (
    <div style={{ marginTop: -8, marginBottom: 16, padding: '8px 12px', background: BRAND.surfaceAlt, border: `1px solid ${BRAND.border}`, borderRadius: 8 }}>
      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
        Ví dụ dòng Tấn công ghi 100 trong bảng khoảng chỉ số (+0):
      </Typography.Text>
      <Space wrap size={[16, 2]} style={{ display: 'flex', marginTop: 2 }}>
        {QUALITY_NAMES.map((q, i) => (
          <span key={q} style={{ fontSize: 13 }}>
            <span style={{ color: GAME.quality[i], fontWeight: 600 }}>{q}</span> <span className="num">{at(i)}</span>
            {match[i] > 0 && (
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                {' '}
                (đúng hệ <span className="num">{Math.round((at(i) * (100 + match[i])) / 100)}</span>)
              </Typography.Text>
            )}
          </span>
        ))}
      </Space>
    </div>
  )
}

function SetsTable({ cfg, rows }: { cfg: ConfigDraft<GearTuning>; rows: GearSetTier[] }) {
  const set = (fn: (d: GearSetTier[]) => void) => mutate(cfg, (d) => fn(d.sets))
  const columns: TableColumnsType<Keyed<GearSetTier>> = [
    {
      title: 'Số món cùng hệ',
      key: 'need',
      render: (_, t, i) => {
        const bad = t.need < 2 || t.need > SLOT_COUNT || (i > 0 && t.need <= rows[i - 1].need)
        return (
          <Space orientation="vertical" size={2}>
            <IntInput size="small" aria-label="Số món" min={0} max={SLOT_COUNT} width={80} value={t.need} status={bad ? 'error' : undefined} onChange={(v) => set((d) => void (d[i].need = v))} />
            {bad && <Hint danger>2–{SLOT_COUNT}, tăng dần</Hint>}
          </Space>
        )
      },
    },
    {
      title: '+% tấn công',
      key: 'atk',
      render: (_, t, i) => <IntInput size="small" aria-label="% tấn công" max={PERCENT_MAX} width={90} suffix="%" value={t.attack_percent} onChange={(v) => set((d) => void (d[i].attack_percent = v))} />,
    },
    {
      title: '+% sinh lực',
      key: 'hp',
      render: (_, t, i) => <IntInput size="small" aria-label="% sinh lực" max={PERCENT_MAX} width={90} suffix="%" value={t.hp_percent} onChange={(v) => set((d) => void (d[i].hp_percent = v))} />,
    },
    {
      title: 'Phẩm chất từ',
      key: 'q',
      render: (_, t, i) => (
        <Select size="small" aria-label="Phẩm chất thấp nhất" value={t.min_quality} options={QUALITY_OPTIONS} onChange={(v) => set((d) => void (d[i].min_quality = v))} style={{ width: 100 }} />
      ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ bậc" onClick={() => set((d) => void d.splice(i, 1))} />,
    },
  ]
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Mặc đủ số món cùng hệ nhân vật (còn độ bền, phẩm chất từ mức đặt) thì tấn công và sinh lực tối đa thêm %. Nhiều bậc thì cộng mọi bậc
        đã đạt (game gốc: bậc 6 ghi "thêm +4%" trên bậc 4). Client hiện dòng "Bộ cùng hệ" theo gói GearBonus của server.
      </Typography.Text>
      <Table<Keyed<GearSetTier>> rowKey="_key" size="small" pagination={false} dataSource={keyed(rows)} columns={columns} scroll={{ x: 'max-content' }} />
      <Button
        icon={<PlusOutlined />}
        disabled={rows.length >= SLOT_COUNT - 1}
        onClick={() => set((d) => void d.push({ need: Math.min(SLOT_COUNT, (d[d.length - 1]?.need ?? 3) + 1), attack_percent: 5, hp_percent: 5, min_quality: 2 }))}
      >
        Thêm bậc
      </Button>
    </Space>
  )
}

/**
 * Bảng +1…+20 của một dòng cường hoá: mỗi ô một số (tổng cộng thêm ở +n). Server lưu 1–20 số; ô xám là phần tự nối theo
 * bước cuối (không lưu), sửa ô xám thì lưu dài thêm tới ô đó.
 */
function PlusGrid({ value, onChange }: { value: number[]; onChange: (v: number[]) => void }) {
  return (
    <Space size={4} wrap={false}>
      {Array.from({ length: PLUS_MAX }, (_, i) => {
        const n = i + 1
        const v = plusAt(value, n)
        const stored = n <= value.length
        const bad = stored && (v > STAT_VALUE_MAX || (i > 0 && v < plusAt(value, n - 1)))
        return (
          <Tooltip key={n} title={stored ? `+${n}: lưu trong bảng` : `+${n}: tự nối theo bước cuối; sửa thì lưu`}>
            <div style={{ textAlign: 'center' }}>
              <div style={{ fontSize: 11, color: GAME.plus }}>+{n}</div>
              <IntInput
                size="small"
                aria-label={`Cộng thêm ở +${n}`}
                max={STAT_VALUE_MAX}
                width={56}
                controls={false}
                value={v}
                status={bad ? 'error' : undefined}
                onChange={(x) => {
                  const next = Array.from({ length: Math.max(value.length, n) }, (_, j) => plusAt(value, j + 1))
                  next[i] = x
                  onChange(next)
                }}
                style={stored ? undefined : { color: BRAND.textMuted, background: BRAND.surfaceAlt }}
              />
            </div>
          </Tooltip>
        )
      })}
      {value.length > 1 && (
        <Tooltip title="Bỏ ô cuối đang lưu (từ đó tự nối theo bước cuối)">
          <Button size="small" type="text" onClick={() => onChange(value.slice(0, -1))}>
            −1 ô
          </Button>
        </Tooltip>
      )}
    </Space>
  )
}

function PlusTable({ cfg, rows }: { cfg: ConfigDraft<GearTuning>; rows: GearPlusRow[] }) {
  const set = (fn: (d: GearPlusRow[]) => void) => mutate(cfg, (d) => fn(d.plus))
  const columns: TableColumnsType<Keyed<GearPlusRow>> = [
    { title: 'Bậc', key: 'tier', width: 70, render: (_, p) => <span className="num">{p.tier}</span> },
    { title: 'Chỉ số', key: 'stat', width: 150, render: (_, p) => statLabel(p.stat) },
    {
      title: 'Tổng cộng thêm ở +1 … +20 (Hiếm; nhân % phẩm chất; quá +16 chỉ trang bị cấp 151). Ô xám: tự nối theo bước cuối',
      key: 'add',
      render: (_, p, i) => <PlusGrid value={p.add} onChange={(v) => set((d) => void (d[i].add = v))} />,
    },
  ]
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Phần cường hoá cộng vào một dòng chỉ số theo bậc món và chỉ số: số thứ n là tổng thêm ở +n; quá bảng thì nối tiếp bước cuối;
        chỉ số không có dòng thì +20% chỉ số gốc mỗi cấp. Bậc và chỉ số theo dòng loại món nên không thêm, bớt dòng ở đây.
      </Typography.Text>
      <Table<Keyed<GearPlusRow>> rowKey="_key" size="small" pagination={false} dataSource={keyed(rows)} columns={columns} scroll={{ x: 'max-content' }} />
    </Space>
  )
}

/** Tổng cộng thêm ở +`n` như `gear::plus_add` (trước khi nhân phẩm chất). */
function plusAt(add: number[], n: number) {
  if (!add.length) return 0
  if (n <= add.length) return add[n - 1]
  const last = add[add.length - 1]
  const step = add.length >= 2 ? last - add[add.length - 2] : last
  return last + step * (n - add.length)
}

function RangeInputs({ r, onChange }: { r: StatRange; onChange: (fn: (x: StatRange) => void) => void }) {
  const bad = r.min > r.max || r.max > STAT_VALUE_MAX
  return (
    <Space size={4}>
      <IntInput size="small" aria-label={`${statLabel(r.stat)} ít nhất`} max={STAT_VALUE_MAX} width={76} value={r.min} status={bad ? 'error' : undefined} onChange={(v) => onChange((x) => void (x.min = v))} />
      <Typography.Text type="secondary">–</Typography.Text>
      <IntInput size="small" aria-label={`${statLabel(r.stat)} nhiều nhất`} max={STAT_VALUE_MAX} width={76} value={r.max} status={bad ? 'error' : undefined} onChange={(v) => onChange((x) => void (x.max = v))} />
    </Space>
  )
}

function KindsTable({ cfg, rows }: { cfg: ConfigDraft<GearTuning>; rows: GearKind[] }) {
  const set = (k: Keyed<GearKind>, fn: (k: GearKind) => void) => mutate(cfg, (d) => fn(d.kinds[Number(k._key)]))
  const pins = usePins()
  /** Xếp theo bậc tăng dần (cùng bậc giữ thứ tự gốc); `_key` giữ vị trí trong `kinds` để sửa đúng dòng. Server không xét thứ tự. */
  const byTier = useMemo(() => keyed(rows).sort((a, b) => a.tier - b.tier), [rows])
  /** Dòng bốc theo weight (bỏ dòng "luôn có" và dòng trùng chỉ số chính, như `gear::stats`): % là phần ở mỗi lần bốc. */
  const drawn = (k: GearKind) => k.pool.flatMap((r, j) => (r.always || r.stat === k.main.stat ? [] : [j]))
  /** Xác suất món có từng dòng "bốc" (sau mọi lượt bốc, `gear::stats`): số lượt = số dòng phụ − số dòng luôn có. */
  // Tính một lần mỗi loại mỗi lần bảng đổi (đệ quy mũ theo số lượt bốc), ô từng dòng chỉ tra lại.
  const haveByKind = useMemo(
    () =>
      rows.map((k) => {
        const always = k.pool.filter((r) => r.always && r.stat !== k.main.stat).length
        return inclusion(
          drawn(k).map((j) => k.pool[j].weight),
          Math.max(0, k.subs - always),
        )
      }),
    [rows],
  )
  const columns: TableColumnsType<Keyed<GearKind>> = [
    { title: 'Loại', key: 'slot', width: 100, render: (_, k) => slotLabel(k.slot) },
    { title: 'Bậc', key: 'tier', width: 60, render: (_, k) => <span className="num">{k.tier}</span> },
    {
      title: 'Chỉ số chính',
      key: 'main',
      render: (_, k) => (
        <Space size={6}>
          <span style={{ minWidth: 90, display: 'inline-block' }}>{statLabel(k.main.stat)}</span>
          <RangeInputs r={k.main} onChange={(fn) => set(k, (x) => fn(x.main))} />
        </Space>
      ),
    },
    {
      title: 'Số dòng phụ',
      key: 'subs',
      width: 90,
      render: (_, k) => {
        const bad = k.subs > k.pool.length || k.pool.filter((r) => r.always).length > k.subs
        return (
          <Space orientation="vertical" size={2}>
            <IntInput size="small" aria-label="Số dòng phụ" max={k.pool.length} width={64} value={k.subs} status={bad ? 'error' : undefined} onChange={(v) => set(k, (x) => void (x.subs = v))} />
            {bad && <Hint danger>≤ bộ phụ, ≥ dòng luôn có</Hint>}
          </Space>
        )
      },
    },
    {
      title: 'Bộ chỉ số phụ (khoảng · % mỗi lần bốc · luôn có)',
      key: 'pool',
      render: (_, k) => (
        <Space orientation="vertical" size={4}>
          {k.pool.length === 0 && <Typography.Text type="secondary">không có</Typography.Text>}
          {k.pool.map((r, j) => (
            <Space key={r.stat} size={6} wrap>
              <span style={{ minWidth: 120, display: 'inline-block' }}>{statLabel(r.stat)}</span>
              <RangeInputs r={r} onChange={(fn) => set(k, (x) => fn(x.pool[j]))} />
              {r.always ? (
                <Hint>luôn có, không bốc</Hint>
              ) : r.stat === k.main.stat ? (
                <Hint>trùng chỉ số chính, không bốc</Hint>
              ) : (
                <>
                  <ShareInput
                    label={statLabel(r.stat)}
                    weights={drawn(k).map((d) => k.pool[d].weight)}
                    index={drawn(k).indexOf(j)}
                    pinned={pins.get(`g${k._key}`)}
                    onPin={() => pins.toggle(`g${k._key}`, drawn(k).indexOf(j))}
                    onChange={(w) => set(k, (x) => drawn(x).forEach((d, n) => void (x.pool[d].weight = w[n])))}
                  />
                  {(() => {
                    const h = haveByKind[Number(k._key)]?.[drawn(k).indexOf(j)]
                    return h == null ? null : (
                      <Tooltip title="Phần món của loại này có dòng chỉ số này, sau mọi lượt bốc dòng phụ">
                        <Tag color="geekblue" style={{ marginInlineEnd: 0 }}>
                          có trên {formatPercent(h)} món
                        </Tag>
                      </Tooltip>
                    )
                  })()}
                </>
              )}
              <Select
                size="small"
                aria-label={`${statLabel(r.stat)} luôn có`}
                value={r.always}
                options={[
                  { value: false, label: 'bốc' },
                  { value: true, label: 'luôn có' },
                ]}
                onChange={(v) => {
                  set(k, (x) => void (x.pool[j].always = v))
                  pins.reset()
                }}
                style={{ width: 90 }}
              />
            </Space>
          ))}
        </Space>
      ),
    },
  ]
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Khoảng bốc đều của từng chỉ số ở phẩm chất Hiếm, +0 (nhân % phẩm chất). Chỉ số món không lưu mà tính lại từ mã bốc mỗi lần, nên đổi
        khoảng là đổi chỉ số của <b>mọi món đã có</b>. Loại, bậc và tên chỉ số theo bảng vật phẩm nên chỉ xem.
      </Typography.Text>
      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
        Dòng phụ bốc lần lượt theo weight, không trùng chỉ số: % là phần của dòng ở mỗi lần bốc (các dòng “bốc” của một loại luôn
        cộng đủ 100%). Kéo thanh hay gõ % một dòng thì các dòng chưa ghim (đinh ghim) tăng giảm theo tỉ lệ; “w” là weight lưu lên server (100% =
        10.000). Đổi đúng weight là đổi chỉ số của mọi món đã có như đổi khoảng.
      </Typography.Text>
      <Table<Keyed<GearKind>> rowKey="_key" size="small" pagination={false} dataSource={byTier} columns={columns} scroll={{ x: 'max-content' }} />
    </Space>
  )
}

/** Trang bị (khoá `gear`): % theo phẩm chất, phẩm chất đồ cửa hàng, % đúng hệ, bộ cùng hệ, cường hoá theo +, khoảng chỉ số; cánh ở trang riêng. */
export function GearPage() {
  const cfg = useConfigDraft<GearTuning>('gear')
  useLeaveGuard(cfg.dirty)
  const g = cfg.draft
  const set = (fn: (d: GearTuning) => void) => mutate(cfg, fn)
  const tabs = g
    ? [
        { key: 'sets', label: `Bộ cùng hệ (${g.sets.length})`, children: <SetsTable cfg={cfg} rows={g.sets} /> },
        { key: 'plus', label: `Cường hoá theo + (${g.plus.length})`, children: <PlusTable cfg={cfg} rows={g.plus} /> },
        { key: 'kinds', label: `Khoảng chỉ số (${g.kinds.length})`, children: <KindsTable cfg={cfg} rows={g.kinds} /> },
      ]
    : []
  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Chỉ số trang bị do server tính: chỉ số món đi trong bản ghi món, chỉ số nhân vật trong CharacterInfo, dòng "Đúng hệ" và "Bộ cùng hệ"
          trong gói GearBonus. Client không tự tính số nào ở đây (ItemCatalog.txt của client không có chỉ số), nên mọi ô đều sửa được; áp
          dụng xong mọi người đang online nhận lại CharacterInfo, túi và đồ đang mặc. Tỉ lệ phẩm chất đồ rơi sửa ở trang Đồ rơi (khoá riêng); mức phẩm chất kích bộ cùng hệ chỉ sửa trong world.toml. Dòng chỉ số của cánh, cải trang sửa ở <Link to="/gear/wings">Cánh</Link>, <Link to="/gear/costumes">Cải trang</Link>
          (cùng khoá với trang này: Về mặc định và Lịch sử ở đây gồm cả cánh).
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {g && (
          <Form layout="vertical">
            <Form.Item label="% chỉ số theo phẩm chất" extra="Nhân khoảng chỉ số và phần cường hoá; đổi là đổi chỉ số mọi món đã có.">
              <QualityRow value={g.quality_percent} min={1} suffix="%" onChange={(i, v) => set((d) => void (d.quality_percent[i] = v))} />
            </Form.Item>
            <Form.Item label='"Đúng hệ nhân vật: +x% chỉ số trang bị" theo phẩm chất'>
              <QualityRow value={g.element_match_percent} min={0} suffix="%" onChange={(i, v) => set((d) => void (d.element_match_percent[i] = v))} />
            </Form.Item>
            <QualityExample quality={g.quality_percent} match={g.element_match_percent} />
            <Form.Item label="Phẩm chất đồ mua ở cửa hàng NPC">
              <Select value={g.shop_quality} options={QUALITY_OPTIONS} onChange={(v) => set((d) => void (d.shop_quality = v))} style={{ width: 140 }} />
            </Form.Item>
          </Form>
        )}
        {g && <Tabs items={tabs} />}
      </Space>
    </Card>
  )
}
