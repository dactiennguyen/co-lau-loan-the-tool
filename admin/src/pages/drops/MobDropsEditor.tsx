import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Empty, InputNumber, Select, Space, Table, Tag, Typography } from 'antd'
import { DeleteOutlined, EditOutlined, PlusOutlined, RollbackOutlined } from '@ant-design/icons'
import { AdminConfigService } from '@/services/adminConfig.service'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { formatPercent } from '@/lib/format'
import { fold } from '@/lib/text'
import { SHARE_TOTAL, addRow, removeRow } from '@/lib/rebalance'
import { IndependentHint, ShareHint, ShareInput, usePins } from '@/components/config/ShareInput'
import type { MobDrop, MobDropsMap, QualityBand } from '@/types'
import { ChanceInput, mutate } from './BandsEditor'
import { QUALITY_NAMES, itemName } from '@/lib/constants'
import { keyed, type Keyed } from '@/lib/keyed'

export function useDropMobs() {
  return useQuery({ queryKey: ['admin-config', 'drop-mobs'], queryFn: AdminConfigService.dropMobs })
}

export function MobDropsEditor({
  cfg,
  mob,
  onMob,
}: {
  cfg: ConfigDraft<MobDropsMap>
  mob: number | null
  onMob: (id: number) => void
}) {
  const mobs = useDropMobs()
  const map = cfg.draft ?? {}
  const current = mobs.data?.find((m) => m.id === mob)
  const rows: MobDrop[] | undefined = mob != null ? map[String(mob)] : undefined
  const names = useItemNames(Object.values(map).flatMap((d) => d.map((x) => x.item)))
  const set = (fn: (d: MobDropsMap) => void) => mutate(cfg, fn)
  const edited = useMemo(() => new Set(Object.keys(map).map(Number)), [map])
  const pins = usePins()
  const group = String(mob)
  const pinned = pins.get(group)
  const one = !!current?.dropOne
  /** `drop_one`: `chance` là trọng số; sửa % thì ghi lại cả bảng theo phần vạn (tổng 1). */
  const setChances = (list: MobDrop[], w: number[]) => list.forEach((x, j) => void (x.chance = w[j] / SHARE_TOTAL))

  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={12}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Rơi thêm của riêng một quái hay boss, bốc trước bảng nhóm cấp. Quái chưa sửa giữ đồ rơi của world.toml.
      </Typography.Paragraph>
      <Select
        showSearch={{ filterOption: (input, o) => fold(String(o?.label ?? '')).includes(fold(input)) }}
        placeholder="Chọn quái…"
        value={mob ?? undefined}
        onChange={onMob}
        loading={mobs.isLoading}
        style={{ width: '100%', maxWidth: 480 }}
        options={(mobs.data ?? []).map((m) => ({
          value: m.id,
          label: `${m.name} · cấp ${m.level} · #${m.id}${m.boss ? ' · boss' : ''}${edited.has(m.id) ? ' · đã sửa' : ''}`,
        }))}
      />
      {edited.size > 0 && (
        <Space wrap size={4}>
          <Typography.Text type="secondary">Đang sửa riêng:</Typography.Text>
          {[...edited].map((id) => (
            <Tag key={id} color="gold" style={{ cursor: 'pointer' }} onClick={() => onMob(id)}>
              {mobs.data?.find((m) => m.id === id)?.name ?? `#${id}`}
            </Tag>
          ))}
        </Space>
      )}
      {current && (one ? (
        <Alert
          type="info"
          showIcon
          title={`${current.name} rớt đúng một món mỗi trận`}
          description={
            <ShareHint />
          }
        />
      ) : (
        <IndependentHint>
          Mỗi dòng bốc riêng theo tỉ lệ của nó (một trận có thể ra nhiều dòng hoặc không dòng nào), rồi bốc tiếp bảng nhóm cấp; các tỉ
          lệ không cần cộng thành 100%.
        </IndependentHint>
      ))}
      {current == null ? (
        <Empty description="Chọn một quái để xem đồ rơi riêng" />
      ) : rows == null ? (
        <Space orientation="vertical" style={{ width: '100%' }}>
          <Alert
            type="info"
            showIcon
            title={`${current.name} đang dùng đồ rơi của world.toml`}
            description={
              current.defaultDrops.length
                ? current.defaultDrops.map((d) => `${formatPercent(d.chance)} ${itemName(d.item, d.name)} ×${d.qty}`).join(' · ')
                : 'Không có đồ rơi riêng (chỉ theo bảng nhóm cấp).'
            }
          />
          <Button
            icon={<EditOutlined />}
            onClick={() => set((d) => void (d[String(current.id)] = current.defaultDrops.map(({ item, qty, chance }) => ({ item, qty, chance }))))}
          >
            Sửa riêng quái này
          </Button>
        </Space>
      ) : (
        <Space orientation="vertical" style={{ width: '100%' }}>
          <Table<Keyed<MobDrop>>
            rowKey="_key"
            size="small"
            pagination={false}
            dataSource={keyed(rows)}
            locale={{ emptyText: 'Không rơi gì riêng (vẫn rơi theo bảng nhóm cấp)' }}
            columns={[
              one
                ? {
                    title: '% ra (trong 1 món)',
                    width: 190,
                    render: (_, __, i) => (
                      <ShareInput
                        label={`Dòng ${i + 1}`}
                        weights={rows.map((x) => Math.round(x.chance * SHARE_TOTAL))}
                        index={i}
                        pinned={pinned}
                        onPin={() => pins.toggle(group, i)}
                        onChange={(w) => set((d) => setChances(d[String(current.id)], w))}
                        showRaw={false}
                      />
                    ),
                  }
                : {
                    title: 'Tỉ lệ',
                    width: 130,
                    render: (_, r, i) => <ChanceInput value={r.chance} onChange={(v) => set((d) => void (d[String(current.id)][i].chance = v))} />,
                  },
              {
                title: 'Món',
                render: (_, r, i) => (
                  <ItemSelect money names={names} value={r.item} onChange={(v) => set((d) => void (d[String(current.id)][i].item = v))} style={{ width: 300 }} />
                ),
              },
              {
                title: 'Số lượng',
                width: 110,
                render: (_, r, i) => (
                  <InputNumber min={1} max={999} value={r.qty} onChange={(v) => set((d) => void (d[String(current.id)][i].qty = Number(v ?? 1)))} />
                ),
              },
              {
                title: '',
                width: 50,
                render: (_, __, i) => (
                  <Button
                    type="text"
                    danger
                    icon={<DeleteOutlined />}
                    aria-label="Bỏ dòng"
                    onClick={() => {
                      set((d) => {
                        const list = d[String(current.id)]
                        const w = one ? removeRow(list.map((x) => Math.round(x.chance * SHARE_TOTAL)), i, pinned) : null
                        list.splice(i, 1)
                        if (w) setChances(list, w)
                      })
                      pins.remove(group, i)
                    }}
                  />
                ),
              },
            ]}
          />
          <Space wrap>
            <Button
              size="small"
              icon={<PlusOutlined />}
              onClick={() =>
                set((d) => {
                  const list = d[String(current.id)]
                  const w = one ? addRow(list.map((x) => Math.round(x.chance * SHARE_TOTAL)), pinned) : null
                  list.push({ item: current.defaultDrops[0]?.item ?? 1, qty: 1, chance: 0.1 })
                  if (w) setChances(list, w)
                })
              }
            >
              Thêm dòng
            </Button>
            <Button size="small" icon={<RollbackOutlined />} onClick={() => set((d) => void delete d[String(current.id)])}>
              Dùng lại đồ rơi của world.toml
            </Button>
          </Space>
        </Space>
      )}
    </Space>
  )
}

export function QualityEditor({ cfg }: { cfg: ConfigDraft<QualityBand[]> }) {
  const rows = cfg.draft ?? []
  const set = (fn: (d: QualityBand[]) => void) => mutate(cfg, fn)
  const pins = usePins()
  return (
    <Space orientation="vertical" style={{ width: '100%' }} size={12}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Phẩm chất của trang bị rơi theo cấp quái: dùng mốc lớn nhất không quá cấp quái, bốc theo trọng số. Để trống thì
        phẩm chất lấy theo dòng rơi (mặc định Hiếm).
      </Typography.Paragraph>
      <ShareHint />
      <Table<Keyed<QualityBand>>
        rowKey="_key"
        size="small"
        pagination={false}
        dataSource={keyed(rows)}
        locale={{ emptyText: 'Trống: phẩm chất theo dòng rơi' }}
        scroll={{ x: 'max-content' }}
        columns={[
          {
            title: 'Từ cấp quái',
            width: 120,
            render: (_, r, i) => <InputNumber min={0} value={r.level} onChange={(v) => set((d) => void (d[i].level = Number(v ?? 0)))} />,
          },
          ...QUALITY_NAMES.map((label, q) => ({
            title: label,
            width: 190,
            render: (_: unknown, r: QualityBand, i: number) => (
              <ShareInput
                label={`Mốc ${r.level} ${label}`}
                weights={r.weights}
                index={q}
                pinned={pins.get(`q${i}`)}
                onPin={() => pins.toggle(`q${i}`, q)}
                min={0}
                onChange={(w) => set((d) => void (d[i].weights = w as QualityBand['weights']))}
              />
            ),
          })),
          {
            title: '',
            width: 50,
            render: (_: unknown, __: QualityBand, i: number) => (
              <Button
                type="text"
                danger
                icon={<DeleteOutlined />}
                onClick={() => {
                  set((d) => void d.splice(i, 1))
                  pins.reset()
                }}
              />
            ),
          },
        ]}
      />
      <Button
        icon={<PlusOutlined />}
        onClick={() =>
          set((d) => void d.push({ level: d.length ? d[d.length - 1].level + 10 : 1, weights: [6000, 3000, 900, 100] }))
        }
      >
        Thêm mốc
      </Button>
    </Space>
  )
}
