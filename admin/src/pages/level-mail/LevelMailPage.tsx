import { useMemo } from 'react'
import { Alert, Button, Card, Space, Table, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, PrizeFields } from '@/components/config/fields'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { LevelMail } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'

/** Giới hạn của server (`mail/level.rs`): 255 mốc, cấp 2 tới cấp tối đa, tối đa `REWARD_ITEMS_MAX` món mỗi thư. */
const ROWS_MAX = 255
const LEVEL_MAX = 1000
const ITEMS_MAX = 20

/** Quà lên cấp (khoá `level_mail`): mốc cấp → thư quà của Hệ Thống. */
export function LevelMailPage() {
  const cfg = useConfigDraft<LevelMail[]>('level_mail')
  useLeaveGuard(cfg.dirty)
  const rows = useMemo(() => cfg.draft ?? [], [cfg.draft])
  const set = (fn: (d: LevelMail[]) => void) => mutate(cfg, fn)
  const count = (level: number) => rows.filter((r) => r.level === level).length

  const columns: TableColumnsType<Keyed<LevelMail>> = [
    {
      title: 'Cấp',
      key: 'level',
      width: 120,
      render: (_, m, i) => {
        const bad = m.level < 2 || count(m.level) > 1
        return (
          <Space orientation="vertical" size={2}>
            <IntInput size="small" aria-label="Cấp" min={0} max={LEVEL_MAX} width={90} value={m.level} status={bad ? 'error' : undefined} onChange={(v) => set((d) => void (d[i].level = v))} />
            {count(m.level) > 1 && <Hint danger>trùng mốc</Hint>}
            {m.level < 2 && <Hint danger>từ cấp 2</Hint>}
          </Space>
        )
      },
    },
    {
      title: 'Thư',
      key: 'title',
      width: 170,
      render: (_, m) => (
        <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
          “Quà đạt cấp {m.level}”
        </Typography.Text>
      ),
    },
    {
      title: 'Quà (mỗi món chọn Khóa / Không khóa)',
      key: 'gift',
      render: (_, m, i) => (
        <Space orientation="vertical" size={2}>
          <PrizeFields value={m.gift} itemsMax={ITEMS_MAX} onChange={(v) => set((d) => void (d[i].gift = { xu_khoa: v.xu_khoa, items: v.items }))} />
          {m.gift.xu_khoa === 0 && m.gift.items.length === 0 && <Hint danger>Quà rỗng</Hint>}
        </Space>
      ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ mốc" onClick={() => set((d) => void d.splice(i, 1))} />,
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Lên tới mốc cấp lúc đang chơi thì Hệ Thống gửi thư “Quà đạt cấp N” (tiêu đề, nội dung theo bản dịch của server) kèm Xu khóa và
          món. Mỗi nhân vật một thư mỗi mốc: người đã qua mốc từ trước không được gửi bù, đã nhận rồi thì không nhận lại. Khác “Quà thăng
          cấp” của Phúc lợi (bấm nhận trong cửa sổ Phúc lợi).
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} extra={<Typography.Text type="secondary">{rows.length} mốc</Typography.Text>} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        <Table<Keyed<LevelMail>>
          rowKey="_key"
          size="small"
          columns={columns}
          dataSource={keyed(rows)}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Không có mốc nào: không gửi thư quà lên cấp' }}
        />
        <Button
          icon={<PlusOutlined />}
          disabled={rows.length >= ROWS_MAX}
          onClick={() => set((d) => void d.push({ level: Math.min(LEVEL_MAX, Math.max(0, ...d.map((x) => x.level)) + 10), gift: { xu_khoa: 1000, items: [] } }))}
        >
          Thêm mốc
        </Button>
      </Space>
    </Card>
  )
}
