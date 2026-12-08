import { useEffect } from 'react'
import { App, Alert, Checkbox, Col, DatePicker, Divider, Form, InputNumber, Modal, Row, Select, Typography } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { useQuery } from '@tanstack/react-query'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import { AdminConfigService } from '@/services/adminConfig.service'
import { useItemNames } from '@/components/config/ItemSelect'
import type { ArenaRules } from '@/types/rules'
import { useEditPlayer } from '@/hooks/usePlayerQueries'
import { useMaps } from '@/hooks/useStatusQueries'
import { errorMessage } from '@/lib/apiError'
import { useCan } from '@/hooks/usePerms'
import { numberInputProps } from '@/lib/format'
import type { EditReq, PlayerDetail } from '@/types'
import { searchFilter } from '@/lib/text'
import { previewLevel } from '@/lib/leveling'

/** Tên tiếng Việt của các trường gửi lên `PATCH /players/{id}` (dòng "Sẽ sửa"). */
const CHANGE_LABELS: Record<string, string> = {
  level: 'cấp',
  addExp: 'EXP',
  map: 'vị trí',
  x: 'vị trí',
  y: 'vị trí',
  xu: 'Xu',
  xuKhoa: 'Xu khóa',
  luong: 'Lượng',
  quest: 'nhiệm vụ',
  fame: 'danh vọng',
  title: 'danh hiệu',
  titleUntil: 'danh hiệu',
}

/** Trần danh vọng của server (`titles::FAME_MAX`). */
const FAME_MAX = 2_000_000_000

interface Values {
  level: number
  addExp?: number
  map: number
  x: number
  y: number
  xu: number
  xuKhoa: number
  luong: number
  fame: number
  /** 0 = không có danh hiệu. */
  title: number
  titleUntil?: Dayjs | null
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
  const initialUntil = c.title && c.titleUntil ? dayjs(c.titleUntil) : null
  const initial: Partial<Values> = {
    level: c.level, map: c.map, x: c.x, y: c.y, xu: c.xu, xuKhoa: c.xuKhoa, luong: c.luong, fame: c.fame, title: c.title, titleUntil: initialUntil, kick: false,
  }
  // Danh hiệu đặt được: `title` của các thẻ danh hiệu Đấu Trường (khoá cấu hình `arena`), server chỉ nhận các mã này.
  const arena = useQuery({ queryKey: [CONFIG_KEY, 'arena'], queryFn: () => AdminConfigService.get<ArenaRules>('arena'), enabled: open })
  const titleIds = [...new Set([...(arena.data?.value.titles ?? []).map((t) => t.title), ...(c.title ? [c.title] : [])])]
  const titleNames = useItemNames(titleIds)
  const title = Form.useWatch('title', form)
  // Mỗi lần mở: điền lại số đang có của nhân vật. `initialValues` thôi chưa đủ: cùng một instance `form` giữ số cũ
  // trong store (rc-field-form gộp store cũ đè lên initialValues mới), nên sau khi Lưu, mở lại vẫn hiện cấp, Xu trước khi sửa.
  useEffect(() => {
    if (open) form.setFieldsValue({ ...initial, addExp: undefined, questId: undefined, questStep: undefined, questProgress: undefined })
    // Chỉ chạy lúc mở (không theo `initial`, kẻo dữ liệu tự tải lại xoá số đang gõ).
  }, [open, form])

  function body(v: Values): EditReq {
    const b: EditReq = {}
    if (v.level !== c.level) b.level = v.level
    if (v.addExp) b.addExp = v.addExp
    if (v.map !== c.map || v.x !== c.x || v.y !== c.y) Object.assign(b, { map: v.map, x: v.x, y: v.y })
    if (v.xu !== c.xu) b.xu = v.xu
    if (v.xuKhoa !== c.xuKhoa) b.xuKhoa = v.xuKhoa
    if (v.luong !== c.luong) b.luong = v.luong
    if (v.fame !== c.fame) b.fame = v.fame
    const until = v.title && v.titleUntil ? v.titleUntil.valueOf() : 0
    // Chỉ gửi ô đã đổi: chỉ đổi hạn thì không gửi `title`, để danh hiệu không còn trong thẻ Đấu Trường vẫn lưu được.
    if (v.title !== c.title) {
      b.title = v.title
      if (v.title) b.titleUntil = until
    } else if (v.title && until !== c.titleUntil) {
      b.titleUntil = until
    }
    if (v.questId != null) b.quest = { id: v.questId, step: v.questStep ?? 0, progress: v.questProgress ?? 0 }
    if (player.online) b.kick = v.kick
    return b
  }
  const changes = values ? Object.keys(body(values)).filter((k) => k !== 'kick') : []
  const changeText = [...new Set(changes.map((k) => CHANGE_LABELS[k] ?? k))].join(', ')
  const levelText = values ? levelPreviewText(player, values) : null

  async function onOk() {
    // Ô sai thì Form tự hiện lỗi; không để promise bị từ chối lọt ra ngoài (unhandled rejection).
    const v = await form.validateFields().catch(() => null)
    if (!v) return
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
  // Sửa tiền là tặng tiền: cần thêm Tặng đồ/tiền (server từ chối 403 khi gửi xu, xuKhoa, luong mà thiếu quyền).
  const canGift = useCan('gift')
  const money = { ...numberInputProps, disabled: !canGift }
  const moneyHelp = canGift ? undefined : 'Cần quyền Tặng đồ/tiền để sửa tiền'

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
        // Không giữ giá trị khi modal đóng: mở lại (kể cả sau Huỷ) luôn bắt đầu từ số đang có của nhân vật.
        preserve={false}
        layout="vertical"
        initialValues={initial}
      >
        <Row gutter={12}>
          <Col xs={12} sm={4}>{num('level', 'Cấp', { min: 1 })}</Col>
          <Col xs={12} sm={6}>
            <Form.Item
              name="addExp"
              label="Cộng EXP"
              tooltip={`Đang có ${c.exp.toLocaleString('vi-VN')} / ${c.expToNext.toLocaleString('vi-VN')} EXP của cấp ${c.level}. Đủ mốc thì tự lên cấp (nhiều cấp cũng được), cộng điểm như EXP của trận; không gửi thư quà mốc cấp.`}
            >
              <InputNumber min={1} placeholder="0" style={{ width: '100%' }} {...numberInputProps} />
            </Form.Item>
          </Col>
          <Col xs={24} sm={8}>
            <Form.Item name="map" label="Bản đồ">
              <Select
                showSearch={searchFilter}
                options={(maps.data ?? [{ id: c.map, name: c.mapName }]).map((m) => ({ value: m.id, label: `${m.id} · ${m.name}` }))}
              />
            </Form.Item>
          </Col>
          <Col xs={12} sm={3}>{num('x', 'x')}</Col>
          <Col xs={12} sm={3}>{num('y', 'y')}</Col>
          {levelText && (
            <Col span={24}>
              <Typography.Text style={{ display: 'block', marginTop: -12, marginBottom: 12 }}>{levelText}</Typography.Text>
            </Col>
          )}
          <Col xs={24} sm={8}>{num('xu', 'Xu', money)}</Col>
          <Col xs={24} sm={8}>{num('xuKhoa', 'Xu khóa', money)}</Col>
          <Col xs={24} sm={8}>{num('luong', 'Lượng', money)}</Col>
          {moneyHelp && (
            <Col span={24}>
              <Typography.Text type="secondary" style={{ display: 'block', marginTop: -12, marginBottom: 12, fontSize: 12 }}>
                {moneyHelp}
              </Typography.Text>
            </Col>
          )}
        </Row>
        <Divider titlePlacement="start" plain style={{ margin: '4px 0 12px' }}>
          Đấu Trường
        </Divider>
        <Row gutter={12}>
          <Col xs={24} sm={6}>{num('fame', 'Danh vọng', { ...numberInputProps, max: FAME_MAX })}</Col>
          <Col xs={24} sm={9}>
            <Form.Item name="title" label="Danh hiệu" tooltip="Danh hiệu trên đầu nhân vật. Chỉ chọn được danh hiệu của thẻ danh hiệu Đấu Trường">
              <Select
                options={[
                  { value: 0, label: 'Không có' },
                  ...titleIds.map((id) => ({ value: id, label: `${id} · ${titleNames.get(id)?.name ?? `Vật phẩm #${id}`}` })),
                ]}
              />
            </Form.Item>
          </Col>
          <Col xs={24} sm={9}>
            <Form.Item
              name="titleUntil"
              label="Hết hạn lúc"
              rules={[{ validator: (_, v: Dayjs | null) => (!title || v ? Promise.resolve() : Promise.reject(new Error('Cần hạn danh hiệu'))) }]}
            >
              <DatePicker showTime format="HH:mm DD/MM/YYYY" style={{ width: '100%' }} disabled={!title} />
            </Form.Item>
          </Col>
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
          {changes.length ? `Sẽ sửa: ${changeText}.` : 'Chưa đổi gì.'} Toạ độ được thả xuống chỗ đứng được. Tăng cấp cộng
          điểm như lên cấp thường; hạ cấp không trả lại điểm đã cộng. Đổi cấp thì EXP trong cấp về 0 rồi mới cộng EXP.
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

/** Dòng "Sau khi lưu: cấp …" khi đổi Cấp hoặc nhập Cộng EXP; tính như máy chủ (`previewLevel`). */
function levelPreviewText(player: PlayerDetail, v: Values): string | null {
  const c = player.character
  const setLevel = v.level != null && v.level !== c.level ? v.level : undefined
  if (setLevel == null && !v.addExp) return null
  const p = previewLevel(player.leveling, c, setLevel, v.addExp ?? undefined)
  const n = (x: number) => x.toLocaleString('vi-VN')
  const gains = [
    p.points && `+${n(p.points)} điểm tiềm năng`,
    p.skillPoints && `+${n(p.skillPoints)} điểm kỹ năng`,
  ].filter(Boolean)
  return (
    `Sau khi lưu: cấp ${p.level}${p.level === c.level ? ' (giữ nguyên)' : ''}, EXP ${n(p.exp)} / ${n(p.expToNext)}` +
    (gains.length ? `, ${gains.join(', ')}` : '') +
    (p.capped && v.addExp ? ' (cấp tối đa)' : '') +
    '.'
  )
}
