import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Card, Segmented, Typography } from 'antd'
import { CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { AdminHistoryService } from '@/services/adminHistory.service'
import { useDebounce } from '@/hooks/useDebounce'
import { errorMessage } from '@/lib/apiError'
import { CHART, chartProps } from '@/theme'
import type { CurveRow, DropBand, MobDropsMap, QualityBand } from '@/types'
import type { LuyenNgucRules } from '@/types/rules'

type Metric = 'xuKhoa' | 'items'

const METRICS: Record<Metric, string> = { xuKhoa: 'Xu khóa mỗi trận', items: 'Số món mỗi trận' }

/** Kỳ vọng mỗi trận thắng theo cấp quái (mọi quái thường), bản đang chạy so với bản nháp. */
export function CurveCard({
  bands,
  mobDrops,
  quality,
  luyenNguc,
}: {
  bands?: DropBand[]
  mobDrops?: MobDropsMap
  quality?: QualityBand[]
  /** Bản nháp Luyện Ngục (bảng rơi riêng, % bảng cấp). */
  luyenNguc?: LuyenNgucRules
}) {
  const [metric, setMetric] = useState<Metric>('xuKhoa')
  const draft = useMemo(
    () =>
      bands || mobDrops || quality || luyenNguc
        ? { drop_bands: bands, mob_drops: mobDrops, drop_quality: quality, luyen_nguc: luyenNguc }
        : undefined,
    [bands, mobDrops, quality, luyenNguc],
  )
  const debounced = useDebounce(draft, 500)
  const q = useQuery({
    queryKey: ['admin-config', 'curve', debounced],
    queryFn: () => AdminHistoryService.curve(debounced),
    retry: false,
    placeholderData: (prev) => prev,
  })
  const rows = useMemo(
    () =>
      (q.data ?? []).map((r: CurveRow) => ({
        level: r.level,
        name: r.name,
        current: r.current[metric],
        draft: r.draft ? r.draft[metric] : undefined,
      })),
    [q.data, metric],
  )
  const hasDraft = rows.some((r) => r.draft !== undefined)
  const fmt = (v: number) => v.toLocaleString('vi-VN', { maximumFractionDigits: metric === 'items' ? 3 : 0 })

  return (
    <Card
      size="small"
      title="Theo cấp quái"
      extra={
        <Segmented
          size="small"
          value={metric}
          onChange={(v) => setMetric(v as Metric)}
          options={[
            { value: 'xuKhoa', label: 'Xu khóa' },
            { value: 'items', label: 'Số món' },
          ]}
        />
      }
    >
      {q.isError && <Alert type="error" showIcon title={errorMessage(q.error, 'Không tính được')} />}
      <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
        {METRICS[metric]} của từng quái thường, đã tính sự kiện đang chạy.{hasDraft ? ' Đường đứt là bản nháp.' : ''}
      </Typography.Text>
      <div style={{ height: 260, marginTop: 8 }}>
        <ResponsiveContainer>
          <LineChart data={rows} margin={{ top: 8, right: 12, bottom: 0, left: 0 }}>
            <CartesianGrid {...chartProps.grid} />
            <XAxis dataKey="level" type="number" domain={['dataMin', 'dataMax']} {...chartProps.axis} unit="" />
            <YAxis {...chartProps.axis} width={56} tickFormatter={fmt} />
            <Tooltip
              {...chartProps.tooltip}
              labelFormatter={(_, p) => {
                const r = p?.[0]?.payload as { name: string; level: number } | undefined
                return r ? `${r.name} · cấp ${r.level}` : ''
              }}
              formatter={(v, k) => [fmt(Number(v)), k === 'current' ? 'Đang chạy' : 'Bản nháp']}
            />
            <Legend formatter={(k) => (k === 'current' ? 'Đang chạy' : 'Bản nháp')} wrapperStyle={{ fontSize: 12 }} />
            <Line
              type="monotone"
              dataKey="current"
              stroke={CHART.series[0]}
              strokeWidth={2}
              dot={{ r: 2 }}
              isAnimationActive={false}
            />
            {hasDraft && (
              <Line
                type="monotone"
                dataKey="draft"
                stroke={CHART.series[1]}
                strokeWidth={2}
                strokeDasharray="5 4"
                dot={{ r: 2 }}
                isAnimationActive={false}
              />
            )}
          </LineChart>
        </ResponsiveContainer>
      </div>
    </Card>
  )
}
