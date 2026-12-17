import { Alert, Form, Input, Select, Space } from 'antd'
import { IntInput } from '@/components/config/fields'
import { searchLabel, useWorldRefs } from '@/hooks/useWorldRefs'
import { SNOW_LIMITS } from '@/lib/snowEvent'
import type { SnowRules } from '@/types'

type Props = { r: SnowRules; set: (fn: (d: SnowRules) => void) => void }

const BUTTONS: { key: 'craft' | 'boxes' | 'build' | 'guide'; label: string }[] = [
  { key: 'craft', label: 'Nút mở thẻ Chế tạo' },
  { key: 'boxes', label: 'Nút mở thẻ Quà mốc' },
  { key: 'build', label: 'Nút mở thẻ Người Tuyết' },
  { key: 'guide', label: 'Nút Hướng dẫn' },
]

/** NPC của sự kiện: tên, chỗ đứng, lời thoại, chữ trên nút và bài hướng dẫn. */
export function SnowNpc({ r, set }: Props) {
  const refs = useWorldRefs()
  const map = refs.maps.find((m) => m.id === r.npc.map)
  const out = !!map && (r.npc.x >= map.width || r.npc.y >= map.height)
  const text = (value: string, max: number, onChange: (v: string) => void, required = true) => (
    <Input value={value} maxLength={max} status={required && !value.trim() ? 'error' : undefined} onChange={(e) => onChange(e.target.value)} />
  )
  return (
    <Form layout="vertical" style={{ maxWidth: 900 }}>
      <Space wrap align="start" size={[16, 0]}>
        <Form.Item label="Tên NPC" style={{ width: 240 }}>
          {text(r.npc.name, SNOW_LIMITS.labelMax, (v) => set((d) => void (d.npc.name = v)))}
        </Form.Item>
        <Form.Item label="Đứng ở bản đồ">
          <Select showSearch={searchLabel} value={r.npc.map} options={refs.mapOptions} onChange={(v) => set((d) => void (d.npc.map = v))} style={{ width: 260 }} />
        </Form.Item>
        <Form.Item label="X (trái sang phải)">
          <IntInput value={r.npc.x} max={map?.width ?? 65535} status={out ? 'error' : undefined} onChange={(v) => set((d) => void (d.npc.x = v))} />
        </Form.Item>
        <Form.Item label="Y (trên xuống dưới)">
          <IntInput value={r.npc.y} max={map?.height ?? 65535} status={out ? 'error' : undefined} onChange={(v) => set((d) => void (d.npc.y = v))} />
        </Form.Item>
        <Form.Item label="Quái đứng cách NPC" tooltip="Khi sự kiện mở, quái cùng nền đất không đi vào khoảng này nên không che NPC. Hết sự kiện quái lại đi như cũ. 0 là quái đi như thường.">
          <IntInput value={r.mob_gap} max={SNOW_LIMITS.mobGapMax} suffix="ô mỗi bên" width={150} onChange={(v) => set((d) => void (d.mob_gap = v))} />
        </Form.Item>
      </Space>
      {out && map && <Alert type="error" showIcon style={{ marginBottom: 12 }} title={`Ngoài bản đồ ${map.name} (${map.width} × ${map.height})`} />}
      <Form.Item label="Lời chào">
        <Input.TextArea
          autoSize={{ minRows: 2, maxRows: 5 }}
          value={r.npc.text ?? ''}
          maxLength={SNOW_LIMITS.textMax}
          showCount
          onChange={(e) => set((d) => void (d.npc.text = e.target.value))}
        />
      </Form.Item>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', columnGap: 16 }}>
        {BUTTONS.map((b) => (
          <Form.Item key={b.key} label={b.label}>
            {text(r.labels[b.key], SNOW_LIMITS.labelMax, (v) => set((d) => void (d.labels[b.key] = v)), b.key !== 'guide' || !!r.labels.guide_text.trim())}
          </Form.Item>
        ))}
      </div>
      <Form.Item label="Bài hướng dẫn" extra="Để trống thì NPC không có nút Hướng dẫn.">
        <Input.TextArea
          autoSize={{ minRows: 3, maxRows: 10 }}
          value={r.labels.guide_text}
          maxLength={SNOW_LIMITS.guideMax}
          showCount
          onChange={(e) => set((d) => void (d.labels.guide_text = e.target.value))}
        />
      </Form.Item>
    </Form>
  )
}
