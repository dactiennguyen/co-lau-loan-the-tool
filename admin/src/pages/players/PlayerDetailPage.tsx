import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import {
  Alert,
  App,
  Button,
  Card,
  Col,
  Descriptions,
  Progress,
  Result,
  Row,
  Skeleton,
  Space,
  Table,
  Tabs,
  Tag,
  Typography,
  type TableColumnsType,
} from 'antd'
import { ArrowLeftOutlined, CopyOutlined, CrownFilled, DeleteOutlined, EditOutlined, HeartFilled, KeyOutlined, LockOutlined, LogoutOutlined, MailFilled, MoneyCollectFilled, PlusOutlined, StarFilled, ThunderboltOutlined, UnlockOutlined } from '@ant-design/icons'
import { useKickPlayer, usePlayerDetail, useRemovePinLock, useResetTrial, useSetClone, useUnlockAccount } from '@/hooks/usePlayerQueries'
import { useCan } from '@/hooks/usePerms'
import { Guarded } from '@/components/Guarded'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatDay, formatLockUntil, formatTime } from '@/lib/format'
import { EQUIP_SLOTS } from '@/lib/constants'
import { ElementTag, ItemElementCell, ItemKindCell, ItemLinesCell, ItemNameCell, LockedTag, MONEY, OnlineTag, ToneTag, statColor } from '@/components/GameCells'
import { StatCard } from '@/components/StatCard'
import { timeLeft } from '@/lib/titleBook'
import { autoLockText, pinLockState } from '@/lib/pinLock'
import { TRIAL_ENDS } from '@/lib/trials'
import { termKeepsLock } from '@/lib/term'
import { cleanFlags, deviceLine, foundFlags } from '@/lib/device'
import { DeviceFlags } from '@/components/DeviceFlags'
import { AccountVerifyCell } from '@/components/AccountVerifyCell'
import { useAccountVerify } from '@/hooks/useEmailVerifyQueries'
import type { Account, AccountDevice, Item, OwnedTitle, PlayerDetail, PlayerPinLock, PlayerTrial, Quest } from '@/types'
import { LockAccountModal } from './LockAccountModal'
import { ResetPasswordModal } from './ResetPasswordModal'
import { EditPlayerModal } from './EditPlayerModal'
import { GiveItemModal, LockItemModal, RemoveItemModal, type ItemTarget } from './BagItemModals'
import { HistoryTab } from './HistoryTab'
import { EarningsTab } from './EarningsTab'
import { OpponentSelect, PvpPreview } from '@/components/PvpPreview'
import { FriendsTab, MailsTab } from './SocialTabs'
import { BRAND, GAME } from '@/theme'

/** Có quyền Lệnh: Gmail đầy đủ và nút xác minh tay; chỉ xem thì Gmail che (server không trả bản đầy đủ). */
function AccountEmail({ account }: { account: Account }) {
  const full = useAccountVerify(useCan('commands.edit') ? account.username : null)
  if (full.data) return <AccountVerifyCell account={full.data} />
  return (
    <Space size={8} wrap>
      {account.email}
      <Typography.Text type="secondary">{account.emailVerifiedAt ? 'đã xác minh' : 'chưa xác minh'}</Typography.Text>
    </Space>
  )
}

export function PlayerDetailPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const { message, modal } = App.useApp()
  const playerId = Number(id)
  const { data: d, isLoading, error } = usePlayerDetail(playerId)
  const kick = useKickPlayer()
  const canLogs = useCan('logs.view')
  const unlock = useUnlockAccount()
  const setClone = useSetClone()
  const [lockOpen, setLockOpen] = useState(false)
  const [passwordOpen, setPasswordOpen] = useState(false)
  const [editOpen, setEditOpen] = useState(false)

  if (isLoading) return <Card><Skeleton active /></Card>
  if (error || !d)
    return (
      <Result
        status="404"
        title="Không mở được nhân vật"
        subTitle={errorMessage(error, 'Không có nhân vật này')}
        extra={<Button onClick={() => navigate('/players')}>Về danh sách</Button>}
      />
    )
  const c = d.character
  const user = d.account.username

  function confirmKick() {
    modal.confirm({
      title: 'Đẩy ra khỏi game?',
      content: `${c.name} (#${c.id}). Vị trí và HP được lưu như khi thoát bình thường.`,
      okText: 'Đẩy ra',
      okButtonProps: { danger: true },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await kick.mutateAsync(c.id)
          message.success(`Đã đẩy ${c.name} ra khỏi game`)
        } catch (err) {
          message.error(errorMessage(err, 'Đẩy ra thất bại'))
        }
      },
    })
  }

  function confirmUnlock() {
    modal.confirm({
      title: 'Mở khoá tài khoản?',
      content: `${user}, đang khoá ${formatLockUntil(d!.account.lockedUntil)}.`,
      okText: 'Mở khoá',
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await unlock.mutateAsync(user)
          message.success(`Đã mở khoá ${user}`)
        } catch (err) {
          message.error(errorMessage(err, 'Mở khoá thất bại'))
        }
      },
    })
  }

  function confirmClone() {
    const on = !d!.account.clone
    modal.confirm({
      title: on ? 'Đánh dấu tài khoản clone?' : 'Bỏ đánh dấu clone?',
      content: on
        ? `${user} thành nick clone: mã quà tặng có bật “Không dùng cho tài khoản clone” sẽ từ chối tài khoản này. Người chơi không thấy dấu này.`
        : `${user} không còn là nick clone: dùng được mọi mã quà tặng như người khác.`,
      okText: on ? 'Đánh dấu clone' : 'Bỏ đánh dấu',
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await setClone.mutateAsync({ username: user, clone: on })
          message.success(on ? `Đã đánh dấu ${user} là clone` : `Đã bỏ đánh dấu clone của ${user}`)
        } catch (err) {
          message.error(errorMessage(err, 'Đổi dấu clone thất bại'))
        }
      },
    })
  }

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Row gutter={[16, 16]} justify="space-between" align="middle">
          <Col>
            <Space orientation="vertical" size={4}>
              <Button type="link" icon={<ArrowLeftOutlined />} style={{ padding: 0 }} onClick={() => navigate('/players')}>
                Người chơi
              </Button>
              <Space wrap>
                <Typography.Title level={3} style={{ margin: 0 }}>
                  {c.name}
                </Typography.Title>
                <ToneTag tone={BRAND.primary}>Cấp {c.level}</ToneTag>
                <ElementTag element={c.element} />
                <OnlineTag online={d.online} battle={d.live?.battle} />
                {d.account.locked && <LockedTag />}
                {d.account.clone && <Tag color="orange">Clone</Tag>}
              </Space>
              <Typography.Text type="secondary">
                #{c.id} · ID game{' '}
                <Typography.Text type="secondary" copyable={{ text: String(c.gameId), tooltips: ['Sao chép ID game', 'Đã sao chép'] }}>
                  {c.gameId}
                </Typography.Text>{' '}
                · tài khoản {user} · {c.mapName} ({c.x}, {c.y})
                {d.live && (d.live.x !== c.x || d.live.y !== c.y) ? ` · đang đứng ${d.live.x}, ${d.live.y}` : ''}
              </Typography.Text>
            </Space>
          </Col>
          <Col>
            <Space wrap>
              {/* Lệnh cho người chơi: Lệnh (Sửa). Thiếu quyền thì nút khoá kèm chú thích; server vẫn kiểm lại. */}
              <Guarded need="commands.edit">
                <Button icon={<LogoutOutlined />} disabled={!d.online} loading={kick.isPending} onClick={confirmKick}>
                  Đẩy ra
                </Button>
              </Guarded>
              {d.account.locked ? (
                <Guarded need="commands.edit">
                  <Button icon={<UnlockOutlined />} loading={unlock.isPending} onClick={confirmUnlock}>
                    Mở khoá
                  </Button>
                </Guarded>
              ) : (
                <Guarded need="commands.edit">
                  <Button danger icon={<LockOutlined />} onClick={() => setLockOpen(true)}>
                    Khoá
                  </Button>
                </Guarded>
              )}
              <Guarded need="commands.edit">
                <Button icon={<CopyOutlined />} loading={setClone.isPending} onClick={confirmClone}>
                  {d.account.clone ? 'Bỏ đánh dấu clone' : 'Đánh dấu clone'}
                </Button>
              </Guarded>
              <Guarded need="commands.edit">
                <Button icon={<KeyOutlined />} onClick={() => setPasswordOpen(true)}>
                  Đặt lại mật khẩu
                </Button>
              </Guarded>
              <Guarded need="commands.edit">
                <Button type="primary" icon={<EditOutlined />} onClick={() => setEditOpen(true)}>
                  Sửa
                </Button>
              </Guarded>
            </Space>
          </Col>
        </Row>
      </Card>

      <Row gutter={[16, 16]}>
        {(
          [
            ...(['xu', 'kim'] as const).map((k) => {
              const m = MONEY[k]
              return { title: m.label, value: c[k], icon: <m.icon />, tone: m.tone, colorValue: true }
            }),
            { title: 'HP', value: `${formatCount(c.hp)} / ${formatCount(d.stats.maxHp)}`, icon: <HeartFilled />, tone: GAME.stat.hp, colorValue: false },
            { title: 'Thư chưa đọc', value: d.unreadMail, icon: <MailFilled />, tone: BRAND.info, colorValue: false },
            { title: 'Danh vọng', value: c.fame, icon: <StarFilled />, tone: GAME.fame, colorValue: true },
            { title: 'Thanh vàng', value: c.goldBar, icon: <MoneyCollectFilled />, tone: GAME.goldBar, colorValue: true },
            { title: 'Danh hiệu', value: titleText(c), icon: <CrownFilled />, tone: GAME.title, colorValue: false },
          ] as const
        ).map((x) => (
          <Col key={x.title} xs={12} md={8} xxl={4}>
            <StatCard {...x} />
          </Col>
        ))}
      </Row>

      <Card>
        <Tabs
          items={[
            { key: 'stats', label: 'Chỉ số', children: <StatsTab d={d} /> },
            { key: 'bag', label: `Túi và trang bị (${d.bag.length + d.equipment.length + (d.stash?.length ?? 0)})`, children: <BagTab d={d} /> },
            {
              key: 'skills',
              label: 'Kỹ năng',
              children: (
                <Table
                  rowKey="id"
                  size="small"
                  pagination={false}
                  dataSource={d.skills}
                  locale={{ emptyText: 'Chưa học kỹ năng nào' }}
                  columns={[
                    { title: 'Mã', dataIndex: 'id', width: 80, align: 'right' },
                    { title: 'Kỹ năng', dataIndex: 'name' },
                    { title: 'Cấp', dataIndex: 'level', width: 80, align: 'right' },
                  ]}
                />
              ),
            },
            { key: 'quests', label: 'Nhiệm vụ', children: <QuestsTab quests={d.quests} /> },
            { key: 'titles', label: `Sổ danh hiệu (${c.titles.length})`, children: <TitlesTab c={c} /> },
            { key: 'daily', label: 'Hằng ngày và Phúc lợi', children: <DailyTab d={d} /> },
            { key: 'friends', label: 'Bạn bè', children: <FriendsTab id={c.id} /> },
            { key: 'mails', label: `Thư${d.unreadMail ? ` (${d.unreadMail} chưa đọc)` : ''}`, children: <MailsTab id={c.id} /> },
            // Lịch sử trận, đồ, đập, đăng nhập và Thu nhập (đọc cùng lịch sử) thuộc Nhật ký: không có quyền thì ẩn tab.
            ...(canLogs
              ? [
                  { key: 'history', label: 'Lịch sử', children: <HistoryTab id={c.id} /> },
                  { key: 'earnings', label: 'Thu nhập', children: <EarningsTab id={c.id} /> },
                ]
              : []),
            {
              key: 'device',
              label: deviceTabLabel(d.device?.flags.map((f) => f.code) ?? []),
              children: <DeviceTab d={d} />,
            },
            {
              key: 'account',
              label: 'Tài khoản',
              children: (
                <Descriptions bordered column={{ xs: 1, md: 2 }} size="small">
                  <Descriptions.Item label="Tên đăng nhập">{user}</Descriptions.Item>
                  <Descriptions.Item label="Họ tên">{d.account.fullName}</Descriptions.Item>
                  <Descriptions.Item label="Ngày sinh">{formatDay(d.account.birthDate)}</Descriptions.Item>
                  <Descriptions.Item label="Email">
                    <AccountEmail account={d.account} />
                  </Descriptions.Item>
                  <Descriptions.Item label="Khoá">
                    {d.account.locked ? <LockedTag>{formatLockUntil(d.account.lockedUntil)}</LockedTag> : <ToneTag tone={BRAND.success}>Không</ToneTag>}
                  </Descriptions.Item>
                  <Descriptions.Item label="Lý do khoá">{d.account.lockReason ?? '—'}</Descriptions.Item>
                  <Descriptions.Item label="Clone">
                    {d.account.clone ? <Tag color="orange">Clone: mã quà chặn clone từ chối</Tag> : <ToneTag tone={BRAND.success}>Không</ToneTag>}
                  </Descriptions.Item>
                </Descriptions>
              ),
            },
          ]}
        />
      </Card>

      <LockAccountModal open={lockOpen} player={d} onClose={() => setLockOpen(false)} />
      <ResetPasswordModal open={passwordOpen} player={d} onClose={() => setPasswordOpen(false)} />
      <EditPlayerModal open={editOpen} player={d} onClose={() => setEditOpen(false)} />
    </Space>
  )
}

/** Nhãn tab Thiết bị: đếm dấu vết, không đếm cờ chỉ để biết (`check_crashed`). */
function deviceTabLabel(codes: readonly string[]): string {
  const found = foundFlags(codes).length
  return found ? `Thiết bị (${found})` : 'Thiết bị'
}

/** Tab Thiết bị: các máy tài khoản đã đăng nhập, rồi báo cáo kiểm tra thiết bị mới nhất (game-server/docs/rules/device.md). */
function DeviceTab({ d }: { d: PlayerDetail }) {
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <AccountDevices d={d} />
      <Typography.Title level={5} style={{ margin: 0 }}>
        Báo cáo kiểm tra thiết bị mới nhất
      </Typography.Title>
      <DeviceReportView d={d} />
    </Space>
  )
}

/** Mọi máy tài khoản đã đăng nhập (lịch sử đăng nhập còn giữ): mỗi máy một dòng, lần cuối mới trước. */
function AccountDevices({ d }: { d: PlayerDetail }) {
  const user = encodeURIComponent(d.account.username)
  const columns: TableColumnsType<AccountDevice> = [
    {
      title: 'Máy',
      key: 'model',
      render: (_, r) => (
        <Space orientation="vertical" size={0}>
          <span>{deviceLine(r.platform, r.model)}</span>
          {r.os && <Typography.Text type="secondary">{r.os}</Typography.Text>}
        </Space>
      ),
    },
    {
      title: 'Mã máy',
      dataIndex: 'id',
      render: (id: string) => (
        <Link to={`/history/logins?device=${id}`} title={id}>
          <span className="num">{id.slice(0, 12)}…</span>
        </Link>
      ),
    },
    { title: 'Vào được', dataIndex: 'count', align: 'right', render: (n: number) => formatCount(n) },
    {
      title: 'Không vào được',
      dataIndex: 'fails',
      align: 'right',
      render: (n: number) => (n ? <Typography.Text type="danger">{formatCount(n)}</Typography.Text> : '0'),
    },
    { title: 'Lần đầu', dataIndex: 'firstAt', render: (t: number) => formatTime(t) },
    { title: 'Lần cuối', dataIndex: 'lastAt', render: (t: number) => formatTime(t) },
    {
      title: 'Nick khác cùng máy',
      dataIndex: 'others',
      align: 'right',
      render: (n: number) => (n ? <Link to={`/history/logins?devicesOf=${user}`}>{formatCount(n)}</Link> : '0'),
    },
  ]
  return (
    <Space orientation="vertical" size={8} style={{ width: '100%' }}>
      <Typography.Title level={5} style={{ margin: 0 }}>
        Các máy đã đăng nhập ({d.devices.length})
      </Typography.Title>
      <Table<AccountDevice>
        size="small"
        rowKey="id"
        columns={columns}
        dataSource={d.devices}
        pagination={false}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Chưa có lần đăng nhập nào ghi được máy.' }}
      />
      <Typography.Text type="secondary">
        Trong {formatCount(d.devicesDays)} ngày lịch sử đăng nhập còn giữ. Mỗi máy một mã (đã băm, không lộ mã gốc); mã đổi khi
        khôi phục cài đặt gốc, cài lại hệ điều hành, và trên iOS khi gỡ hết app của nhà phát hành.
      </Typography.Text>
    </Space>
  )
}

/** Báo cáo thiết bị mới nhất (game-server/docs/rules/device.md). */
function DeviceReportView({ d }: { d: PlayerDetail }) {
  const v = d.device
  if (!v)
    return <Alert type="info" showIcon title="Chưa có báo cáo thiết bị: người chơi chưa vào game bằng bản có kiểm tra thiết bị." />
  const names = Object.fromEntries([...v.flags, ...v.checked].map((f) => [f.code, f.name]))
  const codes = v.flags.map((f) => f.code)
  const clean = cleanFlags(
    codes,
    v.checked.map((f) => f.code),
  )
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Descriptions bordered column={{ xs: 1, md: 2 }} size="small">
        <Descriptions.Item label="Thiết bị" span={2}>
          {deviceLine(v.platform, v.model, v.appVersion)}
        </Descriptions.Item>
        <Descriptions.Item label="Hệ điều hành">{v.os || '—'}</Descriptions.Item>
        <Descriptions.Item label="Mã máy (đã băm)">
          {v.deviceId ? (
            <Space size={8} wrap>
              <Link to={`/history/logins?device=${v.deviceId}`}>
                <span className="num">{v.deviceId.slice(0, 12)}…</span>
              </Link>
              <Link to={`/history/logins?devicesOf=${encodeURIComponent(d.account.username)}`}>Nick khác cùng máy</Link>
            </Space>
          ) : (
            'không rõ'
          )}
        </Descriptions.Item>
        <Descriptions.Item label="Thấy" span={2}>
          <Space size={4} wrap>
            {foundFlags(codes).length === 0 && <ToneTag tone={BRAND.success}>Không thấy gì</ToneTag>}
            {codes.length > 0 && <DeviceFlags codes={codes} names={names} />}
          </Space>
        </Descriptions.Item>
        <Descriptions.Item label="Đã kiểm, không thấy" span={2}>
          {clean.map((c) => names[c] ?? c).join(', ') || '—'}
        </Descriptions.Item>
        <Descriptions.Item label="Bằng chứng" span={2}>
          {v.evidence.length ? (
            <Space orientation="vertical" size={2}>
              {v.evidence.map((x) => (
                <Typography.Text key={x} code>
                  {x}
                </Typography.Text>
              ))}
            </Space>
          ) : (
            '—'
          )}
        </Descriptions.Item>
        <Descriptions.Item label="Báo lần đầu">{formatTime(v.firstAt)}</Descriptions.Item>
        <Descriptions.Item label="Báo gần nhất">{formatTime(v.at)}</Descriptions.Item>
        <Descriptions.Item label="Số báo cáo">{formatCount(v.reports)}</Descriptions.Item>
      </Descriptions>
      <Typography.Text type="secondary">
        Client tự kiểm rồi báo khi vào game và khi lần kiểm lại thấy điều mới; người sửa client có thể giấu hay giả. Cảnh
        báo ở trang Cảnh báo (loại Công cụ can thiệp, Máy root).
      </Typography.Text>
    </Space>
  )
}

function StatsTab({ d }: { d: PlayerDetail }) {
  const s = d.stats
  const c = d.character
  return (
    <Row gutter={[24, 16]}>
      <Col xs={24} lg={12}>
        <Space orientation="vertical" style={{ width: '100%' }}>
          <Typography.Text strong>
            EXP {formatCount(c.exp)} / {formatCount(c.expToNext)}
          </Typography.Text>
          <Progress percent={c.expToNext ? Math.floor((c.exp / c.expToNext) * 100) : 0} strokeColor={{ from: BRAND.primary, to: BRAND.success }} />
          <Typography.Text type="secondary">
            Điểm tiềm năng chưa cộng: {c.points} · điểm kỹ năng: {c.skillPoints}
            {c.expX2Until > Date.now() ? ` · x2 EXP tới ${formatTime(c.expX2Until)}` : ''}
            {c.expLockUntil > Date.now() ? ` · khoá EXP tới ${formatTime(c.expLockUntil)}` : ''}
          </Typography.Text>
          <Table
            rowKey="n"
            size="small"
            pagination={false}
            dataSource={s.potentialNames.map((n, i) => ({ n, v: s.potentials[i], a: s.alloc[i] }))}
            columns={[
              { title: 'Tiềm năng', dataIndex: 'n', render: (n: string) => <span style={{ color: statColor(n) }}>{n}</span> },
              { title: 'Đã cộng', dataIndex: 'a', align: 'right', render: formatCount },
              { title: 'Tổng (gồm đồ)', dataIndex: 'v', align: 'right', render: (v: number) => <b>{formatCount(v)}</b> },
            ]}
          />
        </Space>
      </Col>
      <Col xs={24} lg={12}>
        <Descriptions bordered column={2} size="small" title="Chỉ số tính sẵn">
          <Descriptions.Item label="Tấn công">{formatCount(s.attack)}</Descriptions.Item>
          <Descriptions.Item label="Phòng thủ">{formatCount(s.defense)}</Descriptions.Item>
          <Descriptions.Item label="Chính xác">{formatCount(s.accuracy)}</Descriptions.Item>
          <Descriptions.Item label="Né tránh">{formatCount(s.evasion)}</Descriptions.Item>
          <Descriptions.Item label="Chí mạng">{s.crit}%</Descriptions.Item>
          <Descriptions.Item label="HP tối đa">{formatCount(s.maxHp)}</Descriptions.Item>
        </Descriptions>
      </Col>
      <Col span={24}>
        <PvpCard d={d} />
      </Col>
    </Row>
  )
}

/** Tính trước trận Khiêu chiến của nhân vật này với một người chơi khác (mặc định với bản sao của chính mình). */
function PvpCard({ d }: { d: PlayerDetail }) {
  const [foe, setFoe] = useState<number | null>(null)
  const me = d.character.id
  return (
    <Card
      size="small"
      title="Trước khi PK (Khiêu chiến)"
      extra={<OpponentSelect value={foe} onChange={setFoe} self={d.character.name} />}
    >
      <PvpPreview req={{ a: { characterId: me }, b: { characterId: foe ?? me } }} labels={[d.character.name, foe ? `#${foe}` : `${d.character.name} (bản sao)`]} />
    </Card>
  )
}

function itemColumns(slot: (it: Item) => string): TableColumnsType<Item> {
  return [
    { title: 'Ô', key: 'slot', width: 100, render: (_, it) => slot(it) },
    { title: 'Món', key: 'name', render: (_, it) => <ItemNameCell it={it} /> },
    { title: 'Loại', key: 'kind', width: 150, render: (_, it) => <ItemKindCell it={it} /> },
    // Đồ cửa hàng, nhiệm vụ, quà không có hệ; chỉ đồ rơi từ quái mới có (docs/rules/drops.md).
    { title: 'Hệ', key: 'el', width: 150, render: (_, it) => <ItemElementCell it={it} /> },
    { title: 'Dòng chỉ số (gốc + cường hoá + bảo thạch, sao)', key: 'lines', render: (_, it) => <ItemLinesCell it={it} /> },
    {
      title: 'Độ bền',
      key: 'dur',
      width: 90,
      align: 'right',
      render: (_, it) =>
        it.maxDurability ? (
          <Typography.Text
            className="num"
            type={it.durability === 0 ? 'danger' : it.durability * 4 < it.maxDurability ? 'warning' : undefined}
            title={it.durability === 0 ? 'Hỏng: không cộng chỉ số' : undefined}
          >
            {it.durability}/{it.maxDurability}
          </Typography.Text>
        ) : (
          '—'
        ),
    },
    { title: 'Khoá', dataIndex: 'locked', width: 70, render: (v: boolean) => (v ? <ToneTag tone={GAME.locked}>Khoá</ToneTag> : '') },
  ]
}

function editableColumns(slot: (it: Item) => string, onLock: (it: Item) => void, onRemove: (it: Item) => void): TableColumnsType<Item> {
  return [
    ...itemColumns(slot),
    {
      title: '',
      key: 'actions',
      width: 150,
      align: 'right',
      render: (_, it) => (
        <Space size={4}>
          <Guarded need="commands.edit">
            <Button
              size="small"
              type="text"
              icon={it.locked ? <UnlockOutlined /> : <LockOutlined />}
              disabled={it.locked && termKeepsLock(it.term)}
              title={it.locked && termKeepsLock(it.term) ? 'Cải trang đang đếm hạn hay đã hết hạn thì không mở khoá được' : undefined}
              onClick={() => onLock(it)}
            >
              {it.locked ? 'Mở khoá' : 'Khoá'}
            </Button>
          </Guarded>
          <Guarded need="commands.edit">
            <Button size="small" danger type="text" icon={<DeleteOutlined />} aria-label={`Xoá ${it.name}`} title="Xoá món này" onClick={() => onRemove(it)} />
          </Guarded>
        </Space>
      ),
    },
  ]
}

function BagTab({ d }: { d: PlayerDetail }) {
  const [giveOpen, setGiveOpen] = useState(false)
  const [locking, setLocking] = useState<ItemTarget | null>(null)
  const [removing, setRemoving] = useState<ItemTarget | null>(null)
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Row justify="space-between" align="middle" gutter={[8, 8]}>
        <Col>
          <Typography.Title level={5} style={{ margin: 0 }}>
            Đang mặc
          </Typography.Title>
        </Col>
        <Col>
          <Guarded need={['commands.edit', 'gift']}>
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setGiveOpen(true)}>
              Thêm đồ
            </Button>
          </Guarded>
        </Col>
      </Row>
      {d.pinLock && <PinLockLine d={d} lock={d.pinLock} />}
      <Table
        rowKey={(it) => `e${it.slot}`}
        size="small"
        pagination={false}
        scroll={{ x: 'max-content' }}
        dataSource={d.equipment}
        columns={editableColumns((it) => EQUIP_SLOTS[it.slot] ?? `Ô ${it.slot}`, (item) => setLocking({ place: 'worn', item }), (item) => setRemoving({ place: 'worn', item }))}
        locale={{ emptyText: 'Không mặc gì' }}
      />
      <Typography.Title level={5} style={{ margin: 0 }}>
        Túi ({d.bag.length} ô)
      </Typography.Title>
      <Table
        rowKey={(it) => `b${it.slot}`}
        size="small"
        pagination={false}
        scroll={{ x: 'max-content' }}
        dataSource={d.bag}
        columns={editableColumns((it) => String(it.slot + 1), (item) => setLocking({ place: 'bag', item }), (item) => setRemoving({ place: 'bag', item }))}
        locale={{ emptyText: 'Túi trống' }}
      />
      {d.stash && (
        <>
          <Typography.Title level={5} style={{ margin: 0 }}>
            Kho đồ ({d.stash.length} ô, chỉ xem)
          </Typography.Title>
          <Table
            rowKey={(it) => `s${it.slot}`}
            size="small"
            pagination={false}
            scroll={{ x: 'max-content' }}
            dataSource={d.stash}
            columns={itemColumns((it) => String(it.slot + 1))}
            locale={{ emptyText: 'Kho đồ trống' }}
          />
        </>
      )}
      <GiveItemModal open={giveOpen} player={d} onClose={() => setGiveOpen(false)} />
      <LockItemModal target={locking} player={d} onClose={() => setLocking(null)} />
      <RemoveItemModal target={removing} player={d} onClose={() => setRemoving(null)} />
    </Space>
  )
}

/** Khoá đồ bằng mã 4 số: trạng thái và nút gỡ cho người quên mã. */
function PinLockLine({ d, lock }: { d: PlayerDetail; lock: PlayerPinLock }) {
  const { message, modal } = App.useApp()
  const remove = useRemovePinLock()
  const [now, setNow] = useState(Date.now)
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 10_000)
    return () => clearInterval(timer)
  }, [])
  const { open, blocked } = pinLockState(lock, now)
  const text = [
    !open ? 'Đang khoá' : lock.autoMinutes ? `Mở tới ${formatTime(lock.openUntil)} trên máy đã nhập mã` : 'Đang mở trên máy đã nhập mã',
    lock.fails > 0 && `sai ${lock.fails} lần liền`,
    blocked && `chặn nhập tới ${formatTime(lock.blockedUntil)}`,
  ]
    .filter(Boolean)
    .join(', ')

  function confirm() {
    modal.confirm({
      title: 'Gỡ khoá đồ?',
      content: `Bỏ mã 4 số của ${d.character.name}. Ai đăng nhập được tài khoản đều bán, gửi được đồ và tiền tới khi đặt mã mới, nên kiểm đúng chủ trước.`,
      okText: 'Gỡ khoá',
      okButtonProps: { danger: true },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await remove.mutateAsync(d.character.id)
          message.success(`Đã gỡ khoá đồ của ${d.character.name}`)
        } catch (err) {
          message.error(errorMessage(err, 'Gỡ khoá thất bại'))
        }
      },
    })
  }

  return (
    <Space wrap>
      <LockOutlined />
      <Typography.Text>Đồ có khoá bằng mã 4 số, {autoLockText(lock.autoMinutes)}. {text}</Typography.Text>
      <Guarded need="commands.edit">
        <Button size="small" icon={<UnlockOutlined />} loading={remove.isPending} onClick={confirm}>
          Gỡ khoá đồ
        </Button>
      </Guarded>
    </Space>
  )
}

/** Lượt leo Thập Nhị Ải của hôm nay và nút cho leo lại. */
function TrialLine({ d, trial }: { d: PlayerDetail; trial: PlayerTrial }) {
  const { message, modal } = App.useApp()
  const reset = useResetTrial()
  const running = trial.end === null

  function confirm() {
    modal.confirm({
      title: 'Cho leo lại Vượt Tháp?',
      content: running
        ? `${d.character.name} đang leo dở (qua ${trial.cleared} tầng). Lượt này, quà của nó và Kim đã trả để đánh tiếp sẽ mất, ${d.character.name} leo lại từ tầng 1.`
        : `${d.character.name} được leo thêm một lượt trong hôm nay. Quà lượt trước mà chưa bấm nhận thì mất, lượt mới có quà riêng.`,
      okText: 'Cho leo lại',
      okButtonProps: { danger: true },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await reset.mutateAsync(d.character.id)
          message.success(`${d.character.name} leo lại được rồi`)
        } catch (err) {
          message.error(errorMessage(err, 'Chưa cho leo lại được'))
        }
      },
    })
  }

  return (
    <Space wrap>
      <ThunderboltOutlined />
      <Typography.Text>
        Vượt Tháp hôm nay: qua {trial.cleared}/{trial.gates} tầng, {trial.end === null ? 'đang leo dở' : TRIAL_ENDS[trial.end].toLowerCase()} (xuất trận {formatTime(trial.started)}, cấp {trial.level}).
      </Typography.Text>
      <Guarded need="commands.edit">
        <Button size="small" loading={reset.isPending} onClick={confirm}>
          Cho leo lại
        </Button>
      </Guarded>
    </Space>
  )
}

function QuestsTab({ quests }: { quests: Quest[] }) {
  return (
    <Table
      rowKey="id"
      size="small"
      pagination={false}
      scroll={{ x: 'max-content' }}
      dataSource={quests}
      locale={{ emptyText: 'Chưa nhận nhiệm vụ nào' }}
      columns={[
        { title: 'Mã', dataIndex: 'id', width: 70, align: 'right', sorter: (a, b) => a.id - b.id },
        { title: 'Nhiệm vụ', dataIndex: 'name' },
        { title: 'Bước', key: 's', width: 80, render: (_, q) => `${q.step}/${q.steps}` },
        { title: 'Bước hiện tại', dataIndex: 'stepText', render: (v: string) => v || '—' },
        { title: 'Tiến độ', key: 'p', width: 90, align: 'right', render: (_, q) => (q.need ? `${q.progress}/${q.need}` : '—') },
        { title: '', dataIndex: 'done', width: 70, render: (v: boolean) => (v ? <ToneTag tone={BRAND.success}>Xong</ToneTag> : '') },
      ]}
    />
  )
}

function DailyTab({ d }: { d: PlayerDetail }) {
  const w = d.welfare
  const q = d.daily.quest
  return (
    <Row gutter={[24, 16]}>
      {d.trial && (
        <Col span={24}>
          <TrialLine d={d} trial={d.trial} />
        </Col>
      )}
      <Col xs={24} lg={12}>
        <Descriptions bordered column={1} size="small" title="Nhiệm vụ hằng ngày">
          <Descriptions.Item label="Ngày">{formatDay(d.daily.day)}</Descriptions.Item>
          <Descriptions.Item label="Lượt đã nhận">{d.daily.taken}</Descriptions.Item>
          <Descriptions.Item label="Đang làm">
            {q ? `#${q.questId} (cấp ${q.level}) ${q.progress}/${q.target}` : 'không có'}
          </Descriptions.Item>
        </Descriptions>
      </Col>
      <Col xs={24} lg={12}>
        <Descriptions bordered column={1} size="small" title="Phúc lợi">
          <Descriptions.Item label="Tháng">
            {w.month ? `${w.month % 100}/${Math.floor(w.month / 100)}` : '—'}: điểm danh {w.daysChecked} ngày
          </Descriptions.Item>
          <Descriptions.Item label="Mốc tháng đã nhận">{w.monthClaimed.join(', ') || '—'}</Descriptions.Item>
          <Descriptions.Item label="Quà thăng cấp đã nhận">{w.levelClaimed.join(', ') || '—'}</Descriptions.Item>
          <Descriptions.Item label={w.onlineDay ? `Online ngày ${formatDay(w.onlineDay)}` : 'Online'}>
            {Math.floor(w.onlineSecs / 60)} phút, đã nhận mốc {w.onlineClaimed.join(', ') || '—'}
          </Descriptions.Item>
        </Descriptions>
      </Col>
      {d.online && (
        <Col span={24}>
          <Alert type="info" showIcon title="Số liệu đã lưu trong database; người chơi online thì phút online của phiên đang chạy chưa được cộng." />
        </Col>
      )}
    </Row>
  )
}

/** Ô "Danh hiệu": danh hiệu đang đeo và hạn còn lại theo giờ máy chủ (còn tác dụng khi hạn chưa qua, như `titles::active`). */
function titleText(c: PlayerDetail['character']): string {
  if (!c.title) return 'Không đeo'
  const name = c.titleName || `#${c.title}`
  return c.titleUntil > c.now ? `${name} · còn ${timeLeft(c.titleUntil, c.now)}` : `${name} (hết hạn)`
}

/** Sổ danh hiệu: mọi danh hiệu nhân vật đang giữ, hạn còn lại (số nổi nhất) theo giờ máy chủ, dòng nào đang đeo. */
function TitlesTab({ c }: { c: PlayerDetail['character'] }) {
  return (
    <Table<OwnedTitle>
      rowKey="title"
      size="small"
      pagination={false}
      dataSource={c.titles}
      locale={{ emptyText: 'Sổ danh hiệu trống' }}
      columns={[
        { title: 'Mã', dataIndex: 'title', width: 80, align: 'right' },
        { title: 'Danh hiệu', dataIndex: 'name', render: (v: string, t) => <span style={{ color: GAME.title }}>{v || `#${t.title}`}</span> },
        {
          title: 'Còn lại',
          key: 'left',
          width: 200,
          align: 'right',
          sorter: (a, b) => a.until - b.until,
          render: (_, t) => (
            <b style={{ fontSize: 16, color: t.expired ? BRAND.error : BRAND.text }}>{timeLeft(t.until, c.now)}</b>
          ),
        },
        { title: 'Hết hạn lúc', dataIndex: 'until', width: 180, render: (v: number) => <Typography.Text type="secondary">{formatTime(v)}</Typography.Text> },
        {
          title: '',
          key: 'worn',
          width: 110,
          render: (_, t) => (t.worn ? <ToneTag tone={GAME.title}>Đang đeo</ToneTag> : t.expired ? <ToneTag tone={BRAND.error}>Hết hạn</ToneTag> : ''),
        },
      ]}
    />
  )
}
