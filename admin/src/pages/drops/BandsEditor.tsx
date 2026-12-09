import { useState } from 'react'
import { Button, InputNumber, Select, Space, Table, Tag, Tooltip, Typography } from 'antd'
import { CopyOutlined, DeleteOutlined, PlusOutlined, QuestionCircleOutlined } from '@ant-design/icons'
import { LockMark } from '@/components/config/LockMark'
import { useItemNames } from '@/components/config/ItemSelect'
import { IndependentHint } from '@/components/config/ShareInput'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { QUALITY_NAMES } from '@/lib/constants'
import type { DropBand, DropRoll } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { onlyMoney, setUnlocked } from '@/lib/mobDrops'
import { PerHundred, RollItems, gearPresets, rollText, useItemDefs } from './RollItems'
import { formatPercent } from '@/lib/format'
import { gearOfLevel, noneChance } from '@/lib/dropGroups'
import { Rate, RateLegend, rateInput } from '@/components/config/Explain'
import { eventChance } from '@/lib/odds'
import { EventChance, EventDropControl, onlyXuKhoa, type EventDrop } from './EventDrop'

const QUALITY_OPTIONS = QUALITY_NAMES.map((label, value) => ({ value, label }))

export const newRoll = (): DropRoll => ({ chance: 0.1, items: [], min: 1, max: 1, quality: 1 })

/** Phần của `ConfigDraft` mà ô sửa cần: bản nháp và hàm đặt. Cho phép sửa một nhánh của mục khác (bảng rơi của Luyện Ngục). */
export type DraftOf<T> = Pick<ConfigDraft<T>, 'draft' | 'setDraft'>

/** Sửa bản nháp theo kiểu đột biến trên một bản sao. */
export function mutate<T>(cfg: DraftOf<T>, fn: (d: T) => void) {
  cfg.setDraft((d) => {
    if (d == null) return d
    const next = structuredClone(d)
    fn(next)
    return next
  })
}

/** Tỉ lệ 0..1 sửa dưới dạng %. */
/** `tone`: tô màu theo độ cao (tỉ lệ ra); tắt cho "% không khóa" (không phải độ hiếm). */
export function ChanceInput({ value, onChange, tone = true }: { value: number; onChange: (v: number) => void; tone?: boolean }) {
  return (
    <InputNumber
      min={0}
      max={100}
      step={0.5}
      precision={3}
      value={Math.round(value * 100_000) / 1000}
      onChange={(v) => onChange(Math.min(1, Math.max(0, Number(v ?? 0) / 100)))}
      suffix="%"
      {...(tone ? rateInput(value * 100, { width: 110 }) : { style: { width: 110 } })}
    />
  )
}

/** Tiêu đề cột "% không khóa" (Đồ rơi riêng, Bảng rơi theo cấp). */
export function UnlockedTitle() {
  return (
    <Tooltip title="Phần số lần dòng này ra mà món nhặt lên không khóa giao dịch (bán được ở Chợ trời). 0% là luôn khóa như trước. Tỉ lệ riêng của từng dòng, không cộng với dòng khác. Tiền (Xu, Xu khóa, Lượng) bỏ qua.">
      <span>
        % không khóa <QuestionCircleOutlined style={{ opacity: 0.6 }} />
      </span>
    </Tooltip>
  )
}

/** Ô "% không khóa" (0..1 hiện thành %); dòng chỉ ra tiền thì tắt. */
export function UnlockedInput({ value, onChange, money }: { value: number; onChange: (v: number) => void; money?: boolean }) {
  if (money)
    return (
      <Tooltip title="Tiền không có khóa hay không khóa">
        <Typography.Text type="secondary">—</Typography.Text>
      </Tooltip>
    )
  return (
    <Space size={6}>
      <ChanceInput value={value} onChange={onChange} tone={false} />
      <LockMark share={value} />
    </Space>
  )
}

function overlaps(bands: DropBand[], i: number) {
  const b = bands[i]
  return bands.some((o, j) => j !== i && o.min_level <= b.max_level && b.min_level <= o.max_level)
}

/** Đánh lại chỉ số các dòng đang mở "Sửa từng món" ("nhóm-dòng") sau khi xoá: dòng sau dòng bị xoá lùi lên một. */
function shiftOpen(open: Set<string>, band: number, roll: number | null): Set<string> {
  const out = new Set<string>()
  for (const k of open) {
    const [b, r] = k.split('-').map(Number)
    if (roll == null) {
      if (b !== band) out.add(`${b > band ? b - 1 : b}-${r}`)
    } else if (b !== band || r !== roll) out.add(`${b}-${b === band && r > roll ? r - 1 : r}`)
  }
  return out
}

export function BandsEditor({ cfg, event }: { cfg: DraftOf<DropBand[]>; event?: EventDrop }) {
  const bands = cfg.draft ?? []
  const pct = event?.value ?? 100
  const eff = (r: DropRoll) => eventChance(r.chance, pct, onlyXuKhoa(r.items))
  const [open, setOpen] = useState<Set<string>>(() => new Set())
  const names = useItemNames(bands.flatMap((b) => b.rolls.flatMap((r) => r.items)))
  const set = (fn: (d: DropBand[]) => void) => mutate(cfg, fn)
  const defs = useItemDefs()
  const presets = gearPresets(bands, defs)

  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={12}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Mỗi nhóm áp cho quái có cấp trong khoảng; mỗi dòng bốc riêng theo tỉ lệ, ra thì lấy ngẫu nhiên một món trong danh
        sách, số lượng đều trong khoảng. Dòng trang bị một cấp hiện gọn “Trang bị cấp 21 (30 món)”; dòng “tự cập nhật” (chọn
        bằng “Trang bị theo cấp…”) không lưu danh sách: server lấy mọi trang bị thường của cấp đó, nên thêm trang bị cấp 51
        vào world.toml là món đó tự rơi ở dòng cấp 51. Món nhiều phần ra nhiều
        hơn (ví dụ Đá cấp 1 hai phần, Đá cấp 2 một phần = 67% / 33%). Cột “Mỗi 100 trận” là trung bình dòng đó ra trên 100
        trận thắng. Xu khóa còn nhân % của sự kiện. Boss thế giới không rơi đồ theo bảng này.
      </Typography.Paragraph>
      <IndependentHint>
        Tỉ lệ từng dòng là độc lập: một trận có thể ra nhiều dòng hoặc không dòng nào, nên các tỉ lệ không cần cộng thành 100% và
        tăng dòng này không làm giảm dòng khác. “% không khóa” cũng riêng từng dòng: khi dòng ra một món không phải tiền, phần đó
        nhặt lên không khóa giao dịch.
      </IndependentHint>
      {event && <EventDropControl event={event} />}
      <RateLegend />
      <Table<Keyed<DropBand>>
        rowKey="_key"
        size="middle"
        pagination={false}
        dataSource={keyed(bands, 'band-')}
        scroll={{ x: 'max-content' }}
        expandable={{
          defaultExpandedRowKeys: bands.length <= 3 ? bands.map((_, i) => `band-${i}`) : [],
          expandedRowRender: (b, bi) => (
            <Space orientation="vertical" style={{ width: '100%' }}>
              <Table<Keyed<DropRoll>>
                rowKey="_key"
                size="small"
                pagination={false}
                dataSource={keyed(b.rolls)}
                scroll={{ x: 'max-content' }}
                columns={[
                  {
                    title: 'Tỉ lệ',
                    width: 130,
                    render: (_, r, ri) => (
                      <Space orientation="vertical" size={2}>
                        <ChanceInput value={r.chance} onChange={(v) => set((d) => void (d[bi].rolls[ri].chance = v))} />
                        <EventChance base={r.chance} items={r.items} pct={pct} />
                      </Space>
                    ),
                  },
                  {
                    title: 'Món (ra một trong số này)',
                    render: (_, r, ri) => (
                      <RollItems
                        items={r.items}
                        gearLevel={r.gear_level}
                        onGearLevel={(level) =>
                          set((d) => {
                            const row = d[bi].rolls[ri]
                            if (level == null) {
                              // Về danh sách mã: đúng các món server đang bốc của cấp đó.
                              if (row.gear_level != null) row.items = gearOfLevel(defs.list, row.gear_level)
                              delete row.gear_level
                            } else {
                              row.items = []
                              row.gear_level = level
                            }
                          })
                        }
                        editing={open.has(`${bi}-${ri}`)}
                        setEditing={(v) =>
                          setOpen((o) => {
                            const next = new Set(o)
                            if (v) next.add(`${bi}-${ri}`)
                            else next.delete(`${bi}-${ri}`)
                            return next
                          })
                        }
                        names={names}
                        defs={defs}
                        presets={presets}
                        onChange={(v) =>
                          set((d) => {
                            d[bi].rolls[ri].items = v
                            delete d[bi].rolls[ri].gear_level
                            if (onlyMoney(v)) setUnlocked(d[bi].rolls[ri], 0)
                          })
                        }
                      />
                    ),
                  },
                  {
                    title: 'Số lượng',
                    width: 190,
                    render: (_, r, ri) => (
                      <Space size={4}>
                        <InputNumber
                          min={1}
                          value={r.min}
                          status={r.min > r.max ? 'error' : undefined}
                          onChange={(v) => set((d) => void (d[bi].rolls[ri].min = Number(v ?? 1)))}
                          style={{ width: 80 }}
                        />
                        –
                        <InputNumber
                          min={1}
                          value={r.max}
                          status={r.min > r.max ? 'error' : undefined}
                          onChange={(v) => set((d) => void (d[bi].rolls[ri].max = Number(v ?? 1)))}
                          style={{ width: 80 }}
                        />
                      </Space>
                    ),
                  },
                  {
                    title: 'Mỗi 100 trận',
                    width: 130,
                    render: (_, r) => <PerHundred roll={r} chance={eff(r)} />,
                  },
                  {
                    title: <UnlockedTitle />,
                    width: 160,
                    render: (_, r, ri) => (
                      <UnlockedInput
                        value={r.unlocked ?? 0}
                        money={onlyMoney(r.items)}
                        onChange={(v) => set((d) => setUnlocked(d[bi].rolls[ri], v))}
                      />
                    ),
                  },
                  {
                    title: 'Phẩm chất',
                    width: 120,
                    render: (_, r, ri) => (
                      <Select
                        value={r.quality}
                        options={QUALITY_OPTIONS}
                        onChange={(v) => set((d) => void (d[bi].rolls[ri].quality = v))}
                        style={{ width: 110 }}
                      />
                    ),
                  },
                  {
                    title: '',
                    width: 50,
                    render: (_, __, ri) => (
                      <Button
                        type="text"
                        danger
                        icon={<DeleteOutlined />}
                        onClick={() => {
                          set((d) => void d[bi].rolls.splice(ri, 1))
                          setOpen((o) => shiftOpen(o, bi, ri))
                        }}
                      />
                    ),
                  },
                ]}
              />
              <Button size="small" icon={<PlusOutlined />} onClick={() => set((d) => void d[bi].rolls.push(newRoll()))}>
                Thêm dòng rơi
              </Button>
            </Space>
          ),
        }}
        columns={[
          {
            title: 'Cấp quái',
            render: (_, b, i) => (
              <Space size={4}>
                <InputNumber
                  min={1}
                  value={b.min_level}
                  status={overlaps(bands, i) || b.min_level > b.max_level ? 'error' : undefined}
                  onChange={(v) => set((d) => void (d[i].min_level = Number(v ?? 1)))}
                  style={{ width: 80 }}
                />
                –
                <InputNumber
                  min={1}
                  value={b.max_level}
                  status={overlaps(bands, i) || b.min_level > b.max_level ? 'error' : undefined}
                  onChange={(v) => set((d) => void (d[i].max_level = Number(v ?? 1)))}
                  style={{ width: 80 }}
                />
                {overlaps(bands, i) && <Tag color="red">chồng nhóm khác</Tag>}
              </Space>
            ),
          },
          { title: 'Số dòng', render: (_, b) => b.rolls.length, width: 90, align: 'right' },
          {
            title: (
              <Tooltip title="Phần trận thắng của nhóm không ra món nào (các dòng bốc độc lập: tích của 1 − tỉ lệ từng dòng; không tính dòng chỉ ra tiền), theo tỉ lệ rơi sự kiện đang chọn ở trên. Dòng nhỏ: không ra gì cả, kể cả tiền. Chưa tính đồ rơi riêng của quái; ô Xem trước tính đủ.">
                <span>
                  Không ra món <QuestionCircleOutlined style={{ opacity: 0.6 }} />
                </span>
              </Tooltip>
            ),
            width: 150,
            render: (_, b) => {
              const rolls = b.rolls.map((r) => ({ ...r, chance: eff(r) }))
              const none = noneChance(rolls, (r) => onlyMoney(r.items))
              return (
                <Space orientation="vertical" size={0}>
                  <Rate pct={100 - none * 100} text={`${formatPercent(none)} trận`} />
                  <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
                    kể cả tiền: {formatPercent(noneChance(rolls))}
                  </Typography.Text>
                </Space>
              )
            },
          },
          {
            title: 'Tóm tắt',
            render: (_, b) => (
              <Typography.Text type="secondary" style={{ fontSize: 12.5, display: 'block', maxWidth: 620, whiteSpace: 'normal' }}>
                {b.rolls.map((r) => rollText(r, defs, names)).join(' · ')}
              </Typography.Text>
            ),
          },
          {
            title: '',
            width: 100,
            render: (_, b, i) => (
              <Space size={0}>
                <Button
                  type="text"
                  icon={<CopyOutlined />}
                  title="Nhân bản nhóm"
                  onClick={() =>
                    set((d) => {
                      const copy = structuredClone(b)
                      const top = Math.max(...d.map((x) => x.max_level))
                      copy.min_level = top + 1
                      copy.max_level = top + 1 + (b.max_level - b.min_level)
                      d.push(copy)
                    })
                  }
                />
                <Button
                  type="text"
                  danger
                  icon={<DeleteOutlined />}
                  title="Xoá nhóm"
                  onClick={() => {
                    set((d) => void d.splice(i, 1))
                    setOpen((o) => shiftOpen(o, i, null))
                  }}
                />
              </Space>
            ),
          },
        ]}
      />
      <Button
        icon={<PlusOutlined />}
        onClick={() =>
          set((d) => {
            const top = d.length ? Math.max(...d.map((x) => x.max_level)) : 0
            d.push({ min_level: top + 1, max_level: top + 10, rolls: [newRoll()] })
          })
        }
      >
        Thêm nhóm cấp
      </Button>
    </Space>
  )
}
