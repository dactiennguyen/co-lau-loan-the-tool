import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  Alert,
  App,
  Button,
  Card,
  Checkbox,
  DatePicker,
  Empty,
  Form,
  Input,
  InputNumber,
  Modal,
  Segmented,
  Space,
  Switch,
  Table,
  Tag,
  TimePicker,
  Tooltip,
  Typography,
  type TableColumnsType,
} from 'antd'
import { DeleteOutlined, EditOutlined, HistoryOutlined, PlusOutlined, ReloadOutlined, SendOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { AdminAnnouncementsService } from '@/services/adminStats.service'
import { errorMessage } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import { LIMITS } from '@/lib/constants'
import type { AnnouncementInput, RepeatKind, ScheduledAnnouncement, ScheduledAnnouncements } from '@/types/stats'
import { useCan } from '@/hooks/usePerms'
import { needTip } from '@/components/Guarded'

const KEY = ['admin-scheduled-announcements']

const STATUS: Record<ScheduledAnnouncement['status'], { color: string; label: string }> = {
  waiting: { color: 'green', label: 'Đang chờ' },
  done: { color: 'default', label: 'Xong' },
  off: { color: 'orange', label: 'Tắt' },
}

/** "Mỗi 30 phút", "Hằng ngày 20:30", "Một lần". */
export function repeatText(a: Pick<ScheduledAnnouncement, 'repeat' | 'everyMins' | 'dailyAt'>): string {
  if (a.repeat === 'every') {
    const m = a.everyMins ?? 0
    return m % 60 === 0 ? `Mỗi ${m / 60} giờ` : `Mỗi ${m} phút`
  }
  if (a.repeat === 'daily') return `Hằng ngày ${a.dailyAt ?? ''}`
  return 'Một lần'
}

interface FormValues {
  text: string
  repeat: RepeatKind
  start: Dayjs
  end?: Dayjs | null
  everyMins?: number
  dailyAt?: Dayjs
  mail: boolean
  mailTitle?: string
  enabled: boolean
}

function AnnouncementModal({
  list,
  editing,
  open,
  onClose,
}: {
  list?: ScheduledAnnouncements
  editing: ScheduledAnnouncement | null
  open: boolean
  onClose: () => void
}) {
  const { message } = App.useApp()
  const queryClient = useQueryClient()
  const [form] = Form.useForm<FormValues>()
  const repeat = Form.useWatch('repeat', form)
  const mail = Form.useWatch('mail', form)
  const save = useMutation({
    mutationFn: (body: AnnouncementInput) =>
      editing ? AdminAnnouncementsService.edit(editing.id, body) : AdminAnnouncementsService.create(body),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: KEY })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })

  useEffect(() => {
    if (!open) return
    if (editing)
      form.setFieldsValue({
        text: editing.text,
        repeat: editing.repeat,
        start: dayjs(editing.startMs),
        end: editing.endMs ? dayjs(editing.endMs) : null,
        everyMins: editing.everyMins ?? 60,
        dailyAt: dayjs(editing.dailyAt ?? '20:00', 'HH:mm'),
        mail: editing.mailTitle != null,
        mailTitle: editing.mailTitle ?? '',
        enabled: editing.enabled,
      })
    else
      form.setFieldsValue({
        text: '',
        repeat: 'once',
        start: dayjs().add(5, 'minute').second(0).millisecond(0),
        end: null,
        everyMins: 60,
        dailyAt: dayjs('20:00', 'HH:mm'),
        mail: false,
        mailTitle: 'Thông báo',
        enabled: true,
      })
  }, [open, editing, form])

  const textMax = list?.textMax ?? 500
  return (
    <Modal
      title={editing ? `Sửa thông báo #${editing.id}` : 'Thêm thông báo hẹn giờ'}
      open={open}
      onCancel={onClose}
      okText={editing ? 'Lưu' : 'Thêm'}
      cancelText="Thôi"
      confirmLoading={save.isPending}
      width={600}
      onOk={async () => {
        const v = await form.validateFields().catch(() => null)
        if (!v) return
        try {
          await save.mutateAsync({
            text: v.text,
            startMs: v.start.valueOf(),
            endMs: v.repeat === 'once' ? null : (v.end?.valueOf() ?? null),
            repeat: v.repeat,
            everyMins: v.repeat === 'every' ? (v.everyMins ?? null) : null,
            dailyAt: v.repeat === 'daily' && v.dailyAt ? v.dailyAt.format('HH:mm') : null,
            mailTitle: v.mail ? (v.mailTitle ?? '') : null,
            enabled: v.enabled,
          })
          message.success(editing ? 'Đã lưu thông báo' : 'Đã thêm thông báo')
          onClose()
        } catch (err) {
          message.error(errorMessage(err, 'Lưu thất bại'))
        }
      }}
    >
      <Form form={form} layout="vertical">
        <Form.Item
          name="text"
          label="Nội dung"
          extra="Hiện ở kênh chat Hệ Thống cho mọi người đang online."
          rules={[{ required: true, whitespace: true, message: 'Cần nội dung' }]}
        >
          <Input.TextArea rows={3} showCount maxLength={textMax} />
        </Form.Item>
        <Form.Item name="repeat" label="Lặp">
          <Segmented
            options={[
              { value: 'once', label: 'Một lần' },
              { value: 'every', label: 'Mỗi N phút' },
              { value: 'daily', label: 'Hằng ngày' },
            ]}
          />
        </Form.Item>
        <Space wrap size={12} align="start">
          <Form.Item
            name="start"
            label={repeat === 'once' ? 'Lúc gửi (giờ máy bạn)' : 'Bắt đầu (giờ máy bạn)'}
            rules={[{ required: true, message: 'Chọn giờ' }]}
          >
            <DatePicker showTime={{ format: 'HH:mm' }} format="HH:mm DD/MM/YYYY" style={{ width: 200 }} />
          </Form.Item>
          {repeat === 'every' && (
            <Form.Item
              name="everyMins"
              label="Mỗi"
              rules={[{ required: true, message: 'Cần số phút' }]}
            >
              <InputNumber min={list?.everyMin ?? 5} max={list?.everyMax ?? 10080} suffix="phút" style={{ width: 140 }} />
            </Form.Item>
          )}
          {repeat === 'daily' && (
            <Form.Item name="dailyAt" label="Lúc (giờ Việt Nam)" rules={[{ required: true, message: 'Chọn giờ' }]}>
              <TimePicker format="HH:mm" minuteStep={5} style={{ width: 120 }} />
            </Form.Item>
          )}
          {repeat !== 'once' && (
            <Form.Item name="end" label="Kết thúc (không chọn là không hết)">
              <DatePicker showTime={{ format: 'HH:mm' }} format="HH:mm DD/MM/YYYY" style={{ width: 200 }} allowClear />
            </Form.Item>
          )}
        </Space>
        <Form.Item name="mail" valuePropName="checked" style={{ marginBottom: 8 }}>
          <Checkbox>Gửi thêm thư tới mọi nhân vật (một lần, lần gửi đầu tiên)</Checkbox>
        </Form.Item>
        {mail && (
          <Form.Item
            name="mailTitle"
            label="Tiêu đề thư"
            rules={[{ required: true, whitespace: true, max: LIMITS.titleMax, message: `Tiêu đề 1–${LIMITS.titleMax} ký tự` }]}
          >
            <Input maxLength={LIMITS.titleMax} />
          </Form.Item>
        )}
        <Form.Item name="enabled" label="Bật" valuePropName="checked">
          <Switch />
        </Form.Item>
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Server xem lịch mỗi 10 giây. Server tắt lúc tới giờ quá {list?.lateMins ?? 10} phút thì mốc đó bị bỏ (không gửi bù khi bật
          lại). Đổi giờ hay cách lặp thì tính như thông báo mới.
        </Typography.Text>
      </Form>
    </Modal>
  )
}

export function ScheduledAnnouncementsPage() {
  // Thêm, sửa, bật/tắt, gửi ngay, xoá: Lệnh (Sửa).
  const canEdit = useCan('commands.edit')
  const editTip = needTip(canEdit, 'commands.edit')
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const q = useQuery({ queryKey: KEY, queryFn: AdminAnnouncementsService.list, refetchInterval: 30_000 })
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<ScheduledAnnouncement | null>(null)
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: KEY })
    void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
  }
  const toggle = useMutation({
    mutationFn: ({ id, on }: { id: number; on: boolean }) => AdminAnnouncementsService.setEnabled(id, on),
    onSettled: refresh,
  })
  const send = useMutation({ mutationFn: AdminAnnouncementsService.sendNow, onSettled: refresh })
  const remove = useMutation({ mutationFn: AdminAnnouncementsService.remove, onSettled: refresh })
  const list = q.data

  const cols: TableColumnsType<ScheduledAnnouncement> = [
    { title: '#', dataIndex: 'id', width: 56, render: (v: number) => <span className="num">{v}</span> },
    {
      title: 'Nội dung',
      dataIndex: 'text',
      render: (v: string, a) => (
        <Space orientation="vertical" size={2}>
          <Typography.Paragraph style={{ margin: 0, maxWidth: 420 }} ellipsis={{ rows: 2, tooltip: v }}>
            {v}
          </Typography.Paragraph>
          {a.mailTitle != null && (
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              kèm thư “{a.mailTitle}”{a.mailedAt ? ` · đã gửi thư ${formatTime(a.mailedAt)}` : ''}
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: 'Lịch',
      key: 'schedule',
      render: (_, a) => (
        <Space orientation="vertical" size={0}>
          <span>{repeatText(a)}</span>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {a.repeat === 'once' ? formatTime(a.startMs) : `từ ${formatTime(a.startMs)}`}
            {a.endMs ? ` tới ${formatTime(a.endMs)}` : ''}
          </Typography.Text>
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'status',
      width: 110,
      render: (s: ScheduledAnnouncement['status']) => <Tag color={STATUS[s].color}>{STATUS[s].label}</Tag>,
    },
    { title: 'Lần tới', dataIndex: 'nextAt', render: (v: number | null) => <span className="num">{formatTime(v)}</span> },
    {
      title: 'Đã gửi',
      key: 'sent',
      render: (_, a) => (
        <Space orientation="vertical" size={0}>
          <span className="num">{a.sentCount} lần</span>
          {a.sentAt && (
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              gần nhất {formatTime(a.sentAt)}
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: 'Bật',
      dataIndex: 'enabled',
      width: 70,
      render: (on: boolean, a) => (
        <Switch
          size="small"
          checked={on}
          disabled={!canEdit}
          loading={toggle.isPending && toggle.variables?.id === a.id}
          onChange={async (next) => {
            try {
              await toggle.mutateAsync({ id: a.id, on: next })
            } catch (err) {
              message.error(errorMessage(err, next ? 'Không bật được' : 'Không tắt được'))
            }
          }}
          aria-label={on ? 'Tắt thông báo' : 'Bật thông báo'}
        />
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 170,
      render: (_, a) => (
        <Space size={4}>
          <Tooltip title={editTip ?? 'Gửi ngay'}>
            <Button
              size="small"
              disabled={!canEdit}
              icon={<SendOutlined />}
              aria-label="Gửi ngay"
              onClick={() =>
                modal.confirm({
                  title: 'Gửi thông báo này ngay cho mọi người đang online?',
                  content: `“${a.text}”`,
                  okText: 'Gửi',
                  cancelText: 'Thôi',
                  onOk: async () => {
                    try {
                      const r = await send.mutateAsync(a.id)
                      message.success(`Đã gửi tới ${r.recipients} người đang online${r.mailing ? ', đang gửi thư' : ''}`)
                    } catch (err) {
                      message.error(errorMessage(err, 'Gửi thất bại'))
                    }
                  },
                })
              }
            />
          </Tooltip>
          <Tooltip title={editTip ?? 'Sửa'}>
            <Button
              size="small"
              disabled={!canEdit}
              icon={<EditOutlined />}
              aria-label="Sửa"
              onClick={() => {
                setEditing(a)
                setOpen(true)
              }}
            />
          </Tooltip>
          <Tooltip title="Lịch sử gửi">
            <Link to={`/history/admin?target=announcement:${a.id}`}>
              <Button size="small" icon={<HistoryOutlined />} aria-label="Lịch sử gửi" />
            </Link>
          </Tooltip>
          <Tooltip title={editTip ?? 'Xoá'}>
            <Button
              size="small"
              disabled={!canEdit}
              danger
              icon={<DeleteOutlined />}
              aria-label="Xoá"
              onClick={() =>
                modal.confirm({
                  title: `Xoá thông báo #${a.id}?`,
                  content: 'Lịch sử gửi vẫn còn trong Lịch sử thao tác.',
                  okText: 'Xoá',
                  okButtonProps: { danger: true },
                  cancelText: 'Thôi',
                  onOk: async () => {
                    try {
                      await remove.mutateAsync(a.id)
                      message.success('Đã xoá')
                    } catch (err) {
                      message.error(errorMessage(err, 'Xoá thất bại'))
                    }
                  },
                })
              }
            />
          </Tooltip>
        </Space>
      ),
    },
  ]

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap size={12} style={{ width: '100%', justifyContent: 'space-between' }}>
          <Button
            type="primary"
            icon={<PlusOutlined />}
            title={editTip}
            disabled={!canEdit || (!!list && list.items.length >= list.max)}
            onClick={() => {
              setEditing(null)
              setOpen(true)
            }}
          >
            Thêm thông báo
          </Button>
          <Space wrap size={12}>
            <Typography.Text type="secondary">
              {list ? `${list.items.length}/${list.max} thông báo · giờ server ${formatTime(list.now)}` : ''}
            </Typography.Text>
            <Button icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching}>
              Tải lại
            </Button>
          </Space>
        </Space>
      </Card>
      <Alert
        type="info"
        showIcon
        title="Thông báo hiện ở kênh chat Hệ Thống của mọi người đang online (như Thông báo cả server). Gửi tay ở trang Thông báo cả server không cần hẹn giờ."
      />
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được thông báo hẹn giờ')} />}
      <Card size="small">
        <Table
          rowKey="id"
          size="small"
          loading={q.isLoading}
          columns={cols}
          dataSource={list?.items ?? []}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: <Empty description="Chưa có thông báo hẹn giờ" /> }}
        />
      </Card>
      <AnnouncementModal list={list} editing={editing} open={open} onClose={() => setOpen(false)} />
    </Space>
  )
}
