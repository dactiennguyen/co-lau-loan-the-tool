import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Form, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { BarChartOutlined, EyeOutlined, GiftOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { CONFIG_KEY, type ConfigDraft } from '@/hooks/useConfigDraft'
import { useWorldRefs } from '@/hooks/useWorldRefs'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import { BandsEditor, mutate, type DraftOf } from '@/pages/drops/BandsEditor'
import type { EventDrop } from '@/pages/drops/EventDrop'
import { PinnedFields, num } from '@/pages/rules/parts'
import { AdminConfigService } from '@/services/adminConfig.service'
import type { DropBand, MobStats, SpawnDef } from '@/types'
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

const inBand = (b: DropBand, level: number) => level >= b.min_level && level <= b.max_level

/**
 * Bảng rơi riêng của Luyện Ngục như một bản nháp con của mục `luyen_nguc`. Xoá hết nhóm thì bỏ trường: server không gửi
 * trường khi rỗng, giữ trường rỗng sẽ làm nháp khác bản đang chạy dù không đổi gì.
 */
function ownBands(cfg: ConfigDraft<LuyenNgucRules>): DraftOf<DropBand[]> {
  return {
    draft: cfg.draft?.drop_bands ?? [],
    setDraft: (next) =>
      cfg.setDraft((d) => {
        if (d == null) return d
        const v = typeof next === 'function' ? next(d.drop_bands ?? []) : next
        const out = { ...d }
        if (v?.length) out.drop_bands = v
        else delete out.drop_bands
        return out
      }),
  }
}

/**
 * Luyện Ngục (khoá `luyen_nguc`, `[luyen_nguc]` của world.toml): % EXP, % Xu, % bảng rơi và bảng rơi theo cấp riêng
 * (`drop_bands`, kiểu rương, cùng ô sửa với tab Bảng rơi theo cấp) cho quái ở Luyện Ngục 1–4; tab "Luyện Ngục" của Quái & đồ
 * rơi. Bảng riêng tách hẳn bảng chung: quái Luyện Ngục không bao giờ bốc bảng chung, nên không có nút chép hay dùng lại
 * bảng chung; bản nháp xoá hết nhóm thì lưu xong server chạy bảng của world.toml (`pinned::luyen_nguc_applied`). Chỉ số, EXP, Xu, đồ rơi riêng của từng con sửa ở tab Chỉ số quái và Đồ rơi
 * riêng của quái (quái Luyện Ngục là loại riêng, không đứng ở bản đồ khác). Tầng chỉ hiện: sửa trong world.toml.
 */
export function LuyenNgucEditor({
  cfg,
  mobs,
  drops,
  event,
  onStats,
  onDrops,
  onPreview,
}: {
  cfg: ConfigDraft<LuyenNgucRules>
  mobs: MobStats[] | null
  drops: (id: number) => MobDropSummary
  event?: EventDrop
  onStats: () => void
  onDrops: (id: number) => void
  /** Chọn quái cho ô Xem trước bên dưới. */
  onPreview: (id: number) => void
}) {
  const refs = useWorldRefs()
  const ids = useLuyenNgucMobs(cfg.draft)
  const rows = useMemo(() => (mobs ?? []).filter((m) => ids.has(m.id)).sort((a, b) => a.level - b.level || a.id - b.id), [mobs, ids])
  const set = (fn: (d: LuyenNgucRules) => void) => mutate(cfg, fn)
  if (cfg.query.error) return <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />
  const r = cfg.draft
  if (r == null) return null
  const own = r.drop_bands ?? []
  const bandText =
    r.band_drop_percent === 0
      ? 'không rơi đồ của bảng rơi riêng (chỉ rơi đồ riêng của từng con)'
      : r.band_drop_percent === 100
        ? 'rơi theo bảng rơi riêng của Luyện Ngục, không theo bảng của quái ngoài'
        : `rơi theo bảng rơi riêng của Luyện Ngục, mỗi rương ra ${times(r.band_drop_percent)} tỉ lệ ghi trong bảng (tối đa 100%)`
  const uncovered = own.length ? rows.filter((m) => !own.some((b) => inBand(b, m.level))) : []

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
      title: 'Bảng theo cấp',
      key: 'band',
      render: (_, m) => {
        if (!own.length) return <Typography.Text type="secondary">mặc định world.toml</Typography.Text>
        const b = own.find((x) => inBand(x, m.level))
        return b ? (
          <Tag color="purple">
            cấp {b.min_level}–{b.max_level}
          </Tag>
        ) : (
          <Tag color="red">không có nhóm cấp</Tag>
        )
      },
    },
    {
      title: '',
      key: 'act',
      width: 260,
      render: (_, m) => (
        <Space size={6}>
          <Button size="small" icon={<GiftOutlined />} onClick={() => onDrops(m.id)}>
            Sửa đồ rơi riêng
          </Button>
          <Button size="small" icon={<EyeOutlined />} onClick={() => onPreview(m.id)}>
            Xem trước
          </Button>
        </Space>
      ),
    },
  ]

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Ba hệ số dưới đây chỉ áp cho quái đứng ở các tầng Luyện Ngục, quái ngoài không đổi. Lưu xong có tác dụng từ trận sau, không cần khởi động lại server hay bản client mới. EXP, Xu, chỉ số và đồ
        rơi riêng của từng con sửa ở tab Chỉ số quái và Đồ rơi riêng của quái (quái Luyện Ngục là loại riêng, sửa không ảnh hưởng bản đồ khác).
      </Typography.Paragraph>
      <Explain title="Người chơi thấy">
        Thắng quái ở Luyện Ngục được EXP {times(r.exp_percent)} và Xu {times(r.xu_percent)} so với cùng con quái ở ngoài (EXP còn nhân tiếp Tăng Kinh Nghiệm, thú cưng và sự kiện); đồ rơi: {bandText}.
      </Explain>
      <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(240px, 1fr))', columnGap: 24 }}>
        <Form.Item label="% EXP" extra={`= ${times(r.exp_percent)}; 100 là như quái ngoài, 1–${num(PERCENT_MAX, 0)}`}>
          <IntInput min={1} max={PERCENT_MAX} width={130} suffix="%" value={r.exp_percent} onChange={(v) => set((d) => void (d.exp_percent = v))} />
        </Form.Item>
        <Form.Item label="% Xu" extra={`= ${times(r.xu_percent)}; Xu của quái và điểm Thanh vàng của thỏi vàng, 0 là không có Xu, không có điểm`}>
          <IntInput max={PERCENT_MAX} width={130} suffix="%" value={r.xu_percent} onChange={(v) => set((d) => void (d.xu_percent = v))} />
        </Form.Item>
        <Form.Item label="% tỉ lệ rơi theo bảng cấp" extra="Nhân tỉ lệ ra của mỗi rương trong bảng rơi riêng bên dưới (sau % sự kiện, tối đa 100%); 0 là tắt, chỉ rơi đồ riêng của quái">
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
      <Space wrap>
        <Typography.Title level={5} style={{ margin: 0 }}>
          Bảng rơi theo cấp riêng của Luyện Ngục
        </Typography.Title>
        <Tag color="purple">{own.length} nhóm cấp</Tag>
      </Space>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Quái Luyện Ngục chỉ rơi theo bảng này, không liên quan tới Bảng rơi theo cấp của quái ngoài: sửa bảng nào chỉ đổi quái bên đó. Mặc định mỗi tầng một nhóm cấp, mỗi nhóm có Rương đồ và Rương
        tiền (world.toml). Đồ rơi riêng của từng con rơi thêm.
      </Typography.Paragraph>
      {own.length === 0 && (
        <Alert
          type="info"
          showIcon
          title="Bản nháp chưa có nhóm cấp nào"
          description="Lưu như vậy thì server dùng bảng mặc định của Luyện Ngục trong world.toml. Muốn quái Luyện Ngục không rơi đồ theo cấp thì đặt “% tỉ lệ rơi theo bảng cấp” là 0."
        />
      )}
      {uncovered.length > 0 && (
        <Alert
          type="warning"
          showIcon
          title={`${uncovered.length} quái không nằm trong nhóm cấp nào của bảng riêng`}
          description={`Những con này không rơi đồ theo bảng cấp (vẫn rơi đồ riêng của từng con), không lấy bảng của quái ngoài: ${uncovered.map((m) => `${m.name} (cấp ${m.level})`).join(', ')}.`}
        />
      )}
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Các cột “Mỗi 100 trận” và “Không ra món” tính theo tỉ lệ ghi trong bảng, chưa nhân “% tỉ lệ rơi theo bảng cấp” ở trên (đang {times(r.band_drop_percent)}); ô Xem trước bên dưới tính đủ.
      </Typography.Paragraph>
      <BandsEditor cfg={ownBands(cfg)} event={event} />
    </Space>
  )
}
