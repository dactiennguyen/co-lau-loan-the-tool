import { useState, type ReactNode } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { App, Button, InputNumber, Select, Space, Tag, Tooltip, Typography } from 'antd'
import { RollbackOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { needTip } from '@/components/Guarded'
import { groupDigits } from '@/components/config/fields'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { useCan } from '@/hooks/usePerms'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import { ROAM_KEEP, resetPart, zoneRanges } from '@/lib/mapBoss'
import { sameValue } from '@/lib/sameValue'
import { AdminEventsService } from '@/services/adminEvents.service'
import type { MapBossDef, MapBossRow } from '@/types'
import { MAP_BOSS_STATUS } from './useMapBosses'

/** Số khu mỗi bản đồ (`zones::ZONES` của server). */
export const ZONES = 100
/** `RESPAWN_MAX_SECS` của crates/core/src/boss/map.rs: 7 ngày. */
export const RESPAWN_MAX_SECS = 604_800
const ZONE_OPTIONS = Array.from({ length: ZONES }, (_, z) => ({ value: z, label: `Khu ${z}` }))

export function StateTag({ state }: { state: 'draft' | 'custom' | null }) {
  return state === 'draft' ? <Tag color="blue">nháp</Tag> : state === 'custom' ? <Tag color="gold">đã sửa</Tag> : null
}

/**
 * Ô số để trống được (`null`: theo `placeholder`), có dấu chấm ngăn hàng nghìn. Đang gõ thì hiện đúng số đang gõ: người
 * gọi có thể đổi số mặc định thành `null`, nếu theo `value` ngay thì gõ 6000 tới "600" (mặc định) là ô bị xoá trắng.
 */
export function OptionalInt({
  label,
  value,
  placeholder,
  min,
  max,
  width = 112,
  suffix,
  onChange,
}: {
  label: string
  value: number | null | undefined
  placeholder: number | string
  min: number
  max?: number
  width?: number
  suffix?: ReactNode
  onChange: (v: number | null) => void
}) {
  const [typed, setTyped] = useState<{ v: number | null } | null>(null)
  return (
    <InputNumber<number>
      formatter={groupDigits.formatter}
      // Xoá hết chữ là để trống, không thành 0.
      parser={(v) => (v?.trim() ? Number(v.replace(/\./g, '')) : (null as unknown as number))}
      aria-label={label}
      size="small"
      min={min}
      max={max}
      precision={0}
      value={typed ? typed.v : (value ?? null)}
      placeholder={typeof placeholder === 'number' ? formatCount(placeholder) : placeholder}
      suffix={suffix}
      onFocus={() => setTyped({ v: value ?? null })}
      onBlur={() => setTyped(null)}
      onChange={(v) => {
        setTyped((t) => t && { v: v ?? null })
        onChange(v ?? null)
      }}
      style={{ width }}
    />
  )
}

/** Các khu boss ra được của một dòng. `reset`: số khu của nút "Đặt lại khu 0–N" (boss thường 10, Yêu Ma 100). */
export function ZoneSelect({ boss, reset, onChange }: { boss: MapBossDef; reset: number; onChange: (zones: number[]) => void }) {
  return (
    <Space orientation="vertical" size={2} style={{ width: '100%' }}>
      <Select
        aria-label="Khu xuất hiện"
        mode="multiple"
        size="small"
        style={{ width: 210 }}
        maxTagCount={0}
        maxTagPlaceholder={() => (boss.zones.length ? `khu ${zoneRanges(boss.zones)} (${boss.zones.length})` : '')}
        placeholder="Chọn khu"
        value={boss.zones}
        options={ZONE_OPTIONS}
        status={boss.zones.length ? undefined : 'error'}
        onChange={(v: number[]) => onChange([...v].sort((p, q) => p - q))}
      />
      {!boss.zones.length ? (
        <Typography.Text type="danger" style={{ fontSize: 12 }}>
          Chọn ít nhất một khu
        </Typography.Text>
      ) : zoneRanges(boss.zones) !== `0–${reset - 1}` ? (
        <Button
          type="link"
          size="small"
          style={{ padding: 0, height: 'auto', fontSize: 12 }}
          onClick={() => onChange(Array.from({ length: reset }, (_, z) => z))}
        >
          Đặt lại khu 0–{reset - 1}
        </Button>
      ) : null}
    </Space>
  )
}

/** Nút Ra ngay; `row` là dòng trạng thái gửi lên server (Yêu Ma: một bản đồ đang bật của con đó). */
export function RespawnButton({ row, roam, bySpawn }: { row?: MapBossRow; roam?: boolean; bySpawn: Map<number, MapBossRow> }) {
  const canEdit = useCan('events.edit')
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const respawn = useMutation({
    mutationFn: AdminEventsService.respawnMapBoss,
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: MAP_BOSS_STATUS })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
  const why = !canEdit
    ? needTip(false, 'events.edit')
    : !row
      ? ''
      : !row.enabled
        ? 'Boss đang tắt'
        : row.pending === 0
          ? 'Đủ con rồi, không con nào chờ'
          : ''

  function confirm(r: MapBossRow) {
    modal.confirm({
      title: `Cho ${r.name} ra ngay?`,
      content: roam
        ? `${r.name} sẽ ra ngay ở một khu ngẫu nhiên của một bản đồ đang bật trong nhóm; cả server nhận thông báo "Yêu Ma loạn thế! ${r.name} đang tác oai tác quái tại …".`
        : `${r.pending} con đang chờ ở ${r.mapName} sẽ ra ngay ở khu còn trống; cả server nhận thông báo "BOSS ${r.name} đang ở …" như lúc tới giờ.`,
      okText: 'Ra ngay',
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          const done = await respawn.mutateAsync(r.spawn)
          // Yêu Ma có thể ra ở bản đồ khác của nhóm: server trả spawn nơi nó ra.
          const where = roam ? ` ${bySpawn.get(done.spawn)?.mapName ?? ''}` : ''
          message.success(done.zones.length ? `${r.name} đã ra ở${where} khu ${done.zones.join(', ')}` : 'Không còn khu trống để ra')
        } catch (err) {
          message.error(errorMessage(err, 'Không cho ra được'))
        }
      },
    })
  }

  return (
    <Tooltip title={why}>
      <Button size="small" icon={<ThunderboltOutlined />} disabled={!row || !!why} onClick={() => row && confirm(row)}>
        Ra ngay
      </Button>
    </Tooltip>
  )
}

/**
 * Trả phần của tab về mặc định trong bản nháp (chưa lưu). Hai tab chung khoá `map_bosses`: nút Về mặc định của
 * `ConfigBar` sẽ xoá luôn phần của tab kia mà ở đây không thấy.
 */
export function PartReset({
  cfg,
  mine,
  name,
  keepPrizes,
}: {
  cfg: ConfigDraft<MapBossDef[]>
  mine: (b: MapBossDef) => boolean
  name: string
  keepPrizes?: boolean
}) {
  const { message } = App.useApp()
  const { draft, info } = cfg
  const next = draft && info ? resetPart(draft, info.default, mine, keepPrizes ? ROAM_KEEP : []) : null
  return (
    <Tooltip title={`Nạp số mặc định của ${name} vào nháp, chưa lưu; ${keepPrizes ? 'phần quà đã đặt và tab kia' : 'tab kia'} giữ nguyên`}>
      <Button
        icon={<RollbackOutlined />}
        disabled={!next || sameValue(next, draft)}
        onClick={() => {
          cfg.setDraft(next)
          message.info(`Đã nạp số mặc định vào nháp${keepPrizes ? ', quà đã đặt giữ nguyên' : ''}; bấm Áp dụng để lưu`)
        }}
      >
        Về mặc định
      </Button>
    </Tooltip>
  )
}
