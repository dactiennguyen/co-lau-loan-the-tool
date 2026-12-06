import { useMutation } from '@tanstack/react-query'
import { App, Alert, Button, Card, Form, Input, Space } from 'antd'
import { NotificationOutlined } from '@ant-design/icons'
import { AdminMailService } from '@/services/adminMail.service'
import { errorMessage } from '@/lib/apiError'
import { LIMITS } from '@/lib/constants'
import { Guarded } from '@/components/Guarded'

export function AnnouncePage() {
  const { message, modal } = App.useApp()
  const [form] = Form.useForm<{ text: string }>()
  const send = useMutation({ mutationFn: AdminMailService.announce })

  function onFinish({ text }: { text: string }) {
    modal.confirm({
      title: 'Gửi thông báo cho mọi người đang online?',
      content: `“${text.trim()}”`,
      okText: 'Gửi',
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          const r = await send.mutateAsync(text)
          message.success(`Đã gửi tới ${r.recipients} người đang online`)
          form.resetFields()
        } catch (err) {
          message.error(errorMessage(err, 'Gửi thất bại'))
        }
      },
    })
  }

  return (
    <Card style={{ maxWidth: 760 }}>
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        <Alert
          type="info"
          showIcon
          title={`Tin của server hiện ở kênh chat cho mọi người đang online. Dài quá ${LIMITS.announceMax} ký tự thì game cắt bớt.`}
        />
        <Form form={form} layout="vertical" onFinish={onFinish}>
          <Form.Item name="text" label="Nội dung" rules={[{ required: true, whitespace: true, message: 'Cần nội dung' }]}>
            <Input.TextArea rows={3} showCount maxLength={LIMITS.announceMax} />
          </Form.Item>
          <Guarded need="commands.edit">
            <Button type="primary" htmlType="submit" icon={<NotificationOutlined />} loading={send.isPending}>
              Gửi
            </Button>
          </Guarded>
        </Form>
      </Space>
    </Card>
  )
}
