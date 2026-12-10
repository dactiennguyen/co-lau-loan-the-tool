import { useMemo, type ReactNode } from 'react'
import { Alert, Button, Card, Col, Descriptions, Empty, Form, Input, Row, Select, Space, Switch, Table, Tag, Typography } from 'antd'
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
  LUONG_PER_THOUSAND_MAX,
  PRESETS_MAX,
  SAMPLE_USERNAME,
  TEXT_MAX,
  USERNAME_SLOT,
  bankName,
  fillMemo,
  memoProblem,
  quote,
  rulesProblems,
  vnd,
} from '@/lib/donate'
import { BRAND, GAME } from '@/theme'
import type { DonateRules } from '@/types/donate'
import { WebhookKeyCard } from './WebhookKeyCard'

/** Số tiền ví dụ cho bảng "Tính Ken" (thêm các mức gợi ý, mốc thưởng). */
const SAMPLE_AMOUNTS = [50_000, 100_000, 500_000]
const SAMPLE_ROWS_MAX = 12

function Section({ title, children, extra }: { title: string; children: ReactNode; extra?: ReactNode }) {
  return (
    <Card size="small" title={title} extra={extra} style={{ marginBottom: 12 }}>
      {children}
    </Card>
  )
}

/**
 * Donate › Cài đặt (khoá `donate`): ngân hàng nhận, nội dung chuyển khoản, mức tiền, tỉ lệ Ken và bậc thưởng; khoá webhook
 * SieuThiCode (`WebhookKeyCard`, lưu riêng).
 */
export function DonateSettingsPage() {
  const cfg = useConfigDraft<DonateRules>('donate')
  useLeaveGuard(cfg.dirty)
  const r = cfg.draft
  const set = (fn: (d: DonateRules) => void) => mutate(cfg, fn)
  const problems = useMemo(() => (r ? rulesProblems(r) : []), [r])
  const memoErr = r ? memoProblem(r.memo_template) : null
  const bank = r ? findBankByBin(r.bank.bin) : undefined
  const samples = useMemo(() => {
    if (!r) return []
    const all = new Set([...SAMPLE_AMOUNTS, ...r.presets, ...r.bonus.map((t) => t.min_amount), r.min_amount])
    return [...all].filter((a) => a > 0).sort((a, b) => a - b).slice(0, SAMPLE_ROWS_MAX)
  }, [r])

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Trang Ủng hộ của web hiện ngân hàng, mã VietQR, nội dung chuyển khoản (có tên tài khoản của người chơi) và các mức
          chọn nhanh. Mỗi giao dịch khớp tài khoản được đổi ra Ken theo tỉ lệ và bậc thưởng bên dưới rồi gửi trong thư cảm ơn;
          <b> trang web không bao giờ hiện Ken</b>. Lưu xong có hiệu lực ngay cho trang web và giao dịch tới sau đó; giao dịch
          đã ghi giữ số Ken đã tính.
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
        {r && (
          <Row gutter={[16, 0]}>
            <Col xs={24} xl={14}>
                <Section title="Trạng thái">
                  <Space size={10} align="center">
                    <Switch checked={r.enabled} onChange={(v) => set((d) => void (d.enabled = v))} />
                    <Typography.Text strong>{r.enabled ? 'Đang mở ủng hộ trên web' : 'Đang đóng'}</Typography.Text>
                  </Space>
                  <div>
                    <Hint>
                      Đóng thì trang web hiện “chưa mở”; chuyển khoản tới vẫn được ghi lại (trạng thái Lúc đang tắt) để gửi quà tay
                      ở tab Giao dịch. Mở cần mã BIN và số tài khoản.
                    </Hint>
                  </div>
                </Section>

                <WebhookKeyCard />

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

                <Section title="Số tiền trên trang web">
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

                <Section title="Ken gửi kèm (chỉ quản trị thấy)">
                  <Form layout="vertical">
                    <Form.Item
                      label="Ken mỗi 1.000 đ"
                      tooltip="Làm tròn xuống: 1 Ken mỗi 1.000 đ thì 50.000 đ được 50 Ken"
                      extra={`50.000 đ → ${formatCount(quote({ luong_per_thousand: r.luong_per_thousand, bonus: [] }, 50_000).luong)} Ken (chưa tính thưởng)`}
                    >
                      <IntInput
                        max={LUONG_PER_THOUSAND_MAX}
                        width={170}
                        value={r.luong_per_thousand}
                        onChange={(v) => set((d) => void (d.luong_per_thousand = v))}
                      />
                    </Form.Item>
                  </Form>
                  <Typography.Text type="secondary">
                    Bậc thưởng theo số tiền một lần chuyển (tối đa {BONUS_TIERS_MAX}): đạt nhiều bậc thì lấy bậc có mốc cao nhất,
                    thưởng = Ken gốc × % (làm tròn xuống).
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
              <Section title="Người chơi thấy (trang Ủng hộ)">
                {!r.enabled && (
                  <Alert type="info" showIcon style={{ marginBottom: 10 }} title="Đang đóng: trang web chỉ hiện “Ủng hộ chưa mở”." />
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
                  <Hint>Trang web không hiện Ken, tỉ lệ hay bậc thưởng; người chơi chỉ nhận thư cảm ơn trong game.</Hint>
                </div>
              </Section>

              <Section title="Tính Ken (chỉ quản trị thấy)">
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
                        title: 'Ken gốc',
                        key: 'base',
                        align: 'right',
                        render: (_, a) => (
                          <span className="num">{formatCount(quote({ luong_per_thousand: r.luong_per_thousand, bonus: [] }, a).luong)}</span>
                        ),
                      },
                      {
                        title: 'Thưởng',
                        key: 'bonus',
                        align: 'right',
                        render: (_, a) => {
                          const b = quote(r, a).bonusPercent
                          return b ? <span className="num" style={{ color: BRAND.success }}>+{b}%</span> : <Typography.Text type="secondary">—</Typography.Text>
                        },
                      },
                      {
                        title: 'Gửi kèm thư',
                        key: 'total',
                        align: 'right',
                        render: (_, a) => (
                          <span className="num" style={{ color: a < r.min_amount ? BRAND.textMuted : GAME.currency.luong, fontWeight: 600 }}>
                            {formatCount(quote(r, a).luong)} Ken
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
                    Theo bản nháp. Dưới mức tối thiểu thì không tự gửi; gửi tay ở tab Giao dịch vẫn tính theo bảng này.
                  </Hint>
                </div>
              </Section>
            </Col>
          </Row>
        )}
      </Space>
    </Card>
  )
}
