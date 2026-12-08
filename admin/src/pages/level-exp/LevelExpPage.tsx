import { useMemo, useState } from 'react'
import { Alert, Button, Card, Space, Table, Typography, type TableColumnsType } from 'antd'
import { MinusOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { LevelExpRow } from '@/types'
import { CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { CHART, chartProps } from '@/theme'

/** Giới hạn của server (`core::tuning::levels`): tối đa 1000 cấp, tổng EXP ≤ `XU_MAX`; đổi quá 50% thì cảnh báo. */
const LEVELS_MAX = 1000
const BIG_CHANGE = 0.5
const PAGE = 50

interface Row extends LevelExpRow {
  /** EXP tích luỹ lúc bắt đầu cấp này (mốc của world.toml). */
  start: number
  /** EXP cần của world.toml cho cấp này; `undefined` khi world.toml không có cấp đó. */
  def?: number
}

/** Bảng EXP lên cấp (khoá `level_exp`): EXP cần mỗi cấp, số dòng là cấp tối đa. */
export function LevelExpPage() {
  const cfg = useConfigDraft<LevelExpRow[]>('level_exp')
  useLeaveGuard(cfg.dirty)
  const rows = useMemo(() => cfg.draft ?? [], [cfg.draft])
  const defaults = useMemo(() => cfg.info?.default ?? [], [cfg.info])
  const running = cfg.info?.value?.length ?? 0
  const set = (fn: (d: LevelExpRow[]) => void) => mutate(cfg, fn)
  const [scale, setScale] = useState({ from: 1, to: 1, percent: 100 })
  const [page, setPage] = useState(1)

  const data: Row[] = useMemo(() => {
    let start = 0
    return rows.map((r, i) => {
      const row = { ...r, start, def: defaults[i]?.exp }
      start += r.exp
      return row
    })
  }, [rows, defaults])
  const total = data.length ? data[data.length - 1].start + data[data.length - 1].exp : 0
  const big = data.filter((r) => r.def != null && Math.abs(r.exp - r.def) > r.def * BIG_CHANGE).length
  // Trục log: dòng EXP < 1 (đang sửa dở, bảng đã báo lỗi) bỏ khỏi biểu đồ thay vì làm hỏng trục.
  const chart = useMemo(() => data.map((r) => ({ level: r.level, exp: r.exp >= 1 ? r.exp : null, def: r.def })), [data])
  const cheaper = data.filter((r) => r.def != null && r.exp < r.def).length
  const bad = data.some((r, i) => r.level !== i + 1 || r.exp < 1) || total > XU_MAX || rows.length > LEVELS_MAX

  const columns: TableColumnsType<Row> = [
    { title: 'Cấp', dataIndex: 'level', width: 70, render: (v: number) => <span className="num">{v}</span> },
    {
      title: 'EXP cần lên cấp sau',
      key: 'exp',
      width: 190,
      render: (_, r) => (
        <Space orientation="vertical" size={2}>
          <IntInput
            size="small"
            aria-label={`EXP cấp ${r.level}`}
            min={1}
            max={XU_MAX}
            width={160}
            value={r.exp}
            status={r.exp < 1 ? 'error' : undefined}
            onChange={(v) => set((d) => void (d[r.level - 1].exp = v))}
          />
          {r.level === rows.length && <Hint>cấp cao nhất: thanh EXP đầy thì đứng</Hint>}
        </Space>
      ),
    },
    {
      title: 'Tích luỹ đầu cấp',
      key: 'start',
      width: 150,
      className: 'col-computed',
      render: (_, r) => <span className="num">{fmt(r.start)}</span>,
    },
    {
      title: 'So với world.toml',
      key: 'def',
      render: (_, r) => {
        if (r.def == null) return <Hint>không có (cấp mới)</Hint>
        // Giống mặc định thì để trống: chỉ dòng đã sửa mới nổi lên.
        if (r.def === r.exp) return null
        const pct = Math.round((r.exp * 100) / r.def)
        const far = Math.abs(r.exp - r.def) > r.def * BIG_CHANGE
        return (
          <Typography.Text type={far ? 'danger' : 'warning'}>
            {fmt(r.def)} → {pct}%
          </Typography.Text>
        )
      },
    },
  ]
  const applyScale = () =>
    set((d) => {
      for (const r of d) {
        if (r.level >= scale.from && r.level <= scale.to) r.exp = Math.max(1, Math.round((r.exp * scale.percent) / 100))
      }
    })

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Mỗi dòng là EXP cần để từ cấp đó lên cấp sau (world.toml lưu mốc tích luỹ, Xuất TOML in lại dạng đó). Số dòng là{' '}
          <b>cấp tối đa</b>; dòng cuối là thanh EXP của cấp cao nhất. Quái, nhiệm vụ, kỹ năng, quà theo cấp phải nằm trong cấp tối đa
          (server kiểm cả dữ liệu). Không hạ được cấp tối đa xuống dưới cấp của nhân vật cao nhất. Nhân vật không bị tính lại: lưu
          xong người online nhận lại thông tin nhân vật, ai có EXP vượt mốc mới thì lên cấp ngay (có thể nhiều cấp một lần, nhận
          điểm như thường, không nhận thư Quà lên cấp của các mốc đó, như lên cấp lúc vào game); người offline lên cấp lúc vào
          game. Client Unity lấy EXP cần lên cấp từ server, không có bảng riêng.
        </Typography.Paragraph>
        <ConfigBar
          cfg={cfg}
          extra={
            <Typography.Text type="secondary">
              cấp tối đa {rows.length}
              {running && running !== rows.length ? ` (đang chạy ${running})` : ''} · tổng {fmt(total)} EXP
            </Typography.Text>
          }
        />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {running > 0 && rows.length < running && (
          <Alert type="warning" showIcon title={`Hạ cấp tối đa từ ${running} xuống ${rows.length}: server từ chối nếu đã có nhân vật trên cấp ${rows.length}`} />
        )}
        {(big > 0 || cheaper > 0) && (
          <Alert
            type="warning"
            showIcon
            title={[
              big > 0 ? `${big} cấp đổi quá 50% so với world.toml` : '',
              cheaper > 0 ? `${cheaper} cấp cần ít EXP hơn world.toml: người đang có EXP vượt mốc mới lên cấp ngay lúc lưu` : '',
            ]
              .filter(Boolean)
              .join(' · ')}
          />
        )}
        <Card size="small" title="EXP cần mỗi cấp" extra={<Typography.Text type="secondary">trục dọc theo cấp số nhân (log)</Typography.Text>}>
          <div style={{ width: '100%', height: 240 }}>
            <ResponsiveContainer>
              <LineChart data={chart} margin={{ top: 8, right: 12, bottom: 0, left: 0 }}>
                <CartesianGrid {...chartProps.grid} />
                <XAxis dataKey="level" type="number" domain={['dataMin', 'dataMax']} {...chartProps.axis} />
                <YAxis {...chartProps.axis} width={64} scale="log" domain={['auto', 'auto']} allowDataOverflow tickFormatter={(v: number) => fmt(v)} />
                <Tooltip
                  {...chartProps.tooltip}
                  labelFormatter={(l) => `Cấp ${l}`}
                  formatter={(v, k) => [`${fmt(Number(v))} EXP`, k === 'exp' ? 'Bản đang sửa' : 'world.toml']}
                />
                <Legend formatter={(k) => (k === 'exp' ? 'Bản đang sửa' : 'world.toml')} wrapperStyle={{ fontSize: 12 }} />
                <Line type="monotone" dataKey="def" stroke={CHART.series[1]} strokeWidth={2} strokeDasharray="5 4" dot={false} isAnimationActive={false} />
                <Line type="monotone" dataKey="exp" stroke={CHART.series[0]} strokeWidth={2} dot={false} isAnimationActive={false} />
              </LineChart>
            </ResponsiveContainer>
          </div>
        </Card>
        {bad && <Alert type="error" showIcon title={`Mỗi cấp cần EXP ≥ 1, tối đa ${LEVELS_MAX} cấp, tổng EXP ≤ ${fmt(XU_MAX)}`} />}
        <Space wrap>
          <Typography.Text>Nhân EXP từ cấp</Typography.Text>
          <IntInput size="small" aria-label="Từ cấp" min={1} max={rows.length || 1} width={80} value={scale.from} onChange={(v) => setScale({ ...scale, from: v })} />
          <Typography.Text>tới cấp</Typography.Text>
          <IntInput size="small" aria-label="Tới cấp" min={1} max={rows.length || 1} width={80} value={scale.to} onChange={(v) => setScale({ ...scale, to: v })} />
          <Typography.Text>với</Typography.Text>
          <IntInput size="small" aria-label="Phần trăm" min={1} max={10_000} width={90} suffix="%" value={scale.percent} onChange={(v) => setScale({ ...scale, percent: v })} />
          <Button size="small" disabled={!rows.length || scale.from > scale.to || scale.percent === 100} onClick={applyScale}>
            Áp vào nháp
          </Button>
        </Space>
        <Table<Row>
          rowKey="level"
          size="small"
          columns={columns}
          dataSource={data}
          loading={cfg.query.isLoading}
          pagination={{ pageSize: PAGE, current: page, onChange: setPage, showSizeChanger: false }}
          scroll={{ x: 'max-content' }}
        />
        <Space>
          <Button
            icon={<PlusOutlined />}
            disabled={rows.length >= LEVELS_MAX}
            onClick={() =>
              set((d) => void d.push({ level: d.length + 1, exp: d.length ? Math.round(d[d.length - 1].exp * 1.05) : 50 }))
            }
          >
            Thêm cấp {rows.length + 1}
          </Button>
          <Button icon={<MinusOutlined />} disabled={rows.length <= 1} onClick={() => set((d) => void d.pop())}>
            Bỏ cấp {rows.length}
          </Button>
        </Space>
      </Space>
    </Card>
  )
}
