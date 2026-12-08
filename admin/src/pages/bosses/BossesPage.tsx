import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App, Button, Card, Progress, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { ThunderboltOutlined } from '@ant-design/icons'
import { AdminEventsService } from '@/services/adminEvents.service'
import { LIVE_MS } from '@/hooks/useStatusQueries'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import type { Boss, WorldBossDef } from '@/types'
import { WorldBossConfig } from './WorldBossConfig'
import { BossBoardPanel } from './BossBoardPanel'
import { BRAND } from '@/theme'
import { Guarded } from '@/components/Guarded'
import { BOSS_PHASE } from '@/lib/bossHistory'

const PHASE: Record<Boss['phase'], { label: string; color: string }> = BOSS_PHASE

const useBosses = () => useQuery({ queryKey: ['admin-bosses'], queryFn: AdminEventsService.bosses, refetchInterval: LIVE_MS })

/** Tab "Cấu hình boss thế giới" (khoá `world_bosses`): lịch, máu, thưởng; bảng trạng thái chỉ để đối chiếu. */
export function WorldBossConfigPage() {
  const { data } = useBosses()
  const cfg = useConfigDraft<WorldBossDef[]>('world_bosses')
  useLeaveGuard(cfg.dirty)
  return (
    <Card>
      <WorldBossConfig cfg={cfg} live={data} />
    </Card>
  )
}

/** Tab "Boss thế giới": trạng thái từng boss (tự làm mới), mở một dòng xem bảng sát thương, gọi boss ra ngoài lịch. */
export function BossesPage() {
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const { data, isLoading } = useBosses()
  const start = useMutation({
    mutationFn: AdminEventsService.startBoss,
    onSettled: () => setTimeout(() => queryClient.invalidateQueries({ queryKey: ['admin-bosses'] }), 500),
  })

  function confirmStart(b: Boss) {
    modal.confirm({
      title: `Gọi ${b.name} ra ngay?`,
      content: `Mở phiên mới ở ${b.mapName} ngoài lịch, kéo dài ${b.openMins} phút; cả server nhận thông báo như lúc tới giờ. Sau đó lịch thường chạy lại.`,
      okText: 'Gọi ra',
      okButtonProps: { danger: true },
      cancelText: 'Huỷ',
      onOk: async () => {
        try {
          await start.mutateAsync(b.spawn)
          message.success(`${b.name} sẽ xuất hiện trong giây lát`)
        } catch (err) {
          message.error(errorMessage(err, 'Không gọi được boss'))
        }
      },
    })
  }

  const columns: TableColumnsType<Boss> = [
    {
      title: 'Boss',
      key: 'n',
      render: (_, b) => (
        <div style={{ lineHeight: 1.25 }}>
          <div style={{ fontWeight: 600 }}>{b.name}</div>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {b.mapName} · spawn {b.spawn}
          </Typography.Text>
        </div>
      ),
    },
    { title: 'Lịch', key: 'd', render: (_, b) => (b.daily ? `${b.daily} hằng ngày, ${b.openMins} phút` : 'luôn mở, hồi sinh') },
    { title: 'Trạng thái', key: 'p', render: (_, b) => <Tag color={PHASE[b.phase].color}>{PHASE[b.phase].label}</Tag> },
    {
      title: 'Máu',
      key: 'hp',
      width: 220,
      render: (_, b) => (
        <Space orientation="vertical" size={0} style={{ width: '100%' }}>
          <Progress percent={b.maxHp ? Math.round((b.hp / b.maxHp) * 100) : 0} strokeColor={BRAND.error} size="small" />
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {formatCount(b.hp)} / {formatCount(b.maxHp)}
          </Typography.Text>
        </Space>
      ),
    },
    { title: 'Người (đang đánh)', key: 'pl', align: 'right', render: (_, b) => `${formatCount(b.players)} (${formatCount(b.fighting)})` },
    {
      title: 'Thời gian',
      key: 't',
      render: (_, b) =>
        b.phase === 'open' ? `mở ${formatTime(b.started)}${b.endsAt ? `, hết ${formatTime(b.endsAt)}` : ''}` : `lần tới ${formatTime(b.nextOpen)}`,
    },
    {
      title: '',
      key: 'act',
      render: (_, b) => (
        <Guarded need="events.edit">
          <Button size="small" icon={<ThunderboltOutlined />} disabled={b.phase === 'open'} onClick={() => confirmStart(b)}>
            Gọi ra ngay
          </Button>
        </Guarded>
      ),
    },
  ]

  return (
    <Card size="small" title="Trạng thái" extra={<Typography.Text type="secondary">tự làm mới mỗi 5 giây</Typography.Text>}>
      <Table
        rowKey="spawn"
        columns={columns}
        dataSource={data}
        loading={isLoading}
        pagination={false}
        scroll={{ x: 1100 }}
        // Mở một dòng: sát thương từng bậc của phiên, tự làm mới như bảng trên.
        expandable={{
          expandedRowRender: (b) => <BossBoardPanel spawn={b.spawn} />,
          rowExpandable: (b) => b.session > 0,
        }}
        locale={{ emptyText: 'Dữ liệu thế giới không có boss' }}
      />
    </Card>
  )
}
