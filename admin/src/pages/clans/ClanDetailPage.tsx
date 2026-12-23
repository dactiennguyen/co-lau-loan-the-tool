import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Alert, App, Button, Card, Descriptions, Input, InputNumber, Modal, Result, Select, Skeleton, Space, Table, Tabs, Tag, Typography, type TableColumnsType } from 'antd'
import { ArrowLeftOutlined, ClearOutlined, CrownOutlined, DeleteOutlined, EditOutlined, LogoutOutlined, ReloadOutlined, RollbackOutlined, SlidersOutlined, UndoOutlined } from '@ant-design/icons'
import { AdminClansService } from '@/services/adminClans.service'
import { Guarded } from '@/components/Guarded'
import { Money, OnlineTag, ToneTag } from '@/components/GameCells'
import { errorMessage } from '@/lib/apiError'
import { detailView } from '@/lib/queryState'
import { formatCount, formatTime } from '@/lib/format'
import type { ClanAdjust, ClanApplication, ClanChatLine, ClanDetail, ClanMember, ClanRefund, ClanTactic, ClanTacticSet } from '@/types/clans'
import { BRAND } from '@/theme'

/** Cáo thị dài nhất (game_core::clan::NOTICE_MAX), tên sứ quân dài nhất (luật tên lúc lập). */
const NOTICE_MAX = 150
const NAME_MAX = 14
/** Cấp sứ quân tối đa (game_core::clan::MAX_LEVEL), quân số ở một cấp (game_core::clan::capacity), lý do dài nhất. */
const MAX_LEVEL = 10
const capacity = (level: number) => 20 + 5 * (Math.max(1, level) - 1)
const NOTE_MAX = 200
const EMPTY_ADJUST: ClanAdjust = { prestige: 0, fund: 0, note: '' }

const ADMISSION = ['Tự duyệt', 'Xét duyệt', 'Đóng']

type Edit = { kind: 'notice' | 'rename'; value: string } | null
/** Đang đặt cấp một Binh pháp (`name`, `from`, `max` để hiện). */
type TacticEdit = ClanTacticSet & { name: string; from: number; max: number }

/**
 * Một sứ quân: thành viên, chức, Quân lương, Thanh thế, nhật ký, Binh pháp, Tiễu phỉ, kênh sứ quân; sửa cáo thị, đổi tên vi
 * phạm, mời thành viên ra, trao chức Chủ soái, chỉnh Thanh thế / quân lương / cấp, xoá lịch sử kênh, giải tán ngay, huỷ giải
 * tán đang chờ, trả lại lượt Tiễu phỉ / Phỉ tướng tuần này, đặt cấp Binh pháp.
 */
export function ClanDetailPage() {
  const { id } = useParams()
  const clanId = Number(id)
  const navigate = useNavigate()
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const [edit, setEdit] = useState<Edit>(null)
  const [adjusting, setAdjusting] = useState<ClanAdjust | null>(null)
  const [tactic, setTactic] = useState<TacticEdit | null>(null)
  const q = useQuery({ queryKey: ['admin-clan', clanId], queryFn: () => AdminClansService.get(clanId), enabled: Number.isFinite(clanId) })
  const done = (d: ClanDetail) => {
    queryClient.setQueryData(['admin-clan', clanId], d)
    void queryClient.invalidateQueries({ queryKey: ['admin-clans'] })
  }
  const notice = useMutation({ mutationFn: (text: string) => AdminClansService.notice(clanId, text), onSuccess: done })
  const rename = useMutation({ mutationFn: (name: string) => AdminClansService.rename(clanId, name), onSuccess: done })
  const disband = useMutation({ mutationFn: () => AdminClansService.disband(clanId) })
  const kick = useMutation({ mutationFn: (who: number) => AdminClansService.kick(clanId, who), onSuccess: done })
  const leader = useMutation({ mutationFn: (who: number) => AdminClansService.leader(clanId, who), onSuccess: done })
  const adjust = useMutation({ mutationFn: (body: ClanAdjust) => AdminClansService.adjust(clanId, body), onSuccess: done })
  const clearChat = useMutation({ mutationFn: () => AdminClansService.clearChat(clanId), onSuccess: done })
  const refund = useMutation({ mutationFn: (body: ClanRefund) => AdminClansService.refundRaid(clanId, body), onSuccess: done })
  const cancelDisband = useMutation({ mutationFn: () => AdminClansService.cancelDisband(clanId), onSuccess: done })
  const setLevel = useMutation({ mutationFn: (body: ClanTacticSet) => AdminClansService.setTactic(clanId, body), onSuccess: done })

  if (q.isLoading)
    return (
      <Card>
        <Skeleton active />
      </Card>
    )
  const c = q.data
  const view = detailView(c, q.error)
  if (view === 'missing' || !c)
    return (
      <Result
        status="404"
        title="Không mở được sứ quân"
        subTitle={errorMessage(q.error, 'Không có sứ quân này')}
        extra={<Button onClick={() => navigate('/clans')}>Về danh sách</Button>}
      />
    )

  async function save() {
    if (!edit) return
    try {
      if (edit.kind === 'notice') {
        await notice.mutateAsync(edit.value)
        message.success('Đã sửa cáo thị')
      } else {
        const d = await rename.mutateAsync(edit.value)
        message.success(`Đã đổi tên thành ${d.name}`)
      }
      setEdit(null)
    } catch (err) {
      message.error(errorMessage(err, edit.kind === 'notice' ? 'Sửa cáo thị thất bại' : 'Đổi tên thất bại'))
    }
  }

  function confirmDisband(d: ClanDetail) {
    modal.confirm({
      title: 'Giải tán sứ quân ngay?',
      content: `${d.name} (#${d.id}), ${d.members} thành viên, Quân lương ${formatCount(d.fund)} Xu. Giải tán ngay, không chờ 24 giờ; thành viên rời sứ quân và vào sứ quân khác được ngay; không hoàn tác được.`,
      okText: 'Giải tán',
      okButtonProps: { danger: true },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          const r = await disband.mutateAsync()
          message.success(`Đã giải tán ${r.name}`)
          void queryClient.invalidateQueries({ queryKey: ['admin-clans'] })
          navigate('/clans')
        } catch (err) {
          message.error(errorMessage(err, 'Giải tán thất bại'))
        }
      },
    })
  }

  function confirmMember(m: ClanMember, kind: 'kick' | 'leader') {
    const isKick = kind === 'kick'
    modal.confirm({
      title: isKick ? `Mời ${m.name} ra khỏi sứ quân?` : `Trao chức Chủ soái cho ${m.name}?`,
      content: isKick
        ? 'Người này rời sứ quân ngay và vào sứ quân khác được ngay (không chờ 24 giờ). Đang ở Doanh Trại hay ải Tiễu phỉ thì bị đưa ra ngoài. Nhật ký sứ quân ghi "Quản trị mời … ra khỏi sứ quân".'
        : `Không cần ở đủ 3 ngày. ${c?.leaderName || 'Chủ soái cũ'} về Quân sĩ. Nhật ký sứ quân ghi việc này.`,
      okText: isKick ? 'Mời ra' : 'Trao chức',
      okButtonProps: { danger: isKick },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await (isKick ? kick : leader).mutateAsync(m.id)
          message.success(isKick ? `Đã mời ${m.name} ra` : `${m.name} là Chủ soái`)
        } catch (err) {
          message.error(errorMessage(err, isKick ? 'Mời ra thất bại' : 'Trao chức thất bại'))
        }
      },
    })
  }

  async function saveAdjust() {
    if (!adjusting) return
    try {
      await adjust.mutateAsync(adjusting)
      message.success('Đã chỉnh sứ quân')
      setAdjusting(null)
    } catch (err) {
      message.error(errorMessage(err, 'Chỉnh thất bại'))
    }
  }

  function confirmClearChat() {
    modal.confirm({
      title: 'Xoá lịch sử kênh sứ quân?',
      content: 'Kênh sứ quân trên máy của thành viên đang online xoá ngay; người vào game sau thấy kênh rỗng. Không hoàn tác được.',
      okText: 'Xoá',
      okButtonProps: { danger: true },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await clearChat.mutateAsync()
          message.success('Đã xoá lịch sử kênh sứ quân')
        } catch (err) {
          message.error(errorMessage(err, 'Xoá thất bại'))
        }
      },
    })
  }

  function confirmRefund(kind: ClanRefund['kind']) {
    const bandits = kind === 'bandits'
    const what = bandits ? 'Tiễu phỉ' : 'Phỉ tướng'
    const started = bandits ? c?.raid.started : c?.raid.warlordStarted
    modal.confirm({
      title: `Trả lại 1 lượt ${what}?`,
      content: `Tuần này đã khởi binh ${started ?? 0} lượt ${what}; sau khi trả còn ${(started ?? 1) - 1}. Dùng khi lượt bị hỏng vì lỗi server. Lượt đang đánh (nếu có) vẫn đánh tiếp. Nhật ký sứ quân ghi "Quản trị trả lại một lượt ${what} tuần này".`,
      okText: 'Trả lại lượt',
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await refund.mutateAsync({ kind, note: '' })
          message.success(`Đã trả lại 1 lượt ${what}`)
        } catch (err) {
          message.error(errorMessage(err, 'Trả lượt thất bại'))
        }
      },
    })
  }

  function confirmCancelDisband(d: ClanDetail) {
    modal.confirm({
      title: 'Huỷ giải tán sứ quân?',
      content: `${d.name} đang chờ giải tán lúc ${formatTime(d.disbandAt)}. Huỷ thì sứ quân ở lại như Chủ soái bấm huỷ; nhật ký sứ quân ghi "Quản trị huỷ giải tán sứ quân".`,
      okText: 'Huỷ giải tán',
      cancelText: 'Đóng',
      onOk: async () => {
        try {
          await cancelDisband.mutateAsync()
          message.success('Đã huỷ giải tán')
        } catch (err) {
          message.error(errorMessage(err, 'Huỷ giải tán thất bại'))
        }
      },
    })
  }

  async function saveTactic() {
    if (!tactic) return
    try {
      await setLevel.mutateAsync({ tactic: tactic.tactic, level: tactic.level, note: tactic.note })
      message.success(`Đã đặt ${tactic.name} cấp ${tactic.level}`)
      setTactic(null)
    } catch (err) {
      message.error(errorMessage(err, 'Đặt Binh pháp thất bại'))
    }
  }

  const memberCols: TableColumnsType<ClanMember> = [
    { title: 'Nhân vật', dataIndex: 'name', render: (v: string, m) => <Link to={`/players/${m.id}`}>{v}</Link> },
    { title: 'Cấp', dataIndex: 'level', width: 70, align: 'right', render: (v: number) => <span className="num">{v}</span> },
    { title: 'Chức', dataIndex: 'roleName', render: (v: string, m) => (m.role === 4 ? <Tag color="gold">{v}</Tag> : m.role > 0 ? <Tag color="blue">{v}</Tag> : v) },
    { title: 'Quân công tuần', dataIndex: 'meritWeek', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Quân công tổng', dataIndex: 'meritTotal', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Trận thắng tuần', dataIndex: 'winsWeek', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Năng động tuần', dataIndex: 'activityWeek', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Quân công còn', dataIndex: 'meritLeft', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Phá hết Tiễu phỉ', dataIndex: 'raidWeek', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    { title: 'Vào lúc', dataIndex: 'joinedAt', render: (v: number) => formatTime(v) },
    { title: '', key: 'on', width: 110, render: (_, m) => <OnlineTag online={m.online} /> },
    {
      title: '',
      key: 'act',
      render: (_, m) =>
        m.role === 4 ? null : (
          <Guarded need="commands.edit">
            <Space size={4}>
              <Button size="small" icon={<CrownOutlined />} onClick={() => confirmMember(m, 'leader')}>
                Trao Chủ soái
              </Button>
              <Button size="small" danger icon={<LogoutOutlined />} onClick={() => confirmMember(m, 'kick')}>
                Mời ra
              </Button>
            </Space>
          </Guarded>
        ),
    },
  ]
  const tacticCols: TableColumnsType<ClanTactic> = [
    { title: 'Binh pháp', dataIndex: 'name' },
    { title: 'Cấp', key: 'lv', width: 90, align: 'right', render: (_, t) => <span className="num">{`${t.level} / ${t.max}`}</span> },
    { title: 'Hiệu ứng', dataIndex: 'effect', render: (v: string) => v || <Typography.Text type="secondary">Chưa nghiên cứu</Typography.Text> },
    {
      title: '',
      key: 'act',
      width: 110,
      render: (_, t) => (
        <Guarded need="commands.edit">
          <Button size="small" icon={<SlidersOutlined />} onClick={() => setTactic({ tactic: t.id, level: t.level, note: '', name: t.name, from: t.level, max: t.max })}>
            Đặt cấp
          </Button>
        </Guarded>
      ),
    },
  ]
  const chatCols: TableColumnsType<ClanChatLine> = [
    { title: 'Lúc', dataIndex: 'at', width: 170, render: (v: number) => <span className="num">{formatTime(v)}</span> },
    { title: 'Người nói', key: 'who', width: 160, render: (_, l) => (l.from ? <Link to={`/players/${l.from}`}>{l.name}</Link> : <Tag>Hệ thống</Tag>) },
    { title: 'Lời', dataIndex: 'text' },
  ]
  const raid = c.raid
  const run = raid.current
  const warlordRun = run?.kind === 1
  const appCols: TableColumnsType<ClanApplication> = [
    { title: 'Nhân vật', dataIndex: 'name', render: (v: string, a) => <Link to={`/players/${a.id}`}>{v}</Link> },
    { title: 'Cấp', dataIndex: 'level', width: 70, align: 'right', render: (v: number) => <span className="num">{v}</span> },
    { title: 'Xin lúc', dataIndex: 'at', render: (v: number) => formatTime(v) },
  ]
  const saving = notice.isPending || rename.isPending
  const newLevel = adjusting?.level ?? c.level

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      {view === 'stale' && (
        <Alert
          type="error"
          showIcon
          title="Làm mới thất bại, đang hiện dữ liệu cũ"
          description={errorMessage(q.error, 'Không tải lại được sứ quân')}
        />
      )}
      <Card
        extra={
          <Space wrap>
            <Button icon={<ReloadOutlined />} loading={q.isFetching} onClick={() => void q.refetch()}>
              Làm mới
            </Button>
            <Guarded need="commands.edit">
              <Button icon={<EditOutlined />} onClick={() => setEdit({ kind: 'notice', value: c.notice })}>
                Sửa cáo thị
              </Button>
            </Guarded>
            <Guarded need="commands.edit">
              <Button icon={<EditOutlined />} onClick={() => setEdit({ kind: 'rename', value: c.name })}>
                Đổi tên
              </Button>
            </Guarded>
            <Guarded need="commands.edit">
              <Button icon={<SlidersOutlined />} onClick={() => setAdjusting({ ...EMPTY_ADJUST })}>
                Chỉnh Thanh thế, quân lương, cấp
              </Button>
            </Guarded>
            {c.disbandAt > 0 && (
              <Guarded need="commands.edit">
                <Button icon={<UndoOutlined />} onClick={() => confirmCancelDisband(c)}>
                  Huỷ giải tán
                </Button>
              </Guarded>
            )}
            <Guarded need="commands.edit">
              <Button danger icon={<DeleteOutlined />} onClick={() => confirmDisband(c)}>
                Giải tán ngay
              </Button>
            </Guarded>
          </Space>
        }
        title={
          <Space orientation="vertical" size={4} style={{ padding: '8px 0' }}>
            <Button type="link" icon={<ArrowLeftOutlined />} style={{ padding: 0 }} onClick={() => navigate('/clans')}>
              Sứ quân
            </Button>
            <Space wrap>
              <Typography.Title level={3} style={{ margin: 0 }}>
                {c.name}
              </Typography.Title>
              <ToneTag tone={BRAND.primary}>Cấp {c.level}</ToneTag>
              {c.rank > 0 && <Tag color="gold">Hạng {c.rank} BXH</Tag>}
              {c.disbandAt > 0 && <Tag color="red">Giải tán lúc {formatTime(c.disbandAt)}</Tag>}
            </Space>
          </Space>
        }
      >
        <Descriptions size="small" column={{ xs: 1, sm: 2, lg: 3 }}>
          <Descriptions.Item label="Mã">#{c.id}</Descriptions.Item>
          <Descriptions.Item label="Chủ soái">{c.leaderId ? <Link to={`/players/${c.leaderId}`}>{c.leaderName}</Link> : '—'}</Descriptions.Item>
          <Descriptions.Item label="Quân số">{`${c.members} / ${c.capacity}`}</Descriptions.Item>
          <Descriptions.Item label="Thanh thế">
            <span className="num">{c.prestigeNext ? `${formatCount(c.prestige)} / ${formatCount(c.prestigeNext)}` : formatCount(c.prestige)}</span>
          </Descriptions.Item>
          <Descriptions.Item label="Quân lương">
            <Money kind="xu" value={c.fund} />
          </Descriptions.Item>
          <Descriptions.Item label="Lên cấp kế tốn">{c.upgradeCost ? <Money kind="xu" value={c.upgradeCost} /> : 'Cấp tối đa'}</Descriptions.Item>
          <Descriptions.Item label="Duy trì mỗi tuần">
            <Money kind="xu" value={c.upkeep} />
            {c.unpaidWeeks > 0 && <Tag color="red" style={{ marginLeft: 8 }}>{`Nợ ${c.unpaidWeeks} tuần`}</Tag>}
          </Descriptions.Item>
          <Descriptions.Item label="Nhận người">{`${ADMISSION[c.admission] ?? c.admission}, từ cấp ${c.minLevel}`}</Descriptions.Item>
          <Descriptions.Item label="Lập lúc">{formatTime(c.createdAt)}</Descriptions.Item>
          <Descriptions.Item label="Mục tiêu 1 (trận thắng)">
            <span className="num">{formatCount(c.winsWeek)}</span> {c.goalDone && <Tag color="green">Đã thưởng</Tag>}
          </Descriptions.Item>
          <Descriptions.Item label="Mục tiêu 2 (Điểm năng động)">
            <span className="num">{formatCount(c.activityWeek)}</span> {c.activityDone && <Tag color="green">Đã thưởng</Tag>}
          </Descriptions.Item>
          <Descriptions.Item label="Cáo thị" span={3}>
            {c.notice ? <Typography.Text style={{ whiteSpace: 'pre-wrap' }}>{c.notice}</Typography.Text> : <Typography.Text type="secondary">Chưa có</Typography.Text>}
          </Descriptions.Item>
        </Descriptions>
      </Card>
      <Card>
        <Tabs
          items={[
            {
              key: 'members',
              label: `Thành viên (${c.roster.length})`,
              children: <Table rowKey="id" size="small" columns={memberCols} dataSource={c.roster} pagination={false} scroll={{ x: 'max-content' }} />,
            },
            {
              key: 'pending',
              label: `Đơn xin (${c.pending.length})`,
              children: (
                <Table rowKey="id" size="small" columns={appCols} dataSource={c.pending} pagination={false} locale={{ emptyText: 'Không có đơn nào' }} />
              ),
            },
            {
              key: 'tactics',
              label: 'Binh pháp',
              children: (
                <Space orientation="vertical" size={8} style={{ width: '100%' }}>
                  {c.unpaidWeeks > 0 && <Alert type="warning" showIcon title="Sứ quân đang thiếu lương: Binh pháp không có tác dụng tới khi trả đủ duy trì." />}
                  <Table rowKey="id" size="small" columns={tacticCols} dataSource={c.tactics} pagination={false} locale={{ emptyText: 'Dữ liệu chưa có Binh pháp' }} />
                </Space>
              ),
            },
            {
              key: 'raid',
              label: run ? (warlordRun ? 'Tiễu phỉ, Phỉ tướng (đang đánh Phỉ tướng)' : 'Tiễu phỉ, Phỉ tướng (đang đánh Tiễu phỉ)') : 'Tiễu phỉ, Phỉ tướng',
              children: (
                <Space orientation="vertical" size={8} style={{ width: '100%' }}>
                <Guarded need="commands.edit">
                  <Space wrap>
                    <Button size="small" icon={<RollbackOutlined />} disabled={raid.started === 0} onClick={() => confirmRefund('bandits')}>
                      Trả lại 1 lượt Tiễu phỉ
                    </Button>
                    <Button size="small" icon={<RollbackOutlined />} disabled={raid.warlordStarted === 0} onClick={() => confirmRefund('warlord')}>
                      Trả lại 1 lượt Phỉ tướng
                    </Button>
                  </Space>
                </Guarded>
                <Descriptions size="small" column={{ xs: 1, sm: 2, lg: 3 }}>
                  <Descriptions.Item label="Lượt tuần này">
                    <span className="num">{`Đã khởi binh ${raid.started}, còn ${raid.left} / ${raid.total}`}</span>
                  </Descriptions.Item>
                  <Descriptions.Item label="Lượt phá hết">
                    <span className="num">{formatCount(raid.cleared)}</span>
                  </Descriptions.Item>
                  <Descriptions.Item label="Phỉ tướng tuần này">
                    <span className="num">
                      {raid.warlordTotal > 0 ? `Đã khởi binh ${raid.warlordStarted}, còn ${raid.warlordLeft} / ${raid.warlordTotal}` : 'Sứ quân chưa đủ cấp'}
                    </span>
                  </Descriptions.Item>
                  <Descriptions.Item label="Thư thưởng chờ gửi">
                    {raid.unpaid > 0 ? <Tag color="orange">{raid.unpaid}</Tag> : <span className="num">0</span>}
                  </Descriptions.Item>
                  {run ? (
                    <>
                      <Descriptions.Item label="Đang đánh">
                        {warlordRun ? 'Phỉ tướng' : run.stage > run.stages ? 'Sào huyệt (Thủ lĩnh phỉ)' : `Ải ${run.stage} / ${run.stages}`}
                      </Descriptions.Item>
                      <Descriptions.Item label={warlordRun ? 'Khí lực còn' : 'Quái còn'}>
                        <span className="num">{`${run.left} / ${run.total}`}</span>
                      </Descriptions.Item>
                      <Descriptions.Item label="Người đã đánh">
                        <span className="num">{run.fighters}</span>
                      </Descriptions.Item>
                      <Descriptions.Item label="Khởi binh">{`${run.starter}, ${formatTime(run.startedAt)}`}</Descriptions.Item>
                      <Descriptions.Item label="Hết giờ">{formatTime(run.endsAt)}</Descriptions.Item>
                    </>
                  ) : (
                    <Descriptions.Item label="Đang đánh">Không có lượt nào</Descriptions.Item>
                  )}
                </Descriptions>
                </Space>
              ),
            },
            {
              key: 'chat',
              label: `Kênh sứ quân (${c.chat.length})`,
              children: (
                <Space orientation="vertical" size={8} style={{ width: '100%' }}>
                  <Space wrap>
                    <Typography.Text type="secondary">Các dòng server giữ để gửi lúc vào game (tối đa 30, cũ trước).</Typography.Text>
                    <Guarded need="commands.edit">
                      <Button size="small" danger icon={<ClearOutlined />} disabled={!c.chat.length} onClick={confirmClearChat}>
                        Xoá lịch sử
                      </Button>
                    </Guarded>
                  </Space>
                  <Table rowKey={(_, i) => String(i)} size="small" columns={chatCols} dataSource={c.chat} pagination={false} locale={{ emptyText: 'Kênh trống' }} />
                </Space>
              ),
            },
            {
              key: 'logs',
              label: 'Nhật ký',
              children: (
                <Table
                  rowKey={(_, i) => String(i)}
                  size="small"
                  dataSource={c.logs}
                  pagination={{ pageSize: 50, size: 'small', showSizeChanger: false }}
                  locale={{ emptyText: 'Nhật ký trống' }}
                  columns={[
                    { title: 'Lúc', dataIndex: 'at', width: 170, render: (v: number) => <span className="num">{formatTime(v)}</span> },
                    { title: 'Việc', dataIndex: 'text' },
                  ]}
                />
              ),
            },
          ]}
        />
      </Card>
      <Modal
        open={adjusting != null}
        title="Chỉnh Thanh thế, quân lương, cấp"
        okText="Lưu"
        cancelText="Huỷ"
        confirmLoading={adjust.isPending}
        onOk={() => void saveAdjust()}
        onCancel={() => setAdjusting(null)}
        destroyOnHidden
      >
        {adjusting && (
          <Space orientation="vertical" size={12} style={{ width: '100%' }}>
            <Space wrap align="center">
              <Typography.Text style={{ width: 150, display: 'inline-block' }}>Cộng Thanh thế</Typography.Text>
              <InputNumber value={adjusting.prestige} precision={0} style={{ width: 180 }} onChange={(v) => setAdjusting({ ...adjusting, prestige: Number(v ?? 0) })} />
              <Typography.Text type="secondary" className="num">{`${formatCount(c.prestige)} → ${formatCount(c.prestige + adjusting.prestige)}`}</Typography.Text>
            </Space>
            <Space wrap align="center">
              <Typography.Text style={{ width: 150, display: 'inline-block' }}>Cộng quân lương (Xu)</Typography.Text>
              <InputNumber value={adjusting.fund} precision={0} style={{ width: 180 }} onChange={(v) => setAdjusting({ ...adjusting, fund: Number(v ?? 0) })} />
              <Typography.Text type="secondary" className="num">{`${formatCount(c.fund)} → ${formatCount(c.fund + adjusting.fund)}`}</Typography.Text>
            </Space>
            <Space wrap align="center">
              <Typography.Text style={{ width: 150, display: 'inline-block' }}>Cấp</Typography.Text>
              <Select
                style={{ width: 180 }}
                value={newLevel}
                onChange={(v: number) => setAdjusting({ ...adjusting, level: v === c.level ? undefined : v })}
                options={Array.from({ length: MAX_LEVEL }, (_, i) => i + 1).map((lv) => ({
                  value: lv,
                  label: `Cấp ${lv} (${capacity(lv)} người)`,
                  disabled: capacity(lv) < c.members,
                }))}
              />
            </Space>
            <Input.TextArea
              placeholder="Lý do (ghi vào lịch sử thao tác)"
              value={adjusting.note}
              maxLength={NOTE_MAX}
              showCount
              autoSize={{ minRows: 2, maxRows: 4 }}
              onChange={(e) => setAdjusting({ ...adjusting, note: e.target.value })}
            />
            {(c.prestige + adjusting.prestige < 0 || c.fund + adjusting.fund < 0) && <Alert type="error" showIcon title="Thanh thế, quân lương không được âm" />}
            <Alert
              type="info"
              showIcon
              title="Số âm là trừ. Đổi cấp không trừ tiền nâng cấp, không đổi Binh pháp đã nghiên cứu; quân số tối đa và duy trì mỗi tuần theo cấp mới. Nhật ký sứ quân ghi việc chỉnh."
            />
          </Space>
        )}
      </Modal>
      <Modal
        open={tactic != null}
        title={tactic ? `Đặt cấp ${tactic.name}` : ''}
        okText="Lưu"
        cancelText="Huỷ"
        okButtonProps={{ disabled: !tactic || tactic.level === tactic.from }}
        confirmLoading={setLevel.isPending}
        onOk={() => void saveTactic()}
        onCancel={() => setTactic(null)}
        destroyOnHidden
      >
        {tactic && (
          <Space orientation="vertical" size={12} style={{ width: '100%' }}>
            <Space wrap align="center">
              <Typography.Text style={{ width: 150, display: 'inline-block' }}>Cấp</Typography.Text>
              <Select
                style={{ width: 180 }}
                value={tactic.level}
                onChange={(v: number) => setTactic({ ...tactic, level: v })}
                options={Array.from({ length: tactic.max + 1 }, (_, lv) => ({ value: lv, label: lv === 0 ? 'Bỏ (cấp 0)' : `Cấp ${lv}` }))}
              />
              <Typography.Text type="secondary" className="num">{`${tactic.from} → ${tactic.level}`}</Typography.Text>
            </Space>
            <Input.TextArea
              placeholder="Lý do (ghi vào lịch sử thao tác)"
              value={tactic.note}
              maxLength={NOTE_MAX}
              showCount
              autoSize={{ minRows: 2, maxRows: 4 }}
              onChange={(e) => setTactic({ ...tactic, note: e.target.value })}
            />
            <Alert
              type="info"
              showIcon
              title="Không trừ hay trả quân lương, không cần cấp sứ quân. Có tác dụng ngay với mọi thành viên (Luyện binh, Lương thảo… từ trận, lần nhặt sau; Uy danh đổi thẻ trên đầu). Nhật ký sứ quân ghi cấp cũ và mới."
            />
          </Space>
        )}
      </Modal>
      <Modal
        open={edit != null}
        title={edit?.kind === 'rename' ? 'Đổi tên sứ quân' : 'Sửa cáo thị'}
        okText="Lưu"
        cancelText="Huỷ"
        confirmLoading={saving}
        onOk={() => void save()}
        onCancel={() => setEdit(null)}
        destroyOnHidden
      >
        <Space orientation="vertical" size={8} style={{ width: '100%' }}>
          {edit?.kind === 'rename' ? (
            <>
              <Input value={edit.value} maxLength={NAME_MAX} showCount onChange={(e) => setEdit({ kind: 'rename', value: e.target.value })} />
              <Alert
                type="info"
                showIcon
                title="Luật tên như lúc lập (4–14 chữ hay số, một dấu cách giữa hai từ), không trùng sứ quân khác. Thẻ trên đầu mọi thành viên đổi theo, nhật ký sứ quân ghi tên cũ và mới."
              />
            </>
          ) : (
            <>
              <Input.TextArea
                value={edit?.value ?? ''}
                maxLength={NOTICE_MAX}
                showCount
                autoSize={{ minRows: 3, maxRows: 6 }}
                onChange={(e) => setEdit({ kind: 'notice', value: e.target.value })}
              />
              <Typography.Text type="secondary">Để trống là xoá cáo thị. Nhật ký sứ quân ghi "Quản trị sửa cáo thị", kênh sứ quân báo có cáo thị mới.</Typography.Text>
            </>
          )}
        </Space>
      </Modal>
    </Space>
  )
}
