import { Button, InputNumber, Space, Tag, Typography } from 'antd'
import { ThunderboltOutlined } from '@ant-design/icons'
import { OneIn } from '@/components/config/Explain'
import { formatPercent } from '@/lib/format'
import { eventChance } from '@/lib/odds'
import { BRAND, tint } from '@/theme'

/**
 * Tỉ lệ rơi sự kiện dùng để tính các cột "Mỗi 100 trận", "Không ra món", "1 trong N" (100 = không sự kiện). `running` null:
 * không đọc được sự kiện đang chạy (thiếu quyền xem Sự kiện), mặc định tính 100%.
 */
export type EventDrop = { value: number; running: number | null; onChange: (v: number | null) => void }

/** Dòng chỉ ra Xu khóa: sự kiện tỉ lệ rơi không nhân (Xu khóa có % riêng), như `ground::Rates::chance`. */
export const onlyXuKhoa = (items: number[]) => items.length > 0 && items.every((id) => id === 41)

/** Ô "Tính theo tỉ lệ rơi sự kiện": mặc định là mức đang chạy, sửa để thử x2, x3 mà không đổi sự kiện thật. */
export function EventDropControl({ event }: { event: EventDrop }) {
  const on = event.value !== 100
  return (
    <div
      style={{
        background: tint(on ? BRAND.warning : BRAND.info, 0.07),
        border: `1px dashed ${tint(on ? BRAND.warning : BRAND.info, 0.4)}`,
        borderRadius: 8,
        padding: '6px 12px',
      }}
    >
      <Space wrap size={[8, 4]}>
        <ThunderboltOutlined style={{ color: on ? BRAND.warning : BRAND.info }} />
        <Typography.Text>Tính theo tỉ lệ rơi sự kiện</Typography.Text>
        <InputNumber<number>
          size="small"
          aria-label="Tỉ lệ rơi sự kiện để tính"
          min={1}
          max={1000}
          step={50}
          value={event.value}
          onChange={(v) => event.onChange(v ?? 100)}
          suffix="%"
          style={{ width: 100 }}
        />
        {event.running != null ? (
          <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
            đang chạy {event.running}%
          </Typography.Text>
        ) : (
          <Typography.Text type="warning" style={{ fontSize: 12.5 }}>
            không đọc được sự kiện đang chạy (cần quyền xem Sự kiện)
          </Typography.Text>
        )}
        {event.running != null && event.value !== event.running && (
          <Button size="small" type="link" onClick={() => event.onChange(null)}>
            Dùng mức đang chạy
          </Button>
        )}
        {event.value !== 100 && (
          <Button size="small" type="link" onClick={() => event.onChange(100)}>
            Không sự kiện (100%)
          </Button>
        )}
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Chỉ để xem số, không đổi sự kiện. Dòng chỉ ra Xu khóa không nhân; quá 100% thì chặn ở 100%.
        </Typography.Text>
      </Space>
    </div>
  )
}

/** Dưới ô tỉ lệ: tỉ lệ khi có sự kiện (hay "chặn 100%") và "≈ 1 trong N trận". */
export function EventChance({ base, items, pct, unit = 'trận' }: { base: number; items: number[]; pct: number; unit?: string }) {
  const xk = onlyXuKhoa(items)
  const eff = eventChance(base, pct, xk)
  const capped = !xk && pct > 100 && base < 1 && (base * pct) / 100 >= 1
  return (
    <Space orientation="vertical" size={0}>
      {pct !== 100 && !xk && eff !== base && (
        <Typography.Text className="num" style={{ fontSize: 12, color: BRAND.warning }}>
          sự kiện → {formatPercent(eff)}
        </Typography.Text>
      )}
      {capped && (
        <Tag color="orange" style={{ fontSize: 11, marginInlineEnd: 0 }}>
          chặn 100%
        </Tag>
      )}
      <OneIn p={eff} unit={unit} />
    </Space>
  )
}
