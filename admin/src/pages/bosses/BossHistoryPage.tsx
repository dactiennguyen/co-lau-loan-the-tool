import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import {
  Alert,
  Button,
  Card,
  Descriptions,
  Drawer,
  Progress,
  Select,
  Space,
  Table,
  Tabs,
  Tag,
  Typography,
  type TableColumnsType,
} from 'antd'
import { EyeOutlined, ReloadOutlined } from '@ant-design/icons'
import { AdminEventsService, BOSS_HISTORY_PAGE } from '@/services/adminEvents.service'
import { FilterBar, FilterField } from '@/components/FilterBar'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { errorMessage } from '@/lib/apiError'
import { hpPercent, outcomeTag, tierRange } from '@/lib/bossHistory'
import { formatCount, formatDuration, formatTime } from '@/lib/format'
import { BRAND } from '@/theme'
import type { BossSession, BossSessionDetail } from '@/types'
import { TierTable } from './BossBoardPanel'

const SCHEMA = { spawn: 'number' } as const

/**
 * Boss › Lịch sử: mọi phiên boss thế giới đã xong (`GET /bosses/history`), mới nhất trước; server giữ mãi cả bảng, mọi bậc,
 * mọi dòng (khác game gốc, chủ game chọn 08/12). Bấm một dòng mở ngăn kéo chi tiết (`GET /bosses/history/{id}`); mã phiên
 * đang mở nằm trên URL (`?id=`), gửi link vẫn mở đúng phiên.
 */
export function BossHistoryPage() {
  const f = useUrlFilters(SCHEMA)
  const [sp, setSp] = useSearchParams()
  const openId = Number(sp.get('id')) || null
  const bosses = useQuery({ queryKey: ['admin-bosses'], queryFn: AdminEventsService.bosses })
  const { data, isFetching, refetch, error } = useQuery({
    queryKey: ['admin-boss-history', f.values, f.page],
    queryFn: () => AdminEventsService.bossHistory({ ...f.values, page: f.page }),
    placeholderData: (prev) => prev,
  })

  function setOpen(id: number | null) {
    setSp(
      (prev) => {
        const next = new URLSearchParams(prev)
        if (id == null) next.delete('id')
        else next.set('id', String(id))
        return next
      },
      { replace: true },
    )
  }

  const bossList = bosses.data ?? []
  // Một boss thế giới thì lọc chẳng để làm gì; vẫn hiện khi URL đã có bộ lọc (link cũ) để còn bỏ được.
  const showFilter = bossList.length > 1 || f.values.spawn != null

  const columns: TableColumnsType<BossSession> = [
    {
      title: 'Bắt đầu',
      key: 'at',
      width: 170,
      render: (_, s) => (
        <div style={{ lineHeight: 1.25 }}>
          <span className="num">{formatTime(s.started)}</span>
          <div>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              dài {formatDuration((s.ended - s.started) / 1000)}
            </Typography.Text>
          </div>
        </div>
      ),
    },
    {
      title: 'Boss',
      key: 'boss',
      render: (_, s) => (
        <div style={{ lineHeight: 1.25 }}>
          <div style={{ fontWeight: 600 }}>{s.bossName}</div>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {s.mapName}
          </Typography.Text>
        </div>
      ),
    },
    {
      title: 'Kết quả',
      key: 'outcome',
      render: (_, s) => {
        const o = outcomeTag(s.outcome)
        return (
          <Space orientation="vertical" size={0}>
            <Tag color={o.color}>{o.label}</Tag>
            {s.outcome !== 'killed' && (
              <Typography.Text type="secondary" style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
                còn {hpPercent(s.hp, s.maxHp)}% máu
              </Typography.Text>
            )}
          </Space>
        )
      },
    },
    {
      title: 'Kết liễu',
      key: 'killer',
      render: (_, s) =>
        s.killer ? (
          <div style={{ lineHeight: 1.25 }}>
            <Link to={`/players/${s.killer.id}`} onClick={(e) => e.stopPropagation()}>
              {s.killer.name}
            </Link>
            <div>
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                bậc {s.killer.tier}
              </Typography.Text>
            </div>
          </div>
        ) : (
          '—'
        ),
    },
    {
      title: 'Hạng 1 từng bậc',
      key: 'leaders',
      render: (_, s) =>
        s.leaders.length ? (
          <Space orientation="vertical" size={2}>
            {s.leaders.map((l) => (
              <span key={l.tier} style={{ whiteSpace: 'nowrap' }}>
                <Tag style={{ marginInlineEnd: 6 }}>{tierRange(l)}</Tag>
                <Link to={`/players/${l.id}`} onClick={(e) => e.stopPropagation()}>
                  {l.name}
                </Link>{' '}
                <Typography.Text type="secondary" className="num">
                  {formatCount(l.damage)}
                </Typography.Text>
              </span>
            ))}
          </Space>
        ) : (
          <Typography.Text type="secondary">Không ai gây sát thương</Typography.Text>
        ),
    },
    { title: 'Người tham gia', dataIndex: 'participants', align: 'right', render: (v: number) => <span className="num">{formatCount(v)}</span> },
    {
      title: '',
      key: 'act',
      width: 80,
      render: (_, s) => (
        <Button
          size="small"
          icon={<EyeOutlined />}
          onClick={(e) => {
            e.stopPropagation()
            setOpen(s.id)
          }}
        >
          Xem
        </Button>
      ),
    },
  ]

  return (
    <Card
      title="Mọi phiên boss thế giới đã xong, mới nhất trước"
      extra={
        <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
          Làm mới
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        {showFilter && (
          <FilterBar active={f.active} onReset={f.reset}>
            <FilterField label="Boss">
              <Select
                allowClear
                placeholder="Mọi boss"
                style={{ width: 240 }}
                loading={bosses.isLoading}
                value={f.values.spawn ?? null}
                onChange={(spawn) => f.set({ spawn: spawn ?? undefined })}
                options={bossList.map((b) => ({ value: b.spawn, label: `${b.name} · ${b.mapName}` }))}
              />
            </FilterField>
          </FilterBar>
        )}
        {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được lịch sử boss')} />}
        <Table
          rowKey="id"
          size="small"
          columns={columns}
          dataSource={data?.items}
          loading={isFetching}
          scroll={{ x: 'max-content' }}
          onRow={(s) => ({ onClick: () => setOpen(s.id), style: { cursor: 'pointer' } })}
          locale={{ emptyText: f.active ? 'Boss này chưa có phiên nào xong' : 'Chưa có phiên nào xong' }}
          pagination={{
            current: f.page,
            pageSize: BOSS_HISTORY_PAGE,
            total: data?.total ?? 0,
            showSizeChanger: false,
            showTotal: (t) => `${t.toLocaleString('vi-VN')} phiên`,
            onChange: f.setPage,
          }}
        />
      </Space>
      <SessionDrawer id={openId} onClose={() => setOpen(null)} />
    </Card>
  )
}

/** Chi tiết một phiên: đầu phiên (giờ, kết quả, kết liễu, máu), rồi mỗi bậc một thẻ với cả bảng. */
function SessionDrawer({ id, onClose }: { id: number | null; onClose: () => void }) {
  const q = useQuery({
    queryKey: ['admin-boss-session', id],
    queryFn: () => AdminEventsService.bossSession(id!),
    enabled: id != null,
    retry: false,
  })
  const s = q.data
  return (
    <Drawer
      title={s ? `${s.bossName} · ${formatTime(s.started)}` : 'Phiên boss'}
      open={id != null}
      onClose={onClose}
      size={860}
      destroyOnHidden
    >
      {q.error ? (
        <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được phiên này')} />
      ) : !s ? (
        <Table loading columns={[]} dataSource={[]} size="small" />
      ) : (
        <SessionDetail s={s} />
      )}
    </Drawer>
  )
}

function SessionDetail({ s }: { s: BossSessionDetail }) {
  const [picked, setPicked] = useState<string>()
  const o = outcomeTag(s.outcome)
  // Mặc định mở bậc đông người nhất, như bảng đang mở.
  const busiest = s.tiers.reduce<BossSessionDetail['tiers'][number] | undefined>((a, t) => (!a || t.count > a.count ? t : a), undefined)
  const active = picked ?? String(busiest?.tier ?? '')
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Descriptions size="small" bordered column={{ xs: 1, md: 2 }}>
        <Descriptions.Item label="Boss">
          {s.bossName} <Typography.Text type="secondary">· {s.mapName}</Typography.Text>
        </Descriptions.Item>
        <Descriptions.Item label="Kết quả">
          <Tag color={o.color}>{o.label}</Tag>
        </Descriptions.Item>
        <Descriptions.Item label="Bắt đầu">
          <span className="num">{formatTime(s.started)}</span>
        </Descriptions.Item>
        <Descriptions.Item label="Kết thúc">
          <span className="num">{formatTime(s.ended)}</span>{' '}
          <Typography.Text type="secondary">(dài {formatDuration((s.ended - s.started) / 1000)})</Typography.Text>
        </Descriptions.Item>
        <Descriptions.Item label="Kết liễu">
          {s.killer ? (
            <>
              <Link to={`/players/${s.killer.id}`}>{s.killer.name}</Link>{' '}
              <Typography.Text type="secondary">
                (bậc {s.killer.tier}, {formatCount(s.killer.damage)} sát thương)
              </Typography.Text>
            </>
          ) : (
            '—'
          )}
        </Descriptions.Item>
        <Descriptions.Item label="Máu còn">
          <Space orientation="vertical" size={0} style={{ width: '100%', minWidth: 160 }}>
            <Progress percent={hpPercent(s.hp, s.maxHp)} strokeColor={BRAND.error} size="small" />
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {formatCount(s.hp)} / {formatCount(s.maxHp)}
            </Typography.Text>
          </Space>
        </Descriptions.Item>
        <Descriptions.Item label="Người tham gia">{formatCount(s.participants)}</Descriptions.Item>
        <Descriptions.Item label="Phiên">
          <span className="num">
            #{s.id} · phiên {s.session} của lần chạy server
          </span>
        </Descriptions.Item>
      </Descriptions>
      {s.tiers.length ? (
        <Tabs
          size="small"
          activeKey={active}
          onChange={setPicked}
          items={s.tiers.map((t) => ({
            key: String(t.tier),
            label: (
              <span>
                Bậc {t.tier} · {tierRange(t)} <Tag style={{ marginInlineStart: 4 }}>{formatCount(t.count)}</Tag>
              </span>
            ),
            children: <TierTable tier={t} scrollY={520} />,
          }))}
        />
      ) : (
        <Typography.Text type="secondary">Phiên này không ai gây sát thương.</Typography.Text>
      )}
    </Space>
  )
}
