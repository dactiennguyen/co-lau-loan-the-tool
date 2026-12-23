import { useEffect, useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Col, Descriptions, Empty, Progress, Row, Space, Statistic, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { AdminClanWarService } from '@/services/adminClanWar.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import type { WarBoardRow, WarLiveZone, WarMail, WarPhase, WarWeek } from '@/types/clanWar'

/** Trực tiếp tải lại mỗi bấy nhiêu ms. */
const LIVE_REFRESH_MS = 5_000

const PHASE: Record<WarPhase, { label: string; color: string }> = {
  0: { label: 'Chưa tới giờ', color: 'default' },
  1: { label: 'Mở cửa', color: 'blue' },
  2: { label: 'Săn Đại Thú Vương', color: 'gold' },
  3: { label: 'Tàn Sát', color: 'red' },
  4: { label: 'Đã kết thúc', color: 'default' },
}

const BOARD = ['Sát Thương Boss', 'Chiến PK'] as const

function BoardTable({ rows, unit }: { rows: WarBoardRow[]; unit: string }) {
  const columns: TableColumnsType<WarBoardRow> = [
    { title: 'Hạng', dataIndex: 'rank', width: 64 },
    { title: 'Sứ quân', key: 'name', render: (_, r) => <span>{r.name} <Typography.Text type="secondary">#{r.clan}</Typography.Text></span> },
    { title: unit, key: 'value', align: 'right', render: (_, r) => <span className="num">{formatCount(r.value)}</span> },
    { title: 'Đạt lúc', key: 'at', width: 170, render: (_, r) => <span className="num">{formatTime(r.at)}</span> },
  ]
  return <Table<WarBoardRow> rowKey="clan" size="small" pagination={false} dataSource={rows} columns={columns} locale={{ emptyText: 'Chưa sứ quân nào có hạng' }} />
}

function ZoneTable({ zones }: { zones: WarLiveZone[] }) {
  const columns: TableColumnsType<WarLiveZone> = [
    { title: 'Khu', dataIndex: 'zone', width: 64 },
    { title: 'Người', dataIndex: 'people', width: 80 },
    {
      title: 'Sứ quân trong khu',
      key: 'clans',
      render: (_, z) => (
        <Space wrap size={[4, 4]}>
          {z.clans.map((c) => (
            <Tag key={c.clan}>
              {c.name} · {c.people}
            </Tag>
          ))}
        </Space>
      ),
    },
    {
      title: 'Đại Thú Vương',
      key: 'boss',
      width: 260,
      render: (_, z) =>
        z.bossHp == null ? (
          <Typography.Text type="secondary">không có</Typography.Text>
        ) : (
          <Space orientation="vertical" size={0} style={{ width: '100%' }}>
            <Progress percent={z.bossMaxHp > 0 ? Math.round((z.bossHp / z.bossMaxHp) * 1000) / 10 : 0} size="small" status={z.bossHp > 0 ? 'active' : 'exception'} />
            <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
              {formatCount(z.bossHp)} / {formatCount(z.bossMaxHp)}
            </Typography.Text>
          </Space>
        ),
    },
  ]
  return <Table<WarLiveZone> rowKey="zone" size="small" pagination={false} dataSource={zones} columns={columns} locale={{ emptyText: 'Chưa ai ở chiến trường' }} />
}

function Mails({ week, sending }: { week: number; sending: boolean }) {
  // Tuần còn đang gửi thư: tải lại để danh sách đủ dần.
  const q = useQuery({ queryKey: ['admin-clan-war-mails', week], queryFn: () => AdminClanWarService.mails(week), refetchInterval: sending ? LIVE_REFRESH_MS : false })
  if (q.error) return <Alert type="error" showIcon title={errorMessage(q.error, 'Không tải được thư quà')} />
  const columns: TableColumnsType<WarMail> = [
    { title: 'Bảng', key: 'board', render: (_, m) => BOARD[m.board] },
    { title: 'Hạng', dataIndex: 'rank', width: 64 },
    { title: 'Sứ quân', dataIndex: 'clanName' },
    { title: 'Nhân vật', key: 'name', render: (_, m) => <span>{m.name} <Typography.Text type="secondary">#{m.characterId}</Typography.Text></span> },
    { title: 'Gửi lúc', key: 'at', render: (_, m) => <span className="num">{formatTime(m.sentAt)}</span> },
  ]
  return (
    <Table<WarMail>
      rowKey={(m) => `${m.board}-${m.characterId}`}
      size="small"
      loading={q.isLoading}
      pagination={{ pageSize: 20, hideOnSinglePage: true }}
      dataSource={q.data ?? []}
      columns={columns}
      locale={{ emptyText: 'Không có thư quà (chưa đặt quà cho hạng này hay không ai đủ điều kiện)' }}
    />
  )
}

/**
 * Tranh Bá Sứ Quân: buổi đang chạy (`GET /clan-war/live`, tự tải lại) và kết quả các tuần đã chốt (`GET /clan-war/weeks`),
 * mở một tuần xem thư quà đã gửi (`GET /clan-war/weeks/{week}/mails`). Lịch, điểm, quà ở tab cấu hình bên cạnh.
 */
export function ClanWarLivePage() {
  const live = useQuery({ queryKey: ['admin-clan-war-live'], queryFn: AdminClanWarService.live, refetchInterval: LIVE_REFRESH_MS })
  // Tuần còn thư đang gửi thì tải lại tới khi gửi xong; đổi giai đoạn hay sổ của buổi vừa đóng (server chốt sau giờ kết thúc
  // vài giây, chờ trận Tàn Sát đang đánh) thì tải lại ngay để tuần mới hiện ra.
  const weeks = useQuery({
    queryKey: ['admin-clan-war-weeks'],
    queryFn: () => AdminClanWarService.weeks(20),
    refetchInterval: (q) => (q.state.data?.some((w) => !w.mailed) ? LIVE_REFRESH_MS : false),
  })
  const [open, setOpen] = useState<number[]>([])
  const l = live.data
  // Dấu của buổi: giai đoạn và tuần của sổ đang giữ (`null` sau khi chốt).
  const mark = l ? `${l.phase}:${l.bookWeek ?? ''}` : undefined
  const lastMark = useRef(mark)
  const refetchWeeks = weeks.refetch
  useEffect(() => {
    const before = lastMark.current
    lastMark.current = mark
    if (before !== undefined && mark !== undefined && before !== mark) void refetchWeeks()
  }, [mark, refetchWeeks])
  const weekColumns: TableColumnsType<WarWeek> = [
    { title: 'Tuần', dataIndex: 'week', width: 80 },
    { title: 'Chốt lúc', key: 'at', width: 170, render: (_, w) => <span className="num">{formatTime(w.settledAt)}</span> },
    { title: 'Nhất Sát Thương Boss', key: 'boss', render: (_, w) => w.boss[0]?.name ?? '—' },
    { title: 'Nhất Chiến PK', key: 'pk', render: (_, w) => w.pk[0]?.name ?? '—' },
    { title: 'Thư quà', key: 'mailed', width: 150, render: (_, w) => (!w.mailed ? <Tag color="orange">đang gửi ({w.mails})</Tag> : w.mails > 0 ? <Tag color="green">đã gửi {w.mails} thư</Tag> : <Tooltip title="Tuần này chưa đặt quà cho hạng nào, hoặc không thành viên nào đủ điều kiện nhận"><Tag>không có thư nào</Tag></Tooltip>) },
  ]
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      {live.error && <Alert type="error" showIcon title={errorMessage(live.error, 'Không tải được buổi đang chạy')} />}
      {l && (
        <Card
          size="small"
          title={
            <Space>
              <span>Buổi tuần {l.week}</span>
              <Tag color={PHASE[l.phase].color}>{PHASE[l.phase].label}</Tag>
              {!l.enabled && <Tag>đang tắt</Tag>}
            </Space>
          }
          extra={<Button size="small" icon={<ReloadOutlined />} loading={live.isFetching} onClick={() => void live.refetch()} aria-label="Tải lại" />}
        >
          <Row gutter={[16, 16]}>
            <Col xs={12} md={6}>
              <Statistic title="Người ở chiến trường" value={l.people} />
            </Col>
            <Col xs={12} md={6}>
              <Statistic title="Trận Tàn Sát đang đánh" value={l.duels} />
            </Col>
            <Col xs={24} md={12}>
              <Descriptions size="small" column={1}>
                <Descriptions.Item label="Mở cửa">{formatTime(l.openAt)}</Descriptions.Item>
                <Descriptions.Item label="Săn boss">
                  {formatTime(l.startAt)} → {formatTime(l.switchAt)}
                </Descriptions.Item>
                <Descriptions.Item label="Tàn Sát">
                  {formatTime(l.switchAt)} → {formatTime(l.endAt)}
                </Descriptions.Item>
              </Descriptions>
            </Col>
          </Row>
          <div style={{ marginTop: 12 }}>
            <ZoneTable zones={l.zones} />
          </div>
          <Row gutter={[16, 16]} style={{ marginTop: 12 }}>
            <Col xs={24} xl={12}>
              <Typography.Text strong>Sát Thương Boss</Typography.Text>
              <BoardTable rows={l.boss} unit="Sát thương" />
            </Col>
            <Col xs={24} xl={12}>
              <Typography.Text strong>Chiến PK</Typography.Text>
              <BoardTable rows={l.pk} unit="Điểm" />
            </Col>
          </Row>
        </Card>
      )}
      <Card size="small" title="Kết quả các tuần">
        {weeks.error && <Alert type="error" showIcon title={errorMessage(weeks.error, 'Không tải được kết quả các tuần')} />}
        {weeks.data && weeks.data.length === 0 ? (
          <Empty description="Chưa có tuần nào chốt" />
        ) : (
          <Table<WarWeek>
            rowKey="week"
            size="small"
            loading={weeks.isLoading}
            pagination={false}
            dataSource={weeks.data ?? []}
            columns={weekColumns}
            expandable={{
              expandedRowKeys: open,
              onExpandedRowsChange: (keys) => setOpen(keys as number[]),
              expandedRowRender: (w) => (
                <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                  <Row gutter={[16, 16]}>
                    <Col xs={24} xl={12}>
                      <Typography.Text strong>Sát Thương Boss</Typography.Text>
                      <BoardTable rows={w.boss} unit="Sát thương" />
                    </Col>
                    <Col xs={24} xl={12}>
                      <Typography.Text strong>Chiến PK</Typography.Text>
                      <BoardTable rows={w.pk} unit="Điểm" />
                    </Col>
                  </Row>
                  <Typography.Text strong>Thư quà đã gửi</Typography.Text>
                  <Mails week={w.week} sending={!w.mailed} />
                </Space>
              ),
            }}
          />
        )}
      </Card>
    </Space>
  )
}
