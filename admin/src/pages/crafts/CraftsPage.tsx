import { useMemo, useRef, useState } from 'react'
import { Alert, App, Button, Card, Input, Segmented, Select, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain, RateLegend, rateInput } from '@/components/config/Explain'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PlayerActionsLink } from '@/components/PlayerActionsLink'
import { ActionStatsCard } from '@/pages/stats/actionStats'
import { IntInput, XU_MAX } from '@/components/config/fields'
import { useItemNames } from '@/components/config/ItemSelect'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { nextId } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import { itemName as nameOf } from '@/lib/constants'
import type { CraftDef } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { CraftDetail, slotLabel } from './CraftDetail'
import { CraftGrid } from './CraftGrid'
import { LockTag, QualityTags, lockOdds, rollsQuality } from './QualityOdds'
import { usePins } from '@/components/config/ShareInput'

const GROUPS = ['Trang bị', 'Cánh', 'Băng Kiếm']
const GROUP_OPTIONS = GROUPS.map((label, value) => ({ value, label }))

/** Loại để lọc bảng: trang bị theo ô (Nón, Áo…), còn lại theo nhóm (Cánh, Băng Kiếm). */
const kindOf = (c: CraftDef) => (c.group === 0 && c.output.slot ? `slot:${c.output.slot}` : `group:${c.group}`)
/** Công thức nằm trong bảng món × bậc (trang bị ngẫu nhiên theo ô). */
const inGrid = (c: CraftDef) => c.group === 0 && c.output.slot != null
const OTHER = 'other'
const kindLabel = (k: string) => (k.startsWith('slot:') ? slotLabel(k.slice(5) as CraftDef['output']['slot']) : GROUPS[Number(k.slice(6))] ?? k)

/**
 * Tab Chế tạo của Pháp sư (khoá `crafts`); bản nháp do SmithPage giữ để chuyển tab không mất. Trên cùng là bảng trang bị
 * món × bậc (sửa nhanh tỉ lệ, phí); dưới là danh sách mọi công thức, mở dòng để sửa nguyên liệu, món ra, món mất khi thất bại.
 */
export function CraftsTab({ cfg }: { cfg: ConfigDraft<CraftDef[]> }) {
  const { modal } = App.useApp()
  const pins = usePins()
  const rows = useMemo(() => cfg.draft ?? [], [cfg.draft])
  const [expanded, setExpanded] = useState<string[]>([])
  const names = useItemNames(rows.flatMap((c) => [...c.inputs.map((x) => x[0]), ...(c.output.slot == null ? [c.output.item] : [])]))
  const defaults = useMemo(() => new Map((cfg.info?.default ?? []).map((c) => [c.id, JSON.stringify(c)])), [cfg.info])
  const dupIds = useMemo(() => {
    const seen = new Set<number>()
    const dup = new Set<number>()
    for (const c of rows) (seen.has(c.id) ? dup : seen).add(c.id)
    return dup
  }, [rows])

  // Mặc định danh sách chỉ hiện công thức ngoài bảng món × bậc (Cánh, Băng Kiếm, món cố định), vì trang bị đã ở bảng.
  const [kind, setKind] = useState(OTHER)
  const kinds = useMemo(() => [...new Set(rows.map(kindOf))], [rows])
  const others = useMemo(() => rows.filter((c) => !inGrid(c)).length, [rows])
  const gridCount = rows.length - others
  // Đang lọc: `i` của bảng là vị trí trong danh sách lọc, `_key` là vị trí gốc trong bản nháp.
  // Loại đang chọn không còn dòng nào (xoá hết, Hủy bản nháp) thì về Tất cả, kẻo bảng trống mà thanh lọc đã ẩn.
  const shown = kind === OTHER ? (others > 0 && gridCount > 0 ? OTHER : 'all') : kind !== 'all' && kinds.includes(kind) ? kind : 'all'
  const view = useMemo(
    () => keyed(rows).filter((c) => shown === 'all' || (shown === OTHER ? !inGrid(c) : kindOf(c) === shown)),
    [rows, shown],
  )
  const at = (i: number) => Number(view[i]?._key ?? i)
  const setAt = (k: number, fn: (c: CraftDef) => void) => mutate(cfg, (d) => fn(d[k]))
  const set = (i: number, fn: (c: CraftDef) => void) => setAt(at(i), fn)
  const itemName = (id: number) => nameOf(id, names.get(id)?.name)
  const mark = (c: CraftDef, k: number) =>
    !defaults.has(c.id) ? <Tag color="blue">mới</Tag> : defaults.get(c.id) !== JSON.stringify(rows[k]) ? <Tag color="gold">sửa</Tag> : null
  const listRef = useRef<HTMLDivElement>(null)
  /** "Sửa đủ" ở bảng: lọc danh sách theo loại của công thức, mở dòng đó và cuộn tới. */
  const open = (k: number) => {
    const c = rows[k]
    if (!c) return
    setKind(kindOf(c))
    setExpanded([String(k)])
    requestAnimationFrame(() => listRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' }))
  }

  const columns: TableColumnsType<Keyed<CraftDef>> = [
    {
      title: 'Mã',
      key: 'id',
      width: 92,
      render: (_, c, i) => (
        <Space orientation="vertical" size={2}>
          <IntInput
            size="small"
            aria-label="Mã công thức"
            min={0}
            max={65535}
            width={72}
            value={c.id}
            status={dupIds.has(c.id) ? 'error' : undefined}
            onChange={(v) => set(i, (x) => void (x.id = v))}
          />
          {mark(c, at(i))}
        </Space>
      ),
    },
    {
      title: 'Tên',
      key: 'name',
      render: (_, c, i) => (
        <Input
          size="small"
          aria-label="Tên công thức"
          value={c.name}
          maxLength={100}
          status={c.name.trim() ? undefined : 'error'}
          onChange={(e) => set(i, (x) => void (x.name = e.target.value))}
          style={{ width: 150 }}
        />
      ),
    },
    {
      title: 'Nhóm',
      key: 'group',
      render: (_, c, i) => (
        <Select size="small" aria-label="Nhóm" value={c.group} options={GROUP_OPTIONS} onChange={(v) => set(i, (x) => void (x.group = v))} style={{ width: 108 }} popupMatchSelectWidth={false} />
      ),
    },
    {
      title: 'Nguyên liệu → món ra',
      key: 'io',
      render: (_, c) => (
        <div style={{ fontSize: 12.5, lineHeight: 1.4, maxWidth: 230 }}>
          <div>{c.inputs.length ? c.inputs.map(([id, q]) => `${q} ${itemName(id)}`).join(', ') : <Typography.Text type="danger">chưa có nguyên liệu</Typography.Text>}</div>
          <Typography.Text type="secondary">
            → {c.output.slot != null ? `${slotLabel(c.output.slot)} cấp ${c.output.level} ngẫu nhiên` : itemName(c.output.item)}
            {c.output.qty > 1 ? ` ×${c.output.qty}` : ''}
          </Typography.Text>
          {(lockOdds(c) > 0 || c.xu_khoa || c.lock_from.length > 0 || rollsQuality(c)) && (
            <div>
              {rollsQuality(c) && <QualityTags craft={c} />}
              {lockOdds(c) > 0 && <LockTag craft={c} />}
              {c.lock_from.length > 0 && <Tag>khoá theo nguyên liệu</Tag>}
            </div>
          )}
        </div>
      ),
    },
    {
      title: 'Cấp cần',
      key: 'level',
      render: (_, c, i) => <IntInput size="small" aria-label="Cấp nhân vật cần" max={65535} width={64} value={c.level} onChange={(v) => set(i, (x) => void (x.level = v))} />,
    },
    {
      title: 'Phí mỗi lần',
      key: 'xu',
      render: (_, c, i) => (
        <Space orientation="vertical" size={0}>
          <IntInput size="small" aria-label="Phí Xu" max={XU_MAX} width={86} value={c.xu} onChange={(v) => set(i, (x) => void (x.xu = v))} />
          <Typography.Text type="secondary" style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
            {c.xu_khoa ? 'Xu khóa hoặc Xu' : 'Xu'}
          </Typography.Text>
        </Space>
      ),
    },
    {
      title: 'Tỉ lệ',
      key: 'rate',
      render: (_, c, i) => (
        <Space orientation="vertical" size={0}>
          <IntInput size="small" aria-label="Tỉ lệ thành công" min={1} max={100} width={68} suffix="%" {...rateInput(c.rate)} value={c.rate} onChange={(v) => set(i, (x) => void (x.rate = v))} />
          {c.rate < 100 && c.rate > 0 && (
            <Typography.Text type="secondary" className="num" style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
              TB {(100 / c.rate).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} lần/món
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, c, i) => (
        <Button
          type="text"
          danger
          size="small"
          icon={<DeleteOutlined />}
          aria-label={`Xoá công thức ${c.id}`}
          onClick={() =>
            modal.confirm({
              title: `Xoá công thức #${c.id} ${c.name}?`,
              content: 'Chỉ xoá trong bản nháp; bấm Áp dụng mới có hiệu lực.',
              okText: 'Xoá',
              okButtonProps: { danger: true },
              cancelText: 'Thôi',
              onOk: () => {
                mutate(cfg, (d) => void d.splice(at(i), 1))
                setExpanded([])
              },
            })
          }
        />
      ),
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Explain title="Chế tạo tính thế nào">
          Mỗi lần chế trả phí rồi bốc theo <b>tỉ lệ</b>: thành công thì mất nguyên liệu và nhận món; thất bại thì mất phí và món
          ở ô “Thất bại thì mất” (trống: mất cả nguyên liệu). Tỉ lệ 50% là trung bình 2 lần mới ra 1 món, tức tốn gấp đôi phí và
          phần nguyên liệu mất khi thất bại. Thành công thì trang bị ra bốc <b>phẩm chất</b> theo tỉ lệ Thường / Hiếm / Quý / Sử
          Thi (luôn cộng đủ 100%). Trang bị gom theo <b>bậc nguyên liệu</b>: đầu mỗi bậc đặt chung tỉ lệ thành công, cấp cần, khoá
          và phẩm chất cho cả 6 món; bảng dưới sửa số nguyên liệu, phí từng món. “Sửa đủ” hoặc mở một dòng ở danh sách (dấu +
          bên trái) để sửa riêng một món: nguyên liệu, món ra, phẩm chất, khoá, món mất khi thất bại, chi phí trung bình. Client gửi mã công thức khi chế nên giữ nguyên mã cũ, không trùng mã. Số mặc định đo trên game gốc.
        </Explain>
        <RateLegend />
        <ConfigBar
          cfg={cfg}
          extra={
            <>
              <Typography.Text type="secondary">{rows.length} công thức</Typography.Text>
              <PlayerActionsLink kinds={[{ kind: 'craft', label: 'Chế tạo' }]} />
            </>
          }
        />
        <ActionStatsCard kinds={['craft']} title="Chế tạo" />
        <Card size="small" title="Trang bị theo bậc nguyên liệu" extra={<Typography.Text type="secondary">Cánh, Băng Kiếm và món cố định ở danh sách dưới</Typography.Text>}>
          <CraftGrid rows={rows} itemName={itemName} mark={mark} onSet={setAt} onOpen={open} pins={pins} />
        </Card>
        <div ref={listRef} />
        {(kinds.length > 1 || shown === OTHER) && (
          <Segmented
            value={shown}
            onChange={(v) => {
              setKind(v)
              setExpanded([])
            }}
            options={[
              ...(others > 0 && gridCount > 0 ? [{ value: OTHER, label: `Ngoài bảng (${others})` }] : []),
              { value: 'all', label: `Tất cả (${rows.length})` },
              ...kinds.map((k) => ({ value: k, label: `${kindLabel(k)} (${rows.filter((c) => kindOf(c) === k).length})` })),
            ]}
          />
        )}
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {dupIds.size > 0 && <Alert type="error" showIcon title={`Mã trùng: ${[...dupIds].join(', ')}`} />}
        <Table<Keyed<CraftDef>>
          rowKey="_key"
          size="small"
          columns={columns}
          dataSource={view}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          expandable={{
            expandedRowKeys: expanded,
            onExpand: (open, c) => setExpanded((e) => (open ? [...e, c._key] : e.filter((k) => k !== c._key))),
            expandedRowRender: (c) => <CraftDetail craft={c} crafts={rows} pins={pins} onChange={(fn) => setAt(Number(c._key), fn)} />,
          }}
          locale={{ emptyText: 'Chưa có công thức nào' }}
        />
        <Button
          icon={<PlusOutlined />}
          onClick={() => {
            const id = nextId(rows.map((c) => c.id))
            mutate(cfg, (d) =>
              void d.push({
                id,
                group: 0,
                name: 'Công thức mới',
                inputs: [[1, 1]],
                xu: 0,
                xu_khoa: false,
                level: 0,
                rate: 100,
                output: { item: 1, slot: null, level: 0, qty: 1 },
                fail_lose: [],
                quality: 0,
                epic_rate: 0,
                quality_weights: [0, 0, 0, 0],
                locked: false,
                lock_from: [],
              }),
            )
            setKind('all')
            setExpanded((e) => [...e, String(rows.length)])
          }}
        >
          Thêm công thức
        </Button>
      </Space>
    </Card>
  )
}
