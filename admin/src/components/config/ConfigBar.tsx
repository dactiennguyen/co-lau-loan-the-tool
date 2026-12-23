import { useState, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, App, Button, Drawer, Input, Space, Table, Tag, Tooltip, Typography } from 'antd'
import {
  CheckCircleOutlined,
  DiffOutlined,
  DownloadOutlined,
  HistoryOutlined,
  PushpinOutlined,
  RollbackOutlined,
  SaveOutlined,
  SafetyOutlined,
  UndoOutlined,
} from '@ant-design/icons'
import { AdminConfigService } from '@/services/adminConfig.service'
import { ExportTomlButton } from './ExportTomlButton'
import { needTip } from '@/components/Guarded'
import { useCanEditKey } from '@/hooks/usePerms'
import { keyEditNeed } from '@/lib/perms'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { errorMessage, errorProblems } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import { sameValue } from '@/lib/sameValue'
import type { ApplyResult, ConfigChange, ConfigVersionRow } from '@/types'

const show = (v: unknown) => (v === undefined ? '—' : typeof v === 'string' ? v : JSON.stringify(v))

/**
 * Bảng khác biệt từng ô của một lần kiểm (dry run). `labels` đổi tên hai cột (mặc định Trước / Sau), ví dụ "Đang chạy" /
 * "world.toml" khi so với mặc định.
 */
export function ChangesTable({
  changes,
  labels = ['Trước', 'Sau'],
  empty = 'Không khác gì bản đang chạy.',
}: {
  changes: ConfigChange[]
  labels?: [string, string]
  empty?: string
}) {
  if (!changes.length) return <Typography.Text type="secondary">{empty}</Typography.Text>
  return (
    <Table
      size="small"
      rowKey="path"
      pagination={changes.length > 12 ? { pageSize: 12, size: 'small' } : false}
      dataSource={changes}
      columns={[
        { title: 'Ô', dataIndex: 'path', render: (v: string) => <Typography.Text code>{v}</Typography.Text> },
        {
          title: labels[0],
          render: (_, c) =>
            c.before === undefined ? <Tag color="green">mới</Tag> : <Typography.Text delete>{show(c.before)}</Typography.Text>,
        },
        {
          title: labels[1],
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

/** Cảnh báo không chặn áp dụng (giá lệch xa mặc định, giá thấp hơn giá mua lại…): đọc kỹ trước khi bấm. */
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

/** Tuỳ chọn của hộp xác nhận một lệnh ghi. */
interface ConfirmOptions {
  /** Ghi chú bắt buộc (Giữ bản sửa). */
  noteRequired?: boolean
  /** Đoạn giải thích ở đầu hộp. */
  intro?: ReactNode
  /** Bảng khác biệt hiện trong hộp thay cho `changes` của lần kiểm (Giữ bản sửa: bản đang chạy so với world.toml). */
  changes?: () => Promise<ConfigChange[]>
  labels?: [string, string]
}

/**
 * Thanh của một mục cấu hình: trạng thái (mặc định hay đã sửa, ai sửa lúc nào), Kiểm tra, Áp dụng (có ghi chú),
 * Bỏ nháp, So với mặc định, Về mặc định, Lịch sử (quay lại bản cũ). Mọi lệnh ghi đều kiểm (dry run) trước rồi mới hỏi
 * xác nhận.
 *
 * Báo lệch world.toml (docs/rules/admin.md#báo-lệch-worldtoml): bản sửa đang chạy làm trên một world.toml cũ hơn
 * (`defaultChanged`) hay không rõ gốc (`baseUnknown`) thì hiện khung nhắc với So với mặc định, Chép mặc định vào nháp
 * (nạp world.toml mới vào nháp, chưa lưu) và Giữ bản sửa (lưu lại bản đang chạy với dấu world.toml mới, ghi chú bắt buộc).
 *
 * `partReset`: trang chỉ sửa một phần của khoá (Cánh trong `gear`) thay nút Về mặc định, Chép mặc định vào nháp (áp cho cả
 * khoá) bằng nút chỉ trả phần của trang về mặc định trong nháp.
 */
export function ConfigBar<T>({ cfg, extra, partReset }: { cfg: ConfigDraft<T>; extra?: ReactNode; partReset?: ReactNode }) {
  const { message, modal } = App.useApp()
  const [busy, setBusy] = useState(false)
  const [historyOpen, setHistoryOpen] = useState(false)
  const info = cfg.info
  // Kiểm tra (dry run), Áp dụng, Về mặc định, Giữ bản sửa, Quay lại đều là PUT/DELETE/POST của khoá: cần quyền Sửa của nhóm.
  const canEdit = useCanEditKey(cfg.key)
  const editTip = needTip(canEdit, keyEditNeed(cfg.key))

  async function confirmWith(
    title: string,
    check: () => Promise<ApplyResult>,
    run: (note: string) => Promise<ApplyResult>,
    okText: string,
    o: ConfirmOptions = {},
  ) {
    setBusy(true)
    let r: ApplyResult
    try {
      r = await check()
      if (o.changes) r = { ...r, changes: await o.changes() }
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
          {o.intro}
          <Warnings items={r.warnings ?? []} />
          <ChangesTable changes={r.changes} labels={o.labels} />
          <Input.TextArea
            placeholder={
              o.noteRequired
                ? 'Ghi chú (bắt buộc): vì sao vẫn chạy bản sửa khi world.toml đã đổi'
                : 'Ghi chú cho lịch sử (không bắt buộc), ví dụ: Sự kiện cuối tuần'
            }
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
        if (o.noteRequired && !note.trim()) {
          message.error('Cần ghi chú')
          throw new Error('Cần ghi chú')
        }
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

  /** Bản đang chạy so với world.toml hiện tại: dùng dry run của "Về mặc định" (không đổi gì). */
  async function compareDefault() {
    setBusy(true)
    try {
      const r = await cfg.checkReset()
      modal.info({
        title: `So với mặc định: ${info?.label ?? ''}`,
        width: 760,
        content: (
          <Space orientation="vertical" style={{ width: '100%' }} size={12}>
            <Typography.Text type="secondary">
              Bản đang chạy (cột trái) so với world.toml server đang nạp (cột phải). Chỉ xem, không đổi gì.
            </Typography.Text>
            <ChangesTable changes={r.changes} labels={['Đang chạy', 'world.toml']} empty="Bản đang chạy giống hệt world.toml." />
            {r.problems.length > 0 && (
              <Alert
                type="warning"
                showIcon
                title="Lúc này chưa về mặc định được (bảng trên vẫn đúng)"
                description={<Problems items={r.problems} />}
              />
            )}
          </Space>
        ),
      })
    } catch (e) {
      message.error(errorMessage(e, 'Không so được'))
    } finally {
      setBusy(false)
    }
  }

  function loadDefault() {
    cfg.loadDefault()
    message.info('Đã chép world.toml vào nháp, chưa lưu: sửa tiếp rồi Áp dụng, hay Bỏ nháp để thôi')
  }

  function keep() {
    void confirmWith(`Giữ bản sửa ${info?.label ?? ''}?`, cfg.checkKeep, cfg.keep, 'Giữ bản sửa', {
      noteRequired: true,
      intro: (
        <Typography.Text type="secondary">
          Server vẫn chạy đúng bản đang chạy; chỉ ghi lại dấu world.toml hiện tại để tắt báo lệch. Bảng dưới: bản đang chạy
          so với world.toml hiện tại (những ô sẽ tiếp tục khác mặc định).
        </Typography.Text>
      ),
      changes: async () => (await cfg.checkReset()).changes,
      labels: ['Đang chạy', 'world.toml'],
    })
  }

  const defaultDraft = info ? sameValue(info.default, cfg.draft) : true
  const drift = info?.defaultChanged || info?.baseUnknown
  const driftActions = (
    <Space wrap size={6}>
      <Button size="small" icon={<DiffOutlined />} loading={busy} onClick={compareDefault}>
        So với mặc định
      </Button>
      {!partReset && (
        <Button size="small" icon={<DownloadOutlined />} disabled={defaultDraft} onClick={loadDefault}>
          Chép mặc định vào nháp
        </Button>
      )}
      <Tooltip title={editTip}>
        <Button size="small" icon={<PushpinOutlined />} loading={busy} disabled={!canEdit} onClick={keep}>
          Giữ bản sửa
        </Button>
      </Tooltip>
    </Space>
  )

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
      {drift && (
        <Alert
          type={info?.defaultChanged ? 'error' : 'info'}
          showIcon
          title={
            info?.defaultChanged
              ? 'world.toml đã đổi sau bản sửa này: server vẫn chạy bản sửa cũ'
              : 'Bản sửa lưu trước khi có dấu world.toml: không biết world.toml có đổi sau đó không'
          }
          description={
            <Space orientation="vertical" size={8} style={{ width: '100%' }}>
              <span>
                So với mặc định để xem khác gì;{' '}
                {!partReset && 'Chép mặc định vào nháp để sửa tiếp trên số world.toml mới rồi Áp dụng; '}Giữ bản sửa nếu vẫn muốn chạy đúng bản này (tắt báo này).
              </span>
              {driftActions}
            </Space>
          }
        />
      )}
      <Space wrap style={{ justifyContent: 'space-between', width: '100%' }}>
        <Space wrap size={6}>
          {info?.overridden ? <Tag color="gold">Đang sửa so với mặc định</Tag> : <Tag>Mặc định world.toml</Tag>}
          {info?.defaultChanged && <Tag color="red">world.toml đã đổi sau bản sửa này</Tag>}
          {info?.baseUnknown && (
            <Tooltip title="Bản sửa lưu trước khi server ghi dấu world.toml (migration 0041)">
              <Tag color="purple">không rõ gốc</Tag>
            </Tooltip>
          )}
          {info && info.version > 0 && (
            <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
              phiên bản {info.version} · {info.at ? formatTime(info.at) : ''} · {info.actor}
              {info.note ? ` · “${info.note}”` : ''}
            </Typography.Text>
          )}
          {cfg.dirty && <Tag color="blue">Có nháp chưa áp dụng</Tag>}
          {!canEdit && (
            <Tooltip title={`${editTip}: sửa nháp trong trình duyệt được, không áp dụng được`}>
              <Tag color="default">Chỉ xem</Tag>
            </Tooltip>
          )}
          {extra}
        </Space>
        <Space wrap size={6}>
          <Button icon={<UndoOutlined />} disabled={!cfg.dirty} onClick={cfg.discard}>
            Bỏ nháp
          </Button>
          <Tooltip title={editTip}>
            <Button icon={<SafetyOutlined />} disabled={!cfg.dirty || !canEdit} loading={busy} onClick={checkOnly}>
              Kiểm tra
            </Button>
          </Tooltip>
          <Tooltip title={editTip}>
            <Button
              type="primary"
              icon={<SaveOutlined />}
              disabled={!cfg.dirty || !canEdit}
              loading={busy}
              onClick={() => confirmWith(`Áp dụng ${info?.label ?? ''}?`, cfg.check, cfg.apply, 'Áp dụng')}
            >
              Áp dụng
            </Button>
          </Tooltip>
          <Button icon={<DiffOutlined />} disabled={!info?.overridden && !drift} loading={busy} onClick={compareDefault}>
            So với mặc định
          </Button>
          {partReset ?? (
            <Tooltip title={editTip}>
              <Button
                icon={<RollbackOutlined />}
                disabled={!info?.overridden || !canEdit}
                onClick={() =>
                  confirmWith(`Về mặc định world.toml cho ${info?.label ?? ''}?`, cfg.checkReset, cfg.reset, 'Về mặc định')
                }
              >
                Về mặc định
              </Button>
            </Tooltip>
          )}
          <Button icon={<HistoryOutlined />} onClick={() => setHistoryOpen(true)}>
            Lịch sử
          </Button>
          <ExportTomlButton />
        </Space>
      </Space>
      <HistoryDrawer
        cfg={cfg}
        editTip={editTip}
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
  editTip,
  open,
  onClose,
  onRestore,
}: {
  cfg: ConfigDraft<T>
  /** Chú thích khi thiếu quyền Sửa (Quay lại khoá); `undefined` là có quyền. */
  editTip?: string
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
              <Tooltip title={editTip}>
                <Button size="small" disabled={r.id === cfg.info?.version || !!editTip} onClick={() => onRestore(r)}>
                  Quay lại
                </Button>
              </Tooltip>
            ),
          },
        ]}
      />
    </Drawer>
  )
}
