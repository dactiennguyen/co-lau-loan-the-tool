import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App, Button, Card, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { PAGE_SIZE } from '@/lib/constants'
import { DeleteOutlined, ReloadOutlined } from '@ant-design/icons'
import { AdminMarketService } from '@/services/adminMarket.service'
import { ItemLinesCell, ItemNameCell } from '@/components/GameCells'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import type { Listing } from '@/types'
import { BRAND } from '@/theme'

export function MarketPage() {
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const { data, isFetching, refetch } = useQuery({
    queryKey: ['admin-market', page],
    queryFn: () => AdminMarketService.list(page),
    placeholderData: (prev) => prev,
  })
  const remove = useMutation({
    mutationFn: AdminMarketService.remove,
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['admin-market'] }),
  })

  function confirmRemove(l: Listing) {
    modal.confirm({
      title: 'Gỡ tin Chợ trời?',
      content: `${l.item.name} ×${l.item.qty} của ${l.seller} (giá ${formatCount(l.price)} Xu). Món được gửi trả về hòm thư người bán.`,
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
      title: 'Giá (Xu)',
      dataIndex: 'price',
      align: 'right',
      sorter: (a, b) => a.price - b.price,
      render: (v: number) => <Typography.Text strong style={{ color: BRAND.primaryHover }}>{formatCount(v)}</Typography.Text>,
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
        <Button size="small" danger icon={<DeleteOutlined />} onClick={() => confirmRemove(l)}>
          Gỡ
        </Button>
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
      <Table
        rowKey="id"
        columns={columns}
        dataSource={data?.items}
        loading={isFetching}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Chợ trống' }}
        pagination={{
          current: page,
          pageSize: PAGE_SIZE,
          total: data?.total ?? 0,
          showSizeChanger: false,
          showTotal: (t) => `${t.toLocaleString('vi-VN')} tin`,
          onChange: setPage,
        }}
      />
    </Card>
  )
}
