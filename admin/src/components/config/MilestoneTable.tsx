import { useState } from 'react'
import { Alert, Button, DatePicker, Space, Switch, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, LockOutlined, PlusOutlined, UnlockOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { Hint, IntInput } from '@/components/config/fields'
import { ItemSelect } from '@/components/config/ItemSelect'
import { VN_TZ, formatTime } from '@/lib/format'
import {
  MILESTONE_LIMITS,
  STATUS_LABEL,
  eventDays,
  eventError,
  eventStatus,
  isMoney,
  itemError,
  milestoneValue,
  needError,
  newMilestone,
  qtyMax,
  topId,
  type EventStatus,
  type MilestoneKind,
} from '@/lib/luckyMilestones'
import type { ItemDef, LuckyMilestone } from '@/types'

const STATUS_COLOR: Record<EventStatus, string> = { off: 'default', upcoming: 'blue', running: 'green', ended: 'orange' }

/** ms Unix → dayjs giờ máy mang đúng giờ đồng hồ Việt Nam (DatePicker hiện và sửa theo giờ máy). */
const toPicker = (ms: number): Dayjs => dayjs(dayjs(ms).tz(VN_TZ).format('YYYY-MM-DDTHH:mm:ss'))
/** Ngược của `toPicker`: giờ đồng hồ đã chọn hiểu là giờ Việt Nam. */
const fromPicker = (d: Dayjs): number => dayjs.tz(d.format('YYYY-MM-DDTHH:mm:ss'), VN_TZ).valueOf()

/** Phần chung của `LuckyRules`, `SpendRules` và `TopupRules`: đợt và bảng mốc. */
export interface MilestoneFields {
  event_start: number
  event_end: number
  milestone_seq?: number
  milestones: LuckyMilestone[]
}

type SetFields = (fn: (d: MilestoneFields) => void) => void

export function EventTag({ r }: { r: MilestoneFields }) {
  const status = eventStatus(r, Date.now())
  return <Tag color={STATUS_COLOR[status]}>{STATUS_LABEL[status]}</Tag>
}

/** Giờ bắt đầu, kết thúc của đợt (giờ Việt Nam). */
export function EventRange({ r, set }: { r: MilestoneFields; set: SetFields }) {
  const days = eventDays(r.event_start, r.event_end)
  return (
    <Space size={8} align="center" wrap>
      <Typography.Text>Thời gian (giờ Việt Nam):</Typography.Text>
      <DatePicker.RangePicker
        showTime={{ format: 'HH:mm' }}
        format="HH:mm DD/MM/YYYY"
        allowClear
        allowEmpty={[true, true]}
        status={eventError(r.event_start, r.event_end) ? 'error' : undefined}
        value={[r.event_start > 0 ? toPicker(r.event_start) : null, r.event_end > 0 ? toPicker(r.event_end) : null]}
        onChange={(v) =>
          set((d) => {
            d.event_start = v?.[0] ? fromPicker(v[0]) : 0
            d.event_end = v?.[1] ? fromPicker(v[1]) : 0
          })
        }
      />
      {days > 0 && (
        <Hint>
          {formatTime(r.event_start)} → {formatTime(r.event_end)} · {days} ngày
        </Hint>
      )}
    </Space>
  )
}

type Row = { m: LuckyMilestone; i: number }

/** Bảng mốc sửa được (thêm, bỏ mốc; mỗi mốc nhiều món, khoá từng món) của Lật hình, Mốc tiêu, Mốc nạp và Noel. */
export function MilestoneTable({
  r,
  set,
  kind,
  names,
  value,
  itemsTitle,
  emptyText,
}: {
  r: MilestoneFields
  set: SetFields
  kind: MilestoneKind
  names: Map<number, ItemDef>
  /** Giá một cái (Xu), `null` khi chưa có giá. */
  value: (item: number) => number | null
  itemsTitle: string
  emptyText: string
}) {
  const list = r.milestones
  // Thứ tự hiện theo `need`; giữ nguyên lúc đang gõ ô mốc để dòng không nhảy giữa chừng.
  const [hold, setHold] = useState<number[] | null>(null)
  const sorted = list.map((m, i) => ({ m, i })).sort((a, b) => a.m.need - b.m.need || a.m.id - b.m.id)
  const order = hold && hold.length === list.length ? hold : sorted.map((x) => x.i)
  const rows: Row[] = order.map((i) => ({ m: list[i], i }))
  const setMs = (i: number, fn: (m: LuckyMilestone) => void) => set((d) => fn(d.milestones[i]))
  const xu = (v: number) => Math.round(v).toLocaleString('vi-VN')
  // Ô mốc rộng đủ cho số lớn nhất của trang (Mốc nạp tới 1.000.000.000 đ).
  const needWidth = kind.needMax > MILESTONE_LIMITS.needMax ? 160 : 110

  const columns: TableColumnsType<Row> = [
    {
      title: `Mốc (${kind.unit})`,
      key: 'need',
      width: needWidth + 40,
      render: (_, { i }) => {
        const err = needError(list, i, kind)
        return (
          <Space orientation="vertical" size={2}>
            <IntInput
              size="small"
              aria-label={`Số ${kind.unit} của mốc`}
              min={1}
              max={kind.needMax}
              width={needWidth}
              suffix={kind.unit}
              value={list[i].need}
              status={err ? 'error' : undefined}
              onFocus={() => setHold(order)}
              onBlur={() => setHold(null)}
              onChange={(v) => setMs(i, (m) => void (m.need = v))}
            />
            {err && <Hint danger>{err}</Hint>}
          </Space>
        )
      },
    },
    {
      title: itemsTitle,
      key: 'items',
      render: (_, { m, i }) => {
        const v = milestoneValue(m, value)
        return (
          <Space orientation="vertical" size={4}>
            {m.items.map((it, k) => {
              const err = itemError(m.items, k, undefined, kind)
              return (
                <Space key={k} orientation="vertical" size={0}>
                  <Space size={6} align="center">
                    <ItemSelect money names={names} value={it.item} onChange={(x) => setMs(i, (mm) => void (mm.items[k].item = x))} style={{ width: 260 }} />
                    <IntInput
                      size="small"
                      aria-label="Số lượng"
                      min={1}
                      max={qtyMax(it.item, kind)}
                      width={110}
                      value={it.qty}
                      status={err ? 'error' : undefined}
                      onChange={(x) => setMs(i, (mm) => void (mm.items[k].qty = x))}
                    />
                    {isMoney(it.item) ? (
                      <Hint>tiền</Hint>
                    ) : (
                      <Switch
                        size="small"
                        aria-label="Khoá giao dịch"
                        checkedChildren={<LockOutlined />}
                        unCheckedChildren={<UnlockOutlined />}
                        checked={it.locked}
                        onChange={(x) => setMs(i, (mm) => void (mm.items[k].locked = x))}
                      />
                    )}
                    <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ món" onClick={() => setMs(i, (mm) => void mm.items.splice(k, 1))} />
                  </Space>
                  {err && <Hint danger>{err}</Hint>}
                </Space>
              )
            })}
            {m.items.length === 0 && <Hint danger>mốc chưa có quà</Hint>}
            <Space size={8} align="center">
              <Button
                size="small"
                icon={<PlusOutlined />}
                disabled={m.items.length >= MILESTONE_LIMITS.itemsMax}
                onClick={() => setMs(i, (mm) => void mm.items.push({ item: 40, qty: 1_000, locked: true }))}
              >
                Thêm món
              </Button>
              {m.items.length > 0 && (
                <Hint>
                  ≈ {v.rough ? 'ước ' : ''}
                  {xu(v.xu)} Xu
                </Hint>
              )}
            </Space>
          </Space>
        )
      },
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, { i }) => (
        <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ mốc" onClick={() =>
            set((d) => {
              // Giữ id lớn nhất trước khi xoá: mốc thêm sau đó không lấy lại id của mốc này.
              d.milestone_seq = topId(d.milestones, d.milestone_seq ?? 0)
              d.milestones.splice(i, 1)
            })
          } />
      ),
    },
  ]

  return (
    <>
      {list.length > MILESTONE_LIMITS.milestonesMax && <Alert type="error" showIcon title={`Tối đa ${MILESTONE_LIMITS.milestonesMax} mốc`} />}
      <Table<Row>
        rowKey={(x) => `${x.m.id}-${x.i}`}
        size="small"
        columns={columns}
        dataSource={rows}
        pagination={false}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText }}
      />
      <div>
        <Button
          icon={<PlusOutlined />}
          disabled={list.length >= MILESTONE_LIMITS.milestonesMax}
          onClick={() =>
            set((d) => {
              const m = newMilestone(d.milestones, d.milestone_seq ?? 0, kind)
              d.milestones.push(m)
              d.milestone_seq = m.id
            })
          }
        >
          Thêm mốc
        </Button>
      </div>
    </>
  )
}
