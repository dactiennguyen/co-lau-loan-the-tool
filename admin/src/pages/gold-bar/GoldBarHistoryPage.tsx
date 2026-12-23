import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, InputNumber, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { DebouncedInput, FilterBar, FilterField } from '@/components/FilterBar'
import { Money } from '@/components/GameCells'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatDay, formatTime } from '@/lib/format'
import { moneyKind, tierTag } from '@/lib/goldBar'
import { DayRange } from '@/pages/donate/common'
import { characterLink } from '@/pages/stats/historyCells'
import { AdminGoldBarService, GOLD_BAR_HISTORY_PAGE } from '@/services/adminGoldBar.service'
import type { GoldBarExchange } from '@/types'

const SCHEMA = { name: 'string', username: 'string', characterId: 'number', from: 'number', to: 'number' } as const

/**
 * Thanh vàng › Lịch sử đổi: mọi lần server tự đổi Thanh vàng ra thưởng (`GET /gold-bar/history`), mới nhất trước. Bộ lọc và
 * trang nằm trên URL: tải lại hay gửi link vẫn giữ nguyên.
 */
export function GoldBarHistoryPage() {
  const f = useUrlFilters(SCHEMA)
  const { data, isFetching, refetch, error } = useQuery({
    queryKey: ['admin-gold-bar-history', f.values, f.page],
    queryFn: () => AdminGoldBarService.history(f.values, f.page),
    placeholderData: (prev) => prev,
  })

  const columns: TableColumnsType<GoldBarExchange> = [
    { title: 'Lúc', dataIndex: 'at', width: 150, render: (v: number) => <span className="num">{formatTime(v)}</span> },
    {
      title: 'Tài khoản',
      dataIndex: 'username',
      render: (v: string) => (
        <Typography.Link title="Lọc theo tài khoản này" onClick={() => f.set({ username: v })}>
          {v}
        </Typography.Link>
      ),
    },
    {
      title: 'Nhân vật',
      key: 'who',
      render: (_, r) => (
        <Space size={6}>
          {characterLink(r.characterId, r.name)}
          {!r.name && <Typography.Text type="secondary">đã xoá</Typography.Text>}
        </Space>
      ),
    },
    { title: 'Kỳ bắt đầu', dataIndex: 'periodStart', width: 120, render: (v: string) => <span className="num">{formatDay(v)}</span> },
    {
      title: 'Lần đổi',
      dataIndex: 'tier',
      width: 100,
      render: (v: string) => {
        const t = tierTag(v)
        return <Tag color={t.color}>{t.label}</Tag>
      },
    },
    {
      title: 'Thưởng',
      key: 'reward',
      render: (_, r) => {
        const kind = moneyKind(r.currency)
        return kind ? <Money kind={kind} value={r.amount} label /> : <span className="num">{formatCount(r.amount)} (tiền #{r.currency})</span>
      },
    },
    { title: 'Mức đầy', dataIndex: 'cap', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    {
      title: 'Thanh trước → sau',
      key: 'bar',
      align: 'right',
      render: (_, r) => (
        <span className="num" style={{ whiteSpace: 'nowrap' }}>
          {formatCount(r.before)} → {formatCount(r.after)}
        </span>
      ),
    },
  ]

  return (
    <Card
      title="Mọi lần đổi Thanh vàng, mới nhất trước"
      extra={
        <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
          Làm mới
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <FilterBar active={f.active} onReset={f.reset}>
          <FilterField label="Tên nhân vật">
            <DebouncedInput value={f.values.name} onChange={(name) => f.set({ name })} placeholder="tiền tố tên" width={160} search />
          </FilterField>
          <FilterField label="Tài khoản">
            <DebouncedInput value={f.values.username} onChange={(username) => f.set({ username })} placeholder="tiền tố tên" width={160} search />
          </FilterField>
          <FilterField label="Mã nhân vật">
            <InputNumber min={1} style={{ width: 120 }} value={f.values.characterId} onChange={(v) => f.set({ characterId: v ?? undefined })} />
          </FilterField>
          <FilterField label="Khoảng ngày">
            <DayRange from={f.values.from} to={f.values.to} onChange={(from, to) => f.set({ from, to })} />
          </FilterField>
        </FilterBar>
        {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được lịch sử đổi Thanh vàng')} />}
        <Table
          rowKey="id"
          size="small"
          columns={columns}
          dataSource={data?.items}
          loading={isFetching}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: f.active ? 'Không có lần đổi nào khớp bộ lọc' : 'Chưa có lần đổi nào' }}
          pagination={{
            current: f.page,
            pageSize: GOLD_BAR_HISTORY_PAGE,
            total: data?.total ?? 0,
            showSizeChanger: false,
            showTotal: (t) => `${t.toLocaleString('vi-VN')} lần đổi`,
            onChange: f.setPage,
          }}
        />
      </Space>
    </Card>
  )
}
