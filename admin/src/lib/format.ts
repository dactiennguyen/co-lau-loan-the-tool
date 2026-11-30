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

export function formatCount(value?: number | null): string {
  return value == null ? '—' : value.toLocaleString('vi-VN')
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
