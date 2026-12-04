import { useMutation } from '@tanstack/react-query'
import { Alert, Button, Card, List, Space, Typography } from 'antd'
import { CheckCircleOutlined } from '@ant-design/icons'
import { AdminEventsService } from '@/services/adminEvents.service'

/** Kiểm world.toml server đang dùng (`POST /world/validate`): chạy mọi phép kiểm như lúc khởi động, không nạp. */
export function ValidateWorldCard() {
  const check = useMutation({ mutationFn: AdminEventsService.validateWorld })
  const v = check.data
  return (
    <Card title="Kiểm tra world.toml" size="small">
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Text type="secondary">
          Đọc lại file world.toml server đang dùng và chạy mọi phép kiểm như lúc khởi động. Chỉ kiểm, không nạp vào server.
        </Typography.Text>
        <Button icon={<CheckCircleOutlined />} loading={check.isPending} onClick={() => check.mutate()}>
          Kiểm world.toml
        </Button>
        {check.error && <Alert type="error" showIcon title={check.error.message} />}
        {v &&
          (v.ok ? (
            <Alert type="success" showIcon title="Không có lỗi" description={v.path} />
          ) : (
            <>
              <Alert type="error" showIcon title={`${v.problems.length} lỗi`} description={v.path} />
              <List size="small" bordered dataSource={v.problems} renderItem={(p) => <List.Item>{p}</List.Item>} />
            </>
          ))}
      </Space>
    </Card>
  )
}
