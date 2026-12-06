import { byId, byName } from 'virtual:item-icons'

/**
 * Mã icon của một món: theo mã món trong bảng món gốc (`data/items.json`, như client game), không có thì theo tên (món
 * đổi mã như 10001 Kim Đan Dược). `undefined` khi không có icon. File: `/game-icons/i<icon>.webp` (vite.config.ts).
 */
export function itemIconId(id: number, name?: string): number | undefined {
  return byId[id] ?? (name ? byName[name] : undefined)
}

export function itemIconUrl(id: number, name?: string): string | undefined {
  const icon = itemIconId(id, name)
  return icon == null ? undefined : `/game-icons/i${icon}.webp`
}
