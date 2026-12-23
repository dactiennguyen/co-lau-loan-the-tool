import { Alert, Card, Checkbox, Col, Descriptions, Form, Row, Space, Switch, Typography } from 'antd'
import { IntInput, fmt } from '@/components/config/fields'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { FEE_PERCENT_MAX, PER_DAY_MAX, PRIZE_DEFAULT, STAKE_MAX, noCurrency, prizeFee, prizePayout, rangeOk, type PrizeRules } from '@/lib/duelPrize'
import type { ArenaRules } from '@/types/rules'

const CURRENCIES = [
  { key: 'xu', name: 'Xu', min: 'xu_min', max: 'xu_max' },
  { key: 'kim', name: 'Kim', min: 'kim_min', max: 'kim_max' },
] as const

/** Đấu Trường › Phần thưởng khiêu chiến (`[arena.prize]`): hiện ẩn trong game, loại tiền, phí, khoảng số góp, số trận mỗi ngày. */
export function DuelPrizeTab({ cfg, p }: { cfg: ConfigDraft<ArenaRules>; p: PrizeRules }) {
  const set = (fn: (r: PrizeRules) => void) =>
    mutate(cfg, (d) => {
      d.prize = { ...(d.prize ?? PRIZE_DEFAULT) }
      fn(d.prize)
    })
  const none = noCurrency(p)
  return (
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={12}>
        <Card size="small" title="Phần thưởng khiêu chiến">
          <Form layout="vertical">
            <Form.Item
              label="Hiện trong game"
              extra={
                p.enabled
                  ? 'Hộp mời Khiêu chiến có ô “Có phần thưởng”. Lưu xong áp dụng ngay cho người đang chơi'
                  : 'Đang ẩn: hộp mời Khiêu chiến không có mục này, server từ chối lời mời có phần thưởng'
              }
            >
              <Switch checked={p.enabled} checkedChildren="Hiện" unCheckedChildren="Ẩn" aria-label="Hiện trong game" onChange={(v) => set((d) => void (d.enabled = v))} />
            </Form.Item>
            <Form.Item
              label="Loại tiền được chọn"
              validateStatus={none ? 'error' : undefined}
              help={none ? 'Đang hiện thì cần cho chọn ít nhất một loại' : undefined}
              extra={none ? undefined : 'Xu đứng trước và được chọn sẵn. Xu khóa không dùng được'}
            >
              <Space size={16}>
                {CURRENCIES.map((c) => (
                  <Checkbox key={c.key} checked={p[c.key]} onChange={(e) => set((d) => void (d[c.key] = e.target.checked))}>
                    {c.name}
                  </Checkbox>
                ))}
              </Space>
            </Form.Item>
            {CURRENCIES.map((c) => {
              const bad = !rangeOk(p[c.min], p[c.max])
              return (
                <Form.Item
                  key={c.key}
                  label={`Mỗi bên góp (${c.name})`}
                  validateStatus={bad ? 'error' : undefined}
                  help={bad ? `cần 1 ≤ ít nhất ≤ nhiều nhất ≤ ${fmt(STAKE_MAX)}` : undefined}
                >
                  <Space wrap>
                    <IntInput min={1} max={STAKE_MAX} width={170} prefix="từ" disabled={!p[c.key]} aria-label={`${c.name} ít nhất`} value={p[c.min]} onChange={(v) => set((d) => void (d[c.min] = v))} />
                    <IntInput min={1} max={STAKE_MAX} width={190} prefix="tới" disabled={!p[c.key]} aria-label={`${c.name} nhiều nhất`} value={p[c.max]} onChange={(v) => set((d) => void (d[c.max] = v))} />
                  </Space>
                </Form.Item>
              )
            })}
            <Space size={24} wrap align="start" style={{ display: 'flex' }}>
              <Form.Item label="Phí" extra={`trên tổng hai bên góp, tối đa ${FEE_PERCENT_MAX}%`}>
                <IntInput max={FEE_PERCENT_MAX} width={100} suffix="%" aria-label="Phí" value={p.fee_percent} onChange={(v) => set((d) => void (d.fee_percent = v))} />
              </Form.Item>
              <Form.Item label="Số trận mỗi ngày" extra="mỗi nhân vật, giờ Việt Nam; 0 là không giới hạn">
                <IntInput max={PER_DAY_MAX} width={110} aria-label="Số trận mỗi ngày" value={p.per_day} onChange={(v) => set((d) => void (d.per_day = v))} />
              </Form.Item>
            </Space>
          </Form>
        </Card>
      </Col>
      <Col xs={24} xl={12}>
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Card size="small" title="Người thắng nhận">
            <Descriptions size="small" bordered column={1}>
              {CURRENCIES.filter((c) => p[c.key]).flatMap((c) =>
                [...new Set([p[c.min], p[c.max]])].map((stake) => (
                  <Descriptions.Item key={`${c.key}${stake}`} label={`Mỗi bên góp ${fmt(stake)} ${c.name}`}>
                    {fmt(prizePayout(stake, p.fee_percent))} {c.name}, phí {fmt(prizeFee(stake, p.fee_percent))}
                  </Descriptions.Item>
                )),
              )}
            </Descriptions>
            <Typography.Paragraph type="secondary" style={{ fontSize: 12.5, margin: '12px 0 0' }}>
              Trừ phần góp của cả hai ngay khi vào trận. Đầu hàng hay rớt mạng là thua, mất phần đã góp. Trận không mở được hay server tắt giữa
              trận thì hoàn đủ, không tính vào số trận trong ngày. Ví người thắng đầy thì gửi vào Hòm thư. Nút “?” trong game nói rõ các điều này
              với đúng mức phí ở đây. Mọi khoản có trong Lịch sử đồ, nguồn “Phần thưởng khiêu chiến”.
            </Typography.Paragraph>
          </Card>
          {p.enabled && p.kim && (
            <Alert
              type="warning"
              showIcon
              title="Kim mua được bằng tiền thật"
              description="Người chơi góp Kim rồi thắng thua Kim dễ bị cửa hàng ứng dụng và cơ quan quản lý coi là cờ bạc. Muốn an toàn hơn thì chỉ bật Xu."
            />
          )}
        </Space>
      </Col>
    </Row>
  )
}
