import { useState } from 'react'
import { Alert, Button, DatePicker, Space, Switch, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, LockOutlined, PlusOutlined, UnlockOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { Hint, IntInput, fmt } from '@/components/config/fields'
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
  topId,
  qtyMax,
  unreachable,
  type EventStatus,
} from '@/lib/luckyMilestones'
import type { ItemDef, LuckyMilestone, LuckyRules } from '@/types'

const STATUS_COLOR: Record<EventStatus, string> = { off: 'default', upcoming: 'blue', running: 'green', ended: 'orange' }

/** ms Unix → dayjs giờ máy mang đúng giờ đồng hồ Việt Nam (DatePicker hiện và sửa theo giờ máy). */
const toPicker = (ms: number): Dayjs => dayjs(dayjs(ms).tz(VN_TZ).format('YYYY-MM-DDTHH:mm:ss'))
/** Ngược của `toPicker`: giờ đồng hồ đã chọn hiểu là giờ Việt Nam. */
const fromPicker = (d: Dayjs): number => dayjs.tz(d.format('YYYY-MM-DDTHH:mm:ss'), VN_TZ).valueOf()

type Row = { m: LuckyMilestone; i: number }

/**
 * Khung "Đợt sự kiện & thưởng mốc" của trang Lật hình: giờ bắt đầu, kết thúc (giờ Việt Nam) và bảng mốc. Đạt mốc trong đợt
 * thì server gửi mọi món của mốc vào Hòm thư (không có nút Nhận).
 */
export function LuckyMilestones({
  r,
  set,
  names,
  value,
}: {
  r: LuckyRules
  set: (fn: (d: LuckyRules) => void) => void
  names: Map<number, ItemDef>
  /** Giá một cái (Xu), `null` khi chưa có giá. */
  value: (item: number) => number | null
}) {
  const list = r.milestones
  // Thứ tự hiện theo `need`; giữ nguyên lúc đang gõ ô mốc để dòng không nhảy giữa chừng.
  const [hold, setHold] = useState<number[] | null>(null)
  const sorted = list.map((m, i) => ({ m, i })).sort((a, b) => a.m.need - b.m.need || a.m.id - b.m.id)
  const order = hold && hold.length === list.length ? hold : sorted.map((x) => x.i)
  const rows: Row[] = order.map((i) => ({ m: list[i], i }))
  const status = eventStatus(r, Date.now())
  const evError = eventError(r.event_start, r.event_end)
  const days = eventDays(r.event_start, r.event_end)
  const far = unreachable(r)
  const setMs = (i: number, fn: (m: LuckyMilestone) => void) => set((d) => fn(d.milestones[i]))
  const xu = (v: number) => Math.round(v).toLocaleString('vi-VN')

  const columns: TableColumnsType<Row> = [
    {
      title: 'Mốc (lượt)',
      key: 'need',
      width: 150,
      render: (_, { i }) => {
        const err = needError(list, i)
        return (
          <Space orientation="vertical" size={2}>
            <IntInput
              size="small"
              aria-label="Số lượt của mốc"
              min={1}
              max={MILESTONE_LIMITS.needMax}
              width={110}
              suffix="lượt"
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
      title: 'Quà (gửi vào Hòm thư)',
      key: 'items',
      render: (_, { m, i }) => {
        const v = milestoneValue(m, value)
        return (
          <Space orientation="vertical" size={4}>
            {m.items.map((it, k) => {
              const err = itemError(m.items, k)
              return (
                <Space key={k} orientation="vertical" size={0}>
                  <Space size={6} align="center">
                    <ItemSelect money names={names} value={it.item} onChange={(x) => setMs(i, (mm) => void (mm.items[k].item = x))} style={{ width: 260 }} />
                    <IntInput
                      size="small"
                      aria-label="Số lượng"
                      min={1}
                      max={qtyMax(it.item)}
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
                onClick={() => setMs(i, (mm) => void mm.items.push({ item: 41, qty: 1_000, locked: true }))}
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
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space size={8} align="center" wrap>
        <Typography.Title level={5} style={{ margin: 0 }}>
          Đợt sự kiện &amp; thưởng mốc
        </Typography.Title>
        <Tag color={STATUS_COLOR[status]}>{STATUS_LABEL[status]}</Tag>
      </Space>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Chỉ lượt lật trong đợt mới được đếm. Lần lật làm số lượt trong đợt vượt mốc thì server gửi ngay mọi món của mốc vào Hòm thư
        (không có nút Nhận). Mỗi mốc có mã cố định: sửa số lượt giữa đợt không gửi lại mốc đã gửi. Đợt mới (giờ bắt đầu khác) thì
        mọi người đếm lại từ 0.
      </Typography.Paragraph>
      <Space size={8} align="center" wrap>
        <Typography.Text>Thời gian (giờ Việt Nam):</Typography.Text>
        <DatePicker.RangePicker
          showTime={{ format: 'HH:mm' }}
          format="HH:mm DD/MM/YYYY"
          allowClear
          allowEmpty={[true, true]}
          status={evError ? 'error' : undefined}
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
      <Hint>
        Sửa giờ của đợt chưa kết thúc, hay kéo dài đợt đã hết, vẫn là đợt đó: người chơi giữ số lượt và các mốc đã nhận. Đợt mới (đếm
        lại từ 0) là đợt đặt sau khi đợt cũ hết, bắt đầu từ giờ kết thúc cũ trở đi.
      </Hint>
      {evError && <Alert type="error" showIcon title={evError} />}
      {!evError && list.length > 0 && r.event_start === 0 && (
        <Alert type="info" showIcon title="Chưa đặt đợt sự kiện: các mốc đang tắt, lượt lật không được đếm" />
      )}
      {list.length > MILESTONE_LIMITS.milestonesMax && <Alert type="error" showIcon title={`Tối đa ${MILESTONE_LIMITS.milestonesMax} mốc`} />}
      {far && (
        <Alert
          type="warning"
          showIcon
          title={`Không đạt được trong đợt: ${far.list.map((m) => `mốc ${fmt(m.need)} lượt`).join(', ')}`}
          description={`Đợt ${far.days} ngày × tối đa ${fmt(r.daily_max)} lượt mỗi ngày = ${fmt(far.most)} lượt.`}
        />
      )}
      <Table<Row>
        rowKey={(x) => `${x.m.id}-${x.i}`}
        size="small"
        columns={columns}
        dataSource={rows}
        pagination={false}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Chưa có mốc: thưởng mốc đang tắt' }}
      />
      <Button icon={<PlusOutlined />} disabled={list.length >= MILESTONE_LIMITS.milestonesMax} onClick={() =>
          set((d) => {
            const m = newMilestone(d.milestones, d.milestone_seq ?? 0)
            d.milestones.push(m)
            d.milestone_seq = m.id
          })
        }>
        Thêm mốc
      </Button>
    </Space>
  )
}
