import type { ReactNode } from 'react'
import { Alert, Card, Descriptions, InputNumber, Space, Tag, Typography, type InputNumberProps } from 'antd'
import { LockOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { rateInput } from '@/components/config/Explain'
import { BRAND } from '@/theme'

/**
 * Khung chung của các trang luật thêm 08/12 (Trận & nhân vật, Năng động & tự động, Đấu Trường, Sứ quân): lời đầu trang,
 * thanh Kiểm tra / Áp dụng, lỗi đọc; nội dung vẽ khi đã có bản nháp. `dirty`: trang có thêm bản nháp khác (router chỉ giữ
 * một lần hỏi khi rời trang) thì truyền "có nháp nào chưa lưu" của cả trang.
 */
export function RulesShell<T>({ cfg, intro, children, dirty }: { cfg: ConfigDraft<T>; intro: ReactNode; children: (draft: T) => ReactNode; dirty?: boolean }) {
  useLeaveGuard(dirty ?? cfg.dirty)
  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          {intro}
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {cfg.draft != null && children(cfg.draft)}
      </Space>
    </Card>
  )
}

/** Ô số thập phân (hệ số, mũ): không cho để trống (trống thì về `min`). */
export function DecimalInput({
  value,
  onChange,
  min = 0,
  max,
  step = 0.01,
  width = 120,
  status,
  ...rest
}: {
  value: number
  onChange: (v: number) => void
  min?: number
  max?: number
  step?: number
  width?: number
  status?: 'error' | 'warning'
} & Omit<InputNumberProps<number>, 'value' | 'onChange' | 'min' | 'max' | 'status' | 'step'>) {
  return (
    <InputNumber<number>
      {...rest}
      min={min}
      max={max}
      step={step}
      value={value}
      status={status}
      onChange={(v) => onChange(Number(v ?? min))}
      style={{ width, ...rest.style }}
    />
  )
}

/**
 * Tỉ lệ 0..1 sửa dưới dạng % (không ép số lẻ cố định: 1,75 hiện 1.75 chứ không 1.750). `tone`: tô màu theo độ cao như các ô
 * tỉ lệ khác (`rateInput`); tắt cho hệ số không phải xác suất (mỗi cấp chênh, EXP mỗi cấp).
 */
export function PctInput({ value, onChange, tone = true, width = 110 }: { value: number; onChange: (v: number) => void; tone?: boolean; width?: number }) {
  return (
    <InputNumber<number>
      min={0}
      max={100}
      step={0.5}
      value={Math.round(value * 1_000_000) / 10_000}
      onChange={(v) => onChange(Math.min(1, Math.max(0, Number(v ?? 0) / 100)))}
      suffix="%"
      {...(tone ? rateInput(value * 100, { width }) : { style: { width } })}
    />
  )
}

/** Một ô chỉ sửa trong world.toml: tên, giá trị đang chạy, lý do. */
export type PinnedRow = { label: ReactNode; value: ReactNode; why: string }

/**
 * Các ô chỉ sửa trong `data/world.toml` (server luôn lấy theo world.toml, gửi khác thì bị từ chối: `tuning::locked`). Hiện
 * để biết đang chạy số nào, kèm lý do không sửa ở đây.
 */
export function PinnedFields({ rows, title = 'Chỉ sửa trong world.toml' }: { rows: PinnedRow[]; title?: ReactNode }) {
  return (
    <Descriptions
      size="small"
      bordered
      column={1}
      title={
        <Space size={6}>
          <LockOutlined style={{ color: BRAND.textMuted }} />
          <span>{title}</span>
        </Space>
      }
      items={rows.map((r, i) => ({
        key: i,
        label: r.label,
        children: (
          <Space size={8} wrap>
            <Tag style={{ marginInlineEnd: 0 }}>{r.value}</Tag>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {r.why}
            </Typography.Text>
          </Space>
        ),
      }))}
    />
  )
}

/** Số làm tròn tối đa `d` chữ số lẻ, dấu phẩy kiểu Việt. */
export const num = (v: number, d = 2) => v.toLocaleString('vi-VN', { maximumFractionDigits: d })
