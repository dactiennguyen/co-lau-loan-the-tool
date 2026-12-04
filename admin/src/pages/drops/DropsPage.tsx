import { useEffect, useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Card, Col, Descriptions, Row, Select, Space, Table, Tabs, Tag, Typography } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { AdminConfigService } from '@/services/adminConfig.service'
import { useDebounce } from '@/hooks/useDebounce'
import { errorMessage, errorProblems } from '@/lib/apiError'
import { formatPercent } from '@/lib/format'
import { QUALITY_NAMES, itemName } from '@/lib/constants'
import type { DropBand, Expect, ExpectRow, MobDropsMap, QualityBand } from '@/types'
import { BandsEditor } from './BandsEditor'
import { MobDropsEditor, QualityEditor, useDropMobs } from './MobDropsEditor'
import { keyed, type Keyed } from '@/lib/keyed'
import { CurveCard } from './CurveCard'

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

function ExpectRows({ e }: { e: Expect }) {
  return (
    <Table<Keyed<ExpectRow>>
      size="small"
      rowKey="_key"
      pagination={false}
      dataSource={keyed(e.rows)}
      locale={{ emptyText: 'Không rơi gì' }}
      columns={[
        {
          title: 'Nguồn',
          dataIndex: 'source',
          width: 70,
          render: (v: string) => (v === 'mob' ? <Tag color="purple">quái</Tag> : <Tag>nhóm</Tag>),
        },
        { title: 'Tỉ lệ', dataIndex: 'chance', width: 70, render: (v: number) => formatPercent(v) },
        {
          title: 'Món',
          render: (_, r) => (
            <span style={{ fontSize: 12.5 }}>
              {r.items.map((i) => itemName(i.id, i.name)).join(' / ')}
              {r.min === r.max ? ` ×${num(r.min, 0)}` : ` ×${num(r.min, 0)}–${num(r.max, 0)}`}
            </span>
          ),
        },
      ]}
    />
  )
}

function PreviewCard({
  bands,
  mobDrops,
  quality,
  mob,
  onMob,
}: {
  bands?: DropBand[]
  mobDrops?: MobDropsMap
  quality?: QualityBand[]
  mob: number | null
  onMob: (id: number) => void
}) {
  const mobs = useDropMobs()
  const draft = useMemo(
    () => (bands || mobDrops || quality ? { drop_bands: bands, mob_drops: mobDrops, drop_quality: quality } : undefined),
    [bands, mobDrops, quality],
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
          showSearch={{
            filterOption: (input, o) => String(o?.label ?? '').toLowerCase().includes(input.toLowerCase()),
          }}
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
                {d && Math.abs(d.anyItem - p.current.anyItem) > 1e-9 && (
                  <Typography.Text type={d.anyItem > p.current.anyItem ? 'success' : 'danger'} style={{ fontSize: 12, marginLeft: 6 }}>
                    → {formatPercent(d.anyItem)}
                  </Typography.Text>
                )}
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

export function DropsPage() {
  const bands = useConfigDraft<DropBand[]>('drop_bands')
  const mobDrops = useConfigDraft<MobDropsMap>('mob_drops')
  const quality = useConfigDraft<QualityBand[]>('drop_quality')
  const mobs = useDropMobs()
  const [mob, setMob] = useState<number | null>(null)
  const [tab, setTab] = useState('bands')
  useLeaveGuard(bands.dirty || mobDrops.dirty || quality.dirty)

  useEffect(() => {
    if (mob == null && mobs.data?.length) setMob((mobs.data.find((m) => !m.boss && m.band) ?? mobs.data[0]).id)
  }, [mob, mobs.data])

  const dot = (dirty: boolean, overridden?: boolean) =>
    dirty ? <Tag color="blue">nháp</Tag> : overridden ? <Tag color="gold">đã sửa</Tag> : null

  return (
    <Row gutter={[16, 16]}>
      <Col xs={24} xxl={16}>
        <Card>
          <Tabs
            activeKey={tab}
            onChange={setTab}
            items={[
              {
                key: 'bands',
                label: <span>Theo cấp quái {dot(bands.dirty, bands.info?.overridden)}</span>,
                children: (
                  <Space orientation="vertical" style={{ width: '100%' }} size={16}>
                    <ConfigBar cfg={bands} />
                    <BandsEditor cfg={bands} />
                  </Space>
                ),
              },
              {
                key: 'mobs',
                label: <span>Theo quái, boss {dot(mobDrops.dirty, mobDrops.info?.overridden)}</span>,
                children: (
                  <Space orientation="vertical" style={{ width: '100%' }} size={16}>
                    <ConfigBar cfg={mobDrops} />
                    <MobDropsEditor cfg={mobDrops} mob={mob} onMob={setMob} />
                  </Space>
                ),
              },
              {
                key: 'quality',
                label: <span>Phẩm chất {dot(quality.dirty, quality.info?.overridden)}</span>,
                children: (
                  <Space orientation="vertical" style={{ width: '100%' }} size={16}>
                    <ConfigBar cfg={quality} />
                    <QualityEditor cfg={quality} />
                  </Space>
                ),
              },
            ]}
          />
        </Card>
      </Col>
      <Col xs={24} xxl={8}>
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <PreviewCard
            mob={mob}
            onMob={setMob}
            bands={bands.dirty ? (bands.draft ?? undefined) : undefined}
            mobDrops={mobDrops.dirty ? (mobDrops.draft ?? undefined) : undefined}
            quality={quality.dirty ? (quality.draft ?? undefined) : undefined}
          />
          <CurveCard
            bands={bands.dirty ? (bands.draft ?? undefined) : undefined}
            mobDrops={mobDrops.dirty ? (mobDrops.draft ?? undefined) : undefined}
            quality={quality.dirty ? (quality.draft ?? undefined) : undefined}
          />
        </Space>
      </Col>
    </Row>
  )
}
