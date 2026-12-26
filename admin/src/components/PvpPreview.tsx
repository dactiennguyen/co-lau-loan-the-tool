import { useState, type ReactNode } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Alert, Card, Col, Progress, Row, Select, Space, Spin, Table, Tooltip, Typography } from 'antd'
import { QuestionCircleOutlined } from '@ant-design/icons'
import { AdminEventsService } from '@/services/adminEvents.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatDecimal } from '@/lib/format'
import { Explain } from '@/components/config/Explain'
import { ElementTag } from '@/components/GameCells'
import { useDebounce } from '@/hooks/useDebounce'
import { BRAND, GAME } from '@/theme'
import type { PvpReq, PvpResult, PvpSide } from '@/types'
import { usePlayers } from '@/hooks/usePlayerQueries'

const BAR = { hp: GAME.stat.hp, mp: '#38BDF8', rage: '#FB923C' }
/** Thanh chia ô theo số hàng cần; quá nhiều hàng thì vẽ thanh liền. */
const STEPS_MAX = 24

const pct = (v: number) => `${(v * 100).toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%`
const dec = (v: number, d = 2) => v.toLocaleString('vi-VN', { maximumFractionDigits: d })

/**
 * Tính trước trận Khiêu chiến giữa hai nhân vật (`POST /sim/pvp`): mỗi bên vào trận đầy máu, nội lực và nộ 0; thanh nội lực,
 * nộ chia ô theo số hàng 3 viên âm dương, đào cần ăn để đầy; bảng hụt, chí mạng, đòn 3 kiếm, số đòn để hạ. Số do server tính
 * bằng đúng công thức của trận.
 */
export function PvpPreview({ req, labels = ['Bên A', 'Bên B'] }: { req: PvpReq | null; labels?: [string, string] }) {
  const body = useDebounce(req, 300)
  const q = useQuery({
    queryKey: ['sim-pvp', body],
    queryFn: () => AdminEventsService.pvp(body!),
    enabled: !!body,
    placeholderData: keepPreviousData,
  })
  if (q.error) return <Alert type="error" showIcon title={errorMessage(q.error, 'Không tính được')} />
  const d = q.data
  if (!d) return <Card loading size="small" />
  const names: [string, string] = [d.a.name || labels[0], d.b.name || labels[1]]
  if (names[1] === names[0]) names[1] += ' (bản sao)'
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%', opacity: q.isPlaceholderData ? 0.6 : 1 }}>
      <Row gutter={[12, 12]}>
        <Col xs={24} lg={12}>
          <SideCard s={d.a} foe={d.b} name={names[0]} foeName={names[1]} r={d.rules} />
        </Col>
        <Col xs={24} lg={12}>
          <SideCard s={d.b} foe={d.a} name={names[1]} foeName={names[0]} r={d.rules} />
        </Col>
      </Row>
      <Fight d={d} names={names} />
      <HowTo d={d} names={names} />
    </Space>
  )
}

function Bar({ label, color, percent, steps, children }: { label: string; color: string; percent: number; steps?: number | null; children: ReactNode }) {
  const n = steps && steps <= STEPS_MAX ? steps : undefined
  return (
    <div>
      <Space size={6} style={{ width: '100%', justifyContent: 'space-between' }}>
        <Typography.Text strong style={{ color }}>
          {label}
        </Typography.Text>
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          {children}
        </Typography.Text>
      </Space>
      <Progress percent={percent} steps={n} size={n ? { height: 10, width: Math.max(8, Math.floor(260 / n)) } : undefined} strokeColor={color} showInfo={false} style={{ margin: 0 }} />
    </div>
  )
}

function SideCard({ s, foe, name, foeName, r }: { s: PvpSide; foe: PvpSide; name: string; foeName: string; r: PvpResult['rules'] }) {
  const extras = [s.absorb && `hấp thu ${s.absorb}%`, s.pierce && `xuyên giáp ${s.pierce}%`, s.block && `cản đòn ${s.block}%`, s.revive && `hồi sinh ${s.revive}%`].filter(Boolean)
  return (
    <Card
      size="small"
      title={
        <Space size={8}>
          <span>{name}</span>
          <ElementTag element={s.element} />
          <Typography.Text type="secondary">cấp {s.level}</Typography.Text>
        </Space>
      }
    >
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        <Bar label={`HP ${formatCount(s.maxHp)}`} color={BAR.hp} percent={100}>
          vào trận đầy máu · 1 hàng 3 tim hồi <b>{formatCount(s.heartRow)}</b> HP ({pct(s.maxHp ? s.heartRow / s.maxHp : 0)} máu)
        </Bar>
        <Bar label={`Nội lực (đầy ${r.mpMax})`} color={BAR.mp} percent={100} steps={s.mpRows}>
          1 hàng 3 âm dương +<b>{s.yinRow}</b> → {s.mpRows ? <b>{s.mpRows} hàng</b> : 'không bao giờ'} là đầy
        </Bar>
        <Bar label={`Nộ (đầy ${r.rageFull})`} color={BAR.rage} percent={100} steps={s.rageRows}>
          1 hàng 3 đào +<b>{s.peachRow}</b> → {s.rageRows ? <b>{s.rageRows} hàng</b> : 'không bao giờ'} là đầy, đòn sau × 2
        </Bar>
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Mỗi ô của thanh là một hàng 3 viên phải ăn để đầy. Vào trận nội lực và nộ đều là 0, hết trận thì mất.
        </Typography.Text>
        <Row gutter={[8, 4]}>
          <Stat label="Tấn công" v={formatCount(s.attack)} />
          <Stat label="P.Thủ" v={formatCount(s.defense)} />
          <Stat label="Chính xác" v={formatCount(s.accuracy)} />
          <Stat label="Né tránh" v={formatCount(s.evasion)} />
          <Stat label="Chí mạng" v={`${s.crit}%`} />
          <Stat label="Né được" v={pct(foe.vs.miss)} hint={`Đòn kiếm của ${foeName} hụt bấy nhiêu phần`} strong />
        </Row>
        {extras.length > 0 && <Typography.Text type="secondary">Thú cưng, cánh: {extras.join(' · ')}</Typography.Text>}
      </Space>
    </Card>
  )
}

function Stat({ label, v, hint, strong }: { label: string; v: string; hint?: string; strong?: boolean }) {
  return (
    <Col span={8}>
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        {label}
        {hint && (
          <Tooltip title={hint}>
            <QuestionCircleOutlined style={{ marginLeft: 4 }} />
          </Tooltip>
        )}
      </Typography.Text>
      <div className="num" style={{ fontWeight: strong ? 700 : 500, color: strong ? BRAND.primary : undefined }}>
        {v}
      </div>
    </Col>
  )
}

function Fight({ d, names }: { d: PvpResult; names: [string, string] }) {
  const [a, b] = [d.a.vs, d.b.vs]
  const rows: { k: string; label: ReactNode; a: ReactNode; b: ReactNode }[] = [
    { k: 'hit', label: 'Đánh trúng', a: pct((1 - a.miss) * (1 - a.blocked)), b: pct((1 - b.miss) * (1 - b.blocked)) },
    { k: 'miss', label: 'Bị né (hụt)', a: pct(a.miss), b: pct(b.miss) },
    ...(a.blocked || b.blocked ? [{ k: 'block', label: 'Bị cản đòn', a: pct(a.blocked), b: pct(b.blocked) }] : []),
    { k: 'crit', label: `Chí mạng (× ${formatDecimal(d.rules.critMultiplier, 1)})`, a: pct(a.crit), b: pct(b.crit) },
    { k: 'hit3', label: 'Ăn 3 kiếm, trúng', a: `${formatCount(a.hit3)} máu (chí mạng ${formatCount(a.crit3)})`, b: `${formatCount(b.hit3)} máu (chí mạng ${formatCount(b.crit3)})` },
    { k: 'avg', label: 'Trung bình mỗi lần ăn 3 kiếm', a: `${dec(a.expected3, 1)} máu`, b: `${dec(b.expected3, 1)} máu` },
    {
      k: 'ko',
      label: 'Số lần ăn 3 kiếm để hạ',
      a: <b>{a.strikes ?? '—'}</b>,
      b: <b>{b.strikes ?? '—'}</b>,
    },
  ]
  return (
    <Table
      size="small"
      pagination={false}
      rowKey="k"
      dataSource={rows}
      columns={[
        { title: 'Khi đánh nhau', dataIndex: 'label' },
        { title: `${names[0]} đánh ${names[1]}`, dataIndex: 'a', align: 'right' },
        { title: `${names[1]} đánh ${names[0]}`, dataIndex: 'b', align: 'right' },
      ]}
      footer={() => (
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Chỉ tính đòn kiếm thường từ máu đầy: chưa tính nộ đầy (gấp đôi), kỹ năng, tim hồi máu, hồi sinh.
        </Typography.Text>
      )}
    />
  )
}

function HowTo({ d, names }: { d: PvpResult; names: [string, string] }) {
  const { a, b, rules: r } = d
  const def = b.defense * (1 - Math.min(a.pierce, 100) / 100)
  return (
    <Explain title={`Cách tính (ví dụ ${names[0]} đánh ${names[1]})`}>
      <div>
        {r.missMode === 'ratio' ? (
          <>
            <b>Hụt</b> = {r.missMax}% × Né tránh {names[1]} / (Né tránh {names[1]} + {dec(r.missK)} × Chính xác {names[0]}) = {r.missMax}% × {formatCount(Math.max(b.evasion, 0))} / (
            {formatCount(Math.max(b.evasion, 0))} + {dec(r.missK)} × {formatCount(Math.max(a.accuracy, 0))}), không dưới {r.missMin}% ={' '}
            <b>{pct(a.vs.miss)}</b>. Chênh bao nhiêu cũng không hụt quá {r.missMax}%.
          </>
        ) : (
          <>
            <b>Hụt</b> = 1 / (1 + e^(−(Né tránh {names[1]} − Chính xác {names[0]}) / {dec(r.missScale)})) = 1 / (1 + e^(−({formatCount(b.evasion)} − {formatCount(a.accuracy)}) / {dec(r.missScale)}))
            {r.missMin > 0 || r.missMax < 100 ? `, trong ${r.missMin}–${r.missMax}%` : ''} = <b>{pct(a.vs.miss)}</b>. Né tránh cao hơn Chính xác của đối thủ thì né được quá nửa.
          </>
        )}
      </div>
      <div>
        <b>Ăn 3 kiếm</b> = Tấn công × {dec(r.defenseK)} / ({dec(r.defenseK)} + P.Thủ đối thủ{a.pierce ? ` × ${100 - a.pierce}% vì xuyên giáp` : ''}) = {formatCount(a.attack)} × {dec(r.defenseK)} / (
        {dec(r.defenseK)} + {dec(def, 1)}) ≈ <b>{formatCount(a.vs.hit3)}</b>
        {b.absorb ? ` (đã trừ ${b.absorb}% hấp thu)` : ''}; ăn 1 hay 2 kiếm thì 1/3, 2/3 số đó. Trận PK chưa tính chênh cấp (hệ số {dec(r.levelGap)}).
      </div>
      <div>
        <b>Chí mạng</b> ={' '}
        {r.critMode === 'ratio'
          ? `Chí mạng bên đánh × ${dec(r.critK)} / (${dec(r.critK)} + Chí mạng bên bị đánh)`
          : 'Chí mạng % của bên đánh'}
        {r.critCap < 100 ? `, tối đa ${r.critCap}%` : ''}, sát thương × {formatDecimal(r.critMultiplier, 1)}. <b>Nộ</b> đầy {r.rageFull} thì đòn kiếm hay kỹ năng kế tiếp × 2 rồi về 0.
      </div>
      <div>
        <b>Mỗi viên</b>: tim hồi {dec(a.heart)} HP, âm dương +{dec(a.yin)} nội lực, đào +{dec(a.peach)} nộ ({names[0]}); trận cộng theo cả nước đi rồi làm tròn, nên một hàng 3 viên là {a.heartRow} HP,
        +{a.yinRow} nội lực, +{a.peachRow} nộ.
      </div>
    </Explain>
  )
}

/** Chọn một nhân vật làm đối thủ (ô tìm tên nhân vật hay tài khoản); để trống là đánh với chính mình. */
export function OpponentSelect({ value, onChange, self }: { value: number | null; onChange: (v: number | null) => void; self: string }) {
  const [search, setSearch] = useState('')
  const term = useDebounce(search.trim(), 250)
  const { data, isFetching } = usePlayers({ q: term, page: 1 })
  return (
    <Select
      allowClear
      showSearch={{ filterOption: false, onSearch: setSearch }}
      placeholder={`Đối thủ: ${self} (bản sao). Tìm tên hay tài khoản…`}
      value={value ?? undefined}
      onChange={(v) => onChange(v ?? null)}
      notFoundContent={isFetching ? <Spin size="small" /> : 'Không thấy ai'}
      options={(data?.items ?? []).flatMap((p) => (p.id == null ? [] : [{ value: p.id, label: `${p.name} · #${p.id} · cấp ${p.level}` }]))}
      style={{ width: 420 }}
    />
  )
}
