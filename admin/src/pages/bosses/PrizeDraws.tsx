import { useMemo, useState, type ReactNode } from 'react'
import { Button, Modal, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, EditOutlined, PlusOutlined } from '@ant-design/icons'
import { barColor } from '@/components/config/Explain'
import { GiftWheel } from '@/components/config/GiftWheel'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { LockCell } from '@/components/config/LockCell'
import { ShareInput, usePins } from '@/components/config/ShareInput'
import { Hint, IntInput } from '@/components/config/fields'
import { KIM, PRIZE_KINDS_MAX, PRIZE_PICKS_MAX, addDraw, drawProblems, isPrizeMoney, newPick, pickLockText, pickQtyMax, pickShares, qtyText, removeDraw, setPickItem } from '@/lib/bossPrize'
import { itemName } from '@/lib/constants'
import { keyed, type Keyed } from '@/lib/keyed'
import { luckyLock, luckyLockMode, setLockRate, setLuckyLockMode } from '@/lib/lock'
import { addRow, removeRow } from '@/lib/rebalance'
import type { BossPrize, BossPrizeDraw, BossPrizePick, ItemDef } from '@/types'

/** Quà Boss thế giới không nhận Kim: ô chọn món ẩn Kim. */
const NO_KIM = [KIM] as const
const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`

type Row = Keyed<BossPrizePick>

/**
 * Các ô ngẫu nhiên của một quà Boss thế giới (`random`, docs/rules/boss.md#ô-ngẫu-nhiên): mỗi ô cho người nhận đúng một món,
 * bốc riêng từng người. Dưới quà là một dòng tóm tắt mỗi ô; bấm Sửa mở cửa sổ sửa các món của ô.
 */
export function PrizeDraws({ title, value, onChange }: { title: string; value: BossPrize; onChange: (v: BossPrize) => void }) {
  const draws = useMemo(() => value.random ?? [], [value.random])
  const [open, setOpen] = useState<number | null>(null)
  const ids = useMemo(() => draws.flatMap((d) => d.picks.map((p) => p.item)), [draws])
  const names = useItemNames(ids)
  const change = (fn: (p: BossPrize) => void) => {
    const next = structuredClone(value)
    fn(next)
    onChange(next)
  }
  const full = value.items.length + draws.length >= PRIZE_KINDS_MAX
  const editing = open != null ? draws[open] : undefined
  return (
    <Space orientation="vertical" size={4} style={{ width: '100%' }}>
      {draws.map((d, i) => (
        <DrawLine key={i} name={`Ô ngẫu nhiên ${i + 1}`} draw={d} names={names} onEdit={() => setOpen(i)} onRemove={() => change((p) => removeDraw(p, i))} label={`${title}: ô ngẫu nhiên ${i + 1}`} />
      ))}
      <Space size={8} wrap>
        <Button
          size="small"
          icon={<PlusOutlined />}
          disabled={full}
          onClick={() => {
            change(addDraw)
            setOpen(draws.length)
          }}
        >
          Thêm ô ngẫu nhiên
        </Button>
        {full && <Hint>món cố định cộng số ô tối đa {PRIZE_KINDS_MAX}</Hint>}
      </Space>
      {editing && open != null && (
        <DrawModal
          title={`${title}: ô ngẫu nhiên ${open + 1}`}
          draw={editing}
          names={names}
          note={
            <>
              Mỗi người nhận quà này được thêm <b>đúng một món</b> trong danh sách, bốc riêng từng người theo % lúc boss chết. Số
              lượng bốc đều từ ít nhất tới nhiều nhất. Món đã bốc gửi chung thư với phần quà cố định. Bấm Xong rồi Áp dụng ở
              đầu trang để lưu.
            </>
          }
          lockNote="Mỗi người nhận bốc một lần cho cả chồng món."
          money
          fresh={newPick}
          set={(fn) => change((p) => fn(p.random![open].picks))}
          onClose={() => setOpen(null)}
        />
      )}
    </Space>
  )
}

/** Một dòng tóm tắt: "Ô ngẫu nhiên 1 (một món): Xu ×10.000–30.000 60% · Đá cấp 7 ×1–2 30% (Không khóa)". */
export function DrawLine({ name, draw, names, onEdit, onRemove, label }: { name: string; draw: BossPrizeDraw; names: Map<number, ItemDef>; onEdit: () => void; onRemove: () => void; label: string }) {
  const shares = pickShares(draw)
  const problems = drawProblems(draw)
  return (
    <div style={{ maxWidth: 620 }}>
      <Space size={4} wrap style={{ rowGap: 2 }}>
        <Tag color="purple" style={{ marginInlineEnd: 4 }}>
          {name} · một món
        </Tag>
        <Button type="text" size="small" icon={<EditOutlined />} aria-label={`Sửa ${label}`} onClick={onEdit}>
          Sửa
        </Button>
        <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label={`Bỏ ${label}`} onClick={onRemove} />
      </Space>
      <div style={{ fontSize: 12.5, lineHeight: 1.5 }}>
        {draw.picks.map((p, i) => {
          const lock = pickLockText(p)
          return (
            <span key={i} style={{ whiteSpace: 'nowrap', marginRight: 10 }}>
              <span style={{ display: 'inline-block', width: 8, height: 8, borderRadius: 2, background: barColor(i), marginRight: 5 }} />
              {itemName(p.item, names.get(p.item)?.name)} {qtyText(p)}{' '}
              <Typography.Text type="secondary" className="num">
                {pct(shares[i])}
              </Typography.Text>
              {/* Khóa là mặc định của quà: chỉ ghi khi khác. */}
              {lock && lock !== 'Khóa' && <Typography.Text type="secondary"> · {lock}</Typography.Text>}
            </span>
          )
        })}
      </div>
      {problems.map((e) => (
        <div key={e}>
          <Hint danger>{e}</Hint>
        </div>
      ))}
    </div>
  )
}

/**
 * Cửa sổ sửa các món của một ô: vòng %, bảng món (số lượng từ–đến, % trong ô, khóa). Sửa vào thẳng bản nháp; Xong chỉ đóng.
 * `money`: chọn được Xu; `fresh`: món của dòng mới.
 */
export function DrawModal({
  title,
  draw,
  names,
  note,
  lockNote,
  money = false,
  fresh,
  set,
  onClose,
}: {
  title: string
  draw: BossPrizeDraw
  names: Map<number, ItemDef>
  note: ReactNode
  lockNote: string
  money?: boolean
  fresh: () => BossPrizePick
  set: (fn: (p: BossPrizePick[]) => void) => void
  onClose: () => void
}) {
  const pins = usePins()
  const picks = draw.picks
  const pinned = pins.get('w')
  const weights = picks.map((x) => x.weight)
  const setWeights = (p: BossPrizePick[], w: number[]) => p.forEach((x, i) => void (x.weight = w[i]))
  const problems = drawProblems(draw)

  const columns: TableColumnsType<Row> = [
    {
      title: 'Món',
      key: 'item',
      render: (_, x, i) => (
        <ItemSelect names={names} money={money} exclude={NO_KIM} value={x.item} onChange={(v) => set((p) => setPickItem(p[i], v))} style={{ width: 240 }} aria-label={`${title}: món ${i + 1}`} />
      ),
    },
    {
      title: 'Số lượng (bốc đều)',
      key: 'qty',
      render: (_, x, i) => {
        const most = pickQtyMax(x.item)
        const bad = x.min < 1 || x.min > x.max || x.max > most
        return (
          <Space orientation="vertical" size={2}>
            <Space size={4}>
              <IntInput size="small" aria-label={`${title}: ít nhất của món ${i + 1}`} min={1} max={most} width={110} value={x.min} status={bad ? 'error' : undefined} onChange={(v) => set((p) => void (p[i].min = v))} />
              <Typography.Text type="secondary">–</Typography.Text>
              <IntInput size="small" aria-label={`${title}: nhiều nhất của món ${i + 1}`} min={1} max={most} width={110} value={x.max} status={bad ? 'error' : undefined} onChange={(v) => set((p) => void (p[i].max = v))} />
            </Space>
            {bad && <Hint danger>cần ít nhất ≤ nhiều nhất</Hint>}
          </Space>
        )
      },
    },
    {
      title: '% trong ô',
      key: 'share',
      render: (_, _x, i) => (
        <ShareInput
          weights={weights}
          index={i}
          pinned={pinned}
          onPin={() => pins.toggle('w', i)}
          onChange={(w) => set((p) => setWeights(p, w))}
          label={`${title}: món ${i + 1}`}
          sliderWidth={100}
          showRaw={false}
        />
      ),
    },
    {
      title: 'Khóa',
      key: 'locked',
      width: 160,
      render: (_, x, i) =>
        isPrizeMoney(x.item) ? (
          <Hint>tiền vào ví</Hint>
        ) : (
          <LockCell
            mode={luckyLockMode(x)}
            rate={luckyLock(x)}
            autoLabel="Mặc định"
            modes={['locked', 'free', 'random']}
            note={lockNote}
            label={`${title}: khóa giao dịch món ${i + 1}`}
            pins={pins}
            pinKey={`lock-${i}`}
            onMode={(m) => set((p) => setLuckyLockMode(p[i], m))}
            onRate={(v) => set((p) => setLockRate(p[i], v))}
          />
        ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, _x, i) => (
        <Button
          type="text"
          danger
          size="small"
          icon={<DeleteOutlined />}
          aria-label={`${title}: bỏ món ${i + 1}`}
          disabled={picks.length <= 1}
          onClick={() => {
            set((p) => {
              const w = removeRow(weights, i, pinned)
              p.splice(i, 1)
              setWeights(p, w)
            })
            // Các dòng sau đổi chỗ: bỏ mọi ghim của cửa sổ (cả ghim vòng khóa).
            pins.reset()
          }}
        />
      ),
    },
  ]

  return (
    <Modal
      open
      title={title}
      width={1040}
      onCancel={onClose}
      footer={
        <Button type="primary" onClick={onClose}>
          Xong
        </Button>
      }
    >
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          {note}
        </Typography.Paragraph>
        <GiftWheel caption="món" parts={picks.map((x, i) => ({ label: `${itemName(x.item, names.get(x.item)?.name)} ${qtyText(x)}`, value: x.weight, color: barColor(i) }))} />
        <Table<Row> rowKey="_key" size="small" columns={columns} dataSource={keyed(picks)} pagination={false} scroll={{ x: 'max-content' }} />
        <Space size={8} wrap>
          <Button
            size="small"
            icon={<PlusOutlined />}
            disabled={picks.length >= PRIZE_PICKS_MAX}
            onClick={() =>
              set((p) => {
                const w = addRow(weights, pinned)
                p.push(fresh())
                setWeights(p, w)
              })
            }
          >
            Thêm món
          </Button>
          {problems.map((e) => (
            <Hint key={e} danger>
              {e}
            </Hint>
          ))}
        </Space>
      </Space>
    </Modal>
  )
}
