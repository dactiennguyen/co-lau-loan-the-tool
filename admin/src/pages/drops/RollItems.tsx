import { useMemo, useState } from 'react'
import { Button, InputNumber, Select, Space, Tag, Tooltip, Typography } from 'antd'
import { EditOutlined, SyncOutlined, UnorderedListOutlined, WarningOutlined } from '@ant-design/icons'
import { ItemSelect, useAllItems } from '@/components/config/ItemSelect'
import { itemName } from '@/lib/constants'
import { convertibleLevel, expand, gearGroup, gearLevels, gearOfLevel, perHundred, shares, withItems, type GearGroup } from '@/lib/dropGroups'
import type { DropBand, DropRoll, ItemDef } from '@/types'
import { BRAND, gearTierTone } from '@/theme'

const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%`
const n1 = (v: number) => v.toLocaleString('vi-VN', { maximumFractionDigits: 1 })
/** Bảng phần chỉ hiện khi dòng có ít món (dòng trang bị 30–57 món thì chỉ bốc đều). */
const SHARES_MAX = 8

/** Cả bảng vật phẩm theo mã, để nhận nhóm trang bị. */
export function useItemDefs() {
  const all = useAllItems()
  return useMemo(() => {
    const list = all.data ?? []
    return { list, map: new Map<number, ItemDef>(list.map((d) => [d.id, d])) }
  }, [all.data])
}

/** Danh sách trang bị đang dùng cho từng cấp trong bảng (dòng đầu gặp): nút "Trang bị cấp L" chép đúng danh sách đó. */
export function gearPresets(bands: DropBand[], defs: ReturnType<typeof useItemDefs>): Map<number, number[]> {
  const out = new Map<number, number[]>()
  for (const b of bands)
    for (const r of b.rolls) {
      const g = gearGroup(r.items, defs.map, defs.list)
      if (g && !out.has(g.level)) out.set(g.level, [...r.items])
    }
  return out
}

/** "Trang bị cấp 21 (30 món)". */
export const groupLabel = (g: GearGroup) => `Trang bị cấp ${g.level} (${g.count} món)`

/** Dòng `gear_level`: "Trang bị cấp 51 (tự cập nhật, 58 món)"; bảng món chưa tải thì không ghi số món. */
export const autoLabel = (level: number, count: number | null) => `Trang bị cấp ${level} (tự cập nhật${count == null ? '' : `, ${count} món`})`

/** Tóm tắt một dòng: "3,9% Trang bị cấp 21 (30 món)", "20% Đá cấp 3 71% / Đá cấp 4 29%". */
export function rollText(r: DropRoll, defs: ReturnType<typeof useItemDefs>, names: Map<number, ItemDef>): string {
  const g = gearGroup(r.items, defs.map, defs.list)
  const name = (id: number) => itemName(id, names.get(id)?.name ?? defs.map.get(id)?.name)
  let what: string
  if (r.gear_level != null) what = autoLabel(r.gear_level, defs.list.length ? gearOfLevel(defs.list, r.gear_level).length : null)
  else if (g) what = groupLabel(g)
  else {
    const s = shares(r.items)
    const total = s.reduce((a, x) => a + x.parts, 0)
    const parts = s.slice(0, 3).map((x) => (s.length > 1 && s.some((y) => y.parts > 1) ? `${name(x.id)} ${pct((x.parts / total) * 100)}` : name(x.id)))
    what = parts.join(' / ') + (s.length > 3 ? ` / … (${s.length} món)` : '')
  }
  return `${pct(r.chance * 100)} ${what}`
}

/**
 * Ô "Món" của một dòng rơi. Dòng trang bị một cấp hiện gọn "Trang bị cấp 21 (30 món)" (bấm Sửa để chọn từng món); dòng ít
 * món có số phần của từng món (server lưu bằng cách lặp mã: 2 phần = mã xuất hiện 2 lần) và % tương ứng.
 *
 * Có `onGearLevel` (Bảng rơi theo cấp): "Trang bị theo cấp…" lưu dòng dạng `gear_level` (server tự lấy mọi trang bị thường
 * của cấp, kể cả món thêm sau), dòng danh sách đủ món có nút "Chuyển thành tự cập nhật". Không có (Mở hộp): chép danh sách
 * mã như trước.
 */
export function RollItems({
  items,
  gearLevel,
  onGearLevel,
  names,
  defs,
  presets,
  onChange,
  editing,
  setEditing,
  money = true,
  bySlot = false,
  width = 340,
}: {
  items: number[]
  /** Dòng "trang bị cấp L" tự cập nhật (`gear_level`). */
  gearLevel?: number | null
  /** Đặt dòng thành `gear_level` (cấp) hay về danh sách mã (`null`: chép trang bị thường của cấp lúc này). */
  onGearLevel?: (level: number | null) => void
  names: Map<number, ItemDef>
  defs: ReturnType<typeof useItemDefs>
  presets: Map<number, number[]>
  onChange: (items: number[]) => void
  /** Đang mở "Sửa từng món" của dòng trang bị: chỗ gọi giữ theo dòng (xoá dòng phía trên không làm ô nhảy sang dòng khác). */
  editing: boolean
  setEditing: (v: boolean) => void
  /** Cho chọn tiền (Xu, Xu khóa, Kim). */
  money?: boolean
  /** Tính % của từng món trong loại trang bị của nó (hộp chọn loại đồ), không phải trong cả dòng. */
  bySlot?: boolean
  width?: number
}) {
  // Ô chọn nhanh luôn trống: chọn xong thì dựng lại ô.
  const [quickKey, setQuickKey] = useState(0)
  const group = gearGroup(items, defs.map, defs.list)
  const list = shares(items)
  const total = list.reduce((a, s) => a + s.parts, 0)
  const slotOf = (id: number) => defs.map.get(id)?.slot
  const totalFor = (id: number) => (bySlot ? list.filter((x) => slotOf(x.id) === slotOf(id)).reduce((a, x) => a + x.parts, 0) : total)
  const name = (id: number) => itemName(id, names.get(id)?.name ?? defs.map.get(id)?.name)
  const levels = gearLevels(defs.list)

  const quick = (
    <Select<number>
      key={quickKey}
      size="small"
      placeholder="Trang bị theo cấp…"
      aria-label="Đặt dòng thành trang bị theo cấp"
      style={{ width: onGearLevel ? 220 : 170 }}
      options={levels.map((l) => ({ value: l, label: `Trang bị cấp ${l}${onGearLevel ? ' (tự cập nhật)' : presets.has(l) ? '' : ' (mọi món)'}` }))}
      onChange={(l) => {
        if (onGearLevel) onGearLevel(l)
        else onChange(presets.get(l) ?? gearOfLevel(defs.list, l))
        setEditing(false)
        setQuickKey((k) => k + 1)
      }}
    />
  )

  if (onGearLevel && gearLevel != null) {
    const pool = gearOfLevel(defs.list, gearLevel)
    const loaded = defs.list.length > 0
    return (
      <Space size={6} wrap>
        <Tooltip
          title={
            loaded
              ? `Server bốc đều trong mọi trang bị thường cấp ${gearLevel} (không Luyện Ngục, cánh, thú); thêm trang bị cấp ${gearLevel} vào world.toml là món đó tự vào dòng. Đang có: ${pool.map(name).join(', ')}`
              : 'Đang tải bảng vật phẩm'
          }
        >
          <Tag color={gearTierTone(gearLevel)} style={{ marginInlineEnd: 0, fontSize: 13, padding: '2px 8px', color: BRAND.bg, fontWeight: 600 }}>
            <SyncOutlined /> {autoLabel(gearLevel, loaded ? pool.length : null)}
          </Tag>
        </Tooltip>
        {loaded && pool.length === 0 && (
          <Typography.Text type="danger" style={{ fontSize: 12 }}>
            <WarningOutlined /> cấp {gearLevel} không có trang bị thường nào: server sẽ từ chối khi lưu
          </Typography.Text>
        )}
        <Tooltip title={`Đổi thành danh sách ${pool.length} mã đang có để chọn từng món. Món cấp ${gearLevel} thêm sau sẽ không tự vào dòng nữa.`}>
          <Button
            size="small"
            type="link"
            icon={<UnorderedListOutlined />}
            disabled={!loaded || pool.length === 0}
            onClick={() => {
              onGearLevel(null)
              setEditing(true)
            }}
          >
            Sửa từng món
          </Button>
        </Tooltip>
        {quick}
      </Space>
    )
  }

  const auto = onGearLevel ? convertibleLevel(items, defs.map, defs.list) : null
  const convert = auto != null && (
    <Tooltip title={`Lưu dòng thành "trang bị cấp ${auto}": server lấy mọi trang bị thường cấp ${auto}, đúng ${items.length} món đang có nên cách rơi không đổi; món cấp ${auto} thêm vào world.toml sau này tự vào dòng.`}>
      <Button size="small" type="link" icon={<SyncOutlined />} onClick={() => onGearLevel?.(auto)}>
        Chuyển thành tự cập nhật
      </Button>
    </Tooltip>
  )

  if (group && !editing)
    return (
      <Space size={6} wrap>
        <Tooltip title={items.map(name).join(', ')}>
          <Tag color={gearTierTone(group.level)} style={{ marginInlineEnd: 0, fontSize: 13, padding: '2px 8px', color: BRAND.bg, fontWeight: 600 }}>
            {groupLabel(group)}
          </Tag>
        </Tooltip>
        {group.missing.length > 0 && (
          <Tooltip title={`Trang bị cấp ${group.level} không có trong dòng: ${group.missing.map(name).join(', ')}`}>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              <WarningOutlined /> thiếu {group.missing.length} món cùng cấp
            </Typography.Text>
          </Tooltip>
        )}
        <Button size="small" type="link" icon={<EditOutlined />} onClick={() => setEditing(true)}>
          Sửa từng món
        </Button>
        {convert}
        {quick}
      </Space>
    )

  return (
    <Space orientation="vertical" size={4}>
      <Space size={6} align="start" wrap>
        <ItemSelect
          mode="multiple"
          money={money}
          names={names}
          value={list.map((s) => s.id)}
          status={items.length ? undefined : 'error'}
          onChange={(v) => onChange(withItems(items, v))}
          style={{ width }}
        />
        {/* Chọn nhanh chỉ ở dòng mới (chưa có món) và dòng trang bị, để bảng không chật. */}
        {(group || items.length === 0) && quick}
        {group && (
          <Button size="small" type="link" onClick={() => setEditing(false)}>
            Thu gọn
          </Button>
        )}
      </Space>
      {list.length > 1 && list.length <= SHARES_MAX && (
        <Space size={[12, 2]} wrap>
          {list.map((s, i) => (
            <Space key={s.id} size={4} align="center">
              <Typography.Text style={{ fontSize: 12.5 }}>{name(s.id)}</Typography.Text>
              <Tooltip title="Số phần: món nhiều phần ra nhiều hơn khi dòng này ra (server lưu bằng cách lặp mã)">
                <InputNumber
                  size="small"
                  aria-label={`Số phần ${name(s.id)}`}
                  min={1}
                  max={99}
                  precision={0}
                  value={s.parts}
                  style={{ width: 56 }}
                  onChange={(v) => onChange(expand(list.map((x, j) => (j === i ? { ...x, parts: Number(v ?? 1) } : x))))}
                />
              </Tooltip>
              <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
                phần = {pct((s.parts / totalFor(s.id)) * 100)}{bySlot && ' trong loại'}
              </Typography.Text>
            </Space>
          ))}
        </Space>
      )}
    </Space>
  )
}

/** Ô "Mỗi 100 trận": số lần dòng ra và số cái trung bình nhận được. */
export function PerHundred({ roll, chance = roll.chance }: { roll: DropRoll; chance?: number }) {
  const p = perHundred(chance, roll.min, roll.max)
  const one = roll.min === 1 && roll.max === 1
  return (
    <Tooltip title="Trung bình trên 100 trận thắng quái ở nhóm cấp này, theo tỉ lệ rơi đang chọn ở trên (chưa tính đồ rơi riêng của quái, % Xu khóa của sự kiện)">
      <span className="num" style={{ fontSize: 12.5 }}>
        {n1(p.times)} lần{one ? '' : ` ≈ ${p.qty.toLocaleString('vi-VN', { maximumFractionDigits: 0 })} cái`}
      </span>
    </Tooltip>
  )
}
