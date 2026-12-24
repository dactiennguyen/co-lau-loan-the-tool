import { Button, DatePicker, Input, Switch, Table, Tag, Tooltip, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined, QuestionCircleOutlined, SortAscendingOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { Hint, IntInput } from '@/components/config/fields'
import { VN_TZ } from '@/lib/format'
import { BONUS_PERCENT_MAX, PROMO_NAME_MAX, PROMOS_MAX, promoState } from '@/lib/donate'
import type { DonateRules, Promo } from '@/types/donate'

const DAY_MS = 86_400_000
/** Việt Nam không đổi giờ mùa hè: luôn UTC+7. */
const VN_OFFSET_MS = 7 * 3_600_000

/** ms Unix → dayjs giờ máy mang đúng giờ đồng hồ Việt Nam (DatePicker hiện và sửa theo giờ máy). */
export const toPicker = (ms: number): Dayjs => dayjs(dayjs(ms).tz(VN_TZ).format('YYYY-MM-DDTHH:mm:ss'))
/** Ngược của `toPicker`: giờ đồng hồ đã chọn hiểu là giờ Việt Nam. */
export const fromPicker = (d: Dayjs): number => dayjs.tz(d.format('YYYY-MM-DDTHH:mm:ss'), VN_TZ).valueOf()

/** 00:00 giờ Việt Nam của ngày chứa `ms`. */
const vnDayStart = (ms: number) => Math.floor((ms + VN_OFFSET_MS) / DAY_MS) * DAY_MS - VN_OFFSET_MS

const STATE: Record<ReturnType<typeof promoState>, { color: string; label: string }> = {
  upcoming: { color: 'blue', label: 'Chưa tới' },
  running: { color: 'green', label: 'Đang chạy' },
  ended: { color: 'default', label: 'Đã hết' },
}

/** Đợt mới: từ 00:00 ngày mai giờ Việt Nam, 7 ngày, thưởng 20%. */
function newPromo(now: number): Promo {
  const start = vnDayStart(now) + DAY_MS
  return { name: 'Khuyến mại', start, end: start + 7 * DAY_MS, percent: 20, first_only: false }
}

/**
 * Bảng "Khuyến mại theo ngày" của tab Kim & khuyến mại: giao dịch tới trong đợt được thêm % Kim khi cao hơn bậc thưởng (lấy
 * mức cao hơn, không cộng dồn). Giờ là giờ Việt Nam.
 */
export function DonatePromos({ r, set }: { r: DonateRules; set: (fn: (d: DonateRules) => void) => void }) {
  const promos = r.promos ?? []
  const now = Date.now()
  const edit = (i: number, fn: (p: Promo) => void) => set((d) => fn((d.promos ??= [])[i]))
  return (
    <>
      <Typography.Text type="secondary">
        Giao dịch tới trong đợt được thêm % Kim. Bậc thưởng và đợt không cộng dồn: lấy mức cao hơn (bằng nhau tính là bậc). Nhiều
        đợt cùng chạy thì lấy đợt % cao nhất. Tối đa {PROMOS_MAX} đợt; đợt đã hết vẫn để lại được để xem.
      </Typography.Text>
      <Table
        size="small"
        style={{ marginTop: 8 }}
        rowKey={(_, i) => String(i)}
        pagination={false}
        dataSource={promos}
        locale={{ emptyText: 'Không có đợt khuyến mại' }}
        scroll={{ x: 'max-content' }}
        columns={[
          {
            title: 'Tên đợt',
            key: 'name',
            render: (_, p, i) => (
              <Input
                maxLength={PROMO_NAME_MAX}
                style={{ width: 180 }}
                value={p.name}
                status={p.name.trim() ? undefined : 'error'}
                placeholder="Mừng khai mở"
                onChange={(e) => edit(i, (x) => void (x.name = e.target.value))}
              />
            ),
          },
          {
            title: 'Thời gian (giờ Việt Nam)',
            key: 'time',
            render: (_, p, i) => (
              <DatePicker.RangePicker
                showTime={{ format: 'HH:mm' }}
                format="DD/MM/YYYY HH:mm"
                allowClear={false}
                status={p.start && p.end > p.start ? undefined : 'error'}
                value={p.start ? [toPicker(p.start), toPicker(p.end)] : null}
                onChange={(v) => {
                  if (v?.[0] && v[1]) edit(i, (x) => ((x.start = fromPicker(v[0]!)), (x.end = fromPicker(v[1]!))))
                }}
              />
            ),
          },
          {
            title: 'Thưởng thêm',
            key: 'percent',
            render: (_, p, i) => (
              <IntInput
                min={1}
                max={BONUS_PERCENT_MAX}
                width={110}
                suffix="%"
                value={p.percent}
                onChange={(v) => edit(i, (x) => void (x.percent = v))}
              />
            ),
          },
          {
            title: (
              <Tooltip title="Chỉ lần nạp đầu tiên của mỗi tài khoản trong đợt; các lần sau tính như không có đợt này">
                Chỉ lần đầu <QuestionCircleOutlined />
              </Tooltip>
            ),
            key: 'first',
            render: (_, p, i) => (
              <Switch size="small" checked={p.first_only} onChange={(v) => edit(i, (x) => void (x.first_only = v))} />
            ),
          },
          {
            title: '',
            key: 'state',
            render: (_, p) => {
              const s = STATE[promoState(p, now)]
              return (
                <Tag color={s.color} style={{ marginInlineEnd: 0 }}>
                  {s.label}
                </Tag>
              )
            },
          },
          {
            title: '',
            key: 'del',
            width: 48,
            render: (_, __, i) => (
              <Button aria-label="Bỏ đợt" icon={<DeleteOutlined />} onClick={() => set((d) => void d.promos?.splice(i, 1))} />
            ),
          },
        ]}
      />
      <div style={{ display: 'flex', gap: 8, marginTop: 8, flexWrap: 'wrap' }}>
        <Button
          type="dashed"
          icon={<PlusOutlined />}
          disabled={promos.length >= PROMOS_MAX}
          onClick={() => set((d) => void (d.promos ??= []).push(newPromo(Date.now())))}
        >
          Thêm đợt
        </Button>
        <Button
          icon={<SortAscendingOutlined />}
          disabled={promos.length < 2}
          onClick={() => set((d) => void d.promos?.sort((a, b) => a.start - b.start))}
        >
          Sắp theo ngày
        </Button>
      </div>
      <div style={{ marginTop: 6 }}>
        <Hint>
          Tính theo giờ máy chủ nhận giao dịch (thường vài giây sau khi chuyển), từ giờ bắt đầu tới trước giờ kết thúc; gửi tay
          ở tab Giao dịch cũng tính theo giờ đó. Thư ghi tên đợt; cửa sổ Nạp Kim trong game ghi tên và % của đợt đang chạy.
        </Hint>
      </div>
    </>
  )
}
