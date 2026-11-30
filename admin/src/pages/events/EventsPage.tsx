import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App, Alert, Button, Card, Col, InputNumber, List, Row, Space, Statistic, Typography } from 'antd'
import { CheckCircleOutlined, SaveOutlined, UndoOutlined } from '@ant-design/icons'
import { AdminEventsService } from '@/services/adminEvents.service'
import { errorMessage } from '@/lib/apiError'

export function EventsPage() {
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const { data: e } = useQuery({ queryKey: ['admin-events'], queryFn: AdminEventsService.events })
  const [value, setValue] = useState<number | null>(null)
  useEffect(() => {
    if (e) setValue(e.xu_khoa_percent)
  }, [e])
  const save = useMutation({
    mutationFn: AdminEventsService.setXuKhoa,
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['admin-events'] }),
  })
  const check = useMutation({ mutationFn: AdminEventsService.validateWorld })

  function confirmSave() {
    if (value == null || !e) return
    modal.confirm({
      title: 'Đổi % Xu khóa rơi?',
      content: `Cả server từ ${e.xu_khoa_percent}% sang ${value}%, có hiệu lực ngay cho đồ rơi sau đó. Khởi động lại server thì về ${e.xu_khoa_default}%.`,
      okText: 'Lưu',
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await save.mutateAsync(value)
          message.success(`Đã đổi sang ${value}%`)
        } catch (err) {
          message.error(errorMessage(err, 'Lưu thất bại'))
        }
      },
    })
  }

  const v = check.data
  return (
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={12}>
        <Card title="Sự kiện Xu khóa rơi">
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Row gutter={16}>
              <Col span={12}>
                <Statistic title="Đang dùng" value={e?.xu_khoa_percent ?? 0} suffix="%" styles={{ content: e && e.xu_khoa_percent !== e.xu_khoa_default ? { color: '#b07d2b' } : undefined }} />
              </Col>
              <Col span={12}>
                <Statistic title="Mặc định (world.toml)" value={e?.xu_khoa_default ?? 0} suffix="%" />
              </Col>
            </Row>
            <Typography.Text type="secondary">Mỗi đống Xu khóa quái rơi nhân với %. Giá trị chỉ giữ tới khi server khởi động lại.</Typography.Text>
            <Space wrap>
              <InputNumber
                min={e?.xu_khoa_min ?? 1}
                max={e?.xu_khoa_max ?? 1000}
                value={value}
                onChange={setValue}
                suffix="%"
                style={{ width: 160 }}
              />
              <Button type="primary" icon={<SaveOutlined />} disabled={!e || value == null || value === e.xu_khoa_percent} loading={save.isPending} onClick={confirmSave}>
                Lưu
              </Button>
              {e && e.xu_khoa_percent !== e.xu_khoa_default && (
                <Button icon={<UndoOutlined />} onClick={() => setValue(e.xu_khoa_default)}>
                  Về mặc định
                </Button>
              )}
            </Space>
          </Space>
        </Card>
      </Col>
      <Col xs={24} xl={12}>
        <Card title="Kiểm tra dữ liệu thế giới">
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Typography.Text type="secondary">
              Đọc lại file world.toml server đang dùng và chạy mọi phép kiểm như lúc khởi động. Chỉ kiểm, không nạp vào server.
            </Typography.Text>
            <Button type="primary" icon={<CheckCircleOutlined />} loading={check.isPending} onClick={() => check.mutate()}>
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
      </Col>
    </Row>
  )
}
