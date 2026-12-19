import { createContext, useContext, useMemo, useState } from 'react'
import { Alert, Button, Card, Descriptions, Popconfirm, Select, Space, Table, Tabs, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined, UndoOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { ItemIcon } from '@/components/ItemIcon'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Explain } from '@/components/config/Explain'
import { Hint, IntInput } from '@/components/config/fields'
import { useAllItems } from '@/components/config/ItemSelect'
import { ShareInput, usePins, type Pins } from '@/components/config/ShareInput'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { STAT_LABELS, itemName } from '@/lib/constants'
import { formatPercent } from '@/lib/format'
import { keyed, type Keyed } from '@/lib/keyed'
import { inclusion } from '@/lib/odds'
import { addRow, removeRow } from '@/lib/rebalance'
import { WING_CAP_MAX, addOwnWing, badRange, badWingLines, changeStat, dropOwnWing, freeWingStats, isFixed, isFlat, isPercentStat, lineMax, newLine, ownWing, plusTotal, wingItemProblems, wingTable } from '@/lib/wings'
import { mutate } from '@/pages/drops/BandsEditor'
import type { GearTuning, StatKey, WingLine, WingRules } from '@/types'

/** + tối đa và cấp tối đa theo server (`gear/config.rs`). */
const PLUS_MAX = 16
const LEVEL_MAX = 65535

/** Loại món của trang: cánh (`[gear.wing]`) hay cải trang (`[gear.costume]`), cùng cách bốc dòng. */
type Kind = { key: 'wing' | 'costume'; one: string; title: string }
const WING: Kind = { key: 'wing', one: 'cánh', title: 'Cánh' }
const COSTUME: Kind = { key: 'costume', one: 'cải trang', title: 'Cải trang' }
const KindContext = createContext<Kind>(WING)
const useKind = () => useContext(KindContext)

const statLabel = (s: StatKey) => STAT_LABELS[s] ?? s
const rangeText = (r: WingLine) => `${statLabel(r.stat)} ${r.min === r.max ? r.min : `${r.min}–${r.max}`}`

type LinesTable = { lines: number; pool: WingLine[] }
type SetWing = (fn: (d: WingRules) => void) => void

/**
 * Số dòng và bảng dòng của cánh (chung hay riêng một cánh). `free` (bảng riêng): thêm, bớt, đổi được chỉ số; bảng chung chỉ
 * sửa số vì đụng mọi cánh. `flat`: bảng chỉ số thẳng (`plus_percent`), không có trần dòng.
 */
function LinesEditor({ t, set, pins, group, free, flat, name }: { t: LinesTable; flat: boolean; set: (fn: (d: LinesTable) => void) => void; pins: Pins; group: string; free?: boolean; name: string }) {
  const { one } = useKind()
  const weights = t.pool.map((r) => r.weight)
  const pinned = pins.get(group)
  const have = useMemo(() => inclusion(t.pool.map((r) => r.weight), t.lines), [t.pool, t.lines])
  const unused = freeWingStats(t.pool, flat)
  const bad = badWingLines(t)
  const setWeights = (d: LinesTable, ws: number[]) => ws.forEach((x, j) => void (d.pool[j].weight = x))
  const columns: TableColumnsType<Keyed<WingLine>> = [
    {
      title: 'Chỉ số',
      key: 'stat',
      width: 190,
      render: (_, r, i) =>
        free ? (
          <Select<StatKey>
            size="small"
            aria-label={`${name}: chỉ số dòng ${i + 1}`}
            style={{ width: 175 }}
            value={r.stat}
            options={[r.stat, ...unused].map((s) => ({ value: s, label: statLabel(s) }))}
            onChange={(v) => set((d) => changeStat(d.pool[i], v, flat))}
          />
        ) : (
          statLabel(r.stat)
        ),
    },
    {
      title: `Gốc khi có ${one} (bốc đều)`,
      key: 'range',
      render: (_, r, i) => {
        const wrong = badRange(r, flat)
        const unit = { max: flat ? lineMax(r.stat) : WING_CAP_MAX, width: isPercentStat(r.stat) ? 70 : 90, suffix: isPercentStat(r.stat) ? '%' : undefined }
        return (
          <Space orientation="vertical" size={2}>
            <Space size={4}>
              <IntInput size="small" aria-label={`${name}: ${statLabel(r.stat)} ít nhất`} {...unit} value={r.min} status={wrong ? 'error' : undefined} onChange={(v) => set((d) => void (d.pool[i].min = v))} />
              <Typography.Text type="secondary">–</Typography.Text>
              <IntInput size="small" aria-label={`${name}: ${statLabel(r.stat)} nhiều nhất`} {...unit} value={r.max} status={wrong ? 'error' : undefined} onChange={(v) => set((d) => void (d.pool[i].max = v))} />
            </Space>
            {wrong && <Hint danger>{flat ? `ít nhất ≤ nhiều nhất ≤ ${lineMax(r.stat).toLocaleString('vi-VN')}` : 'ít nhất ≤ nhiều nhất ≤ trần'}</Hint>}
          </Space>
        )
      },
    },
    ...(flat
      ? []
      : [
          {
            title: 'Trần (cả phần cường hoá)',
            key: 'cap',
            width: 140,
            render: (_: unknown, r: Keyed<WingLine>, i: number) => (
              <IntInput size="small" aria-label={`${name}: trần ${statLabel(r.stat)}`} min={1} max={WING_CAP_MAX} width={80} suffix="%" value={r.cap} status={r.max > r.cap ? 'error' : undefined} onChange={(v) => set((d) => void (d.pool[i].cap = v))} />
            ),
          },
        ]),
    {
      title: '% mỗi lần bốc',
      key: 'weight',
      render: (_, r, i) => (
        <Space size={6}>
          <ShareInput showRaw={!free} label={`${name}: ${statLabel(r.stat)}`} weights={weights} index={i} pinned={pinned} onPin={() => pins.toggle(group, i)} onChange={(ws) => set((d) => setWeights(d, ws))} />
          {have?.[i] != null && (
            <Tooltip title={`Phần ${one} có dòng này, sau ${t.lines} lượt bốc không trùng`}>
              <Tag color="geekblue" style={{ marginInlineEnd: 0 }}>
                có trên {formatPercent(have[i])} {one}
              </Tag>
            </Tooltip>
          )}
        </Space>
      ),
    },
    ...(free
      ? [
          {
            title: '',
            key: 'del',
            width: 44,
            render: (_: unknown, r: Keyed<WingLine>, i: number) => (
              <Button
                type="text"
                danger
                size="small"
                icon={<DeleteOutlined />}
                aria-label={`${name}: bỏ dòng ${statLabel(r.stat)}`}
                disabled={t.pool.length <= 1}
                onClick={() => {
                  set((d) => {
                    const ws = removeRow(d.pool.map((x) => x.weight), i, pinned)
                    d.pool.splice(i, 1)
                    setWeights(d, ws)
                    d.lines = Math.min(d.lines, d.pool.length)
                  })
                  pins.remove(group, i)
                }}
              />
            ),
          },
        ]
      : []),
  ]
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Space wrap size={8}>
        <Typography.Text strong>Số dòng</Typography.Text>
        <IntInput aria-label={`${name}: số dòng`} min={1} max={t.pool.length} width={90} value={t.lines} status={bad ? 'error' : undefined} onChange={(v) => set((d) => void (d.lines = v))} />
        {bad ? <Hint danger>1 tới số dòng của bảng ({t.pool.length})</Hint> : <Typography.Text type="secondary">bốc trong {t.pool.length} loại dưới</Typography.Text>}
        {isFixed(t) && <Tag color="green">dòng cố định, {one} nào cũng như nhau</Tag>}
      </Space>
      {/* Bảng và nút chung một khung: bảng đứng một mình trong dòng mở rộng bị antd thụt lề. */}
      <div>
        <Table<Keyed<WingLine>> rowKey="_key" size="small" pagination={false} dataSource={keyed(t.pool)} columns={columns} scroll={{ x: 'max-content' }} />
        {free && (
          <Button
            style={{ marginTop: 8 }}
            size="small"
            type="dashed"
            icon={<PlusOutlined />}
            disabled={unused.length === 0}
            onClick={() =>
              set((d) => {
                const ws = addRow(d.pool.map((x) => x.weight), pinned)
                d.pool.push(newLine(unused[0], flat))
                setWeights(d, ws)
              })
            }
          >
            Thêm loại chỉ số
          </Button>
        )}
      </div>
    </Space>
  )
}

/** Từng cánh: theo bảng chung hay riêng, số dòng, dòng có thể ra; mở dòng để sửa bảng riêng. */
function WingList({ w, set, pins }: { w: WingRules; set: SetWing; pins: Pins }) {
  const { key: slot, one, title } = useKind()
  const items = useAllItems()
  const [open, setOpen] = useState<number[]>([])
  const wings = useMemo(() => {
    const known = (items.data ?? []).filter((i) => i.slot === slot).map((i) => ({ id: i.id, name: itemName(i.id, i.name) }))
    const extra = (w.items ?? []).filter((i) => !known.some((k) => k.id === i.item)).map((i) => ({ id: i.item, name: itemName(i.item) }))
    return [...known, ...extra]
  }, [items.data, w.items, slot])
  const nameOf = (id: number) => wings.find((x) => x.id === id)?.name ?? `#${id}`
  const columns: TableColumnsType<(typeof wings)[number]> = [
    {
      title,
      key: 'wing',
      width: 240,
      render: (_, x) => (
        <Space size={8}>
          <ItemIcon id={x.id} name={x.name} size={32} />
          <Space orientation="vertical" size={0}>
            <Typography.Text strong>{x.name}</Typography.Text>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              #{x.id}
            </Typography.Text>
          </Space>
        </Space>
      ),
    },
    {
      title: 'Bảng dòng',
      key: 'own',
      width: 120,
      render: (_, x) => (ownWing(w, x.id) ? <Tag color="orange">riêng</Tag> : <Tag>theo bảng chung</Tag>),
    },
    { title: 'Số dòng', key: 'lines', width: 90, render: (_, x) => <b className="num">{wingTable(w, x.id).lines}</b> },
    {
      title: 'Dòng có thể ra (số gốc)',
      key: 'pool',
      render: (_, x) => (
        <Space wrap size={[4, 4]}>
          {wingTable(w, x.id).pool.map((r) => (
            <Tag key={r.stat} style={{ marginInlineEnd: 0 }}>
              {rangeText(r)}
            </Tag>
          ))}
        </Space>
      ),
    },
    {
      title: '',
      key: 'act',
      width: 150,
      render: (_, x) =>
        ownWing(w, x.id) ? (
          <Popconfirm
            title={`Bỏ bảng riêng của ${x.name}?`}
            description={`${title} này theo bảng chung; các số riêng trong nháp mất.`}
            okText="Về bảng chung"
            cancelText="Giữ"
            onConfirm={() => {
              set((d) => dropOwnWing(d, x.id))
              setOpen((o) => o.filter((id) => id !== x.id))
              pins.reset()
            }}
          >
            <Button size="small" icon={<UndoOutlined />}>
              Về bảng chung
            </Button>
          </Popconfirm>
        ) : (
          <Button
            size="small"
            type="primary"
            ghost
            aria-label={`Đặt riêng ${x.name}`}
            onClick={() => {
              set((d) => addOwnWing(d, x.id))
              setOpen((o) => [...o, x.id])
            }}
          >
            Đặt riêng
          </Button>
        ),
    },
  ]
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
        Bấm <b>Đặt riêng</b> để một {one} có số dòng và loại chỉ số khác (ví dụ {one} này 3 dòng, {one} kia 4 dòng); bảng riêng bắt đầu giống
        bảng chung. Muốn dòng <b>cố định</b> như thú cưng: để số dòng bằng số loại trong bảng và gốc ít nhất = nhiều nhất.
      </Typography.Text>
      {items.error && <Alert type="error" showIcon title={errorMessage(items.error, `Không đọc được danh sách ${one}`)} />}
      <Table
        rowKey="id"
        size="small"
        loading={items.isLoading}
        pagination={false}
        dataSource={wings}
        columns={columns}
        scroll={{ x: 960 }}
        expandable={{
          // Cánh vừa hết bảng riêng (Về bảng chung, Bỏ nháp, Cánh về mặc định) thì không còn dòng mở rộng trống.
          expandedRowKeys: open.filter((id) => ownWing(w, id)),
          onExpandedRowsChange: (keys) => setOpen(keys.map(Number)),
          rowExpandable: (x) => ownWing(w, x.id) != null,
          expandedRowRender: (x) => {
            const own = ownWing(w, x.id)
            return own && <LinesEditor free flat={isFlat(w)} t={own} name={nameOf(x.id)} pins={pins} group={`wing-${x.id}`} set={(fn) => set((d) => fn(ownWing(d, x.id)!))} />
          },
        }}
      />
    </Space>
  )
}

/** Mỗi cấp + cộng thêm bao nhiêu và trần + theo cấp nhân vật: chung cho mọi cánh. */
function PlusRules({ w, set }: { w: WingRules; set: SetWing }) {
  const { one, title } = useKind()
  const [lo, hi] = w.step
  const badStep = lo > hi
  const capBad = (i: number) => {
    const c = w.plus_cap[i]
    return c.plus > PLUS_MAX || (i > 0 && (c.max_level <= w.plus_cap[i - 1].max_level || c.plus < w.plus_cap[i - 1].plus))
  }
  const capOf = (level: number) => w.plus_cap.find((c) => level <= c.max_level)?.plus
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      {w.plus_percent != null ? (
        <Space orientation="vertical" size={2}>
          <Typography.Text strong>Mỗi cấp + mọi dòng tăng bao nhiêu % số gốc</Typography.Text>
          <IntInput aria-label="Mỗi cấp tăng % gốc" max={WING_CAP_MAX} width={90} suffix="%" value={w.plus_percent} onChange={(v) => set((d) => void (d.plus_percent = v))} />
          <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
            {w.plus_percent > 0
              ? `Dòng gốc 20 thành ${plusTotal(20, w.plus_percent, 4)} ở +4, ${plusTotal(20, w.plus_percent, 8)} ở +8; dòng gốc 200 thành ${plusTotal(200, w.plus_percent, 8)} ở +8.`
              : `0%: cấp + không cộng gì nên server không cho nâng cấp ${one} nữa. Món đã có + vẫn Tách đá được.`}
          </Typography.Text>
        </Space>
      ) : (
        <Space orientation="vertical" size={2}>
          <Typography.Text strong>Mỗi cấp + cộng thêm vào một dòng</Typography.Text>
          <Space size={4}>
            <IntInput aria-label="Cộng ít nhất" max={WING_CAP_MAX} width={80} suffix="%" value={lo} status={badStep ? 'error' : undefined} onChange={(v) => set((d) => void (d.step = [v, d.step[1]]))} />
            <Typography.Text type="secondary">–</Typography.Text>
            <IntInput aria-label="Cộng nhiều nhất" max={WING_CAP_MAX} width={80} suffix="%" value={hi} status={badStep ? 'error' : undefined} onChange={(v) => set((d) => void (d.step = [d.step[0], v]))} />
          </Space>
          {badStep && <Hint danger>ít nhất ≤ nhiều nhất</Hint>}
        </Space>
      )}
      <Typography.Text strong>Trần cường hoá {one} theo cấp nhân vật</Typography.Text>
      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
        Nhân vật cấp ≤ mốc chỉ nâng {one} tới +n; dòng cuối áp cho mọi cấp cao hơn. Bảng rỗng thì {one} theo trần + của Pháp sư (theo cấp
        món). {title} đã quá trần (nâng trước khi đổi) giữ nguyên, chỉ không nâng tiếp.
      </Typography.Text>
      <Table<Keyed<WingRules['plus_cap'][number]>>
        rowKey="_key"
        size="small"
        pagination={false}
        dataSource={keyed(w.plus_cap)}
        scroll={{ x: 'max-content' }}
        columns={[
          {
            title: 'Cấp nhân vật ≤',
            key: 'lv',
            render: (_, c, i) => (
              <Space orientation="vertical" size={2}>
                <IntInput size="small" aria-label="Cấp nhân vật tới" min={1} max={LEVEL_MAX} width={100} value={c.max_level} status={capBad(i) ? 'error' : undefined} onChange={(v) => set((d) => void (d.plus_cap[i].max_level = v))} />
                {capBad(i) && <Hint danger>cấp tăng dần, + không giảm, + tối đa {PLUS_MAX}</Hint>}
              </Space>
            ),
          },
          {
            title: 'Nâng tới',
            key: 'plus',
            render: (_, c, i) => <IntInput size="small" aria-label="Nâng tới +" max={PLUS_MAX} width={80} prefix="+" value={c.plus} status={c.plus > PLUS_MAX ? 'error' : undefined} onChange={(v) => set((d) => void (d.plus_cap[i].plus = v))} />,
          },
          {
            title: '',
            key: 'del',
            width: 44,
            render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ mốc" onClick={() => set((d) => void d.plus_cap.splice(i, 1))} />,
          },
        ]}
      />
      <Button icon={<PlusOutlined />} onClick={() => set((d) => void d.plus_cap.push({ max_level: Math.min(LEVEL_MAX, (d.plus_cap[d.plus_cap.length - 1]?.max_level ?? 50) + 50), plus: PLUS_MAX }))} style={{ alignSelf: 'flex-start' }}>
        Thêm mốc
      </Button>
      <Descriptions size="small" bordered column={1} title="Người chơi thấy">
        <Descriptions.Item label="Mỗi lần nâng thành công">
          {w.plus_percent != null ? `mọi dòng +${w.plus_percent}% số gốc` : `một dòng chưa chạm trần +${lo}–${hi}%`} (thất bại rớt cấp thì các dòng về đúng số của cấp đó)
        </Descriptions.Item>
        <Descriptions.Item label="Trần +">
          {w.plus_cap.length === 0
            ? 'theo trần của Pháp sư'
            : [50, 100, 150, 200].map((lv) => `cấp ${lv}: +${capOf(lv) ?? w.plus_cap[w.plus_cap.length - 1].plus}`).join(' · ')}
        </Descriptions.Item>
      </Descriptions>
    </Space>
  )
}

/** Trả riêng phần cánh (hay cải trang) về world.toml trong nháp (phần khác của khoá `gear` giữ nguyên). */
function WingReset({ cfg, pins }: { cfg: ConfigDraft<GearTuning>; pins: Pins }) {
  const { key, one, title } = useKind()
  const def = cfg.info?.default?.[key]
  return (
    <Tooltip title={`Chỉ phần ${one}, trong nháp: bấm Áp dụng mới lưu`}>
      <Button
        icon={<UndoOutlined />}
        disabled={!def || !cfg.draft?.[key]}
        onClick={() => {
          mutate(cfg, (d) => void (d[key] = structuredClone(def)))
          pins.reset()
        }}
      >
        {title} về mặc định
      </Button>
    </Tooltip>
  )
}

/**
 * Cánh (`[gear.wing]` trong khoá `gear`): số dòng và bảng dòng chung, riêng từng cánh, mỗi cấp + cộng bao nhiêu, trần + theo
 * cấp nhân vật. Chỉ số cánh không lưu mà tính lại từ mã bốc của món mỗi lần (`gear::wing_lines`).
 */
export function WingsPage() {
  return (
    <KindContext.Provider value={WING}>
      <LinesPage />
    </KindContext.Provider>
  )
}

/** Cải trang (`[gear.costume]` trong khoá `gear`): như trang Cánh. */
export function CostumesPage() {
  return (
    <KindContext.Provider value={COSTUME}>
      <LinesPage />
    </KindContext.Provider>
  )
}

function LinesPage() {
  const { key, one, title } = useKind()
  const cfg = useConfigDraft<GearTuning>('gear')
  useLeaveGuard(cfg.dirty)
  const pins = usePins()
  const w = cfg.draft?.[key]
  const set: SetWing = (fn) => mutate(cfg, (d) => fn(d[key]!))
  const bad = w ? wingItemProblems(w, key, one) : []
  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Dòng chỉ số của {one}: bảng chung cho mọi {one}, hay bảng riêng của từng {one}. Lưu chung khoá với <Link to="/gear">Chỉ số, cường hoá</Link>, nên Lịch sử ›
          Quay lại trả cả trang đó. Đá, phí, tỉ lệ nâng {one} sửa ở <Link to="/smith">Pháp sư › Nâng cấp</Link> (loại {title}).
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} partReset={<WingReset cfg={cfg} pins={pins} />} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {cfg.draft && !w && <Alert type="warning" showIcon title={`Server chưa gửi [gear.${key}]: cập nhật server rồi tải lại`} />}
        {w && (
          <>
            <Explain title="Cách tính">
              {title} sinh ra bốc đủ số dòng trong bảng của nó (theo % bốc, không trùng loại), mỗi dòng lấy một số gốc trong khoảng.{' '}
              {w.plus_percent != null ? (
                <>
                  Mỗi cấp cường hoá +1, +2… <b>mọi dòng</b> tăng thêm <b>{w.plus_percent}%</b> số gốc của dòng.{' '}
                </>
              ) : (
                <>
                  Mỗi cấp cường hoá +1, +2… cộng thêm{' '}
                  <b>
                    {w.step[0]}–{w.step[1]}%
                  </b>{' '}
                  vào một dòng ngẫu nhiên chưa chạm trần.{' '}
                </>
              )}
              {title} không có hệ, không nhân % phẩm chất. Chỉ số {one} <b>không lưu</b> mà tính lại từ mã bốc
              của món mỗi lần, nên đổi bảng là đổi dòng của <b>mọi {one} đã có</b> thuộc bảng đó (bảng chung: mọi {one} chưa đặt riêng). Chỉ tăng số
              dòng thì các dòng cũ giữ loại và số gốc{w.plus_percent == null && ', phần cường hoá chia lại'}. Áp dụng xong người online nhận lại túi, đồ đang mặc và chỉ số.
            </Explain>
            {/* Bản sửa lưu trước khi cải trang có chỉ số thẳng: server vẫn chạy bảng % đó tới khi đổi. */}
            {!isFlat(w) && cfg.info?.default?.[key]?.plus_percent != null && (
              <Alert type="warning" showIcon title={`${title} đang chạy bảng % đã lưu từ trước`} description={`Mặc định mới là chỉ số thẳng (Cường lực, Tấn công, Sinh lực…). Bấm "${title} về mặc định" rồi Áp dụng để đổi.`} />
            )}
            {bad.length > 0 && <Alert type="error" showIcon title="Ô sai" description={bad.join(' · ')} />}
            <Tabs
              items={[
                { key: 'each', label: `Từng ${one} (${w.items?.length ?? 0} riêng)`, children: <WingList w={w} set={set} pins={pins} /> },
                {
                  key: 'shared',
                  label: 'Bảng chung',
                  children: (
                    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
                      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
                        Cho mọi {one} chưa đặt riêng. Loại chỉ số của bảng chung cố định; muốn một dòng ít ra thì hạ % bốc.
                      </Typography.Text>
                      <LinesEditor flat={isFlat(w)} t={w} set={set} pins={pins} group="shared" name="Bảng chung" />
                    </Space>
                  ),
                },
                { key: 'plus', label: 'Cường hoá', children: <PlusRules w={w} set={set} /> },
              ]}
            />
          </>
        )}
      </Space>
    </Card>
  )
}
