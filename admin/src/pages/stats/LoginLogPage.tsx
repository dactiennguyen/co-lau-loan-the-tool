import { useState, type ReactNode } from 'react'
import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Col, DatePicker, Empty, List, Row, Segmented, Select, Space, Tag, Typography } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { AdminHistoryService } from '@/services/adminHistory.service'
import { DebouncedInput, FilterBar, FilterField } from '@/components/FilterBar'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime, VN_TZ } from '@/lib/format'
import { LoginsTable, useHistoryLabels } from './historyCells'

const SCHEMA = {
  q: 'string',
  username: 'string',
  ip: 'string',
  device: 'string',
  result: 'string',
  channel: 'string',
  from: 'number',
  to: 'number',
  ipsOf: 'string',
  devicesOf: 'string',
} as const

const PAGE = 50
const DAYS = [1, 7, 30] as const

/** Một nhóm của thẻ Cùng IP / Cùng máy: một IP hay một máy, và mọi tài khoản đã đăng nhập từ đó. */
interface SharedGroup {
  key: string
  label: ReactNode
  sub?: string
  others: number
  /** `fails`: số lần không vào được (chỉ thẻ Cùng máy). */
  accounts: { username: string; count: number; fails?: number; lastAt: number }[]
}

/** Thẻ Cùng IP / Cùng máy: nhập tài khoản, chọn số ngày, liệt kê nhóm; bấm nhóm để lọc bảng, bấm tên để xem tài khoản đó. */
function SharedCard({
  title,
  user,
  load,
  empty,
  onUser,
  onGroup,
}: {
  title: string
  user?: string
  load: (user: string, days: number) => Promise<{ username: string; groups: SharedGroup[] }>
  empty: string
  onUser: (u?: string) => void
  onGroup: (key: string) => void
}) {
  const [days, setDays] = useState<number>(7)
  const q = useQuery({
    queryKey: ['history', 'logins', 'shared', title, user, days],
    queryFn: () => load(user ?? '', days),
    enabled: !!user,
  })
  const d = q.data
  return (
    <Card
      size="small"
      title={title}
      extra={
        <Segmented
          size="small"
          value={days}
          onChange={(v) => setDays(Number(v))}
          options={DAYS.map((n) => ({ value: n, label: n === 1 ? '24 giờ' : `${n} ngày` }))}
        />
      }
    >
      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
        <DebouncedInput value={user} onChange={onUser} placeholder="tên tài khoản" width={220} search />
        {!user && <Typography.Text type="secondary">Nhập tên tài khoản, hay bấm một tên trong bảng.</Typography.Text>}
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được')} />}
        {d && !d.groups.length && <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={empty} />}
        {d && d.groups.length > 0 && (
          <List
            size="small"
            dataSource={d.groups}
            renderItem={(g) => (
              <List.Item>
                <Space orientation="vertical" size={4} style={{ width: '100%' }}>
                  <Space wrap>
                    <Typography.Link onClick={() => onGroup(g.key)}>{g.label}</Typography.Link>
                    {g.sub && <Typography.Text type="secondary">{g.sub}</Typography.Text>}
                    {g.others ? <Tag color="warning">{g.others} tài khoản khác</Tag> : <Tag>Chỉ tài khoản này</Tag>}
                  </Space>
                  <Space size={4} wrap>
                    {g.accounts.map((a) => (
                      <Tag
                        key={a.username}
                        color={a.username === d.username ? 'processing' : undefined}
                        style={{ cursor: 'pointer' }}
                        onClick={() => onUser(a.username)}
                      >
                        {a.username} · {formatCount(a.count)} lần{a.fails ? ` · ${formatCount(a.fails)} lần sai` : ''} · {formatTime(a.lastAt)}
                      </Tag>
                    ))}
                  </Space>
                </Space>
              </List.Item>
            )}
          />
        )}
      </Space>
    </Card>
  )
}

const loadIps = async (user: string, days: number) => {
  const d = await AdminHistoryService.loginIps(user, days)
  return {
    username: d.username,
    groups: d.ips.map((g) => ({ key: g.ip, label: <span className="num">{g.ip}</span>, others: g.others, accounts: g.accounts })),
  }
}

const loadDevices = async (user: string, days: number) => {
  const d = await AdminHistoryService.loginDevices(user, days)
  return {
    username: d.username,
    groups: d.devices.map((g) => ({
      key: g.id,
      label: g.model || 'Máy không rõ tên',
      sub: [g.os, `mã ${g.id.slice(0, 8)}`].filter(Boolean).join(' · '),
      others: g.others,
      accounts: g.accounts,
    })),
  }
}

/** Lịch sử đăng nhập cả server: lọc tên, IP, máy, kết quả, ngày; Cùng IP, Cùng máy. */
export function LoginLogPage() {
  const f = useUrlFilters(SCHEMA)
  const labels = useHistoryLabels()
  const { ipsOf, devicesOf, ...filter } = f.values
  const q = useInfiniteQuery({
    queryKey: ['history', 'logins', 'all', filter],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => AdminHistoryService.logins(filter, PAGE, pageParam),
    getNextPageParam: (last) => {
      const next = last.offset + last.items.length
      return next < last.total ? next : undefined
    },
  })
  const rows = q.data?.pages.flatMap((p) => p.items) ?? []
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Row gutter={[12, 12]}>
        <Col xs={24} xl={12}>
          <SharedCard
            title="Cùng IP"
            user={ipsOf}
            load={loadIps}
            empty="Tài khoản chưa đăng nhập trong khoảng này"
            onUser={(ipsOf) => f.set({ ipsOf })}
            onGroup={(ip) => f.set({ ip })}
          />
        </Col>
        <Col xs={24} xl={12}>
          <SharedCard
            title="Cùng máy"
            user={devicesOf}
            load={loadDevices}
            empty="Chưa có máy nào: tài khoản chưa vào game bằng bản có Kiểm tra thiết bị trong khoảng này"
            onUser={(devicesOf) => f.set({ devicesOf })}
            onGroup={(device) => f.set({ device })}
          />
        </Col>
      </Row>
      <Card title="Mọi lần đăng nhập (không có mật khẩu)">
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <FilterBar
            active={Object.keys(filter).length}
            onReset={() =>
              f.set({
                q: undefined,
                username: undefined,
                ip: undefined,
                device: undefined,
                result: undefined,
                channel: undefined,
                from: undefined,
                to: undefined,
              })
            }
            extra={
              <Space>
                <Typography.Text type="secondary">{formatCount(q.data?.pages[0]?.total)} lần</Typography.Text>
                <Button icon={<ReloadOutlined />} loading={q.isFetching && !q.isFetchingNextPage} onClick={() => q.refetch()}>
                  Tải lại
                </Button>
              </Space>
            }
          >
            <FilterField label="Tài khoản hay nhân vật">
              <DebouncedInput value={f.values.q} onChange={(v) => f.set({ q: v })} placeholder="tiền tố tên" width={180} search />
            </FilterField>
            <FilterField label="Đúng tài khoản">
              <DebouncedInput value={f.values.username} onChange={(username) => f.set({ username })} placeholder="tên" width={150} />
            </FilterField>
            <FilterField label="IP">
              <DebouncedInput value={f.values.ip} onChange={(ip) => f.set({ ip })} placeholder="1.2.3.4" width={150} />
            </FilterField>
            <FilterField label="Mã máy">
              <DebouncedInput value={f.values.device} onChange={(device) => f.set({ device })} placeholder="32 ký tự" width={150} />
            </FilterField>
            <FilterField label="Kết quả">
              <Select
                allowClear
                placeholder="Mọi kết quả"
                style={{ width: 200 }}
                value={f.values.result}
                onChange={(result) => f.set({ result })}
                options={(labels.data?.loginResults ?? []).map((l) => ({ value: l.code, label: l.name }))}
              />
            </FilterField>
            <FilterField label="Nơi">
              <Select
                allowClear
                placeholder="Game và web"
                style={{ width: 130 }}
                value={f.values.channel}
                onChange={(channel) => f.set({ channel })}
                options={(labels.data?.loginChannels ?? []).map((l) => ({ value: l.code, label: l.name }))}
              />
            </FilterField>
            <FilterField label="Khoảng ngày">
              <DatePicker.RangePicker
                format="DD/MM/YYYY"
                value={[
                  f.values.from != null ? dayjs(dayjs(f.values.from).tz(VN_TZ).format('YYYY-MM-DD')) : null,
                  f.values.to != null ? dayjs(dayjs(f.values.to - 1).tz(VN_TZ).format('YYYY-MM-DD')) : null,
                ]}
                onChange={(r) =>
                  f.set({
                    from: r?.[0] ? dayjs.tz(r[0].format('YYYY-MM-DD'), VN_TZ).valueOf() : undefined,
                    to: r?.[1] ? dayjs.tz(r[1].format('YYYY-MM-DD'), VN_TZ).add(1, 'day').valueOf() : undefined,
                  })
                }
              />
            </FilterField>
          </FilterBar>
          {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được lịch sử đăng nhập')} />}
          <LoginsTable
            rows={rows}
            loading={q.isLoading}
            pagination={false}
            onIp={(ip) => f.set({ ip })}
            onUser={(u) => f.set({ ipsOf: u, devicesOf: u })}
            onDevice={(device) => f.set({ device })}
          />
          {q.hasNextPage && (
            <Button loading={q.isFetchingNextPage} onClick={() => q.fetchNextPage()}>
              Tải thêm
            </Button>
          )}
        </Space>
      </Card>
    </Space>
  )
}
