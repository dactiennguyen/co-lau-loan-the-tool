import { useState } from 'react'
import { Alert, Button, Card, Segmented, Space, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined, SettingOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { DebouncedInput } from '@/components/FilterBar'
import { Hint } from '@/components/config/fields'
import { usePackageHits } from '@/hooks/usePackageGuardQueries'
import { errorMessage } from '@/lib/apiError'
import { platformLabel } from '@/lib/device'
import { formatCount, formatTime } from '@/lib/format'
import type { PackageHit, PackageHitGroup } from '@/types'

const PAGE = 20

type Show = 'all' | 'blocked' | 'allowed'

const BLOCKED: Record<Show, boolean | undefined> = { all: undefined, blocked: true, allowed: false }

const time = (v: number) => <span className="num">{formatTime(v)}</span>

/** Một nhóm khớp: thẻ đỏ khi không cho vào game, vàng khi cho vào; dưới là các gói khớp. */
function GroupHit({ g }: { g: PackageHitGroup }) {
  return (
    <div>
      <Tooltip title={g.allow ? 'Nhóm cho vào game' : 'Nhóm không cho vào game'}>
        <Tag color={g.allow ? 'gold' : 'red'} style={{ marginInlineEnd: 0 }}>
          {g.name}
        </Tag>
      </Tooltip>
      <div style={{ marginTop: 2 }}>
        <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
          {g.packages.join(', ')}
        </Typography.Text>
      </div>
    </div>
  )
}

const COLUMNS: TableColumnsType<PackageHit> = [
  {
    title: 'Lúc gần nhất',
    dataIndex: 'at',
    render: (v: number, r) => (
      <Space orientation="vertical" size={2}>
        {time(v)}
        <Tag color={r.blocked ? 'error' : 'success'} style={{ marginInlineEnd: 0 }}>
          {r.blocked ? 'Bị chặn' : 'Được vào'}
        </Tag>
      </Space>
    ),
  },
  { title: 'Nền tảng', dataIndex: 'platform', render: (v: string) => platformLabel(v) },
  {
    title: 'Máy',
    key: 'device',
    render: (_, r) => (
      <Space orientation="vertical" size={0}>
        <span>{r.model || 'Không rõ máy'}</span>
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          {r.os || '—'}
        </Typography.Text>
        {r.deviceId ? (
          <Link to={`/history/logins?device=${encodeURIComponent(r.deviceId)}`} title={r.deviceId} className="num" style={{ fontSize: 12 }}>
            {r.deviceId.slice(0, 12)}…
          </Link>
        ) : (
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            Không có mã máy
          </Typography.Text>
        )}
      </Space>
    ),
  },
  {
    title: 'Tài khoản',
    dataIndex: 'username',
    render: (v: string) =>
      v ? (
        <Link to={`/players?q=${encodeURIComponent(v)}`}>{v}</Link>
      ) : (
        <Tooltip title="Bị chặn từ màn Đăng nhập, hay chưa ai đăng nhập trên máy này">
          <Typography.Text type="secondary">Chưa đăng nhập</Typography.Text>
        </Tooltip>
      ),
  },
  { title: 'IP', dataIndex: 'ip', render: (v: string) => <span className="num">{v || '—'}</span> },
  {
    title: 'Nhóm khớp',
    key: 'groups',
    render: (_, r) => (
      <Space orientation="vertical" size={6}>
        {r.groups.map((g, i) => (
          // Tên nhóm có thể trùng ở dòng ghi trước khi server chặn tên trùng: khoá theo vị trí.
          <GroupHit key={i} g={g} />
        ))}
      </Space>
    ),
  },
  { title: 'Số lần', dataIndex: 'hits', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
  { title: 'Lần đầu', dataIndex: 'firstAt', render: time },
]

/** Cảnh báo › App nguy hiểm: mỗi máy có gói khớp một dòng, mới thấy trước. */
export function PackageGuardDevicesPage() {
  const [show, setShow] = useState<Show>('all')
  const [search, setSearch] = useState<string>()
  const [page, setPage] = useState(1)
  const q = usePackageHits({ blocked: BLOCKED[show], search }, PAGE, (page - 1) * PAGE)
  const filtered = show !== 'all' || !!search
  return (
    <Card
      title="Máy có app nguy hiểm"
      extra={
        <Space size={8}>
          <Link to="/alerts/apps/groups">
            <Button icon={<SettingOutlined />}>Cấu hình nhóm</Button>
          </Link>
          <Button icon={<ReloadOutlined />} loading={q.isFetching} onClick={() => q.refetch()} aria-label="Tải lại" />
        </Space>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Space wrap size={12}>
          <Segmented<Show>
            value={show}
            onChange={(v) => {
              setShow(v)
              setPage(1)
            }}
            options={[
              { value: 'all', label: 'Tất cả' },
              { value: 'blocked', label: 'Bị chặn' },
              { value: 'allowed', label: 'Được vào' },
            ]}
          />
          <DebouncedInput
            value={search}
            onChange={(v) => {
              setSearch(v)
              setPage(1)
            }}
            placeholder="tài khoản, máy, IP, gói, nhóm"
            width={260}
            search
          />
          <Hint>Bị chặn, Được vào: theo lần gần nhất máy vào màn Đăng nhập.</Hint>
        </Space>
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không tải được danh sách')} />}
        <Table
          rowKey="deviceKey"
          size="small"
          columns={COLUMNS}
          dataSource={q.data?.items}
          loading={q.isLoading}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: filtered ? 'Không có máy nào khớp' : 'Chưa có máy nào có app nguy hiểm' }}
          pagination={{
            current: page,
            pageSize: PAGE,
            total: q.data?.total ?? 0,
            showSizeChanger: false,
            hideOnSinglePage: true,
            onChange: setPage,
            showTotal: (n) => `${formatCount(n)} máy`,
          }}
        />
      </Space>
    </Card>
  )
}
