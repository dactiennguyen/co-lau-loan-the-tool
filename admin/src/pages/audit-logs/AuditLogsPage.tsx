import { useInfiniteQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Col, DatePicker, Row, Select, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { AdminAuditService } from '@/services/adminAudit.service'
import { JsonBlock } from '@/components/GameCells'
import { DebouncedInput, FilterBar, FilterField, TriState } from '@/components/FilterBar'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { formatTime, VN_TZ } from '@/lib/format'
import { errorMessage } from '@/lib/apiError'
import type { AuditRow } from '@/types'

const SCHEMA = { action: 'string', actor: 'string', target: 'string', ok: 'bool', from: 'number', to: 'number' } as const

/** Nhóm lệnh để lọc (tiền tố của `action`). */
const ACTION_GROUPS = [
  { value: 'admin.login', label: 'Đăng nhập' },
  { value: 'admin.account.', label: 'Tài khoản quản trị (tạo, khoá, đặt lại mật khẩu)' },
  { value: 'admin.password', label: 'Đổi mật khẩu của mình' },
  { value: 'player.', label: 'Người chơi (sửa, đẩy ra, thêm, xoá đồ)' },
  { value: 'account.', label: 'Tài khoản (khoá, mở khoá, đặt lại mật khẩu)' },
  { value: 'mail.send', label: 'Gửi thư' },
  { value: 'server.announce', label: 'Thông báo' },
  { value: 'market.remove', label: 'Gỡ tin Chợ trời' },
  { value: 'clan.', label: 'Sứ quân (cáo thị, đổi tên, giải tán)' },
  { value: 'boss.start', label: 'Gọi boss' },
  { value: 'map_boss.', label: 'Boss bản đồ (sửa, ra ngay)' },
  { value: 'events.', label: 'Sự kiện' },
  { value: 'gift_batch.', label: 'Lô mã quà tặng (tạo, đổi thời gian, ngừng, mở lại)' },
  { value: 'config.', label: 'Cấu hình (mọi mục)' },
  { value: 'config.drop_bands.', label: 'Cấu hình: đồ rơi theo cấp' },
  { value: 'config.mob_drops.', label: 'Cấu hình: đồ rơi từng quái' },
  { value: 'config.drop_quality.', label: 'Cấu hình: phẩm chất' },
  { value: 'config.shops.', label: 'Cấu hình: cửa hàng' },
  { value: 'config.kim_exchange.', label: 'Cấu hình: Đổi Kim' },
  { value: 'config.map_bosses.', label: 'Cấu hình: boss bản đồ (cả bảng)' },
  { value: 'config.mobs.', label: 'Cấu hình: chỉ số quái' },
  { value: 'config.quests.', label: 'Cấu hình: nhiệm vụ' },
  { value: 'config.maps.', label: 'Cấu hình: tên bản đồ' },
  { value: 'config.spawns.', label: 'Cấu hình: chỗ quái đứng' },
  { value: 'config.npcs.', label: 'Cấu hình: NPC' },
  { value: 'config.npc_menu.', label: 'Cấu hình: Menu NPC' },
  { value: 'config.portals.', label: 'Cấu hình: cổng' },
  { value: 'config.gift_codes.', label: 'Cấu hình: mã quà tặng' },
  { value: 'config.lucky_flip.', label: 'Cấu hình: Lật hình may mắn' },
  { value: 'config.spend_event.', label: 'Cấu hình: Mốc tiêu' },
  { value: 'config.topup_event.', label: 'Cấu hình: Mốc nạp' },
  { value: 'config.snow_event.', label: 'Cấu hình: Sự kiện Noel' },
  { value: 'config.smith.', label: 'Cấu hình: Pháp sư' },
  { value: 'config.crafts.', label: 'Cấu hình: Chế tạo' },
  { value: 'config.welfare.', label: 'Cấu hình: Phúc lợi' },
  { value: 'config.daily.', label: 'Cấu hình: Nhiệm vụ hằng ngày' },
  { value: 'config.world_bosses.', label: 'Cấu hình: Boss thế giới' },
  { value: 'config.battle.', label: 'Cấu hình: Luật trận' },
  { value: 'config.mob_ai.', label: 'Cấu hình: Độ khôn quái' },
  { value: 'config.character.', label: 'Cấu hình: Chỉ số nhân vật' },
  { value: 'config.elements.', label: 'Cấu hình: Hệ số theo hệ' },
  { value: 'config.item_groups.', label: 'Cấu hình: Nhóm vật phẩm' },
  { value: 'config.pets.', label: 'Cấu hình: Thú cưng' },
  { value: 'config.exp_potions.', label: 'Cấu hình: Bình kinh nghiệm' },
  { value: 'config.auto.', label: 'Cấu hình: Giờ tự động' },
  { value: 'config.activity.', label: 'Cấu hình: Điểm năng động' },
  { value: 'config.arena.', label: 'Cấu hình: Đấu Trường' },
  { value: 'config.clan_camp.', label: 'Cấu hình: Doanh Trại sứ quân' },
  { value: 'config.clan_raid.', label: 'Cấu hình: Tiễu phỉ' },
  { value: 'config.clan_core.', label: 'Cấu hình: Luật chung sứ quân' },
  { value: 'config.clan_rules.', label: 'Cấu hình: Từ cấm, thưởng Bạch Hổ sứ quân' },
  { value: 'config.clan_siege.', label: 'Cấu hình: 12 châu' },
  { value: 'config.clan_war.', label: 'Cấu hình: Tranh Bá Sứ Quân' },
  { value: 'config.trials.', label: 'Cấu hình: Vượt Tháp' },
  { value: 'config.profile.', label: 'Cấu hình: Đổi tên, ngoại hình' },
  { value: 'config.ground.', label: 'Cấu hình: Đồ rơi trên đất' },
  { value: 'config.open.', label: 'Cấu hình: Mở hộp' },
  { value: 'config.gear.', label: 'Cấu hình: Trang bị, cường hoá' },
  { value: 'config.level_exp.', label: 'Cấu hình: Bảng EXP' },
  { value: 'config.level_mail.', label: 'Cấu hình: Quà lên cấp' },
  { value: 'config.luyen_nguc.', label: 'Cấu hình: Luyện Ngục' },
  { value: 'config.market.', label: 'Cấu hình: Chợ trời' },
  { value: 'config.donate.', label: 'Cấu hình: Nạp Kim' },
  { value: 'config.referral.', label: 'Cấu hình: Mã giới thiệu' },
  { value: 'config.gold_bar.', label: 'Cấu hình: Thanh vàng' },
  { value: 'config.alerts.', label: 'Cấu hình: Ngưỡng cảnh báo' },
]

const PAGE = 50

const ACTION: Record<string, string> = {
  'admin.login': 'Đăng nhập',
  'admin.bootstrap': 'Tạo tài khoản quản trị đầu tiên',
  'admin.refresh.reuse': 'Phiên bị dùng lại (huỷ lần đăng nhập)',
  'admin.password': 'Đổi mật khẩu của mình',
  'admin.account.create': 'Tạo tài khoản quản trị',
  'admin.account.lock': 'Khoá tài khoản quản trị',
  'admin.account.unlock': 'Mở khoá tài khoản quản trị',
  'admin.account.password': 'Đặt lại mật khẩu quản trị',
  'mail.send': 'Gửi thư',
  'player.kick': 'Đẩy ra',
  'player.edit': 'Sửa nhân vật',
  'player.items.add': 'Thêm đồ vào túi',
  'player.items.remove': 'Xoá đồ của nhân vật',
  'player.items.lock': 'Khoá, mở khoá đồ của nhân vật',
  'player.pin_unlock': 'Gỡ khoá đồ',
  'player.trial_reset': 'Cho leo lại Vượt Tháp',
  'account.lock': 'Khoá tài khoản',
  'account.unlock': 'Mở khoá',
  'account.clone': 'Đánh dấu clone',
  'account.password': 'Đặt lại mật khẩu người chơi',
  'server.announce': 'Thông báo',
  'market.remove': 'Gỡ tin Chợ trời',
  'referral.remove': 'Gỡ người giới thiệu',
  'clan.notice': 'Sửa cáo thị sứ quân',
  'clan.rename': 'Đổi tên sứ quân',
  'clan.disband': 'Giải tán sứ quân',
  'clan.raid_refund': 'Trả lượt Tiễu phỉ / Phỉ tướng',
  'clan.disband_cancel': 'Huỷ giải tán sứ quân',
  'clan.tactic': 'Đặt cấp Binh pháp',
  'boss.start': 'Gọi boss',
  'map_boss.edit': 'Sửa boss bản đồ',
  'map_boss.respawn': 'Boss bản đồ ra ngay',
  'events.set': 'Đổi sự kiện',
  'events.schedule.add': 'Thêm sự kiện',
  'events.schedule.edit': 'Sửa sự kiện',
  'events.schedule.delete': 'Xoá sự kiện',
  'gift_batch.create': 'Tạo lô mã quà tặng',
  'gift_batch.edit': 'Ngừng, mở lại lô mã',
  'gift_batch.time': 'Đổi thời gian lô mã',
}

const CONFIG_NAME: Record<string, string> = {
  drop_bands: 'đồ rơi theo cấp',
  mob_drops: 'đồ rơi từng quái',
  drop_quality: 'phẩm chất',
  shops: 'cửa hàng',
  kim_exchange: 'Đổi Kim',
  map_bosses: 'boss bản đồ',
  mobs: 'chỉ số quái',
  quests: 'nhiệm vụ',
  maps: 'tên bản đồ',
  spawns: 'chỗ quái đứng',
  npcs: 'NPC',
  npc_menu: 'Menu NPC',
  portals: 'cổng',
  gift_codes: 'mã quà tặng',
  lucky_flip: 'Lật hình may mắn',
  spend_event: 'Mốc tiêu',
  topup_event: 'Mốc nạp',
  snow_event: 'Sự kiện Noel',
  smith: 'Pháp sư',
  crafts: 'Chế tạo',
  welfare: 'Phúc lợi',
  daily: 'Nhiệm vụ hằng ngày',
  world_bosses: 'Boss thế giới',
  battle: 'Luật trận',
  mob_ai: 'Độ khôn quái',
  character: 'Chỉ số nhân vật',
  elements: 'Hệ số theo hệ',
  item_groups: 'Nhóm vật phẩm',
  pets: 'thú cưng',
  exp_potions: 'Bình kinh nghiệm',
  auto: 'Giờ tự động',
  activity: 'Điểm năng động',
  arena: 'Đấu Trường',
  clan_camp: 'Doanh Trại sứ quân',
  clan_raid: 'Tiễu phỉ',
  clan_siege: '12 châu',
  clan_war: 'Tranh Bá Sứ Quân',
  trials: 'Vượt Tháp',
  profile: 'Đổi tên, ngoại hình',
  ground: 'đồ rơi trên đất',
  clan_rules: 'từ cấm, thưởng Bạch Hổ sứ quân',
  clan_core: 'luật chung sứ quân',
  referral: 'Mã giới thiệu',
}

function actionName(v: string): string {
  if (ACTION[v]) return ACTION[v]
  const m = v.match(/^config\.([a-z_]+)\.(set|reset|restore)$/)
  if (m) return `Cấu hình ${CONFIG_NAME[m[1]] ?? m[1]}: ${{ set: 'áp dụng', reset: 'về mặc định', restore: 'quay lại bản cũ' }[m[2]]}`
  return v
}

export function AuditLogsPage() {
  const f = useUrlFilters(SCHEMA)
  const q = useInfiniteQuery({
    queryKey: ['admin-audit', f.values],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => AdminAuditService.list({ ...f.values, limit: PAGE, offset: pageParam }),
    getNextPageParam: (last) => {
      const next = last.offset + last.items.length
      return next < last.total ? next : undefined
    },
  })
  const rows = q.data?.pages.flatMap((p) => p.items) ?? []

  const columns: TableColumnsType<AuditRow> = [
    { title: '#', dataIndex: 'id', width: 70, align: 'right' },
    { title: 'Lúc', dataIndex: 'at', width: 160, render: (v: number) => <span className="num">{formatTime(v)}</span> },
    { title: 'Ai', dataIndex: 'actor', render: (v: string) => <Typography.Text code>{v}</Typography.Text> },
    { title: 'Lệnh', dataIndex: 'action', render: (v: string) => actionName(v) },
    { title: 'Đối tượng', dataIndex: 'target', render: (v: string | null) => (v ? <Typography.Text code>{v}</Typography.Text> : '—') },
    {
      title: 'Kết quả',
      key: 'ok',
      render: (_, r) =>
        r.ok ? <Tag color="green">Xong</Tag> : <Tag color="red">{(r.result as { error?: string } | null)?.error ?? 'Bị từ chối'}</Tag>,
    },
  ]

  return (
    <Card
      title="Mọi lệnh ghi, kể cả lệnh bị từ chối"
      extra={
        <Button icon={<ReloadOutlined />} loading={q.isFetching && !q.isFetchingNextPage} onClick={() => q.refetch()}>
          Làm mới
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <FilterBar active={f.active} onReset={f.reset} extra={<Typography.Text type="secondary">{q.data?.pages[0]?.total.toLocaleString('vi-VN') ?? '—'} dòng</Typography.Text>}>
          <FilterField label="Lệnh">
            <Select
              allowClear
              placeholder="Mọi lệnh"
              style={{ width: 240 }}
              value={f.values.action}
              onChange={(action) => f.set({ action })}
              options={ACTION_GROUPS}
            />
          </FilterField>
          <FilterField label="Ai">
            <DebouncedInput value={f.values.actor} onChange={(actor) => f.set({ actor })} placeholder="tên đăng nhập" width={170} />
          </FilterField>
          <FilterField label="Đối tượng">
            <DebouncedInput value={f.values.target} onChange={(target) => f.set({ target })} placeholder="character:12" width={170} />
          </FilterField>
          <FilterField label="Kết quả">
            <TriState value={f.values.ok} onChange={(ok) => f.set({ ok })} yes="Xong" no="Bị từ chối" />
          </FilterField>
          <FilterField label="Khoảng ngày">
            <DatePicker.RangePicker
              format="DD/MM/YYYY"
              value={[
                f.values.from != null ? dayjs(dayjs(f.values.from).tz(VN_TZ).format('YYYY-MM-DD')) : null,
                f.values.to != null ? dayjs(dayjs(f.values.to - 1).tz(VN_TZ).format('YYYY-MM-DD')) : null,
              ]}
              onChange={(r) =>
                // Ngày theo giờ Việt Nam như cột Lúc: từ 00:00 ngày đầu tới hết ngày cuối.
                f.set({
                  from: r?.[0] ? dayjs.tz(r[0].format('YYYY-MM-DD'), VN_TZ).valueOf() : undefined,
                  to: r?.[1] ? dayjs.tz(r[1].format('YYYY-MM-DD'), VN_TZ).add(1, 'day').valueOf() : undefined,
                })
              }
            />
          </FilterField>
        </FilterBar>
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được lịch sử thao tác')} />}
        <Table
          size="small"
          rowKey="id"
          columns={columns}
          dataSource={rows}
          loading={q.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: f.active ? 'Không có dòng nào khớp bộ lọc' : 'Chưa có thao tác nào' }}
          expandable={{
            expandedRowRender: (r) => (
              <Row gutter={16}>
                <Col xs={24} md={12}>
                  <Typography.Text type="secondary">Request</Typography.Text>
                  <JsonBlock value={r.request} />
                </Col>
                <Col xs={24} md={12}>
                  <Typography.Text type="secondary">Kết quả</Typography.Text>
                  <JsonBlock value={r.result} />
                </Col>
              </Row>
            ),
          }}
        />
        {q.hasNextPage && (
          <Button loading={q.isFetchingNextPage} onClick={() => q.fetchNextPage()}>
            Tải thêm
          </Button>
        )}
      </Space>
    </Card>
  )
}
