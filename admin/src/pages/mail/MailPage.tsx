import { useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import {
  App,
  Alert,
  Button,
  Card,
  Checkbox,
  Col,
  Form,
  Input,
  InputNumber,
  Result,
  Row,
  Space,
  Switch,
  Table,
  Typography,
} from 'antd'
import { DeleteOutlined, ReloadOutlined, SendOutlined } from '@ant-design/icons'
import { AdminMailService } from '@/services/adminMail.service'
import { AdminPlayerService } from '@/services/adminPlayer.service'
import { PlayerSelect } from '@/components/PlayerSelect'
import { ItemSelect, useAllItems } from '@/components/config/ItemSelect'
import { numberFieldWidth } from '@/components/config/fields'
import { errorMessage } from '@/lib/apiError'
import { formatCount, numberInputProps } from '@/lib/format'
import { LIMITS } from '@/lib/constants'
import type { ItemDef, MailResult } from '@/types'
import { keyed } from '@/lib/keyed'
import { TERM_DAYS_MAX } from '@/lib/term'
import { useCan } from '@/hooks/usePerms'
import { Guarded } from '@/components/Guarded'

const newKey = () =>
  `mail-${new Date().toISOString().slice(0, 16).replace(/[-:T]/g, '')}-${Math.random().toString(36).slice(2, 7)}`

interface MailItemRow {
  item: number
  name: string
  stack: number
  qty: number
  locked: boolean
  /** Chỉ cải trang có hạn dùng (ngày, 0 vĩnh viễn). */
  days?: number
}

interface Values {
  all: boolean
  to: number[]
  title: string
  body: string
  xu: number
  xuKhoa: number
  luong: number
  dedupKey: string
}

export function MailPage() {
  const { message, modal } = App.useApp()
  const [form] = Form.useForm<Values>()
  const [items, setItems] = useState<MailItemRow[]>([])
  const [result, setResult] = useState<MailResult | null>(null)
  const all = Form.useWatch('all', form)
  const send = useMutation({ mutationFn: AdminMailService.send })
  // Thư có tiền hay đồ là tặng: cần thêm Tặng đồ/tiền; thiếu thì phần quà khoá, vẫn gửi được thư chữ (Lệnh (Sửa)).
  const canGift = useCan('gift')

  async function onFinish(v: Values) {
    const recipients = v.all ? (await AdminPlayerService.list({ q: '', page: 1 })).total : v.to.length
    const gifts = [
      v.xu ? `${formatCount(v.xu)} Xu` : '',
      v.xuKhoa ? `${formatCount(v.xuKhoa)} Xu khóa` : '',
      v.luong ? `${formatCount(v.luong)} Ken` : '',
      ...items.map((i) => `${i.name} ×${i.qty}`),
    ].filter(Boolean)
    // Gửi cho tất cả: nút Gửi chỉ bật khi gõ lại đúng số người nhận (không ném lỗi để giữ hộp mở).
    const matches = (t: string) => t.trim() === String(recipients)
    const confirm = modal.confirm({
      title: v.all ? `Gửi thư cho tất cả ${formatCount(recipients)} nhân vật?` : `Gửi thư cho ${recipients} người?`,
      width: 520,
      content: (
        <Space orientation="vertical" style={{ width: '100%' }}>
          <Typography.Text>
            “{v.title.trim()}” {gifts.length ? `kèm ${gifts.join(', ')}` : '(không kèm quà)'}.
          </Typography.Text>
          {v.all && (
            <>
              <Typography.Text type="danger">Gõ {recipients} để xác nhận.</Typography.Text>
              <Input
                aria-label="Gõ lại số người nhận"
                onChange={(e) => confirm.update({ okButtonProps: { danger: true, disabled: !matches(e.target.value) } })}
              />
            </>
          )}
        </Space>
      ),
      okText: 'Gửi',
      okButtonProps: { danger: v.all, disabled: v.all },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          const r = await send.mutateAsync({
            to: v.all ? 'all' : v.to,
            title: v.title.trim(),
            body: v.body ?? '',
            xu: v.xu ?? 0,
            xuKhoa: v.xuKhoa ?? 0,
            luong: v.luong ?? 0,
            items: items.map(({ item, qty, locked, days }) => ({ item, qty, locked, ...(days ? { days } : {}) })),
            dedupKey: v.dedupKey,
          })
          setResult(r)
          message.success(`Đã gửi ${r.sent}/${r.recipients} người`)
        } catch (err) {
          message.error(errorMessage(err, 'Gửi thư thất bại'))
        }
      },
    })
  }

  return (
    <Form
      form={form}
      layout="vertical"
      onFinish={onFinish}
      initialValues={{ all: false, to: [], title: '', body: '', xu: 0, xuKhoa: 0, luong: 0, dedupKey: newKey() }}
    >
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={12}>
          <Card title="Người nhận và quà">
            {!canGift && (
              <Alert
                type="info"
                showIcon
                style={{ marginBottom: 16 }}
                title="Không có quyền Tặng đồ/tiền: chỉ gửi được thư chữ, phần tiền và vật phẩm bị khoá"
              />
            )}
            <Form.Item name="all" valuePropName="checked" label="Tất cả nhân vật trên server">
              <Switch />
            </Form.Item>
            {!all && (
              <Form.Item name="to" label="Người nhận" rules={[{ required: true, type: 'array', min: 1, message: 'Chọn ít nhất một người' }]}>
                <PlayerSelect />
              </Form.Item>
            )}
            <Row gutter={12}>
              {(['xu', 'xuKhoa', 'luong'] as const).map((k) => (
                <Col xs={24} sm={8} key={k}>
                  <Form.Item name={k} label={{ xu: 'Xu', xuKhoa: 'Xu khóa', luong: 'Ken' }[k]}>
                    <InputNumber min={0} max={LIMITS.moneyMax} style={{ width: '100%' }} disabled={!canGift} {...numberInputProps} />
                  </Form.Item>
                </Col>
              ))}
            </Row>
            <Form.Item label={`Vật phẩm (${items.length}/${LIMITS.itemsMax})`}>
              <ItemPicker
                disabled={!canGift || items.length >= LIMITS.itemsMax}
                onPick={(d) => setItems((xs) => [...xs, { item: d.id, name: d.name, stack: d.stack, qty: 1, locked: true, ...(d.slot === 'costume' ? { days: 0 } : {}) }])}
              />
            </Form.Item>
            {items.length > 0 && (
              <Table
                rowKey="_key"
                size="small"
                pagination={false}
                dataSource={keyed(items)}
                columns={[
                  { title: 'Món', key: 'n', render: (_, it) => <>{it.name} <Typography.Text type="secondary">#{it.item}</Typography.Text></> },
                  {
                    title: 'Số lượng',
                    key: 'q',
                    width: 160,
                    render: (_, it, i) => (
                      <InputNumber
                        min={1}
                        max={Math.min(it.stack, 999)}
                        value={it.qty}
                        onChange={(q) => setItems((xs) => xs.map((x, j) => (j === i ? { ...x, qty: q ?? 1 } : x)))}
                        suffix={`/${Math.min(it.stack, 999)}`}
                        style={{ width: numberFieldWidth(Math.min(it.stack, 999), it.qty, `/${Math.min(it.stack, 999)}`) }}
                      />
                    ),
                  },
                  ...(items.some((x) => x.days != null)
                    ? [
                        {
                          title: 'Hạn (0: vĩnh viễn)',
                          key: 'd',
                          width: 150,
                          render: (_: unknown, it: MailItemRow, i: number) =>
                            it.days == null ? null : (
                              <InputNumber
                                aria-label={`Hạn dùng ${it.name}`}
                                min={0}
                                max={TERM_DAYS_MAX}
                                precision={0}
                                value={it.days}
                                suffix="ngày"
                                onChange={(d) => setItems((xs) => xs.map((x, j) => (j === i ? { ...x, days: d ?? 0 } : x)))}
                                style={{ width: numberFieldWidth(TERM_DAYS_MAX, it.days, 'ngày') }}
                              />
                            ),
                        },
                      ]
                    : []),
                  {
                    title: 'Khoá',
                    key: 'l',
                    width: 70,
                    render: (_, it, i) => (
                      <Checkbox checked={it.locked} onChange={(e) => setItems((xs) => xs.map((x, j) => (j === i ? { ...x, locked: e.target.checked } : x)))} />
                    ),
                  },
                  {
                    title: '',
                    key: 'x',
                    width: 50,
                    render: (_, _it, i) => <Button size="small" type="text" danger icon={<DeleteOutlined />} onClick={() => setItems((xs) => xs.filter((_, j) => j !== i))} />,
                  },
                ]}
              />
            )}
          </Card>
        </Col>
        <Col xs={24} xl={12}>
          <Card title="Nội dung">
            <Form.Item
              name="title"
              label="Tiêu đề"
              rules={[
                { required: true, whitespace: true, message: 'Cần tiêu đề' },
                { max: LIMITS.titleMax, message: `Tối đa ${LIMITS.titleMax} ký tự` },
              ]}
            >
              <Input showCount maxLength={LIMITS.titleMax} />
            </Form.Item>
            <Form.Item name="body" label="Nội dung">
              <Input.TextArea rows={6} showCount maxLength={LIMITS.bodyMax} />
            </Form.Item>
            <Form.Item
              label="Khoá chống gửi trùng"
              extra="Gửi lại cùng khoá thì người đã nhận không nhận thêm."
              required
            >
              <Space.Compact style={{ width: '100%' }}>
                <Form.Item name="dedupKey" noStyle rules={[{ required: true, pattern: /^[A-Za-z0-9_\-:.]{1,64}$/, message: '1–64 ký tự chữ, số, - _ : .' }]}>
                  <Input style={{ fontFamily: 'ui-monospace, Menlo, monospace' }} />
                </Form.Item>
                <Button icon={<ReloadOutlined />} onClick={() => form.setFieldValue('dedupKey', newKey())}>
                  Khoá mới
                </Button>
              </Space.Compact>
            </Form.Item>
            <Guarded need="commands.edit">
              <Button type="primary" htmlType="submit" icon={<SendOutlined />} loading={send.isPending}>
                Gửi thư
              </Button>
            </Guarded>
            {result && (
              <Result
                status="success"
                style={{ padding: '24px 0 0' }}
                title={`Đã gửi ${formatCount(result.sent)}/${formatCount(result.recipients)} người`}
                subTitle={`${formatCount(result.online)} người đang online nhận ngay${
                  result.duplicate ? `; ${formatCount(result.duplicate)} người đã có thư cùng khoá nên bỏ qua` : ''
                }.`}
              />
            )}
            {all && <Alert style={{ marginTop: 16 }} type="warning" showIcon title="Gửi cho tất cả: phải gõ lại số người nhận khi xác nhận." />}
          </Card>
        </Col>
      </Row>
    </Form>
  )
}

function ItemPicker({ onPick, disabled }: { onPick: (d: ItemDef) => void; disabled?: boolean }) {
  const all = useAllItems()
  return (
    <ItemSelect
      names={EMPTY_NAMES}
      value={null}
      disabled={disabled}
      placeholder="Chọn vật phẩm để thêm (lọc theo loại, gõ tên hay mã)…"
      onChange={(id) => {
        const d = all.data?.find((x) => x.id === id)
        if (d) onPick(d)
      }}
      style={{ width: '100%' }}
    />
  )
}

const EMPTY_NAMES = new Map<number, ItemDef>()
