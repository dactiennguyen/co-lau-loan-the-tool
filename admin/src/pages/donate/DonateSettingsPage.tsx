import { useMemo, useState, type ReactNode } from 'react'
import { useSearchParams } from 'react-router-dom'
import {
  Alert,
  Badge,
  Button,
  Card,
  Col,
  DatePicker,
  Descriptions,
  Empty,
  Form,
  Input,
  Row,
  Select,
  Space,
  Switch,
  Table,
  Tabs,
  Tag,
  Typography,
} from 'antd'
import { DeleteOutlined, PlusOutlined, SortAscendingOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput } from '@/components/config/fields'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import { VIETQR_BANKS, findBankByBin } from '@/lib/banks'
import {
  ACCOUNT_NUMBER_MAX,
  AMOUNT_MAX,
  BONUS_PERCENT_MAX,
  BONUS_TIERS_MAX,
  KIM_PER_THOUSAND_MAX,
  PRESETS_MAX,
  SAMPLE_USERNAME,
  TEXT_MAX,
  USERNAME_SLOT,
  bankName,
  fillMemo,
  memoProblem,
  quote,
  tabProblems,
  vnd,
  type DonateTab,
} from '@/lib/donate'
import { BRAND, GAME } from '@/theme'
import type { DonateRules, GameButton } from '@/types/donate'
import { DonateMilestones } from './DonateMilestones'
import { DonatePromos, fromPicker, toPicker } from './DonatePromos'
import { WebhookKeyCard } from './WebhookKeyCard'

/** Số tiền ví dụ cho bảng "Tính Kim" (thêm các mức gợi ý, mốc thưởng). */
const SAMPLE_AMOUNTS = [50_000, 100_000, 500_000]
const SAMPLE_ROWS_MAX = 12

const TABS: { key: DonateTab; label: string }[] = [
  { key: 'receive', label: 'Nhận tiền' },
  { key: 'web', label: 'Nội dung & số tiền' },
  { key: 'kim', label: 'Kim & khuyến mại' },
  { key: 'milestones', label: 'Mốc tích luỹ' },
]
/** Nút Nạp Kim trong game theo nền tảng. */
const GAME_BUTTONS: { key: keyof GameButton; label: string }[] = [
  { key: 'android', label: 'Android' },
  { key: 'ios', label: 'iOS' },
  { key: 'pc', label: 'PC (Windows, Mac)' },
]
const GAME_BUTTON_OFF: GameButton = { android: false, ios: false, pc: false }
const isTab = (v: string | null): v is DonateTab => TABS.some((t) => t.key === v)

function Section({ title, children, extra }: { title: string; children: ReactNode; extra?: ReactNode }) {
  return (
    <Card size="small" title={title} extra={extra} style={{ marginBottom: 12 }}>
      {children}
    </Card>
  )
}

/**
 * Nạp Kim › Cài đặt (khoá `donate`), chia tab: Nhận tiền (bật/tắt, nút trong game theo nền tảng, khoá webhook SieuThiCode lưu riêng, ngân hàng), Nội dung & số tiền
 * (nội dung chuyển khoản, mức tiền), Kim & khuyến mại (tỉ lệ, bậc thưởng, đợt khuyến mại theo ngày), Mốc tích luỹ. Một bản
 * nháp và một nút Áp dụng cho cả bốn tab; tab có lỗi hiện số lỗi.
 */
export function DonateSettingsPage() {
  const cfg = useConfigDraft<DonateRules>('donate')
  useLeaveGuard(cfg.dirty)
  const r = cfg.draft
  const set = (fn: (d: DonateRules) => void) => mutate(cfg, fn)
  const [sp, setSp] = useSearchParams()
  const tab: DonateTab = isTab(sp.get('tab')) ? (sp.get('tab') as DonateTab) : 'receive'
  const byTab = useMemo(() => (r ? tabProblems(r) : null), [r])
  const problems = byTab ? TABS.flatMap((t) => byTab[t.key]) : []
  const memoErr = r ? memoProblem(r.memo_template) : null
  const bank = r ? findBankByBin(r.bank.bin) : undefined

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Cửa sổ Nạp Kim trong game hiện ngân hàng, mã VietQR, nội dung chuyển khoản (có tên tài khoản của người chơi), các mức
          chọn nhanh và số Kim mỗi mức (theo tỉ lệ, bậc thưởng và đợt khuyến mại người chơi đang được). Mỗi giao dịch khớp tài khoản
          được đổi ra Kim rồi cộng thẳng vào nhân vật (hay gửi trong thư, chọn ở tab Kim & khuyến mại), cộng quà mốc tích luỹ qua
          thư nếu vượt mốc. Lưu xong có hiệu lực ngay cho cửa sổ trong game và giao dịch tới sau đó; giao dịch đã ghi giữ số Kim đã tính.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {problems.length > 0 && (
          <Alert
            type="warning"
            showIcon
            title="Server sẽ từ chối bản này"
            description={
              <ul style={{ margin: 0, paddingInlineStart: 18 }}>
                {problems.map((p) => (
                  <li key={p}>{p}</li>
                ))}
              </ul>
            }
          />
        )}
        {r && byTab && (
          <Tabs
            activeKey={tab}
            onChange={(k) =>
              setSp(
                (prev) => {
                  const n = new URLSearchParams(prev)
                  n.set('tab', k)
                  return n
                },
                { replace: true },
              )
            }
            items={TABS.map((t) => ({
              key: t.key,
              label: (
                <Badge count={byTab[t.key].length} size="small" offset={[8, -2]}>
                  <span>{t.label}</span>
                </Badge>
              ),
              children: body(t.key),
            }))}
          />
        )}
      </Space>
    </Card>
  )

  function body(key: DonateTab) {
    if (!r) return null
    switch (key) {
      case 'receive':
        return (
          <Row gutter={[16, 0]}>
            <Col xs={24} xl={14}>
              <Section title="Trạng thái">
                <Space size={10} align="center">
                  <Switch checked={r.enabled} onChange={(v) => set((d) => void (d.enabled = v))} />
                  <Typography.Text strong>{r.enabled ? 'Đang mở Nạp Kim' : 'Đang đóng'}</Typography.Text>
                </Space>
                <div>
                  <Hint>
                    Đóng thì nút Nạp Kim trong game ẩn đi; chuyển khoản tới vẫn được ghi lại (trạng thái Lúc đang tắt) để gửi quà tay
                    ở tab Giao dịch. Mở cần mã BIN và số tài khoản.
                  </Hint>
                </div>
              </Section>

              <Section title="Nút Nạp Kim trong game">
                <Space size={[28, 10]} wrap>
                  {GAME_BUTTONS.map((b) => (
                    <Space key={b.key} size={8} align="center">
                      <Switch
                        aria-label={`Nút Nạp Kim trên ${b.label}`}
                        checked={!!r.game_button?.[b.key]}
                        onChange={(v) => set((d) => void (d.game_button = { ...GAME_BUTTON_OFF, ...d.game_button, [b.key]: v }))}
                      />
                      <Typography.Text strong>{b.label}</Typography.Text>
                    </Space>
                  ))}
                </Space>
                {!r.enabled && GAME_BUTTONS.some((b) => r.game_button?.[b.key]) && (
                  <Alert type="info" showIcon style={{ marginTop: 10 }} title="Nạp Kim đang đóng nên nút trong game vẫn ẩn." />
                )}
                <div>
                  <Hint>
                    Bật nền tảng nào thì game trên nền tảng đó có nút Nạp Kim (viên Kim có dấu cộng) cạnh nút Thư và mục Nạp Kim trong Menu, bấm vào
                    mở cửa sổ Nạp Kim (mã QR, số tài khoản, số Kim mỗi mức). Áp dụng là người đang online thấy ngay. Cần bản game có nút này.
                    Nội dung và số tiền lấy ở tab Nội dung &amp; số tiền, số Kim ở tab Kim &amp; khuyến mại.
                  </Hint>
                </div>
              </Section>

              <Section title="Tài khoản nhận tiền">
                <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(240px, 1fr))', columnGap: 16 }}>
                  <Form.Item label="Ngân hàng (VietQR)" tooltip="Chọn để điền mã BIN và tên; ngân hàng không có trong danh sách thì gõ mã BIN">
                    <Select
                      allowClear
                      showSearch={{ optionFilterProp: 'label' }}
                      placeholder="Chọn ngân hàng"
                      value={bank?.bin}
                      onChange={(bin: string | undefined) =>
                        set((d) => {
                          const prev = findBankByBin(d.bank.bin)
                          const next = bin ? findBankByBin(bin) : undefined
                          d.bank.bin = bin ?? ''
                          // Tên hiện cho người chơi theo ngân hàng mới, trừ khi đã tự đặt tên khác.
                          if (!d.bank.name || d.bank.name === prev?.name) d.bank.name = next?.name ?? ''
                        })
                      }
                      options={VIETQR_BANKS.map((b) => ({ value: b.bin, label: `${b.name} (${b.code}) · ${b.bin}` }))}
                    />
                  </Form.Item>
                  <Form.Item
                    label="Mã BIN"
                    validateStatus={r.bank.bin && !/^\d{6}$/.test(r.bank.bin) ? 'error' : undefined}
                    help={r.bank.bin && !/^\d{6}$/.test(r.bank.bin) ? '6 chữ số' : undefined}
                  >
                    <Input
                      className="num"
                      maxLength={6}
                      placeholder="970422"
                      value={r.bank.bin}
                      onChange={(e) => set((d) => void (d.bank.bin = e.target.value.replace(/\D/g, '')))}
                    />
                  </Form.Item>
                  <Form.Item label="Tên ngân hàng hiện cho người chơi">
                    <Input
                      maxLength={TEXT_MAX}
                      placeholder="MB Bank"
                      value={r.bank.name}
                      onChange={(e) => set((d) => void (d.bank.name = e.target.value))}
                    />
                  </Form.Item>
                  <Form.Item label="Số tài khoản" tooltip={`Chỉ chữ số, tối đa ${ACCOUNT_NUMBER_MAX}`}>
                    <Input
                      className="num"
                      maxLength={ACCOUNT_NUMBER_MAX}
                      placeholder="0123456789"
                      value={r.bank.account_number}
                      onChange={(e) => set((d) => void (d.bank.account_number = e.target.value.replace(/\D/g, '')))}
                    />
                  </Form.Item>
                  <Form.Item label="Chủ tài khoản" tooltip="In hoa không dấu như ngân hàng ghi; gõ có dấu tự bỏ dấu">
                    <Input
                      maxLength={TEXT_MAX}
                      placeholder="NGUYEN VAN A"
                      value={r.bank.account_name}
                      onChange={(e) => set((d) => void (d.bank.account_name = bankName(e.target.value)))}
                    />
                  </Form.Item>
                </Form>
              </Section>
            </Col>
            <Col xs={24} xl={10}>
              <WebhookKeyCard />
            </Col>
          </Row>
        )
      case 'web':
        return (
          <Row gutter={[16, 0]}>
            <Col xs={24} xl={14}>
              <Section title="Nội dung chuyển khoản">
                <Form layout="vertical">
                  <Form.Item
                    label="Mẫu"
                    validateStatus={memoErr ? 'error' : undefined}
                    help={
                      memoErr ?? (
                        <>
                          Người chơi <Typography.Text code>{SAMPLE_USERNAME}</Typography.Text> chuyển với nội dung{' '}
                          <Typography.Text code strong>
                            {fillMemo(r.memo_template, SAMPLE_USERNAME)}
                          </Typography.Text>
                        </>
                      )
                    }
                    extra={`Có đúng một ${USERNAME_SLOT}, trước nó ít nhất 2 chữ hay số (để tìm được tên trong nội dung ngân hàng gửi về; ngân hàng hay bỏ dấu, viết hoa, bỏ “_”). Đổi mẫu thì giao dịch người chơi chuyển theo mẫu cũ không khớp nữa.`}
                  >
                    <Input
                      maxLength={TEXT_MAX}
                      style={{ maxWidth: 360 }}
                      value={r.memo_template}
                      onChange={(e) => set((d) => void (d.memo_template = e.target.value))}
                    />
                  </Form.Item>
                </Form>
              </Section>

              <Section title="Số tiền trong cửa sổ Nạp Kim">
                <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))', columnGap: 16 }}>
                  <Form.Item label="Tối thiểu (đ)" tooltip="Ít hơn thì ghi lại (Dưới mức tối thiểu), không tự gửi quà">
                    <IntInput min={1} max={AMOUNT_MAX} width={170} value={r.min_amount} onChange={(v) => set((d) => void (d.min_amount = v))} />
                  </Form.Item>
                  <Form.Item label="Bước của ô số tiền (đ)">
                    <IntInput min={1} max={AMOUNT_MAX} width={170} value={r.step_amount} onChange={(v) => set((d) => void (d.step_amount = v))} />
                  </Form.Item>
                </Form>
                <Typography.Text type="secondary">Mức chọn nhanh (tối đa {PRESETS_MAX}, mỗi mức từ số tiền tối thiểu):</Typography.Text>
                <Space wrap size={[8, 8]} style={{ marginTop: 8, display: 'flex' }}>
                  {r.presets.map((p, i) => (
                    <Space.Compact key={i}>
                      <IntInput
                        min={1}
                        max={AMOUNT_MAX}
                        width={130}
                        value={p}
                        status={p < r.min_amount ? 'error' : undefined}
                        onChange={(v) => set((d) => void (d.presets[i] = v))}
                      />
                      <Button
                        aria-label="Bỏ mức"
                        icon={<DeleteOutlined />}
                          onClick={() => set((d) => void d.presets.splice(i, 1))}
                      />
                    </Space.Compact>
                  ))}
                  <Button
                    type="dashed"
                    icon={<PlusOutlined />}
                    disabled={r.presets.length >= PRESETS_MAX}
                    onClick={() =>
                      set((d) => void d.presets.push(Math.max(d.min_amount, (d.presets[d.presets.length - 1] ?? 0) * 2 || d.min_amount)))
                    }
                  >
                    Thêm mức
                  </Button>
                  <Button
                    icon={<SortAscendingOutlined />}
                    disabled={r.presets.length < 2}
                    onClick={() => set((d) => void d.presets.sort((a, b) => a - b))}
                  >
                    Sắp xếp
                  </Button>
                </Space>
              </Section>
            </Col>
            <Col xs={24} xl={10}>
              <Section title="Người chơi thấy (cửa sổ Nạp Kim)">
                {!r.enabled && (
                  <Alert type="info" showIcon style={{ marginBottom: 10 }} title="Đang đóng: cửa sổ trong game báo “Nạp Kim chưa mở”." />
                )}
                <Descriptions size="small" bordered column={1} styles={{ label: { whiteSpace: 'nowrap' } }}>
                  <Descriptions.Item label="Ngân hàng">
                    {r.bank.name || <Typography.Text type="secondary">chưa đặt</Typography.Text>}
                    {r.bank.bin && (
                      <Typography.Text type="secondary" className="num">
                        {' '}
                        · BIN {r.bank.bin}
                      </Typography.Text>
                    )}
                  </Descriptions.Item>
                  <Descriptions.Item label="Số tài khoản">
                    {r.bank.account_number ? (
                      <span className="num">{r.bank.account_number}</span>
                    ) : (
                      <Typography.Text type="secondary">chưa đặt</Typography.Text>
                    )}
                  </Descriptions.Item>
                  <Descriptions.Item label="Chủ tài khoản">
                    {r.bank.account_name || <Typography.Text type="secondary">chưa đặt</Typography.Text>}
                  </Descriptions.Item>
                  <Descriptions.Item label="Nội dung">
                    <Typography.Text code>{fillMemo(r.memo_template, SAMPLE_USERNAME)}</Typography.Text>
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      {' '}
                      (người chơi {SAMPLE_USERNAME})
                    </Typography.Text>
                  </Descriptions.Item>
                  <Descriptions.Item label="Số tiền">
                    từ <span className="num">{vnd(r.min_amount)}</span>, bước <span className="num">{vnd(r.step_amount)}</span>
                  </Descriptions.Item>
                  <Descriptions.Item label="Chọn nhanh">
                    {r.presets.length ? (
                      <Space wrap size={[4, 4]}>
                        {r.presets.map((p, i) => (
                          <Tag key={i} className="num" style={{ marginInlineEnd: 0 }}>
                            {vnd(p)}
                          </Tag>
                        ))}
                      </Space>
                    ) : (
                      <Typography.Text type="secondary">không có</Typography.Text>
                    )}
                  </Descriptions.Item>
                  <Descriptions.Item label="Mã VietQR">
                    {r.bank.bin && r.bank.account_number ? (
                      'có (theo ngân hàng, số tài khoản, số tiền và nội dung)'
                    ) : (
                      <Typography.Text type="warning">chưa có: cần mã BIN và số tài khoản</Typography.Text>
                    )}
                  </Descriptions.Item>
                </Descriptions>
                <div style={{ marginTop: 6 }}>
                  <Hint>Cửa sổ Nạp Kim trong game ghi số Kim mỗi mức, nhãn “+N%” trên mức có thưởng, tỉ lệ (hay đợt khuyến mại đang chạy) và các bậc thưởng.</Hint>
                </div>
              </Section>
            </Col>
          </Row>
        )
      case 'kim':
        return (
          <Row gutter={[16, 0]}>
            <Col xs={24} xl={14}>
              <Section title="Cách nhận Kim">
                <Space size={10} align="center">
                  <Switch checked={!!r.via_mail} onChange={(v) => set((d) => void (d.via_mail = v))} />
                  <Typography.Text strong>{r.via_mail ? 'Gửi qua thư cảm ơn' : 'Cộng thẳng vào nhân vật'}</Typography.Text>
                </Space>
                <div>
                  <Hint>
                    Tắt (mặc định): Kim cộng ngay vào nhân vật, người đang online thấy thông báo cảm ơn kèm số Kim, không có thư.
                    Bật: Kim nằm trong thư cảm ơn, người chơi tự nhận ở Hòm thư. Ví Kim đầy thì luôn gửi thư. Quà mốc tích luỹ
                    luôn qua thư.
                  </Hint>
                </div>
              </Section>

              <Section title="Tỉ lệ Kim (người chơi thấy trong cửa sổ Nạp Kim)">
                <Form layout="vertical">
                  <Form.Item
                    label="Kim mỗi 1.000 đ"
                    tooltip="Làm tròn xuống: 1 Kim mỗi 1.000 đ thì 50.000 đ được 50 Kim"
                    extra={`50.000 đ → ${formatCount(quote({ kim_per_thousand: r.kim_per_thousand, bonus: [] }, 50_000).kim)} Kim (chưa tính thưởng)`}
                  >
                    <IntInput
                      max={KIM_PER_THOUSAND_MAX}
                      width={170}
                      value={r.kim_per_thousand}
                      onChange={(v) => set((d) => void (d.kim_per_thousand = v))}
                    />
                  </Form.Item>
                </Form>
                <Typography.Text type="secondary">
                  Bậc thưởng theo số tiền một lần chuyển (tối đa {BONUS_TIERS_MAX}): đạt nhiều bậc thì lấy bậc có mốc cao nhất,
                  thưởng = Kim gốc × % (làm tròn xuống). Đang có đợt khuyến mại thì lấy % cao hơn giữa bậc và đợt.
                </Typography.Text>
                <Table
                  size="small"
                  style={{ marginTop: 8 }}
                  rowKey={(_, i) => String(i)}
                  pagination={false}
                  dataSource={r.bonus}
                  locale={{ emptyText: 'Không có bậc thưởng' }}
                  columns={[
                    {
                      title: 'Chuyển từ (đ)',
                      key: 'min',
                      render: (_, t, i) => (
                        <IntInput
                          min={1}
                          max={AMOUNT_MAX}
                          width={170}
                          value={t.min_amount}
                          status={r.bonus.some((o, j) => j !== i && o.min_amount === t.min_amount) ? 'error' : undefined}
                          onChange={(v) => set((d) => void (d.bonus[i].min_amount = v))}
                        />
                      ),
                    },
                    {
                      title: 'Thưởng thêm (%)',
                      key: 'percent',
                      render: (_, t, i) => (
                        <IntInput
                          max={BONUS_PERCENT_MAX}
                          width={110}
                          value={t.percent}
                          suffix="%"
                          onChange={(v) => set((d) => void (d.bonus[i].percent = v))}
                        />
                      ),
                    },
                    {
                      title: '',
                      key: 'del',
                      width: 48,
                      render: (_, __, i) => (
                        <Button
                          aria-label="Bỏ bậc"
                          icon={<DeleteOutlined />}
                              onClick={() => set((d) => void d.bonus.splice(i, 1))}
                        />
                      ),
                    },
                  ]}
                />
                <Space style={{ marginTop: 8 }}>
                  <Button
                    type="dashed"
                    icon={<PlusOutlined />}
                    disabled={r.bonus.length >= BONUS_TIERS_MAX}
                    onClick={() =>
                      set((d) => {
                        const top = d.bonus.reduce((m, t) => Math.max(m, t.min_amount), 0)
                        d.bonus.push({ min_amount: top ? top * 2 : 100_000, percent: 10 })
                      })
                    }
                  >
                    Thêm bậc
                  </Button>
                  <Button
                    icon={<SortAscendingOutlined />}
                    disabled={r.bonus.length < 2}
                    onClick={() => set((d) => void d.bonus.sort((a, b) => a.min_amount - b.min_amount))}
                  >
                    Sắp xếp
                  </Button>
                </Space>
              </Section>
            </Col>
            <Col xs={24} xl={10}>
              <KimCalc r={r} />
            </Col>
            <Col span={24}>
              <Section title="Khuyến mại theo ngày (người chơi thấy đợt đang được)">
                <DonatePromos r={r} set={set} />
              </Section>
            </Col>
          </Row>
        )
      case 'milestones':
        return <DonateMilestones r={r} set={set} />
    }
  }
}

/** Bảng "Tính Kim" theo bản nháp: chọn giờ giao dịch để xem đợt khuyến mại nào được tính. */
function KimCalc({ r }: { r: DonateRules }) {
  // `null`: bây giờ.
  const [at, setAt] = useState<number | null>(null)
  const [firstUsed, setFirstUsed] = useState(false)
  const when = at ?? Date.now()
  const used = (i: number) => firstUsed && !!r.promos?.[i]?.first_only
  const hasFirst = (r.promos ?? []).some((p) => p.first_only)
  const samples = useMemo(() => {
    const all = new Set([...SAMPLE_AMOUNTS, ...r.presets, ...r.bonus.map((t) => t.min_amount), r.min_amount])
    return [...all].filter((a) => a > 0).sort((a, b) => a - b).slice(0, SAMPLE_ROWS_MAX)
  }, [r])
  const base = (a: number) => quote({ kim_per_thousand: r.kim_per_thousand, bonus: [] }, a).kim
  return (
    <Section title="Tính Kim (chỉ quản trị thấy)">
      <Space wrap size={[12, 8]} style={{ marginBottom: 10 }}>
        <Space size={6}>
          <Typography.Text type="secondary">Giao dịch lúc</Typography.Text>
          <DatePicker
            showTime={{ format: 'HH:mm' }}
            format="DD/MM/YYYY HH:mm"
            placeholder="Bây giờ"
            value={at === null ? null : toPicker(at)}
            onChange={(d) => setAt(d ? fromPicker(d) : null)}
          />
        </Space>
        {hasFirst && (
          <Space size={6}>
            <Switch size="small" checked={firstUsed} onChange={setFirstUsed} />
            <Typography.Text type="secondary">Đã nạp trong đợt “chỉ lần đầu”</Typography.Text>
          </Space>
        )}
      </Space>
      {samples.length ? (
        <Table
          size="small"
          rowKey={(a) => String(a)}
          pagination={false}
          dataSource={samples}
          columns={[
            {
              title: 'Chuyển',
              key: 'amount',
              render: (_, a) => (
                <span className="num">
                  {vnd(a)}
                  {a < r.min_amount && <Tag style={{ marginInlineStart: 6 }}>dưới mức</Tag>}
                </span>
              ),
            },
            {
              title: 'Kim gốc',
              key: 'base',
              align: 'right',
              render: (_, a) => <span className="num">{formatCount(base(a))}</span>,
            },
            {
              title: 'Thưởng',
              key: 'bonus',
              align: 'right',
              render: (_, a) => {
                const q = quote(r, a, when, used)
                if (!q.bonusPercent) return <Typography.Text type="secondary">—</Typography.Text>
                return (
                  <Space size={4} wrap style={{ justifyContent: 'flex-end' }}>
                    <span className="num" style={{ color: BRAND.success }}>
                      +{q.bonusPercent}%
                    </span>
                    {q.promo && (
                      <Tag color="magenta" style={{ marginInlineEnd: 0 }}>
                        {q.promo}
                      </Tag>
                    )}
                  </Space>
                )
              },
            },
            {
              title: r.via_mail ? 'Gửi kèm thư' : 'Nhận',
              key: 'total',
              align: 'right',
              render: (_, a) => (
                <span className="num" style={{ color: a < r.min_amount ? BRAND.textMuted : GAME.currency.kim, fontWeight: 600 }}>
                  {formatCount(quote(r, a, when, used).kim)} Kim
                </span>
              ),
            },
          ]}
        />
      ) : (
        <Empty description="Không có số tiền ví dụ" />
      )}
      <div style={{ marginTop: 6 }}>
        <Hint>
          Theo bản nháp, lấy mức cao hơn giữa bậc thưởng và đợt khuyến mại (thẻ hồng là tên đợt). Dưới mức tối thiểu thì không
          tự gửi; gửi tay ở tab Giao dịch tính theo giờ giao dịch tới.
        </Hint>
      </div>
    </Section>
  )
}
