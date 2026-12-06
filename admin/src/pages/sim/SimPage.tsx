import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import {
  App,
  Alert,
  Button,
  Card,
  Col,
  Form,
  Input,
  InputNumber,
  Radio,
  Row,
  Select,
  Space,
  Statistic,
  Table,
  Typography,
} from 'antd'
import { PlayCircleOutlined } from '@ant-design/icons'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip as RTooltip, XAxis, YAxis } from 'recharts'
import { AdminEventsService } from '@/services/adminEvents.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatDecimal, formatPercent } from '@/lib/format'
import { ELEMENTS, LIMITS } from '@/lib/constants'
import { BRAND, chartProps } from '@/theme'
import type { SimReq, SimRun } from '@/types'
import { searchFilter } from '@/lib/text'

interface Values {
  from: 'spec' | 'char'
  characterId?: number
  level: number
  element: number
  alloc: number[]
  skills: string
  gear: string
  mob?: number
  runs: number
  seed: number
  policy: SimReq['policy']
}

const pairs = (s: string) =>
  (s ?? '')
    .split(/[,;\s]+/)
    .filter(Boolean)
    .map((p) => p.split(/[:x+]/).map(Number))

export function SimPage() {
  const { message } = App.useApp()
  const [form] = Form.useForm<Values>()
  const from = Form.useWatch('from', form)
  const mobs = useQuery({ queryKey: ['admin-mobs'], queryFn: AdminEventsService.mobs })
  const sim = useMutation({ mutationFn: AdminEventsService.sim })
  const [history, setHistory] = useState<SimRun[]>([])
  const last = history[0]

  async function onFinish(v: Values) {
    const body: SimReq = { mob: v.mob!, runs: v.runs, seed: v.seed, policy: v.policy }
    if (v.from === 'char') body.characterId = v.characterId
    else
      body.player = {
        level: v.level,
        element: v.element,
        alloc: v.alloc.map((x) => x ?? 0),
        skills: pairs(v.skills).map(([id, lv]) => ({ id, level: lv || 1 })),
        equipment: pairs(v.gear).map(([item, plus, quality]) => ({ item, plus: plus || 0, quality: quality || 0, roll: 0 })),
      }
    try {
      const r = await sim.mutateAsync(body)
      const label = v.from === 'char' ? `nhân vật #${v.characterId}` : `cấp ${v.level}, hệ ${ELEMENTS[v.element]?.label ?? v.element}`
      setHistory((h) => [{ ...r, n: (h[0]?.n ?? 0) + 1, label }, ...h])
    } catch (err) {
      message.error(errorMessage(err, 'Mô phỏng thất bại'))
    }
  }

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={10}>
          <Card title="Cấu hình">
            <Form
              form={form}
              layout="vertical"
              onFinish={onFinish}
              initialValues={{ from: 'spec', level: 20, element: 1, alloc: [0, 0, 0, 0], skills: '', gear: '', runs: 1000, seed: 1, policy: 'greedy_skill' }}
            >
              <Form.Item name="from">
                <Radio.Group optionType="button" options={[{ value: 'spec', label: 'Tự nhập' }, { value: 'char', label: 'Lấy từ nhân vật' }]} />
              </Form.Item>
              {from === 'char' ? (
                <Form.Item name="characterId" label="Mã nhân vật" rules={[{ required: true, message: 'Nhập mã nhân vật' }]}>
                  <InputNumber min={1} style={{ width: '100%' }} />
                </Form.Item>
              ) : (
                <>
                  <Row gutter={12}>
                    <Col span={12}>
                      <Form.Item name="level" label="Cấp">
                        <InputNumber min={1} style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    <Col span={12}>
                      <Form.Item name="element" label="Hệ">
                        <Select options={Object.entries(ELEMENTS).map(([v, e]) => ({ value: Number(v), label: e.label }))} />
                      </Form.Item>
                    </Col>
                    {['Cường Lực', 'Thân Pháp', 'Nội Lực', 'Thể Lực'].map((k, i) => (
                      <Col xs={12} sm={6} key={k}>
                        <Form.Item name={['alloc', i]} label={k}>
                          <InputNumber min={0} style={{ width: '100%' }} />
                        </Form.Item>
                      </Col>
                    ))}
                  </Row>
                  <Form.Item name="skills" label="Kỹ năng (mã:cấp, cách nhau dấu phẩy)">
                    <Input placeholder="1:3, 4:1" />
                  </Form.Item>
                  <Form.Item name="gear" label="Trang bị (mã+cường hoá+phẩm chất)">
                    <Input placeholder="301+6+1, 331" />
                  </Form.Item>
                </>
              )}
              <Form.Item name="mob" label="Quái" rules={[{ required: true, message: 'Chọn quái' }]}>
                <Select
                  showSearch={searchFilter}
                  loading={mobs.isLoading}
                  placeholder="Chọn quái"
                  options={(mobs.data ?? []).map((m) => ({ value: m.id, label: `${m.name} · cấp ${m.level}${m.boss ? ' · boss' : ''}` }))}
                />
              </Form.Item>
              <Row gutter={12}>
                <Col xs={12} sm={8}>
                  <Form.Item name="runs" label="Số lần">
                    <InputNumber min={1} max={LIMITS.simRunsMax} style={{ width: '100%' }} />
                  </Form.Item>
                </Col>
                <Col xs={12} sm={8}>
                  <Form.Item name="seed" label="Seed">
                    <InputNumber min={0} style={{ width: '100%' }} />
                  </Form.Item>
                </Col>
                <Col xs={24} sm={8}>
                  <Form.Item name="policy" label="Cách đánh">
                    <Select options={[{ value: 'greedy_skill', label: 'Ăn nhiều + kỹ năng' }, { value: 'greedy', label: 'Ăn nhiều nhất' }]} />
                  </Form.Item>
                </Col>
              </Row>
              <Button type="primary" htmlType="submit" icon={<PlayCircleOutlined />} loading={sim.isPending}>
                Chạy
              </Button>
            </Form>
          </Card>
        </Col>
        <Col xs={24} xl={14}>
          <Card title={last ? `Kết quả #${last.n}` : 'Kết quả'}>
            {last ? (
              <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                <Typography.Text type="secondary">
                  {last.label} (HP {formatCount(last.playerHp)}, tấn công {formatCount(last.playerAttack)}) đánh {last.mob} cấp {last.mobLevel} ·{' '}
                  {formatCount(last.runs)} trận trong {formatCount(last.elapsedMs)} ms
                </Typography.Text>
                {last.asked != null && last.runs < last.asked && (
                  <Alert type="warning" showIcon title={`Quá 10 giây: chỉ chạy ${formatCount(last.runs)}/${formatCount(last.asked)} trận.`} />
                )}
                <Row gutter={[16, 16]}>
                  {[
                    ['Tỉ lệ thắng', formatPercent(last.winRate), last.winRate >= 0.8 ? BRAND.success : last.winRate < 0.5 ? BRAND.error : undefined],
                    ['Lượt mỗi trận', formatDecimal(last.avgPlayerTurns)],
                    ['ST/lượt (mình)', formatDecimal(last.avgPlayerDamage)],
                    ['ST/lượt (quái)', formatDecimal(last.avgMobDamage)],
                    ['Chí mạng', formatPercent(last.critRate)],
                    ['Hụt mình / quái', `${formatPercent(last.missRate)} / ${formatPercent(last.mobMissRate)}`],
                    ['HP còn lại', `${formatDecimal(last.avgHpLeftPercent)}%`],
                    ['Kỹ năng mỗi trận', formatDecimal(last.castsPerBattle)],
                  ].map(([k, v, color]) => (
                    <Col xs={12} md={6} key={k}>
                      <Statistic title={k} value={v} styles={{ content: color ? { color } : undefined }} />
                    </Col>
                  ))}
                </Row>
                {last.timeouts > 0 && <Typography.Text type="secondary">{formatCount(last.timeouts)} trận không dứt (tính là thua).</Typography.Text>}
              </Space>
            ) : (
              <Typography.Text type="secondary">Chạy một cấu hình để xem kết quả. Các lần chạy được giữ ở bảng dưới để so sánh (không lưu).</Typography.Text>
            )}
          </Card>
        </Col>
      </Row>
      {history.length > 0 && (
        <Card title="So sánh" extra={<Button onClick={() => setHistory([])}>Xoá bảng</Button>}>
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <ResponsiveContainer width="100%" height={200}>
              <BarChart data={[...history].reverse().map((r) => ({ name: `#${r.n}`, win: Math.round(r.winRate * 1000) / 10 }))}>
                <CartesianGrid {...chartProps.grid} />
                <XAxis dataKey="name" {...chartProps.axis} />
                <YAxis unit="%" domain={[0, 100]} {...chartProps.axis} />
                <RTooltip {...chartProps.tooltip} formatter={(v) => [`${formatDecimal(Number(v))}%`, 'Thắng']} />
                <Bar dataKey="win" fill={BRAND.success} isAnimationActive={false} radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
            <Table
              rowKey="n"
              size="small"
              pagination={false}
              scroll={{ x: 'max-content' }}
              dataSource={history}
              columns={[
                { title: '#', dataIndex: 'n', width: 50 },
                { title: 'Người chơi', dataIndex: 'label' },
                { title: 'Quái', key: 'm', render: (_, r) => `${r.mob} (${r.mobLevel})` },
                { title: 'Cách đánh', dataIndex: 'policy', render: (p: string) => (p === 'greedy' ? 'Ăn nhiều nhất' : 'Ăn nhiều + kỹ năng') },
                { title: 'Thắng', dataIndex: 'winRate', align: 'right', sorter: (a, b) => a.winRate - b.winRate, render: formatPercent },
                { title: 'Lượt', dataIndex: 'avgPlayerTurns', align: 'right', render: (v: number) => formatDecimal(v) },
                { title: 'ST/lượt', dataIndex: 'avgPlayerDamage', align: 'right', render: (v: number) => formatDecimal(v) },
                { title: 'ST quái/lượt', dataIndex: 'avgMobDamage', align: 'right', render: (v: number) => formatDecimal(v) },
                { title: 'HP còn', dataIndex: 'avgHpLeftPercent', align: 'right', render: (v: number) => `${formatDecimal(v, 0)}%` },
                { title: 'Seed', dataIndex: 'seed', align: 'right', render: (v: number) => formatCount(v) },
              ]}
            />
          </Space>
        </Card>
      )}
    </Space>
  )
}
