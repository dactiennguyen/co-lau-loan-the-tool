import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Space, Table, Tabs, Typography } from 'antd'
import { ReloadOutlined, TrophyOutlined } from '@ant-design/icons'
import { OnlineTag } from '@/components/GameCells'
import { AdminWorldService } from '@/services/adminWorld.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { GAME } from '@/theme'

/** Mã tab Danh vọng của server (`ranking::FAME`, docs/rules/ranking.md). */
const FAME_TAB = 11

/** Bảng xếp hạng như người chơi thấy trong game (top 100 mỗi tab). */
export function RankingPage() {
  const [tab, setTab] = useState(0)
  const q = useQuery({ queryKey: ['admin-ranking', tab], queryFn: () => AdminWorldService.ranking(tab) })
  const tabs = q.data?.tabs ?? []
  const current = tabs.find((t) => t.id === tab)
  return (
    <Card
      title="Bảng xếp hạng"
      extra={
        <Button icon={<ReloadOutlined />} loading={q.isFetching} onClick={() => void q.refetch()}>
          Tải lại
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Tabs
          activeKey={String(tab)}
          onChange={(k) => setTab(Number(k))}
          items={(tabs.length ? tabs : [{ id: 0, name: 'Cao thủ' }]).map((t) => ({ key: String(t.id), label: t.name }))}
        />
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được bảng xếp hạng')} />}
        {current?.empty && (
          <Alert type="info" showIcon title={`Tab ${current.name} chưa có dữ liệu: server chưa có tính năng này nên bảng luôn trống.`} />
        )}
        <Typography.Text type="secondary">Bằng điểm thì ai đạt trước xếp trên.</Typography.Text>
        <Table
          rowKey="id"
          size="small"
          loading={q.isLoading}
          dataSource={q.data?.rows ?? []}
          pagination={{ pageSize: 50, size: 'small', showSizeChanger: false }}
          locale={{ emptyText: 'Chưa ai có tên trong bảng' }}
          scroll={{ x: 'max-content' }}
          columns={[
            {
              title: 'Hạng',
              dataIndex: 'rank',
              width: 80,
              render: (v: number) =>
                v <= 3 ? (
                  <Space size={4}>
                    <TrophyOutlined style={{ color: GAME.medal[v - 1] }} aria-hidden />
                    <strong>{v}</strong>
                  </Space>
                ) : (
                  <span className="num">{v}</span>
                ),
            },
            {
              title: current?.clans ? 'Sứ quân' : 'Nhân vật',
              dataIndex: 'name',
              render: (v: string, r) => <Link to={current?.clans ? `/clans/${r.id}` : `/players/${r.id}`}>{v}</Link>,
            },
            {
              title: current?.column ?? 'Giá trị',
              dataIndex: 'value',
              width: 120,
              align: 'right',
              render: (v: number) =>
                current?.id === FAME_TAB ? (
                  <strong className="num" style={{ color: GAME.fame }}>
                    {formatCount(v)}
                  </strong>
                ) : (
                  <span className="num">{formatCount(v)}</span>
                ),
            },
            { title: 'Đạt lúc', dataIndex: 'at', width: 170, render: (v: number) => (v ? formatTime(v) : '—') },
            { title: '', key: 'on', width: 110, render: (_, r) => (current?.clans ? null : <OnlineTag online={r.online} />) },
          ]}
        />
      </Space>
    </Card>
  )
}
