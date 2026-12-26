import { App, Alert, Checkbox, Col, Form, InputNumber, Modal, Row, Select, Typography } from 'antd'
import { useQuery } from '@tanstack/react-query'
import { useGiveItem, useLockItem, useRemoveItem } from '@/hooks/usePlayerQueries'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { errorMessage } from '@/lib/apiError'
import { EQUIP_SLOTS, ELEMENTS, QUALITY_NAMES, itemName } from '@/lib/constants'
import { TERM_DAYS_MAX } from '@/lib/term'
import type { GiveReq, Item, PlayerDetail, SmithRules } from '@/types'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import { useCanViewKey } from '@/hooks/usePerms'
import { AdminConfigService } from '@/services/adminConfig.service'
import { GEM_DEFAULT, gemOf, isGemItem, plusText } from '@/lib/gems'

/** Trùng `QTY_MAX`, `smith::slot_plus_max` của game-server: cánh, cải trang tới +16 (thú cưng không cường hoá). */
const QTY_MAX = 999
const plusMax = (slot?: string | null) => (slot === 'wing' || slot === 'costume' || slot === 'pet' ? 16 : 20)

const ELEMENT_OPTIONS = [
  { value: 0, label: 'Không hệ' },
  ...Object.entries(ELEMENTS).map(([v, e]) => ({ value: Number(v), label: e.label })),
]

function OnlineKick({ name }: { name: string }) {
  return (
    <Alert
      style={{ marginTop: 12 }}
      type="warning"
      showIcon
      title="Người chơi đang online"
      description={
        <Form.Item name={name} valuePropName="checked" style={{ margin: 0 }}>
          <Checkbox>Đẩy ra khỏi game rồi mới làm</Checkbox>
        </Form.Item>
      }
    />
  )
}

interface GiveValues {
  item: number | null
  qty: number
  locked: boolean
  plus: number
  element: number
  quality: number
  days: number
  /** Cấp của bảo thạch rời (gửi ở `plus`). */
  gemLevel: number
  kick: boolean
}

/** Thêm đồ thẳng vào túi (`POST /players/{id}/items`). */
export function GiveItemModal({ open, player, onClose }: { open: boolean; player: PlayerDetail; onClose: () => void }) {
  const { message } = App.useApp()
  const c = player.character
  const [form] = Form.useForm<GiveValues>()
  const give = useGiveItem()
  const itemId = Form.useWatch('item', form) ?? null
  const kick = Form.useWatch('kick', form)
  const names = useItemNames(itemId != null ? [itemId] : [])
  const def = itemId != null ? names.get(itemId) : undefined
  const gear = def?.kind === 'Trang bị'
  const costume = def?.slot === 'costume'
  // Bảo thạch rời: `plus` là cấp đá 1–max_level (`smith.gem`). Đọc khoá `smith` (chung cache với trang Pháp sư); không đọc
  // được (thiếu quyền xem cấu hình) thì theo mặc định, server vẫn chặn cấp sai (`GemLevel`).
  const canSmith = useCanViewKey('smith')
  const smith = useQuery({
    queryKey: [CONFIG_KEY, 'smith'],
    queryFn: () => AdminConfigService.get<SmithRules>('smith'),
    enabled: open && canSmith,
    staleTime: 60_000,
    retry: false,
  })
  const gemRules = smith.data ? gemOf(smith.data.value) : GEM_DEFAULT
  const gem = itemId != null && isGemItem(itemId, gemRules.items.gem_first)

  async function onOk() {
    const v = await form.validateFields().catch(() => null)
    if (!v || v.item == null) return
    const body: GiveReq = { item: v.item, qty: v.qty, locked: v.locked }
    if (gear) Object.assign(body, { plus: v.plus, element: v.element, quality: v.quality })
    if (gem) body.plus = Math.max(1, Math.min(gemRules.max_level, v.gemLevel ?? 1))
    if (costume) body.days = v.days ?? 0
    if (player.online) body.kick = v.kick
    try {
      const r = await give.mutateAsync({ id: c.id, body })
      const name = itemName(v.item, def?.name)
      message.success(`Đã thêm ${v.qty} ${name} cho ${c.name}, túi còn ${r.free} ô trống${r.kicked ? ' (đã đẩy ra trước)' : ''}`)
      onClose()
    } catch (err) {
      message.error(errorMessage(err, 'Thêm đồ thất bại'))
    }
  }

  return (
    <Modal
      open={open}
      title={`Thêm đồ cho ${c.name}`}
      width={600}
      okText={player.online ? 'Đẩy ra rồi thêm' : 'Thêm vào túi'}
      okButtonProps={{ danger: player.online, loading: give.isPending, disabled: itemId == null || (player.online && !kick) }}
      cancelText="Huỷ"
      onOk={onOk}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form
        form={form}
        layout="vertical"
        preserve={false}
        initialValues={{ item: null, qty: 1, locked: true, plus: 0, element: 0, quality: 0, days: 0, gemLevel: 1, kick: false }}
      >
        <Row gutter={12}>
          <Col xs={24} sm={16}>
            <Form.Item name="item" label="Vật phẩm" rules={[{ required: true, message: 'Chọn vật phẩm' }]}>
              <ItemSelect names={names} value={itemId} onChange={(v) => form.setFieldValue('item', v)} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
          <Col xs={24} sm={8}>
            <Form.Item name="qty" label="Số lượng" rules={[{ required: true, message: 'Nhập số lượng' }]}>
              <InputNumber min={1} max={QTY_MAX} precision={0} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
        </Row>
        {gear && (
          <Row gutter={12}>
            <Col xs={8}>
              <Form.Item name="plus" label="Cường hoá">
                <InputNumber min={0} max={plusMax(def?.slot)} precision={0} prefix="+" style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col xs={8}>
              <Form.Item name="element" label="Hệ">
                <Select options={ELEMENT_OPTIONS} />
              </Form.Item>
            </Col>
            <Col xs={8}>
              <Form.Item name="quality" label="Phẩm chất">
                <Select options={QUALITY_NAMES.map((label, value) => ({ value, label }))} />
              </Form.Item>
            </Col>
          </Row>
        )}
        {gem && (
          <Form.Item
            name="gemLevel"
            label="Cấp đá"
            extra={`1–${gemRules.max_level} (Pháp sư › Bảo thạch). Chỉ tặng được đá rời; không tặng được món có sẵn lỗ, sao.`}
          >
            <InputNumber min={1} max={gemRules.max_level} precision={0} style={{ width: 160 }} />
          </Form.Item>
        )}
        {costume && (
          <Form.Item name="days" label="Hạn dùng" extra="0 là vĩnh viễn; có hạn thì đếm từ lần mặc đầu">
            <InputNumber min={0} max={TERM_DAYS_MAX} precision={0} suffix="ngày" style={{ width: 160 }} />
          </Form.Item>
        )}
        <Form.Item name="locked" valuePropName="checked" style={{ marginBottom: 8 }}>
          <Checkbox>Khoá (không bán, không giao dịch được)</Checkbox>
        </Form.Item>
        <Typography.Text type="secondary">
          {def
            ? `${def.kind || 'Vật phẩm'}${def.level ? `, cấp ${def.level}` : ''}${def.gender != null ? `, chỉ ${def.gender === 0 ? 'nam' : 'nữ'}` : ''}; mỗi ô chồng tối đa ${def.stack}. `
            : ''}
          Túi đang có {player.bag.length} ô. Thiếu ô thì không thêm gì.
          {gear ? ' Trang bị bốc chỉ số được thì mỗi cái có chỉ số riêng.' : ''}
        </Typography.Text>
        {player.online && <OnlineKick name="kick" />}
      </Form>
    </Modal>
  )
}

/** Món đang chọn ở bảng Đang mặc hay Túi. */
export interface ItemTarget {
  place: 'bag' | 'worn'
  item: Item
}

const whereText = (t: ItemTarget) =>
  t.place === 'worn' ? `đang mặc (${EQUIP_SLOTS[t.item.slot] ?? `ô ${t.item.slot}`})` : `ô túi ${t.item.slot + 1}`

/** Xoá một món trong túi (bớt được một phần) hay bỏ món đang mặc (`POST /players/{id}/items/remove`). */
export function RemoveItemModal({
  target,
  player,
  onClose,
}: {
  target: ItemTarget | null
  player: PlayerDetail
  onClose: () => void
}) {
  const { message } = App.useApp()
  const c = player.character
  const [form] = Form.useForm<{ qty: number; kick: boolean }>()
  const remove = useRemoveItem()
  const kick = Form.useWatch('kick', form)
  const it = target?.item

  async function onOk() {
    if (!target || !it) return
    const v = await form.validateFields().catch(() => null)
    if (!v) return
    try {
      const r = await remove.mutateAsync({
        id: c.id,
        body: {
          place: target.place,
          slot: it.slot,
          item: it.itemId,
          qty: target.place === 'bag' ? v.qty : undefined,
          kick: player.online ? v.kick : undefined,
        },
      })
      message.success(
        `Đã xoá ${r.removed.qty} ${r.removed.name}${r.left ? `, ô còn ${r.left}` : ''}${r.kicked ? ' (đã đẩy ra trước)' : ''}`,
      )
      onClose()
    } catch (err) {
      message.error(errorMessage(err, 'Xoá thất bại'))
    }
  }

  return (
    <Modal
      open={target != null}
      title={it ? `Xoá ${it.name}${plusText(it.itemId, it.plus)}?` : ''}
      okText={player.online ? 'Đẩy ra rồi xoá' : 'Xoá'}
      okButtonProps={{ danger: true, loading: remove.isPending, disabled: player.online && !kick }}
      cancelText="Huỷ"
      onOk={onOk}
      onCancel={onClose}
      destroyOnHidden
    >
      {target && it && (
        <Form form={form} layout="vertical" preserve={false} initialValues={{ qty: it.qty, kick: false }}>
          <Typography.Paragraph>
            {c.name}, {whereText(target)}. Món bị xoá hẳn, không về hòm thư; lịch sử đồ ghi lại để tra.
          </Typography.Paragraph>
          {target.place === 'bag' && it.qty > 1 && (
            <Form.Item name="qty" label={`Số lượng xoá (ô đang có ${it.qty})`} rules={[{ required: true, message: 'Nhập số lượng' }]}>
              <InputNumber min={1} max={it.qty} precision={0} style={{ width: 160 }} />
            </Form.Item>
          )}
          {player.online && <OnlineKick name="kick" />}
        </Form>
      )}
    </Modal>
  )
}

/** Khoá hay mở khoá giao dịch món đang chọn, ngược với cờ đang có (`POST /players/{id}/items/lock`). */
export function LockItemModal({
  target,
  player,
  onClose,
}: {
  target: ItemTarget | null
  player: PlayerDetail
  onClose: () => void
}) {
  const { message } = App.useApp()
  const c = player.character
  const [form] = Form.useForm<{ kick: boolean }>()
  const lock = useLockItem()
  const kick = Form.useWatch('kick', form)
  const it = target?.item
  const verb = it?.locked ? 'Mở khoá' : 'Khoá'

  async function onOk() {
    if (!target || !it) return
    try {
      const r = await lock.mutateAsync({
        id: c.id,
        body: { place: target.place, slot: it.slot, item: it.itemId, locked: !it.locked, kick: player.online ? kick : undefined },
      })
      message.success(`Đã ${verb.toLowerCase()} ${r.item.name} của ${c.name}${r.kicked ? ' (đã đẩy ra trước)' : ''}`)
      onClose()
    } catch (err) {
      message.error(errorMessage(err, `${verb} thất bại`))
    }
  }

  return (
    <Modal
      open={target != null}
      title={it ? `${verb} ${it.name}${plusText(it.itemId, it.plus)}?` : ''}
      okText={player.online ? `Đẩy ra rồi ${verb.toLowerCase()}` : verb}
      okButtonProps={{ danger: player.online, loading: lock.isPending, disabled: player.online && !kick }}
      cancelText="Huỷ"
      onOk={onOk}
      onCancel={onClose}
      destroyOnHidden
    >
      {target && it && (
        <Form form={form} layout="vertical" preserve={false} initialValues={{ kick: false }}>
          <Typography.Paragraph>
            {c.name}, {whereText(target)}
            {it.qty > 1 ? `, cả ${it.qty} món trong ô` : ''}. Chỉ số, cường hoá, độ bền giữ nguyên.
          </Typography.Paragraph>
          <Typography.Paragraph>
            {it.locked
              ? 'Mở khoá thì người chơi bán được món này ở Chợ trời và gửi thư được.'
              : 'Khoá thì người chơi không bán ở Chợ trời, không gửi thư món này được.'}
            {it.locked && it.kind === 'Trang bị' ? ' Lần mặc kế tiếp game sẽ tự khoá lại.' : ''}
          </Typography.Paragraph>
          {player.online && <OnlineKick name="kick" />}
        </Form>
      )}
    </Modal>
  )
}
