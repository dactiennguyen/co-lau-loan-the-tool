import { ConfigProvider, InputNumber, Slider, Space } from 'antd'
import { rateTone } from '@/theme'
import { rateInput } from './Explain'

/** Núm kéo nhỏ hơn mặc định để bảng nhiều dòng đỡ rối. */
const SMALL_HANDLE = { components: { Slider: { handleSize: 7, handleSizeHover: 9, handleLineWidth: 1.5, handleLineWidthHover: 2, railSize: 3 } } }

/**
 * Thanh kéo 0–100% kèm ô số (giá trị 0..1), dùng chung mọi chỗ sửa tỉ lệ (rương rơi, đồ rơi riêng, mở hộp, lật hình, Khai
 * Linh, cánh). Vạch thanh và ô số tô màu theo `rateTone` (cùng chú thích "Màu tỉ lệ"). Ô số nhận tới `digits` số lẻ cho tỉ
 * lệ nhỏ (0,01%) mà thanh kéo khó chỉnh; `floor` là số nhỏ nhất ô nhận (0..1).
 */
export function PercentSlider({
  value,
  onChange,
  label,
  disabled,
  digits = 2,
  floor = 0,
  width = 150,
  tone = true,
}: {
  value: number
  onChange: (v: number) => void
  label: string
  disabled?: boolean
  digits?: number
  floor?: number
  width?: number
  tone?: boolean
}) {
  const scale = 10 ** digits
  const shown = Math.round(value * 100 * scale) / scale
  const color = tone ? rateTone(shown) : undefined
  const clamp = (v: number) => Math.min(1, Math.max(floor, v / 100))
  const box = tone ? rateInput(shown, { width: 104 }) : { style: { width: 104 } }
  return (
    <Space size={8} align="center" style={{ whiteSpace: 'nowrap' }}>
      <ConfigProvider theme={SMALL_HANDLE}>
        <Slider
          min={0}
          max={100}
          step={0.5}
          value={shown}
          disabled={disabled}
          aria-label={label}
          tooltip={{ formatter: (v) => `${String(v ?? 0).replace('.', ',')}%` }}
          onChange={(v) => onChange(clamp(Number(v)))}
          styles={color ? { track: { background: color }, handle: { ['--ant-slider-handle-color' as string]: color } } : undefined}
          style={{ width, margin: '0 4px' }}
        />
      </ConfigProvider>
      <InputNumber
        size="small"
        min={floor * 100}
        max={100}
        step={0.5}
        value={shown}
        disabled={disabled}
        aria-label={label}
        formatter={(v) => (v == null || String(v) === '' ? '' : String(Math.round(Number(v) * scale) / scale).replace('.', ','))}
        parser={(t) => Number((t ?? '').replace(/\s/g, '').replace(',', '.'))}
        onChange={(v) => v != null && onChange(clamp(Number(v)))}
        suffix="%"
        {...box}
      />
    </Space>
  )
}
