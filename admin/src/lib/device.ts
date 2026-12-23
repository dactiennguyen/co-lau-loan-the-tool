// Kiểm tra thiết bị (game-server/docs/rules/device.md): tên cờ và nền tảng client báo trong DeviceReport, cho cảnh báo
// `device_tamper` / `device_rooted` và ô "Thiết bị" của trang người chơi.

/** Mã cờ (`core::device::DeviceFlag::code`). */
export type DeviceFlagCode =
  | 'root'
  | 'jailbreak'
  | 'emulator'
  | 'frida'
  | 'hook'
  | 'debugger'
  | 'injected_lib'
  | 'cheat_process'
  | 'sip_off'
  | 'system_debuggable'
  | 'check_crashed'

/** Tên cờ như server (`admin.text.device_flag.*`), cho số liệu cảnh báo (chỉ có mã). */
export const DEVICE_FLAG_LABELS: Record<DeviceFlagCode, string> = {
  root: 'Root',
  jailbreak: 'Jailbreak',
  emulator: 'Giả lập',
  frida: 'Frida',
  hook: 'Hook',
  debugger: 'Debugger',
  injected_lib: 'Thư viện lạ',
  cheat_process: 'Công cụ gian lận',
  sip_off: 'Tắt SIP',
  system_debuggable: 'Hệ điều hành bản debug',
  check_crashed: 'Lần kiểm trước bị dừng giữa chừng',
}

/** Cờ công cụ can thiệp (cảnh báo `device_tamper`, người chơi được nhắc); cờ còn lại là máy mở khoá (`device_rooted`). */
const TAMPER: ReadonlySet<string> = new Set(['frida', 'hook', 'debugger', 'injected_lib', 'cheat_process'])

export const PLATFORM_LABELS: Record<string, string> = {
  unknown: 'Không rõ',
  android: 'Android',
  ios: 'iOS',
  windows: 'Windows',
  macos: 'macOS',
  linux: 'Linux',
}

export function isTamperFlag(code: string): boolean {
  return TAMPER.has(code)
}

/** Cờ chỉ để biết (`check_crashed`: lần kiểm trước chết giữa chừng nên phiên này bỏ phần kiểm native), không cảnh báo. */
export function isInfoFlag(code: string): boolean {
  return code === 'check_crashed'
}

/** Cờ thật sự là dấu vết (bỏ cờ chỉ để biết): dùng để đếm và để biết máy có "sạch" không. */
export function foundFlags(codes: readonly string[]): string[] {
  return codes.filter((c) => !isInfoFlag(c))
}

/** Tên một cờ; mã lạ (server mới hơn trang) giữ nguyên mã. */
export function flagLabel(code: string): string {
  return DEVICE_FLAG_LABELS[code as DeviceFlagCode] ?? code
}

export function platformLabel(code: string | undefined): string {
  if (!code) return PLATFORM_LABELS.unknown
  return PLATFORM_LABELS[code] ?? code
}

/** Cờ công cụ can thiệp trước, rồi cờ máy mở khoá, cờ chỉ để biết sau cùng, giữ thứ tự trong mỗi nhóm. */
export function sortFlags(codes: readonly string[]): string[] {
  const rooted = (c: string) => !isTamperFlag(c) && !isInfoFlag(c)
  return [...codes.filter(isTamperFlag), ...codes.filter(rooted), ...codes.filter(isInfoFlag)]
}

/** Cờ đã kiểm mà không thấy ("sạch"); cờ không có trong `checked` là chưa biết. */
export function cleanFlags(flags: readonly string[], checked: readonly string[]): string[] {
  const seen = new Set(flags)
  return checked.filter((c) => !seen.has(c) && !isInfoFlag(c))
}

/** Một dòng tóm tắt: "Android · Pixel 7 · bản 0.1.118". */
export function deviceLine(platform: string | undefined, model?: string, appVersion?: string): string {
  return [platformLabel(platform), model || null, appVersion ? `bản ${appVersion}` : null].filter(Boolean).join(' · ')
}
