import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import dayjs, { type Dayjs } from 'dayjs'
import {
  App,
  Alert,
  Button,
  Card,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  List,
  Modal,
  Row,
  Space,
  Statistic,
  Table,
  Tag,
  Typography,
} from 'antd'
import { CheckCircleOutlined, DeleteOutlined, EditOutlined, PlusOutlined, SaveOutlined, UndoOutlined } from '@ant-design/icons'
import { AdminEventsService } from '@/services/adminEvents.service'
import { errorMessage, errorProblems } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import type { Events, Percents, ScheduledEvent, ScheduleReq } from '@/types'
import { BRAND } from '@/theme'

const EVENTS_KEY = ['admin-events']
const FIELDS: { key: keyof Percents; label: string; short: string; help: string }[] = [
  { key: 'xuKhoaPercent', label: 'Xu khóa rơi', short: 'Xu khóa', help: 'Mỗi đống Xu khóa quái rơi' },
  { key: 'expPercent', label: 'EXP thắng trận', short: 'EXP', help: 'Sau mọi luật khác, kể cả x2 của Tăng Kinh Nghiệm' },
  { key: 'dropPercent', label: 'Tỉ lệ rơi đồ', short: 'Tỉ lệ rơi', help: 'Tỉ lệ mỗi dòng rơi (chặn ở 100%), trừ dòng chỉ có Xu khóa' },
]
const STATUS: Record<ScheduledEvent['status'], { label: string; color: string }> = {
  active: { label: 'Đang chạy', color: 'green' },
  upcoming: { label: 'Sắp tới', color: 'blue' },
  past: { label: 'Đã qua', color: 'default' },
}

function useSaveError() {
  const { message, modal } = App.useApp()
  return (e: unknown, title: string) => {
    const problems = errorProblems(e)
    if (problems.length)
      modal.error({
        title,
        content: (
          <ul style={{ margin: 0, paddingLeft: 18 }}>
            {problems.map((p) => (
              <li key={p}>{p}</li>
            ))}
          </ul>
        ),
      })
    else message.error(errorMessage(e, title))
  }
}

function EffectiveCard({ e }: { e?: Events }) {
  const active = e?.schedule.filter((s) => s.status === 'active') ?? []
  return (
    <Card title="Đang áp dụng">
      <Row gutter={16}>
        {FIELDS.map((f) => {
          const v = e?.effective[f.key] ?? 0
          const raised = e && v !== e.base[f.key]
          return (
            <Col span={8} key={f.key}>
              <Statistic title={f.short} value={v} suffix="%" styles={{ content: raised ? { color: BRAND.primary } : undefined }} />
            </Col>
          )
        })}
      </Row>
      <Typography.Paragraph type="secondary" style={{ margin: '12px 0 0' }}>
        {active.length
          ? `Lấy số lớn nhất của mức gốc và ${active.length} sự kiện đang trong giờ: ${active.map((s) => s.name).join(', ')}.`
          : 'Không có sự kiện nào trong giờ, đang dùng mức gốc.'}{' '}
        Có hiệu lực ngay cho trận và đồ rơi sau đó.
      </Typography.Paragraph>
    </Card>
  )
}

/** Mức gốc đang sửa; ô bỏ trống là null. */
type Draft = { [K in keyof Percents]: number | null }

function BaseCard({ e }: { e?: Events }) {
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const onError = useSaveError()
  // Ô bỏ trống là null (không tự thành 100): báo lỗi và khoá nút Lưu tới khi nhập lại.
  const [value, setValue] = useState<Draft | null>(null)
  useEffect(() => {
    if (e) setValue(e.base)
  }, [e])
  const save = useMutation({
    mutationFn: AdminEventsService.setBase,
    onSuccess: (data) => queryClient.setQueryData(EVENTS_KEY, data),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: EVENTS_KEY })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
  const empty = !!value && FIELDS.some((f) => value[f.key] == null)
  const dirty = !!e && !!value && FIELDS.some((f) => value[f.key] !== e.base[f.key])
  const defaults: Percents | null = e ? { xuKhoaPercent: e.xuKhoaDefault, expPercent: 100, dropPercent: 100 } : null
  const atDefault = !!value && !!defaults && FIELDS.every((f) => value[f.key] === defaults[f.key])

  function confirmSave() {
    if (!e || !value || empty) return
    const full = value as Percents
    const lines = FIELDS.filter((f) => value[f.key] !== e.base[f.key]).map((f) => `${f.label}: ${e.base[f.key]}% → ${value[f.key]}%`)
    modal.confirm({
      title: 'Đổi mức gốc của cả server?',
      content: (
        <Space orientation="vertical">
          {lines.map((l) => (
            <span key={l}>{l}</span>
          ))}
          <Typography.Text type="secondary">Lưu vào database, còn sau khi khởi động lại server.</Typography.Text>
        </Space>
      ),
      okText: 'Lưu',
      cancelText: 'Thôi',
      onOk: async () => {
        try {
          await save.mutateAsync({ ...full, version: e.version })
          message.success('Đã lưu mức gốc')
        } catch (err) {
          onError(err, 'Lưu thất bại')
        }
      },
    })
  }

  return (
    <Card title="Mức gốc">
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Text type="secondary">
          Dùng khi không có sự kiện nào trong giờ. 100% là bình thường, 200% là gấp đôi ({e?.min ?? 1}–{e?.max ?? 1000}%). Xu khóa
          mặc định của world.toml là {e?.xuKhoaDefault ?? 100}%.
        </Typography.Text>
        <Space orientation="vertical" size={10} style={{ width: '100%' }}>
          {FIELDS.map((f) => (
            <Row key={f.key} gutter={12} align="middle" wrap>
              <Col flex="130px">
                <Typography.Text strong>{f.label}</Typography.Text>
              </Col>
              <Col flex="140px">
                <InputNumber
                  min={e?.min ?? 1}
                  max={e?.max ?? 1000}
                  value={value?.[f.key]}
                  onChange={(v) => value && setValue({ ...value, [f.key]: v == null ? null : Number(v) })}
                  suffix="%"
                  aria-label={f.label}
                  status={value?.[f.key] == null ? 'error' : e && value[f.key] !== e.base[f.key] ? 'warning' : undefined}
                  style={{ width: '100%' }}
                />
              </Col>
              <Col flex="1 1 200px">
                {value && value[f.key] == null ? (
                  <Typography.Text type="danger" style={{ fontSize: 12.5 }}>
                    Nhập số từ {e?.min ?? 1} tới {e?.max ?? 1000}%
                  </Typography.Text>
                ) : (
                  <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
                    {f.help}
                  </Typography.Text>
                )}
              </Col>
            </Row>
          ))}
        </Space>
        <Space wrap>
          <Button type="primary" icon={<SaveOutlined />} disabled={!dirty || empty} loading={save.isPending} onClick={confirmSave}>
            Lưu
          </Button>
          <Button icon={<UndoOutlined />} disabled={!dirty} onClick={() => e && setValue(e.base)}>
            Bỏ thay đổi
          </Button>
          <Button disabled={atDefault} onClick={() => defaults && setValue(defaults)}>
            Về mặc định
          </Button>
        </Space>
      </Space>
    </Card>
  )
}

type FormValues = {
  name: string
  range: [Dayjs, Dayjs]
  xuKhoaPercent?: number | null
  expPercent?: number | null
  dropPercent?: number | null
}

function ScheduleModal({
  e,
  editing,
  open,
  onClose,
}: {
  e?: Events
  editing: ScheduledEvent | null
  open: boolean
  onClose: () => void
}) {
  const { message } = App.useApp()
  const queryClient = useQueryClient()
  const onError = useSaveError()
  const [form] = Form.useForm<FormValues>()
  const save = useMutation({
    mutationFn: (body: ScheduleReq) => (editing ? AdminEventsService.editSchedule(editing.id, body) : AdminEventsService.addSchedule(body)),
    onSuccess: (data) => queryClient.setQueryData(EVENTS_KEY, data),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: EVENTS_KEY })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })

  useEffect(() => {
    if (!open) return
    if (editing)
      form.setFieldsValue({
        name: editing.name,
        range: [dayjs(editing.startMs), dayjs(editing.endMs)],
        xuKhoaPercent: editing.xuKhoaPercent,
        expPercent: editing.expPercent,
        dropPercent: editing.dropPercent,
      })
    else {
      const start = dayjs().add(1, 'hour').startOf('hour')
      form.setFieldsValue({ name: '', range: [start, start.add(2, 'day')], xuKhoaPercent: 200, expPercent: null, dropPercent: null })
    }
  }, [open, editing, form])

  return (
    <Modal
      title={editing ? `Sửa sự kiện “${editing.name}”` : 'Thêm sự kiện'}
      open={open}
      onCancel={onClose}
      okText={editing ? 'Lưu' : 'Thêm'}
      cancelText="Thôi"
      confirmLoading={save.isPending}
      width={560}
      onOk={async () => {
        const v = await form.validateFields().catch(() => null)
        if (!v) return
        try {
          await save.mutateAsync({
            name: v.name.trim(),
            startMs: v.range[0].valueOf(),
            endMs: v.range[1].valueOf(),
            xuKhoaPercent: v.xuKhoaPercent ?? null,
            expPercent: v.expPercent ?? null,
            dropPercent: v.dropPercent ?? null,
            version: e?.version,
          })
          message.success(editing ? 'Đã lưu sự kiện' : 'Đã thêm sự kiện')
          onClose()
        } catch (err) {
          onError(err, 'Lưu thất bại')
        }
      }}
    >
      <Form form={form} layout="vertical">
        <Form.Item name="name" label="Tên (hiện trong thông báo cả server)" rules={[{ required: true, whitespace: true, max: 50, message: 'Tên 1–50 ký tự' }]}>
          <Input placeholder="Ví dụ: Cuối tuần x2 Xu khóa" />
        </Form.Item>
        <Form.Item
          name="range"
          label="Thời gian (giờ máy bạn)"
          extra="Dài tối đa 31 ngày. Lúc bắt đầu và kết thúc server báo cho mọi người đang online."
          rules={[{ required: true, message: 'Chọn thời gian' }]}
        >
          <DatePicker.RangePicker showTime={{ format: 'HH:mm' }} format="HH:mm DD/MM/YYYY" style={{ width: '100%' }} />
        </Form.Item>
        <Typography.Text type="secondary">Để trống ô nào thì sự kiện không đổi mục đó. Chồng giờ thì lấy số lớn nhất, không cộng dồn.</Typography.Text>
        <Row gutter={12} style={{ marginTop: 8 }}>
          {FIELDS.map((f) => (
            <Col span={8} key={f.key}>
              <Form.Item name={f.key} label={f.label}>
                <InputNumber min={e?.min ?? 1} max={e?.max ?? 1000} suffix="%" style={{ width: '100%' }} placeholder="không đổi" />
              </Form.Item>
            </Col>
          ))}
        </Row>
        <Form.Item noStyle shouldUpdate>
          {() => {
            const v = form.getFieldsValue()
            return FIELDS.every((f) => v[f.key] == null) ? (
              <Alert type="warning" showIcon title="Cần ít nhất một mục (Xu khóa, EXP hay tỉ lệ rơi)" />
            ) : null
          }}
        </Form.Item>
      </Form>
    </Modal>
  )
}

function ScheduleCard({ e }: { e?: Events }) {
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const onError = useSaveError()
  const [editing, setEditing] = useState<ScheduledEvent | null>(null)
  const [open, setOpen] = useState(false)
  const remove = useMutation({
    mutationFn: (id: number) => AdminEventsService.deleteSchedule(id, e?.version ?? 0),
    onSuccess: (data) => queryClient.setQueryData(EVENTS_KEY, data),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: EVENTS_KEY })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })

  return (
    <Card
      title="Lịch sự kiện"
      extra={
        <Button
          type="primary"
          icon={<PlusOutlined />}
          onClick={() => {
            setEditing(null)
            setOpen(true)
          }}
        >
          Thêm sự kiện
        </Button>
      }
    >
      <Table<ScheduledEvent>
        rowKey="id"
        size="small"
        dataSource={e?.schedule ?? []}
        pagination={false}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Chưa có sự kiện nào' }}
        columns={[
          {
            title: 'Trạng thái',
            dataIndex: 'status',
            width: 100,
            render: (s: ScheduledEvent['status']) => <Tag color={STATUS[s].color}>{STATUS[s].label}</Tag>,
          },
          { title: 'Tên', dataIndex: 'name' },
          {
            title: 'Thời gian',
            width: 170,
            render: (_, r) => (
              <Space orientation="vertical" size={0} style={{ fontSize: 12.5 }}>
                <span>từ {formatTime(r.startMs)}</span>
                <span>đến {formatTime(r.endMs)}</span>
              </Space>
            ),
          },
          { title: 'Hệ số', dataIndex: 'summary' },
          {
            title: '',
            width: 90,
            render: (_, r) => (
              <Space size={0}>
                <Button
                  type="text"
                  icon={<EditOutlined />}
                  onClick={() => {
                    setEditing(r)
                    setOpen(true)
                  }}
                />
                <Button
                  type="text"
                  danger
                  icon={<DeleteOutlined />}
                  onClick={() =>
                    modal.confirm({
                      title: `Xoá sự kiện “${r.name}”?`,
                      content: r.status === 'active' ? 'Sự kiện đang chạy: xoá thì hết hiệu lực ngay và server báo kết thúc.' : undefined,
                      okText: 'Xoá',
                      okButtonProps: { danger: true },
                      cancelText: 'Thôi',
                      onOk: async () => {
                        try {
                          await remove.mutateAsync(r.id)
                          message.success('Đã xoá')
                        } catch (err) {
                          onError(err, 'Xoá thất bại')
                        }
                      },
                    })
                  }
                />
              </Space>
            ),
          },
        ]}
      />
      <ScheduleModal e={e} editing={editing} open={open} onClose={() => setOpen(false)} />
    </Card>
  )
}

function ValidateCard() {
  const check = useMutation({ mutationFn: AdminEventsService.validateWorld })
  const v = check.data
  return (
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
  )
}

export function EventsPage() {
  // Tải lại mỗi 30 giây để trạng thái lịch (sắp tới → đang chạy → đã qua) theo kịp server.
  const { data: e } = useQuery({ queryKey: EVENTS_KEY, queryFn: AdminEventsService.events, refetchInterval: 30_000 })
  return (
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={9}>
        <EffectiveCard e={e} />
      </Col>
      <Col xs={24} xl={15}>
        <BaseCard e={e} />
      </Col>
      <Col span={24}>
        <ScheduleCard e={e} />
      </Col>
      <Col xs={24} xl={12}>
        <ValidateCard />
      </Col>
    </Row>
  )
}
