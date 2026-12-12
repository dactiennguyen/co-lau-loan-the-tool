import { useState } from 'react'
import { useInfiniteQuery } from '@tanstack/react-query'
import {
  Alert,
  Button,
  Card,
  Col,
  DatePicker,
  InputNumber,
  Row,
  Segmented,
  Select,
  Space,
  Tabs,
  Typography,
} from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { AdminHistoryService } from '@/services/adminHistory.service'
import { DebouncedInput, FilterBar, FilterField } from '@/components/FilterBar'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime, VN_TZ } from '@/lib/format'
import { BRAND } from '@/theme'
import { ActionsTable, useHistoryLabels } from './historyCells'
import { ActionStatsTable, DAY_OPTIONS, offCount, useActionStats } from './actionStats'

const SCHEMA = {
  kind: 'string',
  result: 'string',
  name: 'string',
  characterId: 'number',
  item: 'number',
  minPlus: 'number',
  from: 'number',
  to: 'number',
} as const

const PAGE = 50
/** Khoảng ngày theo giờ Việt Nam: từ 00:00 ngày đầu tới hết ngày cuối (như Lịch sử thao tác). */
function DayRange({ from, to, onChange }: { from?: number; to?: number; onChange: (from?: number, to?: number) => void }) {
  return (
    <DatePicker.RangePicker
      format="DD/MM/YYYY"
      value={[
        from != null ? dayjs(dayjs(from).tz(VN_TZ).format('YYYY-MM-DD')) : null,
        to != null ? dayjs(dayjs(to - 1).tz(VN_TZ).format('YYYY-MM-DD')) : null,
      ]}
      onChange={(r) =>
        onChange(
          r?.[0] ? dayjs.tz(r[0].format('YYYY-MM-DD'), VN_TZ).valueOf() : undefined,
          r?.[1] ? dayjs.tz(r[1].format('YYYY-MM-DD'), VN_TZ).add(1, 'day').valueOf() : undefined,
        )
      }
    />
  )
}

/** Danh sách cả server với bộ lọc trên URL. */
function LogTab() {
  const f = useUrlFilters(SCHEMA)
  const labels = useHistoryLabels()
  const q = useInfiniteQuery({
    queryKey: ['history', 'actions', 'all', f.values],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => AdminHistoryService.actions(f.values, PAGE, pageParam),
    getNextPageParam: (last) => {
      const next = last.offset + last.items.length
      return next < last.total ? next : undefined
    },
  })
  const rows = q.data?.pages.flatMap((p) => p.items) ?? []
  const today = dayjs().tz(VN_TZ).startOf('day').valueOf()
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <FilterBar
        active={f.active}
        onReset={f.reset}
        extra={
          <Space>
            <Typography.Text type="secondary">{formatCount(q.data?.pages[0]?.total)} việc</Typography.Text>
            <Button icon={<ReloadOutlined />} loading={q.isFetching && !q.isFetchingNextPage} onClick={() => q.refetch()}>
              Tải lại
            </Button>
          </Space>
        }
      >
        <FilterField label="Việc">
          <Select
            allowClear
            placeholder="Mọi việc"
            style={{ width: 190 }}
            value={f.values.kind}
            onChange={(kind) => f.set({ kind })}
            options={(labels.data?.actionKinds ?? []).map((l) => ({ value: l.code, label: l.name }))}
          />
        </FilterField>
        <FilterField label="Kết quả">
          <Select
            allowClear
            placeholder="Mọi kết quả"
            style={{ width: 170 }}
            value={f.values.result}
            onChange={(result) => f.set({ result })}
            options={(labels.data?.actionResults ?? []).map((l) => ({ value: l.code, label: l.name }))}
          />
        </FilterField>
        <FilterField label="Tên nhân vật">
          <DebouncedInput value={f.values.name} onChange={(name) => f.set({ name })} placeholder="tiền tố tên" width={160} search />
        </FilterField>
        <FilterField label="Mã nhân vật">
          <InputNumber
            min={1}
            style={{ width: 120 }}
            value={f.values.characterId}
            onChange={(v) => f.set({ characterId: v ?? undefined })}
          />
        </FilterField>
        <FilterField label="Mã món">
          <InputNumber min={1} style={{ width: 110 }} value={f.values.item} onChange={(v) => f.set({ item: v ?? undefined })} />
        </FilterField>
        <FilterField label="Cấp + sau ≥">
          <InputNumber
            min={0}
            max={16}
            style={{ width: 100 }}
            value={f.values.minPlus}
            onChange={(v) => f.set({ minPlus: v ?? undefined })}
          />
        </FilterField>
        <FilterField label="Khoảng ngày">
          <DayRange from={f.values.from} to={f.values.to} onChange={(from, to) => f.set({ from, to })} />
        </FilterField>
        <FilterField label="Nhanh">
          <Button
            onClick={() =>
              f.set({ kind: 'upgrade', result: 'success', minPlus: 10, from: today, to: undefined, name: undefined })
            }
          >
            Lên +10 trở lên hôm nay
          </Button>
        </FilterField>
      </FilterBar>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được lịch sử đập, mở')} />}
      <ActionsTable
        rows={rows}
        loading={q.isLoading}
        pagination={false}
        showCharacter
        empty={f.active ? 'Không có việc nào khớp bộ lọc' : 'Chưa có việc nào'}
      />
      {q.hasNextPage && (
        <Button loading={q.isFetchingNextPage} onClick={() => q.fetchNextPage()}>
          Tải thêm
        </Button>
      )}
    </Space>
  )
}

function StatsTab() {
  const [days, setDays] = useState<number>(7)
  const q = useActionStats(days)
  const s = q.data
  const off = offCount(s?.groups)
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
        <Segmented
          value={days}
          onChange={(v) => setDays(Number(v))}
          options={DAY_OPTIONS}
        />
        <Button icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching}>
          Tải lại
        </Button>
      </Space>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được thống kê')} />}
      {s && s.recorder.dropped > 0 && (
        <Alert
          type="warning"
          showIcon
          title={`Đã bỏ ${formatCount(s.recorder.dropped)} dòng lịch sử từ lúc server chạy (hàng đợi đầy hay database lỗi): số liệu thiếu một phần.`}
        />
      )}
      <Row gutter={[12, 12]}>
        <Col xs={12} md={8}>
          <Card size="small">
            <div className="kpi">
              <span className="kpi-label">Việc đã tính</span>
              <span className="kpi-value">{formatCount(s?.total)}</span>
            </div>
          </Card>
        </Col>
        <Col xs={12} md={8}>
          <Card size="small">
            <div className="kpi">
              <span className="kpi-label">Nhóm lệch tỉ lệ</span>
              <span className="kpi-value" style={{ color: off ? BRAND.warning : BRAND.success }}>
                {s ? `${off}/${s.groups.length}` : '—'}
              </span>
            </div>
          </Card>
        </Col>
        <Col xs={24} md={8}>
          <Card size="small">
            <div className="kpi">
              <span className="kpi-label">Từ lúc</span>
              <span className="kpi-value num" style={{ fontSize: 18 }}>
                {s ? formatTime(s.since) : '—'}
              </span>
            </div>
          </Card>
        </Col>
      </Row>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        So tỉ lệ thành công thật với tỉ lệ đã dùng lúc đập (sau Cẩn thận, Bùa…), Nâng cấp tách theo cấp + đích. Khoảng 95%
        tính từ đúng các tỉ lệ đã dùng; dưới 30 lần thì chưa kết luận lệch. Việc chắc chắn (Tách đá, Chuyển hoá…) luôn 100%.
      </Typography.Paragraph>
      <ActionStatsTable groups={s?.groups} loading={q.isLoading} />
    </Space>
  )
}

/** Lịch sử đập, mở cả server: danh sách lọc được và tỉ lệ thật so với tỉ lệ đã dùng. */
export function ActionLogPage() {
  return (
    <Card>
      <Tabs
        items={[
          { key: 'log', label: 'Mọi việc', children: <LogTab /> },
          { key: 'stats', label: 'Tỉ lệ thật', children: <StatsTab /> },
        ]}
      />
    </Card>
  )
}
