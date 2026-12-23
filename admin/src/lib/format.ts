import dayjs from 'dayjs'
import utc from 'dayjs/plugin/utc'
import timezone from 'dayjs/plugin/timezone'
import 'dayjs/locale/vi'

dayjs.extend(utc)
dayjs.extend(timezone)
dayjs.locale('vi')

export const VN_TZ = 'Asia/Ho_Chi_Minh'

/** Giờ Việt Nam `HH:mm DD/MM/YYYY`; số rất lớn (khoá vĩnh viễn) thì "vĩnh viễn". */
export function formatTime(ms?: number | null): string {
  if (ms == null) return '—'
  if (ms >= 9e15) return 'vĩnh viễn'
  return dayjs(ms).tz(VN_TZ).format('HH:mm DD/MM/YYYY')
}

/** Khoá tài khoản đến khi nào: "vĩnh viễn" (server gửi u64::MAX, JS làm tròn nên so ngưỡng) hay "tới HH:mm DD/MM/YYYY". */
export function formatLockUntil(ms?: number | null): string {
  if (ms == null) return '—'
  return ms >= 9e15 ? 'vĩnh viễn' : `tới ${formatTime(ms)}`
}

/** Ngày `YYYY-MM-DD` (ngày sinh, ngày điểm danh…) thành `DD/MM/YYYY`; chuỗi khác giữ nguyên. */
export function formatDay(day?: string | null): string {
  if (!day) return '—'
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(day)
  return m ? `${m[3]}/${m[2]}/${m[1]}` : day
}

export function formatCount(value?: number | null): string {
  return value == null ? '—' : value.toLocaleString('vi-VN')
}

/** Số thập phân kiểu Việt (dấu phẩy thập phân, dấu chấm ngăn nghìn), `digits` chữ số sau dấu phẩy. */
export function formatDecimal(v: number, digits = 1): string {
  return v.toLocaleString('vi-VN', { minimumFractionDigits: digits, maximumFractionDigits: digits })
}

export function formatPercent(v: number): string {
  return `${(v * 100).toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%`
}

export function formatUptime(secs: number): string {
  const d = Math.floor(secs / 86400)
  const h = Math.floor((secs % 86400) / 3600)
  const m = Math.floor((secs % 3600) / 60)
  return d ? `${d} ngày ${h} giờ` : h ? `${h} giờ ${m} phút` : `${m} phút`
}

export const numberInputProps = {
  formatter: (value?: string | number) =>
    value === undefined || value === '' ? '' : `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.'),
  parser: (value?: string) => (value ? Number(value.replace(/\./g, '')) : 0) as unknown as number,
}

/** Khoảng thời gian ngắn gọn: `45 giây`, `5 phút`, `1 giờ 30 phút`, `2 ngày 3 giờ`. */
export function formatDuration(secs: number): string {
  const s = Math.max(0, Math.round(secs))
  if (s < 60) return `${s} giây`
  const d = Math.floor(s / 86400)
  const h = Math.floor((s % 86400) / 3600)
  const m = Math.floor((s % 3600) / 60)
  const r = s % 60
  if (d) return h ? `${d} ngày ${h} giờ` : `${d} ngày`
  if (h) return m ? `${h} giờ ${m} phút` : `${h} giờ`
  return r ? `${m} phút ${r} giây` : `${m} phút`
}
