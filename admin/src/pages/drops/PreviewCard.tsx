import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Card, Descriptions, Select, Space, Table, Tabs, Tag, Tooltip, Typography } from 'antd'
import { AdminConfigService } from '@/services/adminConfig.service'
import { useDebounce } from '@/hooks/useDebounce'
import { errorMessage, errorProblems } from '@/lib/apiError'
import { formatPercent } from '@/lib/format'
import { QUALITY_NAMES, itemName } from '@/lib/constants'
import type { DropBand, Expect, ExpectRow, MobDropsMap, QualityBand } from '@/types'
import type { LuyenNgucRules } from '@/types/rules'
import { useDropMobs } from './MobDropsEditor'
import { autoLabel } from './RollItems'
import { keyed, type Keyed } from '@/lib/keyed'
import { isMoney } from '@/lib/mobDrops'
import { searchFilter } from '@/lib/text'
import { Rate } from '@/components/config/Explain'

const num = (v: number, digits = 2) => v.toLocaleString('vi-VN', { maximumFractionDigits: digits })

function Delta({ now, next }: { now: number; next?: number }) {
  if (next == null || Math.abs(next - now) < 1e-9) return null
  const up = next > now
  return (
    <Typography.Text type={up ? 'success' : 'danger'} style={{ fontSize: 12, marginLeft: 6 }}>
      {up ? '▲' : '▼'} {num(next)}
    </Typography.Text>
  )
}

/** Dòng của bảng xem trước; `nothing` là dòng "Không rơi gì" của quái `drop_one`. */
type PreviewRow = ExpectRow & { nothing?: boolean }

function ExpectRows({ e }: { e: Expect }) {
  const rows: PreviewRow[] = [
    ...e.rows,
    ...(e.none > 0 ? [{ source: 'mob' as const, chance: e.none, items: [], min: 0, max: 0, avgQty: 0, quality: 0, unlocked: 0, nothing: true }] : []),
  ]
  return (
    <Table<Keyed<PreviewRow>>
      size="small"
      rowKey="_key"
      pagination={false}
      dataSource={keyed(rows)}
      locale={{ emptyText: 'Không rơi gì' }}
      columns={[
        {
          title: 'Nguồn',
          dataIndex: 'source',
          width: 70,
          render: (v: string) => (v === 'mob' ? <Tag color="purple">quái</Tag> : <Tag>nhóm</Tag>),
        },
        { title: 'Tỉ lệ', dataIndex: 'chance', width: 70, render: (v: number) => <Rate pct={v * 100} text={formatPercent(v)} /> },
        {
          title: 'Món',
          render: (_, r) =>
            r.nothing ? (
              <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
                Không rơi gì
              </Typography.Text>
            ) : (
              <span style={{ fontSize: 12.5 }}>
                {r.gearLevel != null ? (
                  // Dòng tự cập nhật: server gửi đủ món của cấp lúc tính, ghi gọn như ở Bảng rơi theo cấp.
                  <Tooltip title={r.items.map((i) => itemName(i.id, i.name)).join(', ')}>
                    <span>{autoLabel(r.gearLevel, r.items.length)}</span>
                  </Tooltip>
                ) : (
                  r.items.map((i) => itemName(i.id, i.name)).join(' / ')
                )}
                {r.min === r.max ? ` ×${num(r.min, 0)}` : ` ×${num(r.min, 0)}–${num(r.max, 0)}`}
                {r.unlocked > 0 && r.items.some((i) => !isMoney(i.id)) && (
                  <Tag color="green" style={{ marginInlineStart: 6 }}>
                    {formatPercent(r.unlocked)} không khóa
                  </Tag>
                )}
              </span>
            ),
        },
      ]}
    />
  )
}

/** Xác suất kèm số của bản nháp khi khác (→ xanh khi `goodUp` và tăng). */
function PercentDelta({ now, next, goodUp = true }: { now: number; next?: number; goodUp?: boolean }) {
  if (next == null || Math.abs(next - now) < 1e-9) return null
  return (
    <Typography.Text type={next > now === goodUp ? 'success' : 'danger'} style={{ fontSize: 12, marginLeft: 6 }}>
      → {formatPercent(next)}
    </Typography.Text>
  )
}

/** Kỳ vọng mỗi trận thắng của một quái: bản đang chạy so với bản nháp (cả ba khoá đồ rơi). */
export function PreviewCard({
  bands,
  mobDrops,
  quality,
  luyenNguc,
  mob,
  onMob,
}: {
  bands?: DropBand[]
  mobDrops?: MobDropsMap
  quality?: QualityBand[]
  /** Bản nháp Luyện Ngục (bảng rơi riêng, % bảng cấp). */
  luyenNguc?: LuyenNgucRules
  mob: number | null
  onMob: (id: number) => void
}) {
  const mobs = useDropMobs()
  const draft = useMemo(
    () =>
      bands || mobDrops || quality || luyenNguc
        ? { drop_bands: bands, mob_drops: mobDrops, drop_quality: quality, luyen_nguc: luyenNguc }
        : undefined,
    [bands, mobDrops, quality, luyenNguc],
  )
  const debounced = useDebounce(draft, 400)
  const q = useQuery({
    queryKey: ['admin-config', 'preview', mob, debounced],
    queryFn: () => AdminConfigService.preview(mob as number, debounced),
    enabled: mob != null,
    retry: false,
    placeholderData: (prev) => prev,
  })
  const p = q.data
  const d = p?.draft ?? undefined
  return (
    <Card title="Xem trước: mỗi trận thắng" size="small">
      <Space orientation="vertical" style={{ width: '100%' }} size={10}>
        <Select
          showSearch={searchFilter}
          value={mob ?? undefined}
          onChange={onMob}
          placeholder="Chọn quái"
          style={{ width: '100%' }}
          options={(mobs.data ?? []).map((m) => ({ value: m.id, label: `${m.name} · cấp ${m.level}${m.boss ? ' · boss' : ''}` }))}
        />
        {q.isError && (
          <Alert
            type="error"
            showIcon
            title={errorMessage(q.error, 'Không tính được')}
            description={errorProblems(q.error).slice(0, 5).join('; ') || undefined}
          />
        )}
        {p && (
          <>
            <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
              Đã tính sự kiện đang chạy: Xu khóa {p.rates.xuKhoaPercent}%, tỉ lệ rơi {p.rates.dropPercent}%.
              {p.current.band ? ` Nhóm cấp ${p.current.band[0]}–${p.current.band[1]}.` : ' Không thuộc nhóm cấp nào.'}
              {d ? ' Số xanh/đỏ là bản nháp.' : ''}
            </Typography.Text>
            <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
              Mọi số tính trên một trận thắng được rơi đồ: người chơi cao hơn quái quá {p.rewardMaxGap} cấp, boss thế giới, tỷ
              thí không rơi gì. “Không ra món nào” không tính tiền (Xu, Xu khóa, Lượng); món, tiền đều là đồ thả ra đất.
            </Typography.Text>
            <Descriptions size="small" column={1} bordered>
              <Descriptions.Item label="Xu khóa">
                {num(p.current.xuKhoa)}
                <Delta now={p.current.xuKhoa} next={d?.xuKhoa} />
              </Descriptions.Item>
              <Descriptions.Item label="Số món">
                {num(p.current.items)}
                <Delta now={p.current.items} next={d?.items} />
              </Descriptions.Item>
              <Descriptions.Item label="Có ít nhất 1 món">
                {formatPercent(p.current.anyItem)}
                <PercentDelta now={p.current.anyItem} next={d?.anyItem} />
              </Descriptions.Item>
              <Descriptions.Item label="% trận không ra món nào">
                {formatPercent(1 - p.current.anyItem)}
                <PercentDelta now={1 - p.current.anyItem} next={d ? 1 - d.anyItem : undefined} goodUp={false} />
                <div>
                  <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                    không rơi gì cả, kể cả tiền: {formatPercent(p.current.nothing)}
                    {d && Math.abs(d.nothing - p.current.nothing) > 1e-9 ? ` → ${formatPercent(d.nothing)}` : ''}
                  </Typography.Text>
                </div>
              </Descriptions.Item>
              <Descriptions.Item label="Món không khóa">
                {num(p.current.unlockedItems, 3)}
                <Delta now={p.current.unlockedItems} next={d?.unlockedItems} />
              </Descriptions.Item>
              <Descriptions.Item label="Trang bị theo phẩm chất">
                <Space size={[8, 2]} wrap style={{ fontSize: 12.5 }}>
                  {QUALITY_NAMES.map((name, i) => (
                    <span key={name}>
                      {name} {num((d ?? p.current).gearByQuality[i], 3)}
                    </span>
                  ))}
                </Space>
              </Descriptions.Item>
            </Descriptions>
            <Tabs
              size="small"
              items={[
                { key: 'cur', label: 'Đang chạy', children: <ExpectRows e={p.current} /> },
                ...(d ? [{ key: 'draft', label: 'Bản nháp', children: <ExpectRows e={d} /> }] : []),
              ]}
            />
          </>
        )}
      </Space>
    </Card>
  )
}
