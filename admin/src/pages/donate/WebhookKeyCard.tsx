import { useState } from 'react'
import { Alert, Button, Card, Descriptions, Input, Popconfirm, Space, Tag, Typography } from 'antd'
import { ApiOutlined, KeyOutlined, StopOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { useCan } from '@/hooks/usePerms'
import { useSetWebhookKey, useWebhookKey } from '@/hooks/useDonateQueries'
import { errorMessage } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import { webOrigin } from '@/lib/donate'

/** Khoá ngẫu nhiên 64 ký tự hex (32 byte), sinh trên máy người dùng. */
function randomKey(): string {
  const b = new Uint8Array(32)
  crypto.getRandomValues(b)
  return [...b].map((x) => x.toString(16).padStart(2, '0')).join('')
}

/** Lỗi của khoá như server kiểm (`core::donate::check_webhook_key`); null khi đúng. */
function keyProblem(k: string, min: number, max: number): string | null {
  if (k.length < min || k.length > max) return `Dài từ ${min} tới ${max} ký tự (đang ${k.length})`
  if (!/^[\x21-\x7e]+$/.test(k)) return 'Chỉ chữ không dấu, số và ký hiệu, không có dấu cách'
  return null
}

/**
 * Ủng hộ › Cài đặt › SieuThiCode: đường dẫn webhook và khoá (header `signature`). Khoá lưu riêng, không thuộc khoá cấu hình
 * `donate` (cấu hình có lịch sử, Xuất TOML); server chỉ giữ băm, trang chỉ hiện 4 ký tự cuối.
 */
export function WebhookKeyCard() {
  const key = useWebhookKey()
  const save = useSetWebhookKey()
  const canEdit = useCan(['economy.edit', 'gift'])
  const [draft, setDraft] = useState('')
  const [shown, setShown] = useState(false)
  const k = key.data
  const value = draft.trim()
  const problem = k && value ? keyProblem(value, k.keyMin, k.keyMax) : null
  const origin = webOrigin(window.location.hostname)
  const url = `${origin ?? 'https://<tên miền trang web>'}${k?.path ?? '/api/v1/donate/webhook/sieuthicode'}`

  const source =
    k?.source === 'admin' ? (
      <span>
        đặt ở trang này
        {k.updatedBy ? ` bởi ${k.updatedBy}` : ''}
        {k.updatedAt ? ` lúc ${formatTime(k.updatedAt)}` : ''}
      </span>
    ) : k?.source === 'env' ? (
      <span>
        biến môi trường <Typography.Text code>GAME_PUBLIC_DONATE_SECRET</Typography.Text>
      </span>
    ) : (
      'chưa có'
    )

  return (
    <Card
      size="small"
      title={
        <Space size={6}>
          <KeyOutlined /> SieuThiCode (nhận chuyển khoản tự động)
        </Space>
      }
      style={{ marginBottom: 12 }}
    >
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        {key.error && <Alert type="error" showIcon title={errorMessage(key.error, 'Không đọc được khoá webhook')} />}
        {k && !k.active && (
          <Alert
            type="warning"
            showIcon
            title="Webhook đang tắt: chưa có khoá"
            description="Chuyển khoản tới không được ghi nhận tự động. Bấm Sinh khoá, Lưu khoá, rồi dán đường dẫn và cùng khoá đó vào SieuThiCode."
          />
        )}
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label="Webhook">
            {!k ? (
              '—'
            ) : k.active ? (
              <Tag color="success" icon={<ApiOutlined />}>
                Đang bật
              </Tag>
            ) : (
              <Tag color="warning" icon={<StopOutlined />}>
                Đang tắt
              </Tag>
            )}
          </Descriptions.Item>
          <Descriptions.Item label="Khoá đang dùng">
            {k?.hint ? (
              <Space size={6} wrap>
                <Typography.Text code>…{k.hint}</Typography.Text>
                <Typography.Text type="secondary">{source}</Typography.Text>
              </Space>
            ) : (
              source
            )}
          </Descriptions.Item>
          <Descriptions.Item label="Đường dẫn webhook">
            <Typography.Text code copyable={{ text: url }}>
              {url}
            </Typography.Text>
          </Descriptions.Item>
          <Descriptions.Item label="Header">
            <Typography.Text code>signature</Typography.Text> = khoá
          </Descriptions.Item>
        </Descriptions>

        <Space.Compact style={{ width: '100%' }}>
          <Input.Password
            className="num"
            placeholder={k?.source === 'admin' ? 'Nhập khoá mới để thay' : 'Nhập hay sinh khoá'}
            value={draft}
            visibilityToggle={{ visible: shown, onVisibleChange: setShown }}
            onChange={(e) => setDraft(e.target.value)}
            status={problem ? 'error' : undefined}
            disabled={!canEdit}
            autoComplete="new-password"
          />
          <Button
            icon={<ThunderboltOutlined />}
            disabled={!canEdit}
            onClick={() => {
              setDraft(randomKey())
              setShown(true)
            }}
          >
            Sinh khoá
          </Button>
          <Button type="primary" disabled={!canEdit || !value || !!problem} loading={save.isPending && !!value} onClick={() => save.mutate(value, { onSuccess: () => setShown(false) })}>
            Lưu khoá
          </Button>
        </Space.Compact>
        {problem && <Typography.Text type="danger">{problem}</Typography.Text>}
        {value && !problem && (
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            Dán đúng chuỗi này vào SieuThiCode:{' '}
            <Typography.Text code copyable={{ text: value }} style={{ fontSize: 12 }}>
              {shown ? value : '••••' + value.slice(-4)}
            </Typography.Text>
          </Typography.Text>
        )}
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Lưu khoá có hiệu lực ngay, không cần khởi động lại server, và lưu riêng (không theo nút Áp dụng của cài đặt bên dưới). Server chỉ giữ bản băm của khoá nên trang chỉ hiện 4 ký tự cuối; quên
          khoá thì sinh khoá mới rồi dán lại vào SieuThiCode. Khoá đặt ở đây được dùng trước khoá của biến môi trường. Cần quyền Kinh tế (Sửa) và Tặng đồ/tiền.
        </Typography.Text>
        {k?.source === 'admin' && (
          <Popconfirm
            title="Xoá khoá đặt ở trang này?"
            description={k.env ? 'Webhook về dùng khoá của biến môi trường GAME_PUBLIC_DONATE_SECRET.' : 'Server không có khoá nào khác: webhook tắt, chuyển khoản tới không được ghi nhận.'}
            okText="Xoá khoá"
            okButtonProps={{ danger: true }}
            cancelText="Huỷ"
            onConfirm={() => save.mutate(null)}
            disabled={!canEdit}
          >
            <Button danger size="small" disabled={!canEdit} loading={save.isPending && !value}>
              Xoá khoá
            </Button>
          </Popconfirm>
        )}
      </Space>
    </Card>
  )
}
