import http from '@/api/http'
import type {
  ApplyResult,
  ConfigInfo,
  ConfigKey,
  ConfigValue,
  ConfigVersionRow,
  DropBand,
  DropPreview,
  ItemDef,
  ItemGroup,
  MobDrops,
  MobDropsMap,
  Page,
  QualityBand,
  ShopNpc,
} from '@/types'
import type { LuyenNgucRules } from '@/types/rules'
import { withoutFormerTables } from '@/lib/wings'

export interface ApplyOptions {
  version?: number
  note?: string
  dryRun?: boolean
}

export const AdminConfigService = {
  async list(): Promise<ConfigInfo[]> {
    const { data } = await http.get<ConfigInfo[]>('/config')
    return data
  },
  async get<T>(key: ConfigKey): Promise<ConfigValue<T>> {
    const { data } = await http.get<ConfigValue<T>>(`/config/${key}`)
    return data
  },
  async set(key: ConfigKey, value: unknown, o: ApplyOptions): Promise<ApplyResult> {
    const { data } = await http.put<ApplyResult>(
      `/config/${key}`,
      { value: key === 'gear' ? withoutFormerTables(value) : value, version: o.version, note: o.note ?? '' },
      { params: o.dryRun ? { dryRun: true } : undefined },
    )
    return data
  },
  async reset(key: ConfigKey, o: ApplyOptions): Promise<ApplyResult> {
    const { data } = await http.delete<ApplyResult>(`/config/${key}`, {
      params: { dryRun: o.dryRun || undefined, version: o.version, note: o.note || undefined },
    })
    return data
  },
  async history(key: ConfigKey, page: number, limit = 20): Promise<Page<ConfigVersionRow>> {
    const { data } = await http.get<Page<ConfigVersionRow>>(`/config/${key}/history`, {
      params: { limit, offset: (page - 1) * limit },
    })
    return data
  },
  async restore(key: ConfigKey, id: number, o: ApplyOptions): Promise<ApplyResult> {
    const { data } = await http.post<ApplyResult>(`/config/${key}/restore/${id}`, {}, {
      params: { dryRun: o.dryRun || undefined, version: o.version, note: o.note || undefined },
    })
    return data
  },
  /** "Giữ bản sửa": lưu lại đúng bản đang chạy với dấu world.toml hiện tại (ghi chú bắt buộc khi không phải dry run). */
  async keep(key: ConfigKey, o: ApplyOptions): Promise<ApplyResult> {
    const { data } = await http.post<ApplyResult>(
      `/config/${key}/keep`,
      { version: o.version, note: o.note ?? '' },
      { params: o.dryRun ? { dryRun: true } : undefined },
    )
    return data
  },
  async dropMobs(): Promise<MobDrops[]> {
    const { data } = await http.get<MobDrops[]>('/config/drops/mobs')
    return data
  },
  async preview(
    mob: number,
    draft?: { drop_bands?: DropBand[]; mob_drops?: MobDropsMap; drop_quality?: QualityBand[]; luyen_nguc?: LuyenNgucRules },
  ): Promise<DropPreview> {
    const { data } = draft
      ? await http.post<DropPreview>('/config/drops/preview', { mob, draft })
      : await http.get<DropPreview>('/config/drops/preview', { params: { mob } })
    return data
  },
  async shopNpcs(): Promise<ShopNpc[]> {
    const { data } = await http.get<ShopNpc[]>('/config/shops/npcs')
    return data
  },
  /** Cả bảng vật phẩm, tiền (40, 42) đầu: ô chọn món tải một lần rồi lọc trong trình duyệt. */
  async allItems(): Promise<ItemDef[]> {
    const { data } = await http.get<ItemDef[]>('/items/all')
    return data
  },
  /** Nhóm vật phẩm đặt tên cho rương rơi (Nguyên liệu Bậc 1, Trứng thú…). */
  async itemGroups(): Promise<ItemGroup[]> {
    const { data } = await http.get<ItemGroup[]>('/items/groups')
    return data
  },
  async itemsByIds(ids: number[]): Promise<ItemDef[]> {
    if (!ids.length) return []
    const { data } = await http.get<ItemDef[]>('/items', { params: { ids: ids.slice(0, 200).join(',') } })
    return data
  },
}
