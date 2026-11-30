import { useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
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
  Statistic,
  Table,
  Tabs,
  Tag,
  Typography,
  type TableColumnsType,
} from 'antd'
import { ArrowLeftOutlined, EditOutlined, LockOutlined, LogoutOutlined, UnlockOutlined } from '@ant-design/icons'
import { useKickPlayer, usePlayerDetail, useUnlockAccount } from '@/hooks/usePlayerQueries'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { EQUIP_SLOTS } from '@/lib/constants'
import { ElementTag, ItemLinesCell, ItemNameCell, OnlineTag } from '@/components/GameCells'
import type { Item, PlayerDetail, Quest } from '@/types'
import { LockAccountModal } from './LockAccountModal'
import { EditPlayerModal } from './EditPlayerModal'

export function PlayerDetailPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const { message, modal } = App.useApp()
  const playerId = Number(id)
  const { data: d, isLoading, error } = usePlayerDetail(playerId)
  const kick = useKickPlayer()
  const unlock = useUnlockAccount()
  const [lockOpen, setLockOpen] = useState(false)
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
      content: `${user}, đang khoá tới ${formatTime(d!.account.locked_until)}.`,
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
                <Tag>Cấp {c.level}</Tag>
                <ElementTag element={c.element} />
                <OnlineTag online={d.online} battle={d.live?.battle} />
                {d.account.locked && <Tag color="red">Đang khoá</Tag>}
              </Space>
              <Typography.Text type="secondary">
                #{c.id} · tài khoản {user} · {c.map_name} ({c.x}, {c.y})
                {d.live && (d.live.x !== c.x || d.live.y !== c.y) ? ` · đang đứng ${d.live.x}, ${d.live.y}` : ''}
              </Typography.Text>
            </Space>
          </Col>
          <Col>
            <Space wrap>
              <Button icon={<LogoutOutlined />} disabled={!d.online} loading={kick.isPending} onClick={confirmKick}>
                Đẩy ra
              </Button>
              {d.account.locked ? (
                <Button icon={<UnlockOutlined />} loading={unlock.isPending} onClick={confirmUnlock}>
                  Mở khoá
                </Button>
              ) : (
                <Button danger icon={<LockOutlined />} onClick={() => setLockOpen(true)}>
                  Khoá
                </Button>
              )}
              <Button type="primary" icon={<EditOutlined />} onClick={() => setEditOpen(true)}>
                Sửa
              </Button>
            </Space>
          </Col>
        </Row>
      </Card>

      <Row gutter={[16, 16]}>
        {[
          ['Xu', c.xu],
          ['Xu khóa', c.xu_khoa],
          ['Lượng', c.luong],
          ['HP', `${formatCount(c.hp)} / ${formatCount(d.stats.max_hp)}`],
          ['Thư chưa đọc', d.unread_mail],
        ].map(([k, v]) => (
          <Col key={k} xs={12} md={8} xxl={4}>
            <Card>
              <Statistic groupSeparator="." title={k} value={v} styles={{ content: typeof v === 'number' && k !== 'Thư chưa đọc' ? { color: '#b07d2b' } : undefined }} />
            </Card>
          </Col>
        ))}
      </Row>

      <Card>
        <Tabs
          items={[
            { key: 'stats', label: 'Chỉ số', children: <StatsTab d={d} /> },
            { key: 'bag', label: `Túi và trang bị (${d.bag.length + d.equipment.length})`, children: <BagTab d={d} /> },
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
            { key: 'daily', label: 'Hằng ngày và Phúc lợi', children: <DailyTab d={d} /> },
            {
              key: 'account',
              label: 'Tài khoản',
              children: (
                <Descriptions bordered column={{ xs: 1, md: 2 }} size="small">
                  <Descriptions.Item label="Tên đăng nhập">{user}</Descriptions.Item>
                  <Descriptions.Item label="Họ tên">{d.account.full_name}</Descriptions.Item>
                  <Descriptions.Item label="Ngày sinh">{d.account.birth_date}</Descriptions.Item>
                  <Descriptions.Item label="Điện thoại (che)">{d.account.phone}</Descriptions.Item>
                  <Descriptions.Item label="Khoá">
                    {d.account.locked ? <Tag color="red">tới {formatTime(d.account.locked_until)}</Tag> : <Tag color="green">Không</Tag>}
                  </Descriptions.Item>
                  <Descriptions.Item label="Lý do khoá">{d.account.lock_reason ?? '—'}</Descriptions.Item>
                </Descriptions>
              ),
            },
          ]}
        />
      </Card>

      <LockAccountModal open={lockOpen} player={d} onClose={() => setLockOpen(false)} />
      <EditPlayerModal open={editOpen} player={d} onClose={() => setEditOpen(false)} />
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
            EXP {formatCount(c.exp)} / {formatCount(c.exp_to_next)}
          </Typography.Text>
          <Progress percent={c.exp_to_next ? Math.floor((c.exp / c.exp_to_next) * 100) : 0} strokeColor="#6e9fcf" />
          <Typography.Text type="secondary">
            Điểm tiềm năng chưa cộng: {c.points} · điểm kỹ năng: {c.skill_points}
            {c.exp_x2_until > Date.now() ? ` · x2 EXP tới ${formatTime(c.exp_x2_until)}` : ''}
          </Typography.Text>
          <Table
            rowKey="n"
            size="small"
            pagination={false}
            dataSource={s.potential_names.map((n, i) => ({ n, v: s.potentials[i], a: s.alloc[i] }))}
            columns={[
              { title: 'Tiềm năng', dataIndex: 'n' },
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
          <Descriptions.Item label="HP tối đa">{formatCount(s.max_hp)}</Descriptions.Item>
        </Descriptions>
      </Col>
    </Row>
  )
}

function itemColumns(slot: (it: Item) => string): TableColumnsType<Item> {
  return [
    { title: 'Ô', key: 'slot', width: 100, render: (_, it) => slot(it) },
    { title: 'Món', key: 'name', render: (_, it) => <ItemNameCell it={it} /> },
    { title: 'Hệ', key: 'el', width: 80, render: (_, it) => <ElementTag element={it.element} /> },
    { title: 'Dòng chỉ số (gốc + cường hoá)', key: 'lines', render: (_, it) => <ItemLinesCell it={it} /> },
    {
      title: 'Độ bền',
      key: 'dur',
      width: 90,
      align: 'right',
      render: (_, it) =>
        it.max_durability ? (
          <Typography.Text type={it.durability === 0 ? 'danger' : undefined}>
            {it.durability}/{it.max_durability}
          </Typography.Text>
        ) : (
          '—'
        ),
    },
    { title: 'Khoá', dataIndex: 'locked', width: 70, render: (v: boolean) => (v ? <Tag>Khoá</Tag> : '') },
  ]
}

function BagTab({ d }: { d: PlayerDetail }) {
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Typography.Title level={5} style={{ margin: 0 }}>
        Đang mặc
      </Typography.Title>
      <Table
        rowKey={(it) => `e${it.slot}`}
        size="small"
        pagination={false}
        scroll={{ x: 'max-content' }}
        dataSource={d.equipment}
        columns={itemColumns((it) => EQUIP_SLOTS[it.slot] ?? `Ô ${it.slot}`)}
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
        columns={itemColumns((it) => String(it.slot + 1))}
        locale={{ emptyText: 'Túi trống' }}
      />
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
        { title: 'Bước hiện tại', dataIndex: 'step_text', render: (v: string) => v || '—' },
        { title: 'Tiến độ', key: 'p', width: 90, align: 'right', render: (_, q) => (q.need ? `${q.progress}/${q.need}` : '—') },
        { title: '', dataIndex: 'done', width: 70, render: (v: boolean) => (v ? <Tag color="green">Xong</Tag> : '') },
      ]}
    />
  )
}

function DailyTab({ d }: { d: PlayerDetail }) {
  const w = d.welfare
  const q = d.daily.quest
  return (
    <Row gutter={[24, 16]}>
      <Col xs={24} lg={12}>
        <Descriptions bordered column={1} size="small" title="Nhiệm vụ hằng ngày">
          <Descriptions.Item label="Ngày">{d.daily.day ?? '—'}</Descriptions.Item>
          <Descriptions.Item label="Lượt đã nhận">{d.daily.taken}</Descriptions.Item>
          <Descriptions.Item label="Đang làm">
            {q ? `#${q.quest_id} (cấp ${q.level}) ${q.progress}/${q.target}` : 'không có'}
          </Descriptions.Item>
        </Descriptions>
      </Col>
      <Col xs={24} lg={12}>
        <Descriptions bordered column={1} size="small" title="Phúc lợi">
          <Descriptions.Item label="Tháng">
            {w.month ? `${w.month % 100}/${Math.floor(w.month / 100)}` : '—'}: điểm danh {w.days_checked} ngày
          </Descriptions.Item>
          <Descriptions.Item label="Mốc tháng đã nhận">{w.month_claimed.join(', ') || '—'}</Descriptions.Item>
          <Descriptions.Item label="Quà thăng cấp đã nhận">{w.level_claimed.join(', ') || '—'}</Descriptions.Item>
          <Descriptions.Item label={`Online ${w.online_day ?? ''}`}>
            {Math.floor(w.online_secs / 60)} phút, đã nhận mốc {w.online_claimed.join(', ') || '—'}
          </Descriptions.Item>
        </Descriptions>
      </Col>
      {!d.online && (
        <Col span={24}>
          <Alert type="info" showIcon title="Số liệu đã lưu trong database; người chơi online thì phút online của phiên đang chạy chưa được cộng." />
        </Col>
      )}
    </Row>
  )
}
