import { useState, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, App, Button, Drawer, Input, Space, Table, Tag, Typography } from 'antd'
import {
  CheckCircleOutlined,
  HistoryOutlined,
  RollbackOutlined,
  SaveOutlined,
  SafetyOutlined,
  UndoOutlined,
} from '@ant-design/icons'
import { AdminConfigService } from '@/services/adminConfig.service'
import { ExportTomlButton } from './ExportTomlButton'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { errorMessage, errorProblems } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import type { ApplyResult, ConfigChange, ConfigVersionRow } from '@/types'

const show = (v: unknown) => (v === undefined ? '—' : typeof v === 'string' ? v : JSON.stringify(v))

/** Bảng khác biệt từng ô của một lần kiểm (dry run). */
export function ChangesTable({ changes }: { changes: ConfigChange[] }) {
  if (!changes.length) return <Typography.Text type="secondary">Không khác gì bản đang chạy.</Typography.Text>
  return (
    <Table
      size="small"
      rowKey="path"
      pagination={changes.length > 12 ? { pageSize: 12, size: 'small' } : false}
      dataSource={changes}
      columns={[
        { title: 'Ô', dataIndex: 'path', render: (v: string) => <Typography.Text code>{v}</Typography.Text> },
        {
          title: 'Trước',
          render: (_, c) =>
            c.before === undefined ? <Tag color="green">mới</Tag> : <Typography.Text delete>{show(c.before)}</Typography.Text>,
        },
        {
          title: 'Sau',
          render: (_, c) => (c.after === undefined ? <Tag color="red">bỏ</Tag> : <Typography.Text strong>{show(c.after)}</Typography.Text>),
        },
      ]}
    />
  )
}

function Problems({ items }: { items: string[] }) {
  return (
    <Alert
      type="error"
      showIcon
      title={`${items.length} lỗi, chưa áp dụng được`}
      description={
        <ul style={{ margin: 0, paddingLeft: 18 }}>
          {items.slice(0, 20).map((p) => (
            <li key={p}>{p}</li>
          ))}
          {items.length > 20 && <li>… và {items.length - 20} lỗi nữa</li>}
        </ul>
      }
    />
  )
}

/** Cảnh báo không chặn áp dụng (giá lệch xa mặc định, Xu khóa rẻ hơn Xu…): đọc kỹ trước khi bấm. */
export function Warnings({ items }: { items: string[] }) {
  if (!items.length) return null
  return (
    <Alert
      type="warning"
      showIcon
      title={`${items.length} cảnh báo, vẫn áp dụng được`}
      description={
        <ul style={{ margin: 0, paddingLeft: 18 }}>
          {items.slice(0, 20).map((p) => (
            <li key={p}>{p}</li>
          ))}
          {items.length > 20 && <li>… và {items.length - 20} cảnh báo nữa</li>}
        </ul>
      }
    />
  )
}

/**
 * Thanh của một mục cấu hình: trạng thái (mặc định hay đã sửa, ai sửa lúc nào), Kiểm tra, Áp dụng (có ghi chú),
 * Bỏ nháp, Về mặc định, Lịch sử (quay lại bản cũ). Mọi lệnh ghi đều kiểm (dry run) trước rồi mới hỏi xác nhận.
 */
export function ConfigBar<T>({ cfg, extra }: { cfg: ConfigDraft<T>; extra?: ReactNode }) {
  const { message, modal } = App.useApp()
  const [busy, setBusy] = useState(false)
  const [historyOpen, setHistoryOpen] = useState(false)
  const info = cfg.info

  async function confirmWith(
    title: string,
    check: () => Promise<ApplyResult>,
    run: (note: string) => Promise<ApplyResult>,
    okText: string,
  ) {
    setBusy(true)
    let r: ApplyResult
    try {
      r = await check()
    } catch (e) {
      const problems = errorProblems(e)
      modal.error({
        title: 'Không kiểm tra được',
        width: 640,
        content: problems.length ? <Problems items={problems} /> : errorMessage(e, 'Lỗi'),
      })
      setBusy(false)
      return
    }
    setBusy(false)
    if (r.problems.length) {
      modal.error({ title, width: 720, content: <Problems items={r.problems} /> })
      return
    }
    let note = ''
    // `.then` đặt hộp xác nhận vào chế độ await của antd: onOk bị từ chối thì hộp vẫn mở (để sửa ghi chú hay đóng) mà
    // lỗi không lọt ra thành unhandled rejection; lỗi đã hiện bằng modal.error / message ở dưới.
    void modal.confirm({
      title,
      width: 760,
      okText,
      cancelText: 'Thôi',
      content: (
        <Space orientation="vertical" style={{ width: '100%' }} size={12}>
          <Warnings items={r.warnings ?? []} />
          <ChangesTable changes={r.changes} />
          <Input.TextArea
            placeholder="Ghi chú cho lịch sử (không bắt buộc), ví dụ: Sự kiện cuối tuần"
            maxLength={200}
            showCount
            rows={2}
            // Số đếm ký tự của antd nằm tuyệt đối dưới ô: chừa chỗ để không đè lên hàng nút.
            style={{ marginBottom: 18 }}
            onChange={(e) => {
              note = e.target.value
            }}
          />
        </Space>
      ),
      onOk: async () => {
        try {
          const done = await run(note)
          message.success(`Đã áp dụng (phiên bản ${done.version}), có hiệu lực ngay`)
        } catch (e) {
          const problems = errorProblems(e)
          if (problems.length) modal.error({ title: 'Không áp dụng được', width: 720, content: <Problems items={problems} /> })
          else message.error(errorMessage(e, 'Không áp dụng được'))
          throw e
        }
      },
    }).then(
      () => undefined,
      () => undefined,
    )
  }

  async function checkOnly() {
    setBusy(true)
    try {
      const r = await cfg.check()
      if (r.problems.length) modal.error({ title: 'Kiểm tra', width: 720, content: <Problems items={r.problems} /> })
      else
        modal.success({
          title: 'Hợp lệ, áp dụng được',
          width: 760,
          content: (
            <Space orientation="vertical" style={{ width: '100%' }} size={12}>
              <Warnings items={r.warnings ?? []} />
              <ChangesTable changes={r.changes} />
            </Space>
          ),
        })
    } catch (e) {
      message.error(errorMessage(e, 'Không kiểm tra được'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={10}>
      {info?.invalid && (
        <Alert
          type="warning"
          showIcon
          title="Bản sửa đã lưu không áp dụng được lúc khởi động, đang chạy mặc định world.toml"
          description={info.invalid.join('; ')}
        />
      )}
      <Space wrap style={{ justifyContent: 'space-between', width: '100%' }}>
        <Space wrap size={6}>
          {info?.overridden ? <Tag color="gold">Đang sửa so với mặc định</Tag> : <Tag>Mặc định world.toml</Tag>}
          {info && info.version > 0 && (
            <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
              phiên bản {info.version} · {info.at ? formatTime(info.at) : ''} · {info.actor}
              {info.note ? ` · “${info.note}”` : ''}
            </Typography.Text>
          )}
          {cfg.dirty && <Tag color="blue">Có nháp chưa áp dụng</Tag>}
          {extra}
        </Space>
        <Space wrap size={6}>
          <Button icon={<UndoOutlined />} disabled={!cfg.dirty} onClick={cfg.discard}>
            Bỏ nháp
          </Button>
          <Button icon={<SafetyOutlined />} disabled={!cfg.dirty} loading={busy} onClick={checkOnly}>
            Kiểm tra
          </Button>
          <Button
            type="primary"
            icon={<SaveOutlined />}
            disabled={!cfg.dirty}
            loading={busy}
            onClick={() => confirmWith(`Áp dụng ${info?.label ?? ''}?`, cfg.check, cfg.apply, 'Áp dụng')}
          >
            Áp dụng
          </Button>
          <Button
            icon={<RollbackOutlined />}
            disabled={!info?.overridden}
            onClick={() =>
              confirmWith(`Về mặc định world.toml cho ${info?.label ?? ''}?`, cfg.checkReset, cfg.reset, 'Về mặc định')
            }
          >
            Về mặc định
          </Button>
          <Button icon={<HistoryOutlined />} onClick={() => setHistoryOpen(true)}>
            Lịch sử
          </Button>
          <ExportTomlButton />
        </Space>
      </Space>
      <HistoryDrawer
        cfg={cfg}
        open={historyOpen}
        onClose={() => setHistoryOpen(false)}
        onRestore={(row) =>
          confirmWith(
            `Quay lại phiên bản ${row.id}?`,
            () => cfg.checkRestore(row.id),
            (note) => cfg.restore(row.id, note),
            'Quay lại bản này',
          ).then(() => setHistoryOpen(false))
        }
      />
    </Space>
  )
}

function HistoryDrawer<T>({
  cfg,
  open,
  onClose,
  onRestore,
}: {
  cfg: ConfigDraft<T>
  open: boolean
  onClose: () => void
  onRestore: (row: ConfigVersionRow) => void
}) {
  const [page, setPage] = useState(1)
  const q = useQuery({
    queryKey: ['admin-config-history', cfg.key, page, cfg.info?.version],
    queryFn: () => AdminConfigService.history(cfg.key, page),
    enabled: open,
  })
  return (
    <Drawer title={`Lịch sử: ${cfg.info?.label ?? cfg.key}`} size={640} open={open} onClose={onClose}>
      <Table
        rowKey="id"
        size="small"
        loading={q.isFetching}
        dataSource={q.data?.items}
        pagination={{ current: page, pageSize: 20, total: q.data?.total ?? 0, onChange: setPage, size: 'small' }}
        columns={[
          { title: '#', dataIndex: 'id', width: 60 },
          { title: 'Lúc', dataIndex: 'at', width: 140, render: formatTime },
          { title: 'Ai', dataIndex: 'actor', render: (v: string) => <Typography.Text code>{v}</Typography.Text> },
          {
            title: 'Ghi chú',
            render: (_, r) => (
              <Space size={4} wrap>
                {r.reset && <Tag>về mặc định</Tag>}
                {r.id === cfg.info?.version && <Tag color="gold" icon={<CheckCircleOutlined />}>đang chạy</Tag>}
                <span>{r.note}</span>
              </Space>
            ),
          },
          {
            title: '',
            width: 120,
            render: (_, r) => (
              <Button size="small" disabled={r.id === cfg.info?.version} onClick={() => onRestore(r)}>
                Quay lại
              </Button>
            ),
          },
        ]}
      />
    </Drawer>
  )
}
