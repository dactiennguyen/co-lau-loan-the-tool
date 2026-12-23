import { useState } from 'react'
import { Alert, Button, Card, Col, Form, Popconfirm, Row, Slider, Space, Switch, Table, Typography, type TableColumnsType } from 'antd'
import { BankOutlined, GiftOutlined, ReloadOutlined, ShareAltOutlined, TeamOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { DebouncedInput } from '@/components/FilterBar'
import { StatCard } from '@/components/StatCard'
import { Hint, IntInput } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { useCan } from '@/hooks/usePerms'
import { useReferrals, useReferralStats, useRemoveReferral } from '@/hooks/useReferralQueries'
import { errorMessage } from '@/lib/apiError'
import { vnd } from '@/lib/donate'
import { formatCount, formatTime } from '@/lib/format'
import { characterCode, REFERRAL_CAP_MAX, REFERRAL_DAYS_MAX, REFERRAL_PERCENT_MAX, referralReward } from '@/lib/referral'
import { mutate } from '@/pages/drops/BandsEditor'
import { RulesShell } from '@/pages/rules/parts'
import { BRAND, GAME } from '@/theme'
import type { ReferralOut, ReferralRules, ReferralTop } from '@/types/referral'
import { Kim } from './common'

const PAGE = 20

/** % của một bên: thanh kéo và ô số. */
function Percent({ value, onChange, label }: { value: number; onChange: (v: number) => void; label: string }) {
  return (
    <Space size={12} align="center">
      <Slider min={0} max={REFERRAL_PERCENT_MAX} value={value} onChange={onChange} aria-label={label} style={{ width: 200, margin: '0 6px' }} />
      <IntInput max={REFERRAL_PERCENT_MAX} width={100} suffix="%" value={value} onChange={onChange} aria-label={label} />
    </Space>
  )
}

/** Người chơi: tên dẫn tới trang nhân vật, dưới là ID trong game. */
function Person({ id, name }: { id: number; name: string }) {
  return (
    <Space orientation="vertical" size={0}>
      <Link to={`/players/${id}`}>{name}</Link>
      <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
        {characterCode(id)}
      </Typography.Text>
    </Space>
  )
}

const count = (v: number) => <span className="num">{formatCount(v)}</span>
const money = (v: number) => <span className="num">{vnd(v)}</span>
const kim = (v: number) => <Kim v={v} />

const TOP_COLUMNS: TableColumnsType<ReferralTop> = [
  { title: 'Người giới thiệu', key: 'name', render: (_, t) => <Person id={t.inviterId} name={t.name} /> },
  { title: 'Đã mời', dataIndex: 'invited', align: 'right', render: count },
  { title: 'Người được mời donate', dataIndex: 'amount', align: 'right', render: money },
  { title: 'Kim đã nhận', dataIndex: 'kim', align: 'right', render: kim },
]

/** Donate › Mã giới thiệu: tỉ lệ và điều kiện (khoá `referral`), số liệu, ai nhập mã của ai. */
export function ReferralPage() {
  const cfg = useConfigDraft<ReferralRules>('referral')
  const stats = useReferralStats()
  const [sample, setSample] = useState(100_000)
  const s = stats.data
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <RulesShell
        cfg={cfg}
        intro="Mỗi nhân vật có một mã 6 chữ cái. Người mới nhập mã của bạn bè ở Phúc lợi trong game hoặc trên web. Mỗi lần họ donate, hai bên nhận thêm Kim."
      >
        {(r) => {
          const set = (fn: (d: ReferralRules) => void) => mutate(cfg, fn)
          const x = referralReward(r, sample, s?.kimPerThousand ?? 0)
          return (
            <Form layout="vertical">
              <Form.Item label="Mở mã giới thiệu">
                <Switch checked={r.enabled} onChange={(v) => set((d) => void (d.enabled = v))} checkedChildren="Mở" unCheckedChildren="Tắt" />
              </Form.Item>
              <Row gutter={[32, 0]}>
                <Col>
                  <Form.Item label="Người giới thiệu nhận" extra="% số Kim gốc của lần donate, không tính khuyến mại">
                    <Percent label="Người giới thiệu nhận" value={r.percent} onChange={(v) => set((d) => void (d.percent = v))} />
                  </Form.Item>
                </Col>
                <Col>
                  <Form.Item label="Người nhập mã nhận thêm" extra="0% là chỉ người giới thiệu có quà">
                    <Percent label="Người nhập mã nhận thêm" value={r.invitee_percent} onChange={(v) => set((d) => void (d.invitee_percent = v))} />
                  </Form.Item>
                </Col>
              </Row>
              {s && (
                <Form.Item label="Thử với số tiền" extra="Phần lẻ dưới 1 Kim cộng dồn sang lần donate sau">
                  <Space wrap size={12}>
                    <IntInput max={1_000_000_000} step={10_000} width={150} suffix="đ" value={sample} onChange={setSample} aria-label="Số tiền thử" />
                    <Typography.Text>
                      gốc {kim(x.base)} Kim → người giới thiệu {kim(x.inviter)} Kim, người nhập mã {kim(x.invitee)} Kim
                    </Typography.Text>
                  </Space>
                </Form.Item>
              )}
              <Row gutter={[32, 0]}>
                <Col>
                  <Form.Item label="Thưởng trong" extra={r.days ? 'Tính từ lúc nhập mã' : '0 là mãi mãi'}>
                    <IntInput max={REFERRAL_DAYS_MAX} width={130} suffix="ngày" value={r.days} onChange={(v) => set((d) => void (d.days = v))} />
                  </Form.Item>
                </Col>
                <Col>
                  <Form.Item label="Tối đa từ mỗi người được mời" extra={r.cap ? 'Người giới thiệu nhận tới mức này thì dừng' : '0 là không giới hạn'}>
                    <IntInput max={REFERRAL_CAP_MAX} width={170} suffix="Kim" value={r.cap} onChange={(v) => set((d) => void (d.cap = v))} />
                  </Form.Item>
                </Col>
                <Col>
                  <Form.Item label="Nhập mã được khi tài khoản chưa quá" extra={r.entry_days ? 'Tính từ lúc đăng ký' : '0 là ai cũng nhập được'}>
                    <IntInput max={REFERRAL_DAYS_MAX} width={130} suffix="ngày" value={r.entry_days} onChange={(v) => set((d) => void (d.entry_days = v))} />
                  </Form.Item>
                </Col>
                <Col>
                  <Form.Item label="Chặn hai tài khoản cùng máy" extra="Tránh tự mời nick phụ">
                    <Switch checked={r.block_same_device} onChange={(v) => set((d) => void (d.block_same_device = v))} />
                  </Form.Item>
                </Col>
                <Col>
                  <Form.Item
                    label="Cách nhận Kim"
                    extra={r.via_mail ? 'Người chơi tự nhận trong Hòm thư' : 'Chỉ người đang online thấy thông báo; ví đầy thì vẫn gửi thư'}
                  >
                    <Switch checked={r.via_mail} onChange={(v) => set((d) => void (d.via_mail = v))} checkedChildren="Gửi thư" unCheckedChildren="Cộng thẳng" />
                  </Form.Item>
                </Col>
              </Row>
            </Form>
          )
        }}
      </RulesShell>

      {stats.error && <Alert type="error" showIcon title={errorMessage(stats.error, 'Không tải được số liệu')} />}
      <Row gutter={[16, 16]}>
        {[
          { title: 'Đã nhập mã', value: s?.links, icon: <TeamOutlined />, tone: BRAND.info },
          { title: 'Người giới thiệu', value: s?.inviters, icon: <ShareAltOutlined />, tone: BRAND.success },
          { title: 'Donate được tính', value: s && vnd(s.amount), icon: <BankOutlined />, tone: BRAND.primary },
          { title: 'Kim đã tặng', value: s && s.inviterKim + s.inviteeKim, icon: <GiftOutlined />, tone: GAME.currency.kim },
        ].map((c) => (
          <Col key={c.title} xs={12} xl={6}>
            <StatCard {...c} loading={stats.isLoading} />
          </Col>
        ))}
      </Row>
      {!!s?.top.length && (
        <Card title="Giới thiệu nhiều nhất">
          <Table rowKey="inviterId" size="small" columns={TOP_COLUMNS} dataSource={s.top} pagination={{ pageSize: 5, hideOnSinglePage: true, showSizeChanger: false }} scroll={{ x: 'max-content' }} />
        </Card>
      )}
      <Links />
    </Space>
  )
}

/** Ai nhập mã của ai, mới nhập trước. */
function Links() {
  const [search, setSearch] = useState<string>()
  const [page, setPage] = useState(1)
  const q = useReferrals(search, PAGE, (page - 1) * PAGE)
  const canEdit = useCan('economy.edit')
  const remove = useRemoveReferral()
  const columns: TableColumnsType<ReferralOut> = [
    { title: 'Nhập lúc', dataIndex: 'at', render: (v: number) => <span className="num">{formatTime(v)}</span> },
    { title: 'Người nhập mã', key: 'invitee', render: (_, r) => <Person id={r.inviteeId} name={r.inviteeName} /> },
    { title: 'Người giới thiệu', key: 'inviter', render: (_, r) => <Person id={r.inviterId} name={r.inviterName} /> },
    { title: 'Mã', dataIndex: 'code', render: (v: string) => <Typography.Text code>{v}</Typography.Text> },
    { title: 'Lần donate', dataIndex: 'donations', align: 'right', render: count },
    { title: 'Tiền', dataIndex: 'amount', align: 'right', render: money },
    { title: 'Kim người giới thiệu', dataIndex: 'inviterKim', align: 'right', render: kim },
    { title: 'Kim người nhập mã', dataIndex: 'inviteeKim', align: 'right', render: kim },
  ]
  if (canEdit)
    columns.push({
      title: '',
      key: 'remove',
      align: 'right',
      render: (_, r) => (
        <Popconfirm
          title={`Gỡ người giới thiệu của ${r.inviteeName}?`}
          description="Các lần donate sau không thưởng nữa. Kim đã tặng giữ nguyên."
          okText="Gỡ"
          cancelText="Thôi"
          onConfirm={() => remove.mutateAsync(r.inviteeId).catch(() => undefined)}
        >
          <Button size="small" danger>
            Gỡ
          </Button>
        </Popconfirm>
      ),
    })
  return (
    <Card
      title="Ai nhập mã của ai"
      extra={<Button icon={<ReloadOutlined />} loading={q.isFetching} onClick={() => q.refetch()} aria-label="Tải lại" />}
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Space wrap size={12}>
          <DebouncedInput
            value={search}
            onChange={(v) => {
              setSearch(v)
              setPage(1)
            }}
            placeholder="tên, ID hoặc mã"
            width={220}
            search
          />
          <Hint>Tìm được cả hai bên.</Hint>
        </Space>
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không tải được danh sách')} />}
        <Table
          rowKey="inviteeId"
          size="small"
          columns={columns}
          dataSource={q.data?.items}
          loading={q.isLoading}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: search ? 'Không có ai khớp' : 'Chưa có ai nhập mã' }}
          pagination={{ current: page, pageSize: PAGE, total: q.data?.total ?? 0, showSizeChanger: false, hideOnSinglePage: true, onChange: setPage }}
        />
      </Space>
    </Card>
  )
}
