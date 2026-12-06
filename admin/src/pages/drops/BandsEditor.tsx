import { Button, InputNumber, Select, Space, Table, Tag, Tooltip, Typography } from 'antd'
import { CopyOutlined, DeleteOutlined, PlusOutlined, QuestionCircleOutlined } from '@ant-design/icons'
import { LockMark } from '@/components/config/LockMark'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { IndependentHint } from '@/components/config/ShareInput'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { QUALITY_NAMES, itemName } from '@/lib/constants'
import type { DropBand, DropRoll } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { onlyMoney, setUnlocked } from '@/lib/mobDrops'

const QUALITY_OPTIONS = QUALITY_NAMES.map((label, value) => ({ value, label }))

export const newRoll = (): DropRoll => ({ chance: 0.1, items: [], min: 1, max: 1, quality: 1 })

/** Sửa bản nháp theo kiểu đột biến trên một bản sao. */
export function mutate<T>(cfg: ConfigDraft<T>, fn: (d: T) => void) {
  cfg.setDraft((d) => {
    if (d == null) return d
    const next = structuredClone(d)
    fn(next)
    return next
  })
}

/** Tỉ lệ 0..1 sửa dưới dạng %. */
export function ChanceInput({ value, onChange }: { value: number; onChange: (v: number) => void }) {
  return (
    <InputNumber
      min={0}
      max={100}
      step={0.5}
      precision={3}
      value={Math.round(value * 100_000) / 1000}
      onChange={(v) => onChange(Math.min(1, Math.max(0, Number(v ?? 0) / 100)))}
      suffix="%"
      style={{ width: 110 }}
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
      <ChanceInput value={value} onChange={onChange} />
      <LockMark share={value} />
    </Space>
  )
}

function overlaps(bands: DropBand[], i: number) {
  const b = bands[i]
  return bands.some((o, j) => j !== i && o.min_level <= b.max_level && b.min_level <= o.max_level)
}

export function BandsEditor({ cfg }: { cfg: ConfigDraft<DropBand[]> }) {
  const bands = cfg.draft ?? []
  const names = useItemNames(bands.flatMap((b) => b.rolls.flatMap((r) => r.items)))
  const set = (fn: (d: DropBand[]) => void) => mutate(cfg, fn)

  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={12}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Mỗi nhóm áp cho quái có cấp trong khoảng; mỗi dòng bốc riêng theo tỉ lệ, ra thì lấy ngẫu nhiên một món trong danh
        sách, số lượng đều trong khoảng. Xu khóa còn nhân % của sự kiện. Boss thế giới không rơi đồ theo bảng này.
      </Typography.Paragraph>
      <IndependentHint>
        Tỉ lệ từng dòng là độc lập: một trận có thể ra nhiều dòng hoặc không dòng nào, nên các tỉ lệ không cần cộng thành 100% và
        tăng dòng này không làm giảm dòng khác. “% không khóa” cũng riêng từng dòng: khi dòng ra một món không phải tiền, phần đó
        nhặt lên không khóa giao dịch.
      </IndependentHint>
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
                      <ChanceInput value={r.chance} onChange={(v) => set((d) => void (d[bi].rolls[ri].chance = v))} />
                    ),
                  },
                  {
                    title: 'Món (ra một trong số này)',
                    render: (_, r, ri) => (
                      <ItemSelect
                        mode="multiple"
                        money
                        names={names}
                        value={r.items}
                        status={r.items.length ? undefined : 'error'}
                        onChange={(v) =>
                          set((d) => {
                            d[bi].rolls[ri].items = v
                            if (onlyMoney(v)) setUnlocked(d[bi].rolls[ri], 0)
                          })
                        }
                        style={{ width: 360 }}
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
                        onClick={() => set((d) => void d[bi].rolls.splice(ri, 1))}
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
            title: 'Tóm tắt',
            render: (_, b) => (
              <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
                {b.rolls
                  .slice(0, 4)
                  .map((r) => `${(r.chance * 100).toLocaleString('vi-VN', { maximumFractionDigits: 2 })}% ${r.items.map((id) => itemName(id, names.get(id)?.name)).slice(0, 2).join('/')}${r.items.length > 2 ? '…' : ''}`)
                  .join(' · ')}
                {b.rolls.length > 4 ? ' · …' : ''}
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
                <Button type="text" danger icon={<DeleteOutlined />} title="Xoá nhóm" onClick={() => set((d) => void d.splice(i, 1))} />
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
