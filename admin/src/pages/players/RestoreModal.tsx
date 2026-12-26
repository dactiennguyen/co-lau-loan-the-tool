import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App, Alert, Button, Checkbox, Descriptions, Input, Modal, Space, Spin, Tag, Tooltip, Typography } from 'antd'
import { LockOutlined, RollbackOutlined } from '@ant-design/icons'
import { Guarded } from '@/components/Guarded'
import { AdminRestoreService } from '@/services/adminAlerts.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { ELEMENTS, LIMITS, QUALITY_COLORS, QUALITY_NAMES, itemName } from '@/lib/constants'
import { BRAND } from '@/theme'
import type { Restored, RestoreResult, RestoreSource } from '@/types/alerts'
import { plusText } from '@/lib/gems'
import { ItemGemTags } from '@/components/GameCells'

/** Dòng lịch sử cần hoàn: nguồn, mã dòng, câu tả ngắn cho tiêu đề hộp. */
export interface RestoreTarget {
  source: RestoreSource
  rowId: number
  at: number
  label: string
}

/** Thẻ "Đã hoàn" (người, giờ, lý do) cho cột Hoàn của bảng lịch sử. */
export function RestoredTag({ r }: { r: Restored }) {
  return (
    <Tooltip title={`${r.actor} · ${formatTime(r.at)} · ${r.reason}${r.mailId ? ` · thư #${r.mailId}` : ''}`}>
      <Tag color="success" style={{ marginInlineEnd: 0 }}>
        Đã hoàn
      </Tag>
    </Tooltip>
  )
}

/** Nút "Hoàn" cho một dòng (đã hoàn thì hiện thẻ). */
export function RestoreCell({ restored, onRestore }: { restored: Restored | null; onRestore: () => void }) {
  if (restored) return <RestoredTag r={restored} />
  return (
    // Hoàn đồ là tặng đồ: cần Lệnh (Sửa) + Tặng đồ/tiền (server cho xem trước chỉ với Lệnh (Sửa)).
    <Guarded need={['commands.edit', 'gift']}>
      <Button size="small" icon={<RollbackOutlined />} onClick={onRestore}>
        Hoàn
      </Button>
    </Guarded>
  )
}

/** Nơi món tụt cấp đang nằm, theo `still_held.place` của máy chủ. */
const HELD_AT = { bag: 'trong túi', stash: 'trong Kho đồ', worn: 'đang mặc' } as const

function Preview({ p }: { p: RestoreResult }) {
  const money = [
    p.xu ? `${formatCount(p.xu)} Xu` : '',
    p.kim ? `${formatCount(p.kim)} Kim` : '',
  ].filter(Boolean)
  return (
    <Descriptions size="small" bordered column={1}>
      <Descriptions.Item label="Vật phẩm">
        {p.items.length ? (
          <Space orientation="vertical" size={4}>
            {p.items.map((it, i) => (
              <Space key={i} size={6} wrap>
                <span>
                  {itemName(it.item, it.name)}
                  {plusText(it.item, it.plus)} ×{formatCount(it.qty)}
                </span>
                {it.quality > 0 && <Tag color={QUALITY_COLORS[it.quality]}>{QUALITY_NAMES[it.quality]}</Tag>}
                {it.element > 0 && <Tag>{ELEMENTS[it.element]?.label ?? `hệ ${it.element}`}</Tag>}
                {it.locked && (
                  <Typography.Text type="secondary">
                    <LockOutlined /> khoá
                  </Typography.Text>
                )}
                {it.roll > 0 && <Typography.Text type="secondary">mã bốc {it.roll}</Typography.Text>}
                <ItemGemTags it={it} />
              </Space>
            ))}
          </Space>
        ) : (
          <Typography.Text type="secondary">Không</Typography.Text>
        )}
      </Descriptions.Item>
      <Descriptions.Item label="Tiền">
        {money.length ? (
          <span className="num" style={{ color: BRAND.success }}>
            +{money.join(' · ')}
          </span>
        ) : (
          <Typography.Text type="secondary">Không</Typography.Text>
        )}
      </Descriptions.Item>
    </Descriptions>
  )
}

/**
 * Hộp xác nhận Hoàn đồ: xem trước (dryRun) những gì sẽ gửi, lý do bắt buộc, dòng "Đập, mở" chọn được hoàn cả tiền đã trả.
 * Gửi bằng thư Hệ Thống; mỗi dòng hoàn một lần (docs/rules/admin.md#hoàn-đồ).
 */
export function RestoreModal({ playerId, target, onClose }: { playerId: number; target: RestoreTarget | null; onClose: () => void }) {
  const { message } = App.useApp()
  const qc = useQueryClient()
  const [reason, setReason] = useState('')
  const [refundCost, setRefundCost] = useState(false)
  const action = target?.source === 'action'
  const preview = useQuery({
    queryKey: ['restore-preview', playerId, target?.source, target?.rowId, refundCost],
    queryFn: () =>
      AdminRestoreService.restore(playerId, { source: target!.source, rowId: target!.rowId, refundCost, dryRun: true }),
    enabled: !!target,
    retry: false,
    gcTime: 0,
  })
  const send = useMutation({
    mutationFn: () =>
      AdminRestoreService.restore(playerId, { source: target!.source, rowId: target!.rowId, reason: reason.trim(), refundCost }),
    onSuccess: (r) => {
      message.success(`Đã gửi thư hoàn${r.mailId ? ` #${r.mailId}` : ''}${r.online ? ', người chơi đang online đã nhận thông báo' : ''}`)
      qc.invalidateQueries({ queryKey: ['history'] })
      qc.invalidateQueries({ queryKey: ['admin-player-mails', playerId] })
      close()
    },
    onError: (e) => message.error(errorMessage(e, 'Không hoàn được')),
  })
  function close() {
    setReason('')
    setRefundCost(false)
    onClose()
  }
  const p = preview.data
  const empty = !p || (!p.items.length && !p.xu && !p.kim)
  const reasonOk = reason.trim().length > 0 && reason.trim().length <= LIMITS.reasonMax
  return (
    <Modal
      open={!!target}
      title="Hoàn đồ đã mất"
      okText="Gửi thư hoàn"
      okButtonProps={{ disabled: !reasonOk || empty || !!preview.error, loading: send.isPending }}
      cancelText="Huỷ"
      onOk={() => send.mutate()}
      onCancel={close}
      destroyOnHidden
      width={620}
    >
      {target && (
        <Space orientation="vertical" size={10} style={{ width: '100%' }}>
          <Typography.Text>
            Dòng <b>#{target.rowId}</b> lúc {formatTime(target.at)}: {target.label}
          </Typography.Text>
          {action && (
            <Checkbox checked={refundCost} onChange={(e) => setRefundCost(e.target.checked)}>
              Hoàn cả tiền đã trả (Xu, Kim của lần này)
            </Checkbox>
          )}
          {preview.isFetching && !p && <Spin />}
          {preview.error && <Alert type="error" showIcon title={errorMessage(preview.error, 'Không xem trước được')} />}
          {p && (
            <>
              <Typography.Text type="secondary">Thư Hệ Thống "Hoàn trả vật phẩm" sẽ có:</Typography.Text>
              <Preview p={p} />
              {!p.exact && (
                <Alert
                  type="warning"
                  showIcon
                  title="Dòng ghi trước khi lưu hệ và cờ khoá: món hoàn không có hệ và bị khoá."
                />
              )}
              {p.stillHeld && (
                <Alert
                  type="warning"
                  showIcon
                  title={`Món tụt cấp (+${p.stillHeld.plus}) vẫn ${HELD_AT[p.stillHeld.place]}, ô ${p.stillHeld.slot}.`}
                  description={
                    p.stillHeld.place === 'stash'
                      ? 'Thư không lấy lại món đó. Món trong Kho đồ chỉ xoá được sau khi người chơi lấy về túi.'
                      : 'Thư không lấy lại món đó. Muốn bỏ thì xoá ở tab Túi đồ sau khi gửi.'
                  }
                />
              )}
            </>
          )}
          <Input.TextArea
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            placeholder="Lý do (bắt buộc, ghi vào thư và lịch sử thao tác)"
            maxLength={LIMITS.reasonMax}
            showCount
            autoSize={{ minRows: 2, maxRows: 4 }}
          />
          {/* Chừa chỗ cho số đếm ký tự của ô lý do (nằm dưới ô). */}
          <Typography.Text type="secondary" style={{ display: 'block', marginTop: 16 }}>
            Mỗi dòng chỉ hoàn được một lần. Người chơi online nhận thông báo thư ngay, offline thấy lúc vào game.
          </Typography.Text>
        </Space>
      )}
    </Modal>
  )
}
