import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Alert, App, Button, Card, Segmented, Space, Table, Tag, type TableColumnsType } from 'antd'
import { PAGE_SIZE } from '@/lib/constants'
import { DeleteOutlined, ReloadOutlined } from '@ant-design/icons'
import { AdminMarketService } from '@/services/adminMarket.service'
import { ItemLinesCell, ItemNameCell, MONEY, Money } from '@/components/GameCells'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import type { Listing } from '@/types'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { DebouncedInput, FilterBar, FilterField, RangeInput, TriState } from '@/components/FilterBar'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { Guarded } from '@/components/Guarded'

const SCHEMA = {
  item: 'number',
  seller: 'string',
  minPrice: 'number',
  maxPrice: 'number',
  expired: 'bool',
  sort: 'string',
  currency: 'string',
} as const

/** Lọc theo tiền của giá (bán bằng Ken: khác game gốc, chủ game chọn 13/12). */
const CURRENCIES = [
  { value: '', label: 'Mọi tiền' },
  { value: 'xu', label: 'Xu' },
  { value: 'luong', label: 'Ken' },
]

export function MarketPage() {
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const f = useUrlFilters(SCHEMA)
  const sort = f.values.sort
  const itemNames = useItemNames(f.values.item != null ? [f.values.item] : [])
  const { data, isFetching, refetch, error } = useQuery({
    queryKey: ['admin-market', f.values, f.page],
    queryFn: () => AdminMarketService.list({ ...f.values, page: f.page }),
    placeholderData: (prev) => prev,
  })
  const remove = useMutation({
    mutationFn: AdminMarketService.remove,
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['admin-market'] }),
  })

  function confirmRemove(l: Listing) {
    modal.confirm({
      title: 'Gỡ tin Chợ trời?',
      content: `${l.item.name} ×${l.item.qty} của ${l.seller} (giá ${formatCount(l.price)} ${MONEY[l.currency].label}). Món được gửi trả về hòm thư người bán.`,
      okText: 'Gỡ',
      okButtonProps: { danger: true },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          const r = await remove.mutateAsync(l.id)
          message.success(r.mailed ? `Đã gỡ, món đã gửi về hòm thư ${l.seller}` : 'Đã gỡ; người bán đã có thư trả món từ trước')
        } catch (err) {
          message.error(errorMessage(err, 'Gỡ thất bại'))
        }
      },
    })
  }

  const columns: TableColumnsType<Listing> = [
    { title: 'Tin', dataIndex: 'id', width: 80, align: 'right' },
    { title: 'Món', key: 'item', render: (_, l) => <ItemNameCell it={l.item} /> },
    { title: 'Chỉ số', key: 'lines', render: (_, l) => <ItemLinesCell it={l.item} /> },
    {
      title: 'Giá',
      dataIndex: 'price',
      key: 'price',
      align: 'right',
      sorter: true,
      sortOrder: sort === 'price' ? 'ascend' : sort === '-price' ? 'descend' : null,
      render: (v: number, l) => <Money kind={l.currency} value={v} label />,
    },
    { title: 'Người bán', key: 'seller', render: (_, l) => <Link to={`/players/${l.sellerId}`}>{l.seller}</Link> },
    { title: 'Đăng lúc', dataIndex: 'listedAt', render: formatTime },
    {
      title: 'Hết hạn',
      key: 'exp',
      render: (_, l) => (l.expired ? <Tag color="red">{formatTime(l.expiresAt)}</Tag> : formatTime(l.expiresAt)),
    },
    {
      title: '',
      key: 'act',
      width: 80,
      render: (_, l) => (
        <Guarded need="commands.edit">
          <Button size="small" danger icon={<DeleteOutlined />} onClick={() => confirmRemove(l)}>
            Gỡ
          </Button>
        </Guarded>
      ),
    },
  ]

  return (
    <Card
      title="Tin đang bán (gồm cả tin hết hạn chưa trả về)"
      extra={
        <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
          Làm mới
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <FilterBar active={f.active} onReset={f.reset}>
          <FilterField label="Món">
            <ItemSelect
              names={itemNames}
              value={f.values.item ?? null}
              onChange={(item) => f.set({ item })}
              placeholder="Mọi món"
              style={{ width: 240 }}
            />
          </FilterField>
          {f.values.item != null && (
            <Button type="link" style={{ padding: 0 }} onClick={() => f.set({ item: undefined })}>
              Bỏ món
            </Button>
          )}
          <FilterField label="Người bán">
            <DebouncedInput search value={f.values.seller} onChange={(seller) => f.set({ seller })} placeholder="Tiền tố tên…" width={200} />
          </FilterField>
          <FilterField label="Tiền">
            <Segmented value={f.values.currency ?? ''} options={CURRENCIES} onChange={(v) => f.set({ currency: v ? String(v) : undefined })} />
          </FilterField>
          <FilterField label="Giá">
            <RangeInput min={f.values.minPrice} max={f.values.maxPrice} step={1000} onChange={(minPrice, maxPrice) => f.set({ minPrice, maxPrice })} />
          </FilterField>
          <FilterField label="Hạn">
            <TriState value={f.values.expired} onChange={(expired) => f.set({ expired })} yes="Đã hết hạn" no="Còn hạn" />
          </FilterField>
        </FilterBar>
        {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được Chợ trời')} />}
        <Table
          rowKey="id"
          size="small"
          columns={columns}
          dataSource={data?.items}
          loading={isFetching}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: f.active ? 'Không có tin nào khớp bộ lọc' : 'Chợ trống' }}
          onChange={(_, __, sorter) => {
            const s = Array.isArray(sorter) ? sorter[0] : sorter
            const next = s?.columnKey === 'price' && s.order ? (s.order === 'ascend' ? 'price' : '-price') : undefined
            if (next !== sort) f.set({ sort: next })
          }}
          pagination={{
            current: f.page,
            pageSize: PAGE_SIZE,
            total: data?.total ?? 0,
            showSizeChanger: false,
            showTotal: (t) => `${t.toLocaleString('vi-VN')} tin`,
            onChange: f.setPage,
          }}
        />
      </Space>
    </Card>
  )
}
