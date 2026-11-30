import { App, Alert, Checkbox, Col, Divider, Form, InputNumber, Modal, Row, Select, Typography } from 'antd'
import { useEditPlayer } from '@/hooks/usePlayerQueries'
import { useMaps } from '@/hooks/useStatusQueries'
import { errorMessage } from '@/lib/apiError'
import { numberInputProps } from '@/lib/format'
import type { EditReq, PlayerDetail } from '@/types'

interface Values {
  level: number
  map: number
  x: number
  y: number
  xu: number
  xu_khoa: number
  luong: number
  questId?: number
  questStep?: number
  questProgress?: number
  kick: boolean
}

export function EditPlayerModal({ open, player, onClose }: { open: boolean; player: PlayerDetail; onClose: () => void }) {
  const { message } = App.useApp()
  const c = player.character
  const [form] = Form.useForm<Values>()
  const edit = useEditPlayer()
  const maps = useMaps(false)
  const values = Form.useWatch([], form) as Values | undefined
  const kick = Form.useWatch('kick', form)

  function body(v: Values): EditReq {
    const b: EditReq = {}
    if (v.level !== c.level) b.level = v.level
    if (v.map !== c.map || v.x !== c.x || v.y !== c.y) Object.assign(b, { map: v.map, x: v.x, y: v.y })
    if (v.xu !== c.xu) b.xu = v.xu
    if (v.xu_khoa !== c.xu_khoa) b.xu_khoa = v.xu_khoa
    if (v.luong !== c.luong) b.luong = v.luong
    if (v.questId != null) b.quest = { id: v.questId, step: v.questStep ?? 0, progress: v.questProgress ?? 0 }
    if (player.online) b.kick = v.kick
    return b
  }
  const changes = values ? Object.keys(body(values)).filter((k) => k !== 'kick') : []

  async function onOk() {
    const v = await form.validateFields()
    const b = body(v)
    if (!changes.length) {
      message.info('Chưa đổi gì')
      return
    }
    try {
      const r = await edit.mutateAsync({ id: c.id, body: b })
      message.success(`Đã sửa ${c.name}${r.kicked ? ' (đã đẩy ra trước khi sửa)' : ''}`)
      onClose()
    } catch (err) {
      message.error(errorMessage(err, 'Sửa thất bại'))
    }
  }

  const num = (name: keyof Values, label: string, extra: Record<string, unknown> = {}) => (
    <Form.Item name={name} label={label}>
      <InputNumber min={0} style={{ width: '100%' }} {...extra} />
    </Form.Item>
  )

  return (
    <Modal
      open={open}
      title={`Sửa ${c.name}`}
      width={640}
      okText={player.online ? 'Đẩy ra rồi sửa' : 'Lưu'}
      okButtonProps={{ danger: player.online, loading: edit.isPending, disabled: player.online && !kick }}
      cancelText="Huỷ"
      onOk={onOk}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form
        form={form}
        layout="vertical"
        initialValues={{ level: c.level, map: c.map, x: c.x, y: c.y, xu: c.xu, xu_khoa: c.xu_khoa, luong: c.luong, kick: false }}
      >
        <Row gutter={12}>
          <Col xs={24} sm={6}>{num('level', 'Cấp', { min: 1 })}</Col>
          <Col xs={24} sm={10}>
            <Form.Item name="map" label="Bản đồ">
              <Select
                showSearch={{ optionFilterProp: 'label' }}
                options={(maps.data ?? [{ id: c.map, name: c.map_name }]).map((m) => ({ value: m.id, label: `${m.id} · ${m.name}` }))}
              />
            </Form.Item>
          </Col>
          <Col xs={12} sm={4}>{num('x', 'x')}</Col>
          <Col xs={12} sm={4}>{num('y', 'y')}</Col>
          <Col xs={24} sm={8}>{num('xu', 'Xu', numberInputProps)}</Col>
          <Col xs={24} sm={8}>{num('xu_khoa', 'Xu khóa', numberInputProps)}</Col>
          <Col xs={24} sm={8}>{num('luong', 'Lượng', numberInputProps)}</Col>
        </Row>
        <Divider titlePlacement="start" plain style={{ margin: '4px 0 12px' }}>
          Nhiệm vụ (để trống nếu không sửa)
        </Divider>
        <Row gutter={12}>
          <Col xs={8}>
            <Form.Item name="questId" label="Mã nhiệm vụ">
              <InputNumber min={1} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
          <Col xs={8}>{num('questStep', 'Bước (từ 0)')}</Col>
          <Col xs={8}>{num('questProgress', 'Tiến độ')}</Col>
        </Row>
        <Typography.Text type="secondary">
          {changes.length ? `Sẽ sửa: ${changes.join(', ')}.` : 'Chưa đổi gì.'} Toạ độ được thả xuống chỗ đứng được. Tăng cấp cộng
          điểm như lên cấp thường; hạ cấp không trả lại điểm đã cộng.
        </Typography.Text>
        {player.online && (
          <Alert
            style={{ marginTop: 12 }}
            type="warning"
            showIcon
            title="Người chơi đang online"
            description={
              <Form.Item name="kick" valuePropName="checked" style={{ margin: 0 }}>
                <Checkbox>Đẩy ra khỏi game rồi mới sửa</Checkbox>
              </Form.Item>
            }
          />
        )}
      </Form>
    </Modal>
  )
}
