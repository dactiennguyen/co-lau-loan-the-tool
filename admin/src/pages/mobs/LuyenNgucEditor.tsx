import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Form, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { BarChartOutlined, GiftOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { CONFIG_KEY, type ConfigDraft } from '@/hooks/useConfigDraft'
import { useWorldRefs } from '@/hooks/useWorldRefs'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import { mutate } from '@/pages/drops/BandsEditor'
import { PinnedFields, num } from '@/pages/rules/parts'
import { AdminConfigService } from '@/services/adminConfig.service'
import type { MobStats, SpawnDef } from '@/types'
import type { LuyenNgucRules } from '@/types/rules'
import type { MobDropSummary } from './MobsPage'

/** Giới hạn kiểm của server (`luyen_nguc::problems`). */
const PERCENT_MAX = 10_000

/** Quái đứng ở một tầng Luyện Ngục (`luyen_nguc::floor_mob`), theo chỗ đứng đang chạy. */
export function useLuyenNgucMobs(rules: LuyenNgucRules | null | undefined): Set<number> {
  const spawns = useQuery({
    queryKey: [CONFIG_KEY, 'spawns'],
    queryFn: () => AdminConfigService.get<SpawnDef[]>('spawns'),
    staleTime: 60_000,
  })
  return useMemo(() => {
    const maps = new Set((rules?.floors ?? []).map(([m]) => m))
    return new Set((spawns.data?.value ?? []).filter((s) => maps.has(s.map)).map((s) => s.mob))
  }, [rules, spawns.data])
}

const times = (pct: number) => `x${num(pct / 100)}`

/**
 * Luyện Ngục (khoá `luyen_nguc`, `[luyen_nguc]` của world.toml): % EXP, % Xu, % bảng rơi theo cấp riêng cho quái ở Luyện
 * Ngục 1–4; tab "Luyện Ngục" của Quái & đồ rơi. Chỉ số, EXP, Xu, đồ rơi riêng của từng con sửa ở tab Chỉ số quái và Đồ rơi
 * riêng của quái (quái Luyện Ngục là loại riêng, không đứng ở bản đồ khác). Tầng chỉ hiện: sửa trong world.toml.
 */
export function LuyenNgucEditor({
  cfg,
  mobs,
  drops,
  onStats,
  onDrops,
}: {
  cfg: ConfigDraft<LuyenNgucRules>
  mobs: MobStats[] | null
  drops: (id: number) => MobDropSummary
  onStats: () => void
  onDrops: (id: number) => void
}) {
  const refs = useWorldRefs()
  const ids = useLuyenNgucMobs(cfg.draft)
  const rows = useMemo(() => (mobs ?? []).filter((m) => ids.has(m.id)).sort((a, b) => a.level - b.level || a.id - b.id), [mobs, ids])
  const set = (fn: (d: LuyenNgucRules) => void) => mutate(cfg, fn)
  if (cfg.query.error) return <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />
  const r = cfg.draft
  if (r == null) return null
  const bandText =
    r.band_drop_percent === 0
      ? 'không rơi đồ của bảng rơi theo cấp (chỉ rơi đồ riêng của từng con)'
      : r.band_drop_percent === 100
        ? 'rơi theo bảng rơi theo cấp như quái ngoài cùng cấp'
        : `mỗi dòng của bảng rơi theo cấp ra ${times(r.band_drop_percent)} so với quái ngoài (tối đa 100%)`

  const columns: TableColumnsType<MobStats> = [
    { title: 'Mã', dataIndex: 'id', width: 70 },
    { title: 'Tên', dataIndex: 'name', render: (v: string) => <Typography.Text strong>{v}</Typography.Text> },
    { title: 'Cấp', dataIndex: 'level', width: 70, align: 'right' },
    {
      title: 'EXP của quái',
      dataIndex: 'exp',
      width: 110,
      align: 'right',
      render: (v: number | null) => (v == null ? <Typography.Text type="secondary">tự tính</Typography.Text> : formatCount(v)),
    },
    {
      title: 'Xu → nhận',
      key: 'xu',
      width: 120,
      align: 'right',
      render: (_, m) => `${formatCount(m.xu)} → ${formatCount(Math.floor((m.xu * r.xu_percent) / 100))}`,
    },
    {
      title: 'Đồ rơi riêng',
      key: 'drops',
      render: (_, m) => {
        const d = drops(m.id)
        return d.rows.length ? <Tag color={d.edited ? 'gold' : 'blue'}>{d.rows.length} dòng</Tag> : <Typography.Text type="secondary">không có</Typography.Text>
      },
    },
    {
      title: '',
      key: 'act',
      width: 150,
      render: (_, m) => (
        <Button size="small" icon={<GiftOutlined />} onClick={() => onDrops(m.id)}>
          Sửa đồ rơi
        </Button>
      ),
    },
  ]

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Ba hệ số dưới đây chỉ áp cho quái đứng ở các tầng Luyện Ngục, quái ngoài không đổi. Lưu xong có tác dụng từ trận sau, không
        cần khởi động lại server hay bản client mới. EXP, Xu, chỉ số và đồ rơi riêng của từng con sửa ở tab Chỉ số quái và Đồ rơi
        riêng của quái (quái Luyện Ngục là loại riêng, sửa không ảnh hưởng bản đồ khác).
      </Typography.Paragraph>
      <Explain title="Người chơi thấy">
        Thắng quái ở Luyện Ngục được EXP {times(r.exp_percent)} và Xu {times(r.xu_percent)} so với cùng con quái ở ngoài (EXP còn nhân
        tiếp Tăng Kinh Nghiệm, thú cưng và sự kiện); đồ rơi: {bandText}.
      </Explain>
      <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(240px, 1fr))', columnGap: 24 }}>
        <Form.Item label="% EXP" extra={`= ${times(r.exp_percent)}; 100 là như quái ngoài, 1–${num(PERCENT_MAX, 0)}`}>
          <IntInput min={1} max={PERCENT_MAX} width={130} suffix="%" value={r.exp_percent} onChange={(v) => set((d) => void (d.exp_percent = v))} />
        </Form.Item>
        <Form.Item label="% Xu" extra={`= ${times(r.xu_percent)}; Xu của quái và điểm Thanh vàng của thỏi vàng, 0 là không có Xu, không có điểm`}>
          <IntInput max={PERCENT_MAX} width={130} suffix="%" value={r.xu_percent} onChange={(v) => set((d) => void (d.xu_percent = v))} />
        </Form.Item>
        <Form.Item
          label="% tỉ lệ rơi theo bảng cấp"
          extra="Nhân tỉ lệ mỗi dòng của Bảng rơi theo cấp (sau % sự kiện, tối đa 100%); 0 là tắt, chỉ rơi đồ riêng của quái"
        >
          <IntInput max={PERCENT_MAX} width={130} suffix="%" value={r.band_drop_percent} onChange={(v) => set((d) => void (d.band_drop_percent = v))} />
        </Form.Item>
      </Form>
      <PinnedFields
        rows={[
          {
            label: 'Tầng',
            value: r.floors.map(([m, f]) => `${refs.mapName(m)}: nhẫn tầng ${f}`).join(' · '),
            why: 'Bản đồ nào cần Nhẫn Luyện Ngục tầng nào đi cùng bản đồ và nhẫn của Ghép Nhẫn, nên chỉ đổi trong world.toml.',
          },
        ]}
      />
      <Space wrap style={{ justifyContent: 'space-between', width: '100%' }}>
        <Typography.Title level={5} style={{ margin: 0 }}>
          Quái Luyện Ngục ({rows.length})
        </Typography.Title>
        <Button icon={<BarChartOutlined />} onClick={onStats}>
          Sửa chỉ số, EXP, Xu (tab Chỉ số quái)
        </Button>
      </Space>
      <Table rowKey="id" size="small" dataSource={rows} columns={columns} pagination={false} scroll={{ x: 'max-content' }} />
    </Space>
  )
}
