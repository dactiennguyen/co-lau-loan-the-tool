import { Card, Col, Form, Row, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { Explain } from '@/components/config/Explain'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { CLAN_CORE_LIMITS as L, CLAN_MAX_LEVEL, fallsAt, levelRows, xuForWeeklyMerit, type LevelRow } from '@/lib/clanCore'
import { mutate } from '@/pages/drops/BandsEditor'
import type { ClanCore } from '@/types/rules'
import { RulesShell } from './parts'

/** Nhãn nguồn của một số (như clan.md): đo từ game gốc hay project đặt. */
function Source({ from }: { from: 'gốc' | 'project' | 'một phần' }) {
  const color = from === 'gốc' ? 'green' : from === 'một phần' ? 'gold' : 'default'
  const label = from === 'gốc' ? 'Game gốc' : from === 'một phần' ? 'Gốc một phần' : 'Project đặt'
  return (
    <Tag color={color} style={{ marginInlineStart: 6, fontWeight: 400 }}>
      {label}
    </Tag>
  )
}

type Edit = (fn: (d: ClanCore) => void) => void

/** Bảng theo cấp: mỗi dòng một cấp 1…10 (quân số, duy trì của cấp đó; Thanh thế, Quân lương để lên cấp kế). */
function LevelTable({ r, set }: { r: ClanCore; set: Edit }) {
  const columns: TableColumnsType<LevelRow> = [
    { title: 'Cấp', dataIndex: 'level', width: 60, render: (v: number) => <span className="num">{v}</span> },
    {
      title: (
        <>
          Quân số tối đa
          <Source from="một phần" />
        </>
      ),
      dataIndex: 'capacity',
      render: (_: number, row) => {
        const i = row.level - 1
        return (
          <IntInput
            aria-label={`Quân số cấp ${row.level}`}
            min={1}
            max={L.capacityMax}
            width={100}
            status={fallsAt(r.capacity, i) ? 'error' : undefined}
            value={r.capacity[i] ?? 0}
            onChange={(v) => set((d) => void (d.capacity[i] = v))}
          />
        )
      },
    },
    {
      title: (
        <>
          Duy trì / tuần (Xu)
          <Source from="một phần" />
        </>
      ),
      dataIndex: 'upkeep',
      render: (_: number, row) => {
        const i = row.level - 1
        return <IntInput aria-label={`Duy trì cấp ${row.level}`} max={L.upkeepMax} width={140} value={r.upkeep[i] ?? 0} onChange={(v) => set((d) => void (d.upkeep[i] = v))} />
      },
    },
    {
      title: (
        <>
          Thanh thế cần lên cấp kế
          <Source from="một phần" />
        </>
      ),
      dataIndex: 'prestige',
      render: (v: number | undefined, row) => {
        const i = row.level - 1
        if (v === undefined) return <Hint>cấp tối đa</Hint>
        return (
          <IntInput
            aria-label={`Thanh thế lên cấp ${row.level + 1}`}
            min={1}
            max={L.xuMax}
            width={150}
            status={fallsAt(r.prestige_need, i) ? 'error' : undefined}
            value={v}
            onChange={(x) => set((d) => void (d.prestige_need[i] = x))}
          />
        )
      },
    },
    {
      title: (
        <>
          Quân lương tiêu khi lên (Xu)
          <Source from="một phần" />
        </>
      ),
      dataIndex: 'cost',
      render: (v: number | undefined, row) => {
        const i = row.level - 1
        if (v === undefined) return <Hint>cấp tối đa</Hint>
        return <IntInput aria-label={`Quân lương lên cấp ${row.level + 1}`} max={L.xuMax} width={150} value={v} onChange={(x) => set((d) => void (d.upgrade_cost[i] = x))} />
      },
    },
  ]
  return <Table<LevelRow> rowKey="level" size="small" pagination={false} dataSource={levelRows(r)} columns={columns} scroll={{ x: 'max-content' }} />
}

/** Một ô số trong lưới. */
function Num({
  label,
  help,
  from,
  value,
  onChange,
  min = 0,
  max,
  suffix,
}: {
  label: string
  help: string
  from: 'gốc' | 'project' | 'một phần'
  value: number
  onChange: (v: number) => void
  min?: number
  max: number
  suffix?: string
}) {
  return (
    <Form.Item
      label={
        <>
          {label}
          <Source from={from} />
        </>
      }
      extra={help}
    >
      <IntInput min={min} max={max} width={150} suffix={suffix} value={value} onChange={onChange} />
    </Form.Item>
  )
}

const GRID = { display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(230px, 1fr))', columnGap: 16 } as const

/**
 * Luật Sứ quân › Luật chung (khoá `clan_core`, `[clan_core]` của world.toml): phí và cấp lập, bảng theo cấp, góp, số chức, Tinh
 * binh, Thanh thế từ trận thắng, mục tiêu tuần, đơn xin, lời mời.
 */
export function ClanCorePage() {
  const cfg = useConfigDraft<ClanCore>('clan_core')
  const set: Edit = (fn) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Các số chung của sứ quân. Mặc định là đúng các số đang chạy trước đây; nhãn bên cạnh mỗi ô cho biết số đó đo từ game gốc hay project tự đặt. Lưu xong có tác dụng ngay với lệnh sau đó; người
          đang online nhận lại phí, cấp lập và số góp (không cần khởi động lại, không cần client mới). Hạ quân số hay số Quân sư, Thống lĩnh <b>không đuổi, không hạ chức ai</b>: chỉ chặn người mới
          vào, phong thêm. Đơn hết hạn 48 giờ, chờ 24 giờ sau khi rời, giải tán sau 24 giờ, nhường Chủ soái cần ở 3 ngày giữ cố định (câu trong game ghi sẵn các số này).
        </>
      }
    >
      {(r) => (
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Explain title="Cách tính">
            Lập sứ quân tốn {fmt(r.create_fee)} Ken, nhân vật cấp {r.create_level} trở lên. Lên cấp cần đủ Thanh thế (không tiêu) và tiêu Quân lương; cấp tối đa {CLAN_MAX_LEVEL}. Lúc sang tuần (thứ
            Hai 00:00) trừ phí duy trì theo cấp, thiếu thì tính một tuần thiếu lương. Góp tối thiểu {fmt(r.donate_min)} Xu, mỗi {fmt(r.xu_per_merit)} Xu = 1 quân công, tối đa {r.donate_merit_week}{' '}
            quân công mỗi tuần từ góp (góp {fmt(xuForWeeklyMerit(r))} Xu là đủ). Mỗi trận thắng quái +1 Thanh thế, tối đa {fmt(r.win_prestige_week)} mỗi người mỗi tuần. Cả sứ quân thắng{' '}
            {fmt(r.goal_wins)} trận hay nhận {fmt(r.goal_activity)} điểm năng động trong tuần thì +{fmt(r.goal_prestige)} Thanh thế mỗi mục tiêu (mục tiêu Tiễu phỉ cũng thưởng số này).
          </Explain>
          <Card size="small" title="Bảng theo cấp">
            <Typography.Paragraph type="secondary" style={{ marginTop: 0 }}>
              Quân số và Thanh thế không được giảm dần theo cấp (ô đỏ). Đo từ game gốc: quân số cấp 3 = 30, cấp 5 = 40; duy trì cấp 3 = 15.000, cấp 5 = 25.000; Thanh thế 3→4 = 9.500, 5→6 = 29.500;
              Quân lương lên 3–6. Các ô còn lại project đặt.
            </Typography.Paragraph>
            <LevelTable r={r} set={set} />
          </Card>
          <Row gutter={[16, 16]}>
            <Col xs={24} xl={12}>
              <Card size="small" title="Lập và góp">
                <Form layout="vertical" style={GRID}>
                  <Num label="Phí lập" help="Ken" from="gốc" max={L.createFeeMax} suffix="Ken" value={r.create_fee} onChange={(v) => set((d) => void (d.create_fee = v))} />
                  <Num
                    label="Cấp lập"
                    help="Cấp nhân vật tối thiểu (không quá cấp tối đa)"
                    from="gốc"
                    min={1}
                    max={10_000}
                    value={r.create_level}
                    onChange={(v) => set((d) => void (d.create_level = v))}
                  />
                  <Num label="Góp tối thiểu" help="Xu mỗi lần góp" from="gốc" min={1} max={L.donateXuMax} suffix="Xu" value={r.donate_min} onChange={(v) => set((d) => void (d.donate_min = v))} />
                  <Num label="Xu mỗi quân công" help="Không được 0" from="gốc" min={1} max={L.donateXuMax} suffix="Xu" value={r.xu_per_merit} onChange={(v) => set((d) => void (d.xu_per_merit = v))} />
                  <Num
                    label="Quân công từ góp / tuần"
                    help="Góp thêm vẫn vào quân lương"
                    from="gốc"
                    max={255}
                    value={r.donate_merit_week}
                    onChange={(v) => set((d) => void (d.donate_merit_week = v))}
                  />
                </Form>
              </Card>
            </Col>
            <Col xs={24} xl={12}>
              <Card size="small" title="Chức">
                <Form layout="vertical" style={GRID}>
                  <Num
                    label="Quân sư tối đa"
                    help="Bớt chỗ không hạ ai, chỉ chặn phong thêm"
                    from="project"
                    max={L.roleMax}
                    value={r.strategists_max}
                    onChange={(v) => set((d) => void (d.strategists_max = v))}
                  />
                  <Num
                    label="Thống lĩnh tối đa"
                    help="Bớt chỗ không hạ ai, chỉ chặn phong thêm"
                    from="project"
                    max={L.roleMax}
                    value={r.commanders_max}
                    onChange={(v) => set((d) => void (d.commanders_max = v))}
                  />
                  <Num
                    label="Mốc Tinh binh"
                    help="Quân công tuần vừa qua để lên / giữ Tinh binh, xét lúc sang tuần"
                    from="project"
                    max={L.weekMax}
                    value={r.elite_merit}
                    onChange={(v) => set((d) => void (d.elite_merit = v))}
                  />
                </Form>
              </Card>
            </Col>
            <Col xs={24} xl={12}>
              <Card size="small" title="Thanh thế và mục tiêu tuần">
                <Form layout="vertical" style={GRID}>
                  <Num
                    label="Thanh thế từ trận thắng / tuần"
                    help="Mỗi người, mỗi trận +1"
                    from="project"
                    max={L.weekMax}
                    value={r.win_prestige_week}
                    onChange={(v) => set((d) => void (d.win_prestige_week = v))}
                  />
                  <Num label="Mục tiêu 1: trận thắng" help="Cả sứ quân trong tuần" from="project" min={1} max={L.goalMax} value={r.goal_wins} onChange={(v) => set((d) => void (d.goal_wins = v))} />
                  <Num
                    label="Mục tiêu 2: điểm năng động"
                    help="Game gốc một mẫu 1.680, cách tính chưa rõ"
                    from="project"
                    min={1}
                    max={L.goalMax}
                    value={r.goal_activity}
                    onChange={(v) => set((d) => void (d.goal_activity = v))}
                  />
                  <Num label="Thanh thế mỗi mục tiêu" help="Cả mục tiêu 3 Tiễu phỉ" from="project" max={L.goalMax} value={r.goal_prestige} onChange={(v) => set((d) => void (d.goal_prestige = v))} />
                </Form>
              </Card>
            </Col>
            <Col xs={24} xl={12}>
              <Card size="small" title="Đơn xin và lời mời">
                <Form layout="vertical" style={GRID}>
                  <Num
                    label="Đơn đang chờ mỗi người"
                    help={`1–${L.applicationsPlayerMax}`}
                    from="project"
                    min={1}
                    max={L.applicationsPlayerMax}
                    value={r.applications_per_player}
                    onChange={(v) => set((d) => void (d.applications_per_player = v))}
                  />
                  <Num
                    label="Đơn đang chờ mỗi sứ quân"
                    help={`1–${L.applicationsClanMax}`}
                    from="project"
                    min={1}
                    max={L.applicationsClanMax}
                    value={r.applications_per_clan}
                    onChange={(v) => set((d) => void (d.applications_per_clan = v))}
                  />
                  <Num
                    label="Lời mời tự huỷ sau"
                    help={`${L.inviteSecondsMin}–${L.inviteSecondsMax} giây; người được mời thấy đếm ngược`}
                    from="project"
                    min={L.inviteSecondsMin}
                    max={L.inviteSecondsMax}
                    suffix="giây"
                    value={r.invite_seconds}
                    onChange={(v) => set((d) => void (d.invite_seconds = v))}
                  />
                </Form>
              </Card>
            </Col>
          </Row>
        </Space>
      )}
    </RulesShell>
  )
}
