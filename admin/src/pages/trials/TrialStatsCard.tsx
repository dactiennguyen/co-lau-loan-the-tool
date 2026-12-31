import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Empty, Progress, Segmented, Select, Space, Statistic, Table, type TableColumnsType } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { Hint } from '@/components/config/fields'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import { TRIAL_CARDS, TRIAL_ENDS, gateStats, runTotals, type GateStat } from '@/lib/trials'
import { num } from '@/pages/rules/parts'
import { AdminTrialsService } from '@/services/adminTrials.service'
import type { TrialEnd } from '@/types'
import type { TrialRules } from '@/types/trials'

const DAYS = [1, 7, 30]
const cell = (v: number) => <span className="num">{formatCount(v)}</span>
const percent = (part: number, all: number) => (all > 0 ? Math.round((part / all) * 100) : 0)

const share = (part: number, all: number) => (
  <Space size={8}>
    <Progress percent={percent(part, all)} size="small" style={{ width: 120 }} />
    {cell(part)}
  </Space>
)

/** Người chơi dừng ở ải nào (`GET /trials/stats`), lọc theo bậc cấp của bảng quà. */
export function TrialStatsCard({ r }: { r: TrialRules }) {
  const [days, setDays] = useState(7)
  const [band, setBand] = useState('all')
  const { data, isFetching, refetch, error } = useQuery({ queryKey: ['admin-trials-stats', days], queryFn: () => AdminTrialsService.stats(days) })
  const bands = r.gifts.map((b) => ({ value: `${b.from}-${b.to}`, label: b.to >= 65_535 ? `Cấp ${b.from} trở lên` : `Cấp ${b.from}–${b.to}`, from: b.from, to: b.to }))
  const picked = bands.find((b) => b.value === band)
  const { from, to } = picked ?? { from: 0, to: Infinity }
  const groups = useMemo(() => (data?.groups ?? []).filter((g) => g.level >= from && g.level <= to), [data, from, to])
  const all = runTotals(groups)
  const blows = all.guarded + all.partial + all.countered + all.hit
  const columns: TableColumnsType<GateStat> = [
    { title: 'Tầng', dataIndex: 'gate', width: 190, render: (n: number) => `${n}. ${r.gates[n - 1]?.name ?? 'đã bỏ'}` },
    { title: 'Đã đánh', dataIndex: 'fought', align: 'right', width: 90, render: cell },
    { title: 'Qua được', key: 'passed', width: 210, render: (_, g) => share(g.passed, g.fought) },
    ...(['lost', 'quit', 'dropped', 'day'] as TrialEnd[]).map((e) => ({
      title: TRIAL_ENDS[e],
      key: e,
      align: 'right' as const,
      width: 90,
      render: (_: unknown, g: GateStat) => cell(g.stops[e] ?? 0),
    })),
  ]

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Space wrap>
        <Segmented<number> value={days} onChange={setDays} options={DAYS.map((d) => ({ value: d, label: `${d} ngày` }))} />
        <Select aria-label="Bậc cấp" value={picked ? band : 'all'} onChange={setBand} style={{ width: 170 }} options={[{ value: 'all', label: 'Mọi cấp' }, ...bands.map(({ value, label }) => ({ value, label }))]} />
        <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => void refetch()}>
          Tải lại
        </Button>
      </Space>
      {error && <Alert type="error" showIcon title={errorMessage(error, 'Không đọc được thống kê')} />}
      {data && all.runs === 0 && <Empty description="Chưa có lượt leo nào" />}
      {data && all.runs > 0 && (
        <>
          <Space wrap size={[32, 12]}>
            {!picked && <Statistic title="Người đã leo" value={data.players} groupSeparator="." />}
            <Statistic title="Số lượt" value={all.runs} groupSeparator="." />
            <Statistic title="Qua hết tầng" value={percent(all.won, all.runs)} suffix="%" />
            <Statistic title="Trung bình qua" value={num(all.average, 1)} suffix="tầng" />
            <Statistic title="Kim đánh tiếp" value={all.kim} groupSeparator="." />
          </Space>
          <Table<GateStat> rowKey="gate" size="small" columns={columns} dataSource={gateStats(groups, r.gates.length)} pagination={false} scroll={{ x: 'max-content' }} />
          <div style={{ display: 'grid', gap: 16, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 320px), 1fr))' }}>
            <Table
              rowKey="name"
              size="small"
              title={() => 'Khi sứ quân ra chiêu'}
              pagination={false}
              dataSource={[
                { name: 'Phản được', n: all.countered },
                { name: 'Đỡ đủ', n: all.guarded },
                { name: 'Đỡ một phần', n: all.partial },
                { name: 'Trúng trọn', n: all.hit },
              ]}
              columns={[
                { title: 'Kết quả', dataIndex: 'name' },
                { title: 'Số lần', dataIndex: 'n', render: (n: number) => share(n, blows) },
              ]}
            />
            <Table
              rowKey="card"
              size="small"
              title={() => 'Thẻ còn mang lúc hết lượt (mọi cấp)'}
              pagination={false}
              dataSource={[...data.cards].sort((a, b) => b.runs - a.runs)}
              locale={{ emptyText: 'Chưa ai mang thẻ' }}
              columns={[
                { title: 'Thẻ', dataIndex: 'card', render: (c: number) => TRIAL_CARDS[c - 1] ?? `Thẻ ${c}` },
                { title: 'Số lượt', dataIndex: 'runs', render: (n: number) => share(n, data.groups.reduce((s, g) => s + g.runs, 0)) },
              ]}
            />
          </div>
          <Hint>
            Đếm các lượt đã hết. Lượt đang leo dở, lượt bỏ dở mà người chơi chưa mở lại Vượt Tháp, và lượt bị quản trị cho leo lại thì không tính. “Qua được” so
            với số lượt đã đánh tầng đó, ai tự dừng trước khi đánh không bị tính là thua. Tầng có tỉ lệ qua thấp hẳn so với tầng trước là chỗ nên hạ.
          </Hint>
        </>
      )}
    </Space>
  )
}
