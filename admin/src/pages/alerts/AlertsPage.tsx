import { useState, type ReactNode } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  App,
  Alert,
  Badge,
  Button,
  Card,
  Descriptions,
  Input,
  Modal,
  Popconfirm,
  Segmented,
  Select,
  Space,
  Table,
  Tag,
  Tooltip,
  Typography,
  type TableColumnsType,
} from 'antd'
import { CheckOutlined, EditOutlined, EyeInvisibleOutlined, RadarChartOutlined, ReloadOutlined, SettingOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { AdminAlertsService } from '@/services/adminAlerts.service'
import { SOURCE_LABELS } from '@/services/adminHistory.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatDecimal, formatTime } from '@/lib/format'
import { cleanFlags, deviceLine, flagLabel } from '@/lib/device'
import { DeviceFlags } from '@/components/DeviceFlags'
import { BRAND, tint } from '@/theme'
import type { AlertEvidence, AlertFilter, AlertRow, AlertSeverity, AlertStatus } from '@/types/alerts'
import { Guarded, needTip } from '@/components/Guarded'
import { useCan } from '@/hooks/usePerms'

/** Phần trăm giờ thật → "×2,0". */
const clockRate = (percent = 0) => `×${(percent / 100).toFixed(1).replace('.', ',')}`

/** ms → giây, một chữ số thập phân. */
const seconds = (ms?: number) => formatDecimal((ms ?? 0) / 1000)

const PAGE = 20

/** Màu mức: Cao đỏ, Trung bình cam, Thấp xanh. */
export const SEVERITY_COLOR: Record<AlertSeverity, string> = {
  high: BRAND.error,
  medium: BRAND.warning,
  low: BRAND.info,
}

const STATUS_COLOR: Record<AlertStatus, string> = {
  new: 'error',
  seen: 'processing',
  ignored: 'default',
}

const CURRENCY: Record<string, string> = { xu: 'Xu', xuKhoa: 'Xu khóa', kim: 'Kim' }

function SeverityTag({ s, name }: { s: AlertSeverity; name: string }) {
  const c = SEVERITY_COLOR[s]
  return (
    <Tag style={{ color: c, background: tint(c, 0.14), borderColor: tint(c, 0.4), marginInlineEnd: 0 }}>{name}</Tag>
  )
}

function money(v: number, cur: string) {
  return `${formatCount(v)} ${CURRENCY[cur] ?? cur}`
}

/** Tóm tắt một dòng số liệu cho bảng. */
function summary(a: AlertRow): ReactNode {
  const e = a.evidence
  switch (a.rule) {
    case 'money':
    case 'transfer':
      return (e.windows ?? []).map((w, i) => (
        <div key={i} className="num">
          {w.hours === 1 ? '1 giờ' : `${w.hours} giờ`}: <b style={{ color: BRAND.success }}>+{money(w.net, w.currency)}</b>
          <Typography.Text type="secondary"> / ngưỡng {formatCount(w.limit)}</Typography.Text>
        </div>
      ))
    case 'exp_rate':
      return (
        <span className="num">
          <b>{formatCount(e.perHour)}</b> EXP/giờ, gấp <b style={{ color: BRAND.warning }}>{e.ratio}</b> lần p{e.percentile} cấp{' '}
          {e.levelFrom}–{e.levelTo} ({formatCount(e.percentileExp)}, {e.sample} người)
        </span>
      )
    case 'lucky':
      return (
        <span className="num">
          {e.successes}/{e.rows} lần được, kỳ vọng {e.expected}; z = {e.z}, p = {(e.p ?? 0).toExponential(1)}
        </span>
      )
    case 'same_ip':
      return (
        <span>
          {e.trades} lần với{' '}
          {(e.partners ?? []).map((p, i) => (
            <span key={p.characterId}>
              {i > 0 && ', '}
              <Link to={`/players/${p.characterId}`}>{p.name || `#${p.characterId}`}</Link>
            </span>
          ))}
          {e.marketXu ? <span className="num"> · chợ {formatCount(e.marketXu)} Xu</span> : null}
          {e.marketKim ? <span className="num"> · chợ {formatCount(e.marketKim)} Kim</span> : null}
        </span>
      )
    case 'fast_actions':
      return (
        <span className="num">
          {e.fast ? (
            <>
              <b style={{ color: BRAND.warning }}>{e.fast}</b> trận nhanh (trung vị &lt; {e.fastMs} ms)
            </>
          ) : null}
          {e.fast && e.regular ? ' · ' : null}
          {e.regular ? (
            <>
              <b style={{ color: BRAND.warning }}>{e.regular}</b> trận đều như máy (lệch &lt; {e.regularSdMs} ms)
            </>
          ) : null}
          <Typography.Text type="secondary">
            {' '}
            / {e.battles} trận, nhanh nhất {e.bestMedianMs} ms
          </Typography.Text>
        </span>
      )
    case 'auto_fast':
      return (
        <span className="num">
          <b style={{ color: BRAND.warning }}>{e.fast}</b> trận Tự động dưới {e.fastMs} ms
          <Typography.Text type="secondary">
            {' '}
            / {e.battles} trận Tự động, trung bình {e.avgMedianMs} ms
          </Typography.Text>
        </span>
      )
    case 'gap_regular':
      return (
        <span className="num">
          90% lần nghỉ không quá <b style={{ color: BRAND.warning }}>{seconds(e.p90Ms)} giây</b>
          <Typography.Text type="secondary">
            {' '}
            / {formatCount(e.gaps)} lần nghỉ giữa trận tay trong {e.hours} giờ
          </Typography.Text>
        </span>
      )
    case 'no_device':
      return (
        <span className="num">
          <b style={{ color: BRAND.warning }}>{formatCount(e.battles)}</b> trận tay, không có báo cáo thiết bị
          <Typography.Text type="secondary"> trong {e.hours} giờ</Typography.Text>
        </span>
      )
    case 'too_early':
      return (
        <span className="num">
          <b style={{ color: BRAND.warning }}>{formatCount(e.early)}</b> nước tới trước khi game diễn xong
          <Typography.Text type="secondary">
            {' '}
            / {formatCount(e.moves)} nước trong {e.hours} giờ
          </Typography.Text>
        </span>
      )
    case 'move_reject':
      return (
        <span className="num">
          <b style={{ color: BRAND.warning }}>{formatCount(e.suspect ?? e.count)}</b>{' '}
          {e.suspect === undefined ? 'bước bị chặn' : 'bước nghi tăng tốc, sai luật'} trong {e.hours} giờ
          <Typography.Text type="secondary"> / ngưỡng {formatCount(e.min)}</Typography.Text>
          {!!e.clock && (
            <>
              {' · '}đồng hồ máy nhanh <b style={{ color: BRAND.warning }}>{clockRate(e.clockPercent)}</b>
            </>
          )}
          {!!e.lag && <Typography.Text type="secondary"> · do lag {formatCount(e.lag)}</Typography.Text>}
        </span>
      )
    case 'nonstop':
      return (
        <span className="num">
          Đánh tay liền <b style={{ color: BRAND.warning }}>{e.hours} giờ</b> ({formatCount(e.battles)} trận)
          <Typography.Text type="secondary"> / ngưỡng {e.minHours} giờ</Typography.Text>
        </span>
      )
    case 'device_tamper':
    case 'device_rooted':
      return (
        <span>
          <DeviceFlags codes={e.flags ?? []} />
          <Typography.Text type="secondary">{deviceLine(e.platform, e.model, e.appVersion)}</Typography.Text>
        </span>
      )
  }
}

/** Chi tiết số liệu (hộp xem). */
function Evidence({ a }: { a: AlertRow }) {
  const e: AlertEvidence = a.evidence
  if (a.rule === 'money' || a.rule === 'transfer')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        {summary(a)}
        <Table
          size="small"
          rowKey={(r) => `${r.currency}-${r.source}`}
          pagination={false}
          dataSource={e.sources ?? []}
          columns={[
            { title: 'Tiền', dataIndex: 'currency', render: (v: string) => CURRENCY[v] ?? v },
            { title: 'Nguồn', dataIndex: 'source', render: (v: string) => SOURCE_LABELS[v] ?? v },
            { title: '1 giờ', dataIndex: 'hour', align: 'right', render: (v: number) => <Signed v={v} /> },
            { title: '24 giờ', dataIndex: 'day', align: 'right', render: (v: number) => <Signed v={v} /> },
          ]}
        />
      </Space>
    )
  if (a.rule === 'exp_rate')
    return (
      <Descriptions size="small" bordered column={1}>
        <Descriptions.Item label={`EXP trong ${e.windowMinutes} phút`}>{formatCount(e.exp)}</Descriptions.Item>
        <Descriptions.Item label="Mỗi giờ">{formatCount(e.perHour)}</Descriptions.Item>
        <Descriptions.Item label="Cấp">{e.level}</Descriptions.Item>
        <Descriptions.Item label={`p${e.percentile} cấp ${e.levelFrom}–${e.levelTo}`}>
          {formatCount(e.percentileExp)} ({e.sample} người khác)
        </Descriptions.Item>
        <Descriptions.Item label="Gấp">
          {e.ratio} lần (ngưỡng {e.multiple})
        </Descriptions.Item>
      </Descriptions>
    )
  if (a.rule === 'lucky')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        {summary(a)}
        <Typography.Text type="secondary">
          Trong {e.hours} giờ. p là xác suất được từng ấy lần trở lên với tỉ lệ đã dùng (càng nhỏ càng lạ).
        </Typography.Text>
        <Table
          size="small"
          rowKey="kind"
          pagination={false}
          dataSource={e.byKind ?? []}
          columns={[
            { title: 'Việc', dataIndex: 'kind' },
            { title: 'Lần', dataIndex: 'rows', align: 'right' },
            { title: 'Được', dataIndex: 'successes', align: 'right' },
            { title: 'Kỳ vọng', dataIndex: 'expected', align: 'right' },
          ]}
        />
      </Space>
    )
  if (a.rule === 'fast_actions')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label={`Trận đo được trong ${e.hours} giờ`}>
            {e.battles} trận (≥ {e.minActions} lần đo), {e.auto} trận bật Tự động
          </Descriptions.Item>
          <Descriptions.Item label={`Trận nhanh (trung vị < ${e.fastMs} ms)`}>{e.fast}</Descriptions.Item>
          <Descriptions.Item label={`Trận tay đều như máy (lệch chuẩn < ${e.regularSdMs} ms)`}>
            {e.regular}
          </Descriptions.Item>
          <Descriptions.Item label="Ngưỡng">{e.minBattles} trận</Descriptions.Item>
          <Descriptions.Item label="Trung vị nhỏ nhất / trung bình">
            {e.bestMedianMs} ms / {e.avgMedianMs} ms
          </Descriptions.Item>
          <Descriptions.Item label="Lần nhanh nhất">{e.minMs} ms</Descriptions.Item>
          <Descriptions.Item label="Trận gần nhất">{e.lastAt ? formatTime(e.lastAt) : '—'}</Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary">
          Nhịp tay: từ lúc tới lượt tới lúc server nhận nước, đo ở server. Tự động của game chờ ít nhất 1 giây sau khi
          bàn nhận nước nên không vào ngưỡng nhanh.
        </Typography.Text>
      </Space>
    )
  if (a.rule === 'auto_fast')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label={`Trận bật Tự động trong ${e.hours} giờ`}>
            {e.battles} trận (≥ {e.minActions} lần đo)
          </Descriptions.Item>
          <Descriptions.Item label={`Trận Tự động nhanh (trung vị < ${e.fastMs} ms)`}>{e.fast}</Descriptions.Item>
          <Descriptions.Item label="Ngưỡng">{e.minBattles} trận</Descriptions.Item>
          <Descriptions.Item label="Trung vị nhỏ nhất / trung bình">
            {e.bestMedianMs} ms / {e.avgMedianMs} ms
          </Descriptions.Item>
          <Descriptions.Item label="Lần nhanh nhất">{e.minMs} ms</Descriptions.Item>
          <Descriptions.Item label="Trận nhanh gần nhất">{e.lastAt ? formatTime(e.lastAt) : '—'}</Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary">
          Tự động của game chờ 1 giây mỗi nước nên nhịp đo ở server luôn trên 1000 ms (người chơi thường 2,7–3,5 giây).
          Nhanh hơn ngưỡng là client đã sửa hay dùng công cụ tăng tốc.
        </Typography.Text>
      </Space>
    )
  if (a.rule === 'too_early')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label={`Nước tới sớm trong ${e.hours} giờ`}>
            {formatCount(e.early)} / {formatCount(e.moves)} nước ({e.battles} trận có nước sớm)
          </Descriptions.Item>
          <Descriptions.Item label="Ngưỡng">
            {formatCount(e.minMoves)} nước, lề {e.marginMs} ms
          </Descriptions.Item>
          <Descriptions.Item label="Sớm nhất">{e.maxGapMs} ms trước khi game diễn xong</Descriptions.Item>
          <Descriptions.Item label="Trận có nước sớm gần nhất">{e.lastAt ? formatTime(e.lastAt) : '—'}</Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary">
          Server cộng thời gian hoạt cảnh tối thiểu game phải diễn trước khi mở lượt (mỗi lượt quái ít nhất khoảng 2,4
          giây). Game thật chưa mở lượt thì chưa gửi được nước, mạng chậm hay máy yếu chỉ làm nước tới muộn hơn; tới sớm
          là bot gửi gói thẳng hay client đã bỏ hoạt cảnh.
        </Typography.Text>
      </Space>
    )
  if (a.rule === 'gap_regular')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label={`Lần nghỉ giữa trận tay trong ${e.hours} giờ`}>
            {formatCount(e.gaps)} (chỉ lần nghỉ dưới 60 giây)
          </Descriptions.Item>
          <Descriptions.Item label="Nghỉ trung vị">{seconds(e.p50Ms)} giây</Descriptions.Item>
          <Descriptions.Item label="90% lần nghỉ không quá">{seconds(e.p90Ms)} giây</Descriptions.Item>
          <Descriptions.Item label="Ngưỡng">
            dưới {seconds(e.maxP90Ms)} giây, từ {formatCount(e.minGaps)} lần nghỉ
          </Descriptions.Item>
          <Descriptions.Item label="Trận tay gần nhất">{e.lastAt ? formatTime(e.lastAt) : '—'}</Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary">
          Người chơi thật thỉnh thoảng dừng lại (nhặt đồ, xem túi, đi chỗ khác) nên 10% lần nghỉ dài nhất thường trên 12
          giây. Vào trận liền tay đều đặn hàng nghìn lần là dấu hiệu bot.
        </Typography.Text>
      </Space>
    )
  if (a.rule === 'no_device')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label={`Trận tay trong ${e.hours} giờ`}>{formatCount(e.battles)}</Descriptions.Item>
          <Descriptions.Item label="Ngưỡng">{formatCount(e.minBattles)} trận</Descriptions.Item>
          <Descriptions.Item label="Báo cáo thiết bị gần nhất">
            {e.lastReportAt ? formatTime(e.lastReportAt) : 'chưa từng có'}
          </Descriptions.Item>
          <Descriptions.Item label="Trận tay gần nhất">{e.lastAt ? formatTime(e.lastAt) : '—'}</Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary">
          Game bản mới gửi báo cáo thiết bị mỗi lần vào game. Đánh tay rất nhiều mà không có báo cáo là bot gửi gói thẳng
          hay client đã sửa; cũng có thể là bản game cũ, xem thêm tab Lịch sử → Đăng nhập.
        </Typography.Text>
      </Space>
    )
  if (a.rule === 'move_reject')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label={`Bị chặn trong ${e.hours} giờ`}>{formatCount(e.count)} bước</Descriptions.Item>
          {e.suspect === undefined ? (
            <Descriptions.Item label="Do mạng lag">chưa tách (cảnh báo cũ)</Descriptions.Item>
          ) : (
            <>
              <Descriptions.Item label="Nghi tăng tốc, sai luật">
                {formatCount(e.suspect)} bước (ngưỡng {formatCount(e.min)})
              </Descriptions.Item>
              <Descriptions.Item label="Do mạng lag (không tính)">{formatCount(e.lag)} bước</Descriptions.Item>
              <Descriptions.Item label="Đồng hồ máy chạy nhanh">
                {e.clock ? `${formatCount(e.clock)} lần, nhanh nhất ${clockRate(e.clockPercent)}` : 'không thấy'} (ngưỡng{' '}
                {formatCount(e.minClock)} lần)
              </Descriptions.Item>
            </>
          )}
          <Descriptions.Item label="Quá tốc">{formatCount(e.speed)}</Descriptions.Item>
          <Descriptions.Item label="Sai luật đi (trên không, xuyên nền…)">{formatCount(e.physics)}</Descriptions.Item>
          <Descriptions.Item label="Nhảy quá lâu">{formatCount(e.jump)}</Descriptions.Item>
          <Descriptions.Item label="Ra ngoài bản đồ">{formatCount(e.outside)}</Descriptions.Item>
          <Descriptions.Item label="Bản đồ">{(e.maps ?? []).map((m) => `M${m}`).join(', ')}</Descriptions.Item>
          <Descriptions.Item label="Lần gần nhất">{e.lastAt ? formatTime(e.lastAt) : '—'}</Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary">
          Lag chỉ làm gói tới muộn, không làm nhân vật đi được xa hơn giờ thật, nên bước do lag được tách riêng và không tính vào
          ngưỡng. Đồng hồ máy chạy nhanh là dấu hiệu rõ của công cụ tăng tốc.
        </Typography.Text>
      </Space>
    )
  if (a.rule === 'device_tamper' || a.rule === 'device_rooted')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label="Thiết bị">{deviceLine(e.platform, e.model, e.appVersion)}</Descriptions.Item>
          {e.os && <Descriptions.Item label="Hệ điều hành">{e.os}</Descriptions.Item>}
          {e.deviceId && (
            <Descriptions.Item label="Mã máy (đã băm)">
              <Link to={`/history/logins?device=${e.deviceId}`}>
                <span className="num">{e.deviceId}</span>
              </Link>
            </Descriptions.Item>
          )}
          <Descriptions.Item label="Thấy">
            <DeviceFlags codes={e.flags ?? []} />
          </Descriptions.Item>
          <Descriptions.Item label="Đã kiểm, không thấy">
            {cleanFlags(e.flags ?? [], e.checked ?? [])
              .map(flagLabel)
              .join(', ') || '—'}
          </Descriptions.Item>
          <Descriptions.Item label="Bằng chứng">
            {(e.evidence ?? []).length ? (
              <Space orientation="vertical" size={2}>
                {(e.evidence ?? []).map((x) => (
                  <Typography.Text key={x} code>
                    {x}
                  </Typography.Text>
                ))}
              </Space>
            ) : (
              '—'
            )}
          </Descriptions.Item>
          <Descriptions.Item label="Báo lúc">{e.at ? formatTime(e.at) : '—'}</Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary">
          Client tự kiểm rồi báo (người sửa client có thể giấu hay giả). Chỉ báo cho quản trị viên, không tự khoá. Công cụ
          can thiệp thì người chơi thấy một lời nhắc chung mỗi phiên; máy root, jailbreak, giả lập thì không.
        </Typography.Text>
      </Space>
    )
  if (a.rule === 'nonstop')
    return (
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <Descriptions size="small" bordered column={1}>
          <Descriptions.Item label="Đánh tay liền">
            {e.hours} giờ, {formatCount(e.battles)} trận (ngưỡng {e.minHours} giờ)
          </Descriptions.Item>
          <Descriptions.Item label="Từ">{e.from ? formatTime(e.from) : '—'}</Descriptions.Item>
          <Descriptions.Item label="Tới">{e.to ? formatTime(e.to) : '—'}</Descriptions.Item>
          <Descriptions.Item label="Nghỉ tối đa giữa hai trận">{e.gapMinutes} phút</Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary">
          Không tính trận bật Tự động của game. Người thật cũng có thể chơi lâu: xem cùng các cảnh báo khác.
        </Typography.Text>
      </Space>
    )
  return (
    <Table
      size="small"
      rowKey="characterId"
      pagination={false}
      dataSource={e.partners ?? []}
      columns={[
        {
          title: 'Với',
          key: 'who',
          render: (_, p) => <Link to={`/players/${p.characterId}`}>{p.name || `#${p.characterId}`}</Link>,
        },
        { title: 'IP chung', dataIndex: 'ips', render: (v: string[]) => <span className="num">{v.join(', ')}</span> },
        { title: 'Chợ', key: 'm', align: 'right', render: (_, p) => `${p.market} lần · ${formatCount(p.marketXu)} Xu${p.marketKim ? ` · ${formatCount(p.marketKim)} Kim` : ''}` },
        { title: 'Thư', key: 'mail', align: 'right', render: (_, p) => `${p.mails} thư · ${formatCount(p.mailItems)} món` },
        { title: 'Gần nhất', dataIndex: 'lastAt', render: (v: number) => formatTime(v) },
      ]}
    />
  )
}

function Signed({ v }: { v: number }) {
  const color = v > 0 ? BRAND.success : v < 0 ? BRAND.error : BRAND.textMuted
  return (
    <span className="num" style={{ color }}>
      {v > 0 ? '+' : ''}
      {formatCount(v)}
    </span>
  )
}

/** Hộp xem: số liệu, trạng thái, ghi chú. */
function AlertModal({ a, onClose }: { a: AlertRow | null; onClose: () => void }) {
  const { message } = App.useApp()
  const qc = useQueryClient()
  const [note, setNote] = useState<string | null>(null)
  const save = useMutation({
    mutationFn: (body: { status?: AlertStatus; note?: string }) => AdminAlertsService.patch(a!.id, body),
    onSuccess: () => {
      message.success('Đã lưu')
      qc.invalidateQueries({ queryKey: ['alerts'] })
      setNote(null)
      onClose()
    },
    onError: (e) => message.error(errorMessage(e, 'Không lưu được')),
  })
  const text = note ?? a?.note ?? ''
  // Đổi trạng thái, ghi chú: Lệnh (Sửa) (xử lý cảnh báo là việc của người vận hành).
  const canEdit = useCan('commands.edit')
  return (
    <Modal
      open={!!a}
      title={a ? `${a.ruleName}: ${a.name || `#${a.characterId}`}` : ''}
      onCancel={() => {
        setNote(null)
        onClose()
      }}
      width={760}
      destroyOnHidden
      footer={
        a &&
        (!canEdit ? (
          <Typography.Text type="secondary">{needTip(false, 'commands.edit')} để đổi trạng thái, ghi chú.</Typography.Text>
        ) : (
          <Space wrap>
            <Button onClick={() => save.mutate({ note: text })} loading={save.isPending} icon={<EditOutlined />}>
              Lưu ghi chú
            </Button>
            {a.status !== 'ignored' && (
              <Button onClick={() => save.mutate({ status: 'ignored', note: text })} icon={<EyeInvisibleOutlined />}>
                Bỏ qua
              </Button>
            )}
            {a.status !== 'seen' && (
              <Button type="primary" onClick={() => save.mutate({ status: 'seen', note: text })} icon={<CheckOutlined />}>
                Đã xem
              </Button>
            )}
            {a.status !== 'new' && <Button onClick={() => save.mutate({ status: 'new', note: text })}>Về Mới</Button>}
          </Space>
        ))
      }
    >
      {a && (
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <Space wrap>
            <SeverityTag s={a.severity} name={a.severityName} />
            <Tag color={STATUS_COLOR[a.status]}>{a.statusName}</Tag>
            <Link to={`/players/${a.characterId}`}>Mở người chơi</Link>
            <Typography.Text type="secondary">
              Thấy lần đầu {formatTime(a.firstSeen)}, gần nhất {formatTime(a.lastSeen)}, {a.hits} lần quét
            </Typography.Text>
          </Space>
          <Evidence a={a} />
          {a.updatedBy && (
            <Typography.Text type="secondary">
              Sửa lần cuối: {a.updatedBy} lúc {formatTime(a.updatedAt)}
            </Typography.Text>
          )}
          <Input.TextArea
            value={text}
            onChange={(e) => setNote(e.target.value)}
            placeholder="Ghi chú (đã hỏi người chơi, đã khoá...)"
            maxLength={500}
            showCount
            autoSize={{ minRows: 2, maxRows: 5 }}
          />
        </Space>
      )}
    </Modal>
  )
}

/** Cảnh báo bất thường: server quét lịch sử định kỳ (docs/rules/admin.md#cảnh-báo-bất-thường). */
export function AlertsPage() {
  const canEdit = useCan('commands.edit')
  const { message } = App.useApp()
  const qc = useQueryClient()
  const [page, setPage] = useState(1)
  const [f, setF] = useState<AlertFilter>({ status: 'new' })
  const [open, setOpen] = useState<AlertRow | null>(null)
  const q = useQuery({
    queryKey: ['alerts', 'list', f, page],
    queryFn: () => AdminAlertsService.list(f, PAGE, (page - 1) * PAGE),
    placeholderData: keepPreviousData,
    refetchInterval: 60_000,
  })
  const scan = useMutation({
    mutationFn: AdminAlertsService.scan,
    onSuccess: (r) => {
      message.success(`Quét xong trong ${r.ms} ms: ${r.created} mới, ${r.updated} cập nhật`)
      qc.invalidateQueries({ queryKey: ['alerts'] })
    },
    onError: (e) => message.error(errorMessage(e, 'Không quét được')),
  })
  const seenAll = useMutation({
    mutationFn: () => AdminAlertsService.seenAll(f),
    onSuccess: (r) => {
      message.success(r.updated ? `Đã xem ${formatCount(r.updated)} cảnh báo` : 'Không còn cảnh báo mới nào')
      qc.invalidateQueries({ queryKey: ['alerts'] })
    },
    onError: (e) => message.error(errorMessage(e, 'Không lưu được')),
  })
  const quick = useMutation({
    mutationFn: ({ id, status }: { id: number; status: AlertStatus }) => AdminAlertsService.patch(id, { status }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['alerts'] }),
    onError: (e) => message.error(errorMessage(e, 'Không lưu được')),
  })
  const d = q.data
  const set = (patch: Partial<AlertFilter>) => {
    setF((x) => ({ ...x, ...patch }))
    setPage(1)
  }
  const cols: TableColumnsType<AlertRow> = [
    {
      title: 'Mức',
      dataIndex: 'severity',
      width: 110,
      render: (_, a) => <SeverityTag s={a.severity} name={a.severityName} />,
    },
    { title: 'Luật', dataIndex: 'ruleName', width: 190 },
    {
      title: 'Người chơi',
      key: 'who',
      width: 160,
      render: (_, a) => <Link to={`/players/${a.characterId}`}>{a.name || `#${a.characterId}`}</Link>,
    },
    { title: 'Số liệu', key: 'evidence', render: (_, a) => summary(a) },
    {
      title: 'Thấy',
      key: 'seen',
      width: 190,
      responsive: ['lg'],
      render: (_, a) => (
        <Tooltip title={`Lần đầu ${formatTime(a.firstSeen)}`}>
          <span className="num">
            {formatTime(a.lastSeen)}
            {a.hits > 1 && <Typography.Text type="secondary"> · {a.hits} lần</Typography.Text>}
          </span>
        </Tooltip>
      ),
    },
    {
      title: 'Trạng thái',
      key: 'status',
      width: 150,
      render: (_, a) => (
        <Space orientation="vertical" size={2}>
          <Tag color={STATUS_COLOR[a.status]}>{a.statusName}</Tag>
          {a.note && (
            <Typography.Text type="secondary" ellipsis style={{ maxWidth: 140 }}>
              {a.note}
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: '',
      key: 'act',
      width: 170,
      render: (_, a) => (
        <Space size={4}>
          <Button size="small" onClick={() => setOpen(a)}>
            Xem
          </Button>
          {a.status === 'new' && (
            <Guarded need="commands.edit">
              <Button size="small" icon={<CheckOutlined />} onClick={() => quick.mutate({ id: a.id, status: 'seen' })}>
                Đã xem
              </Button>
            </Guarded>
          )}
        </Space>
      ),
    },
  ]
  const last = d?.lastScan
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Card size="small">
        <Space orientation="vertical" size={8} style={{ width: '100%' }}>
          <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
            Server quét lịch sử {d ? `mỗi ${d.scanMinutes} phút` : 'định kỳ'}: lãi tiền, nhận tiền qua chợ, thư, EXP mỗi giờ so với
            người cùng cấp, may mắn quá mức, tài khoản cùng IP giao dịch với nhau, đi nước nhanh như máy, đi quá tốc, đánh tay liền nhiều giờ. Mỗi (luật, người chơi) một cảnh báo; quét lại
            thì cập nhật. Bỏ qua thì không báo lại trong khoảng của luật.
          </Typography.Paragraph>
          <Space wrap size={[4, 6]}>
            <Typography.Text type="secondary">Loại:</Typography.Text>
            <Tag.CheckableTag checked={!f.rules?.length} onChange={() => set({ rules: undefined })}>
              Tất cả loại
            </Tag.CheckableTag>
            {(d?.rules ?? []).map((r) => {
              const on = !!f.rules?.includes(r.code)
              const n = d?.ruleCounts?.find((c) => c.rule === r.code)?.count ?? 0
              return (
                <Tag.CheckableTag
                  key={r.code}
                  checked={on}
                  onChange={(v) => {
                    const cur = f.rules ?? []
                    const next = v ? [...cur, r.code] : cur.filter((x) => x !== r.code)
                    set({ rules: next.length ? next : undefined })
                  }}
                >
                  {r.name} <span className="num">({formatCount(n)})</span>
                </Tag.CheckableTag>
              )
            })}
          </Space>
          {d && !d.enabled && (
            <Alert type="warning" showIcon title="Quét định kỳ đang tắt ([alerts] enabled = false). Nút Quét ngay vẫn chạy." />
          )}
          <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
            <Space wrap>
              <Segmented
                value={f.status ?? ''}
                onChange={(v) => set({ status: (v || undefined) as AlertStatus | undefined })}
                options={[
                  {
                    value: 'new',
                    label: (
                      <Space size={6}>
                        Mới
                        <Badge count={d?.counts.new ?? 0} size="small" color={BRAND.error} />
                      </Space>
                    ),
                  },
                  { value: 'seen', label: `Đã xem (${formatCount(d?.counts.seen ?? 0)})` },
                  { value: 'ignored', label: `Bỏ qua (${formatCount(d?.counts.ignored ?? 0)})` },
                  { value: '', label: 'Tất cả' },
                ]}
              />
              <Select
                allowClear
                placeholder="Mọi mức"
                style={{ width: 140 }}
                value={f.severity}
                onChange={(v: AlertSeverity | undefined) => set({ severity: v })}
                options={(d?.severities ?? []).map((r) => ({ value: r.code, label: r.name }))}
              />
            </Space>
            <Space wrap>
              {last && (
                <Typography.Text type="secondary">
                  Quét lúc {formatTime(last.at)} ({last.ms} ms): {last.created} mới, {last.updated} cập nhật
                </Typography.Text>
              )}
              <Popconfirm
                title="Đã xem tất cả"
                description={
                  f.rules?.length || f.severity || f.characterId
                    ? 'Mọi cảnh báo Mới của loại, mức đang lọc thành Đã xem?'
                    : `Cả ${formatCount(d?.counts.new ?? 0)} cảnh báo Mới thành Đã xem?`
                }
                okText="Đã xem"
                cancelText="Thôi"
                onConfirm={() => seenAll.mutate()}
                disabled={!d?.counts.new || !canEdit}
              >
                <Button
                  icon={<CheckOutlined />}
                  loading={seenAll.isPending}
                  disabled={!d?.counts.new || !canEdit}
                  title={needTip(canEdit, 'commands.edit')}
                >
                  Đã xem tất cả
                </Button>
              </Popconfirm>
              <Link to="/alerts/rules">
                <Button icon={<SettingOutlined />}>Ngưỡng</Button>
              </Link>
              <Button icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching}>
                Tải lại
              </Button>
              <Guarded need="commands.edit">
                <Button type="primary" icon={<RadarChartOutlined />} onClick={() => scan.mutate()} loading={scan.isPending}>
                  Quét ngay
                </Button>
              </Guarded>
            </Space>
          </Space>
        </Space>
      </Card>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được cảnh báo')} />}
      <Card size="small">
        <Table
          rowKey="id"
          size="small"
          columns={cols}
          dataSource={d?.items}
          loading={q.isFetching}
          scroll={{ x: 1100 }}
          locale={{ emptyText: f.status === 'new' ? 'Không có cảnh báo mới' : 'Không có cảnh báo' }}
          onRow={(a) => ({ style: a.status === 'new' ? { background: tint(SEVERITY_COLOR[a.severity], 0.06) } : undefined })}
          pagination={{
            current: page,
            pageSize: PAGE,
            total: d?.total,
            showSizeChanger: false,
            onChange: setPage,
            showTotal: (t) => `${formatCount(t)} cảnh báo`,
          }}
        />
      </Card>
      <AlertModal a={open} onClose={() => setOpen(null)} />
    </Space>
  )
}
