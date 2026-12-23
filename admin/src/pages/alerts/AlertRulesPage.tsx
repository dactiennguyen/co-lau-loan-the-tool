import { Alert, Card, Form, InputNumber, Select, Space, Switch, Typography } from 'antd'
import { Link } from 'react-router-dom'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput } from '@/components/config/fields'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { AlertRules } from '@/types/alerts'

type NumKey = { [K in keyof AlertRules]: AlertRules[K] extends number ? K : never }[keyof AlertRules]

interface Field {
  key: NumKey
  label: string
  tip?: string
  min?: number
  max?: number
  /** Số thập phân (bội số, xác suất). */
  float?: boolean
}

const GROUPS: { title: string; hint: string; fields: Field[] }[] = [
  {
    title: 'Lãi tiền (1 giờ, 24 giờ)',
    hint: 'Tổng được trừ mất, không tính tiền quản trị viên thêm và tiền nhận qua chợ, thư.',
    fields: [
      { key: 'xu_hour', label: 'Xu / 1 giờ' },
      { key: 'xu_day', label: 'Xu / 24 giờ' },
      { key: 'xu_khoa_hour', label: 'Xu khóa / 1 giờ' },
      { key: 'xu_khoa_day', label: 'Xu khóa / 24 giờ' },
      { key: 'kim_hour', label: 'Kim / 1 giờ' },
      { key: 'kim_day', label: 'Kim / 24 giờ' },
    ],
  },
  {
    title: 'Nhận qua chợ, thư (24 giờ)',
    hint: 'Tiền bán được ở Chợ trời và tiền nhận từ thư (cả thư quản trị viên).',
    fields: [
      { key: 'transfer_xu_day', label: 'Xu' },
      { key: 'transfer_xu_khoa_day', label: 'Xu khóa' },
      { key: 'transfer_kim_day', label: 'Kim' },
    ],
  },
  {
    title: 'EXP mỗi giờ',
    hint: 'So với phân vị của người cùng khoảng cấp (không tính chính người đó).',
    fields: [
      { key: 'exp_window_minutes', label: 'Khoảng (phút)', min: 5, max: 1440 },
      { key: 'exp_percentile', label: 'Phân vị', min: 50, max: 100 },
      { key: 'exp_multiple', label: 'Gấp (lần)', float: true, min: 1 },
      { key: 'exp_level_band', label: 'Cấp ± ', max: 200 },
      { key: 'exp_min_sample', label: 'Ít nhất (người)', min: 1 },
      { key: 'exp_min', label: 'EXP/giờ tối thiểu' },
    ],
  },
  {
    title: 'May mắn',
    hint: 'Các lần đập, mở có tỉ lệ 1–99%: xác suất được từng ấy lần trở lên nhỏ hơn ngưỡng thì báo.',
    fields: [
      { key: 'lucky_window_hours', label: 'Khoảng (giờ)', min: 1, max: 24 * 60 },
      { key: 'lucky_min_rows', label: 'Ít nhất (lần)', min: 1 },
      { key: 'lucky_max_p', label: 'Xác suất dưới', float: true, min: 0, max: 0.05, tip: 'Xác suất may được từng ấy lần trở lên; càng nhỏ càng ít báo' },
    ],
  },
  {
    title: 'Cùng IP giao dịch',
    hint: 'Hai tài khoản từng đăng nhập cùng IP mua bán chợ hay gửi thư cho nhau. Mức Cao khi từ 5 lần, hay tổng giá chợ tới ngưỡng Xu hay Kim của mục Nhận qua chợ, thư (24 giờ).',
    fields: [
      { key: 'same_ip_window_hours', label: 'Khoảng (giờ)', min: 1, max: 24 * 60 },
      { key: 'same_ip_min_trades', label: 'Ít nhất (lần)', min: 1 },
    ],
  },
  {
    title: 'Đi nước nhanh như máy',
    hint: 'Nhịp tay đo ở server: từ lúc tới lượt tới lúc nhận nước. Tự động của game chờ ít nhất 1 giây nên không vào ngưỡng nhanh; trận bật Tự động không xét đều. Ngưỡng ms 0 là tắt kiểm đó.',
    fields: [
      { key: 'fast_window_hours', label: 'Khoảng (giờ)', min: 1, max: 168 },
      { key: 'fast_react_ms', label: 'Nhanh: trung vị dưới (ms)', min: 0, max: 5000 },
      { key: 'regular_sd_ms', label: 'Đều: lệch chuẩn dưới (ms)', min: 0, max: 1000 },
      { key: 'fast_min_actions', label: 'Trận có ít nhất (lần đo)', min: 2 },
      { key: 'fast_min_battles', label: 'Báo khi từ (trận)', min: 1 },
    ],
  },
  {
    title: 'Tự động nhanh hơn game cho phép',
    hint: 'Chỉ trận bật Tự động. Tự động của game chờ 1 giây mỗi nước nên trung vị luôn trên 1000 ms (người chơi thường 2,7–3,5 giây); dưới ngưỡng là client sửa hay công cụ tăng tốc. Dùng chung Khoảng (giờ) của luật trên. 0 là tắt.',
    fields: [
      { key: 'auto_fast_ms', label: 'Trung vị dưới (ms)', min: 0, max: 5000, tip: 'Dưới 1000 không bao giờ bắt nhầm; trên 1000 bắt cả tăng tốc nhẹ nhưng có thể bắt nhầm máy, mạng rất nhanh' },
      { key: 'auto_fast_min_actions', label: 'Trận có ít nhất (lần đo)', min: 2 },
      { key: 'auto_fast_min_battles', label: 'Báo khi từ (trận)', min: 1 },
    ],
  },
  {
    title: 'Đi nước trước khi game diễn xong',
    hint: 'Server cộng thời gian hoạt cảnh tối thiểu game phải diễn trước khi mở lượt (mỗi lượt quái ít nhất khoảng 2,4 giây). Nước tới sớm hơn mức đó trừ Lề là game chưa mở lượt đã gửi: bot gửi gói thẳng hay client bỏ hoạt cảnh. Mạng chậm, máy yếu chỉ làm nước tới muộn hơn nên không bắt nhầm. Dùng chung Khoảng (giờ) của luật Đi nước nhanh như máy. Chỉ cảnh báo, không chặn. 0 là tắt.',
    fields: [
      { key: 'too_early_min_moves', label: 'Báo khi từ (nước sớm)', min: 0 },
      { key: 'too_early_margin_ms', label: 'Lề (ms)', min: 0, max: 5000, tip: 'Sớm hơn hoạt cảnh tối thiểu quá chừng này mới tính; bù làm tròn nhịp 40 ms của game' },
    ],
  },
  {
    title: 'Nghỉ giữa trận đều như máy',
    hint: 'Chỉ trận tay (không bật Tự động). Nghỉ là từ lúc hết trận này tới lúc vào trận sau, chỉ tính lần nghỉ dưới 60 giây. Người chơi thật thỉnh thoảng dừng lại nên 10% lần nghỉ dài nhất thường trên 12 giây; bot vào trận liền tay suốt ngày. Dùng chung Khoảng (giờ) của luật Đi nước nhanh như máy. 0 là tắt.',
    fields: [
      { key: 'gap_min_battles', label: 'Báo khi từ (lần nghỉ)', min: 0 },
      { key: 'gap_p90_ms', label: '90% lần nghỉ ngắn hơn (ms)', min: 1000, max: 60000, tip: 'Phân vị 90 của khoảng nghỉ. Production 12/12: bot 2,9–9,7 giây, người chơi thường từ 12,8 giây' },
    ],
  },
  {
    title: 'Đánh tay rất nhiều, không báo thiết bị',
    hint: 'Game bản mới gửi báo cáo thiết bị mỗi lần vào game; bot gửi gói thẳng thì không. Bản game cũ cũng không gửi nên chỉ xét người đánh tay rất nhiều trận. Báo cáo trong vòng 24 giờ trước đầu khoảng vẫn tính. Dùng chung Khoảng (giờ) của luật Đi nước nhanh như máy. 0 là tắt.',
    fields: [
      { key: 'no_device_min_battles', label: 'Báo khi từ (trận tay)', min: 0, tip: 'Production 12/12: người chơi đánh tay nhiều nhất 636 trận/ngày, bot 3.200–4.600. Hạ xuống khi hầu hết người chơi đã lên bản game mới' },
    ],
  },
  {
    title: 'Đi quá tốc, sai luật đi',
    hint: 'Số bước đi server chặn (quá tốc, đứng trên không, xuyên nền, ra ngoài bản đồ), không kể bước do mạng lag; hay đồng hồ của máy chạy nhanh hơn giờ thật (công cụ tăng tốc). 0 là tắt kiểm đó.',
    fields: [
      { key: 'move_window_hours', label: 'Khoảng (giờ)', min: 1, max: 168 },
      { key: 'move_min_rejects', label: 'Báo khi từ (bước)', min: 0, tip: 'Chỉ đếm bước nghi tăng tốc, sai luật; bước do mạng lag không tính' },
      { key: 'move_min_clock', label: 'Đồng hồ máy nhanh từ (lần)', min: 0, tip: 'Mỗi lần là một đoạn 1–3 phút game gửi gói giữ kết nối dày hơn bình thường; mạng lag không gây ra được' },
    ],
  },
  {
    title: 'Đánh liền nhiều giờ',
    hint: 'Đoạn đánh tay (không bật Tự động) dài nhất trong 24 giờ gần nhất. 0 giờ là tắt.',
    fields: [
      { key: 'nonstop_hours', label: 'Báo khi từ (giờ)', min: 0, max: 24 },
      { key: 'nonstop_gap_minutes', label: 'Nghỉ quá (phút) là hết đoạn', min: 1, max: 240 },
    ],
  },
]

/** Ngưỡng Cảnh báo bất thường (khoá `alerts`, `[alerts]` của world.toml). */
export function AlertRulesPage() {
  const cfg = useConfigDraft<AlertRules>('alerts')
  useLeaveGuard(cfg.dirty)
  const r = cfg.draft
  const set = (fn: (d: AlertRules) => void) => mutate(cfg, fn)
  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Ngưỡng của <Link to="/alerts">Cảnh báo bất thường</Link>. Có hiệu lực từ lần quét sau. Gấp "Lên một mức" lần ngưỡng thì
          cảnh báo lên một mức (Thấp → Trung bình → Cao).
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {r && (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Form layout="inline">
              <Form.Item label="Quét định kỳ">
                <Switch checked={r.enabled} onChange={(v) => set((d) => void (d.enabled = v))} />
              </Form.Item>
              <Form.Item label="Mỗi (phút)">
                <IntInput min={1} max={1440} width={100} value={r.scan_minutes} onChange={(v) => set((d) => void (d.scan_minutes = v))} />
              </Form.Item>
              <Form.Item label="Kiểm tra thiết bị" tooltip="Client kiểm root, giả lập, Frida, hook, debugger, công cụ gian lận rồi báo về. Tắt thì người vào game sau đó không bị kiểm.">
                <Switch checked={r.device_checks} onChange={(v) => set((d) => void (d.device_checks = v))} />
              </Form.Item>
              <Form.Item label="Lên một mức khi gấp">
                <InputNumber<number>
                  min={1}
                  step={0.5}
                  decimalSeparator=","
                  suffix="lần"
                  value={r.high_multiple}
                  onChange={(v) => set((d) => void (d.high_multiple = Number(v ?? 1)))}
                  style={{ width: 100 }}
                />
              </Form.Item>
            </Form>
            {GROUPS.map((g) => (
              <Card key={g.title} size="small" title={g.title}>
                <Typography.Paragraph type="secondary" style={{ marginTop: 0 }}>
                  {g.hint}
                </Typography.Paragraph>
                <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(190px, 1fr))', columnGap: 16 }}>
                  {g.fields.map((f) => (
                    <Form.Item key={f.key} label={f.label} tooltip={f.tip} style={{ marginBottom: 8 }}>
                      {f.key === 'lucky_max_p' ? (
                        // Lưu là xác suất 0–0,05; hiện và gõ theo % cho dễ đọc, kèm "1 trong N".
                        <Space orientation="vertical" size={0}>
                          <InputNumber<number>
                            min={0}
                            max={(f.max ?? 0.05) * 100}
                            step={0.001}
                            precision={4}
                            decimalSeparator=","
                            suffix="%"
                            value={Math.round(r[f.key] * 1e8) / 1e6}
                            onChange={(v) => set((d) => void (d[f.key] = Number(v ?? 0) / 100))}
                            style={{ width: 160 }}
                          />
                          {r[f.key] > 0 && <Hint>≈ 1 trong {Math.round(1 / r[f.key]).toLocaleString('vi-VN')}</Hint>}
                        </Space>
                      ) : f.float ? (
                        <InputNumber<number>
                          min={f.min}
                          max={f.max}
                          step={0.5}
                          decimalSeparator=","
                          value={r[f.key]}
                          onChange={(v) => set((d) => void (d[f.key] = Number(v ?? f.min ?? 0)))}
                          style={{ width: 160 }}
                        />
                      ) : (
                        <IntInput min={f.min} max={f.max} width={160} value={r[f.key]} onChange={(v) => set((d) => void (d[f.key] = v))} />
                      )}
                    </Form.Item>
                  ))}
                  {g.title.startsWith('Cùng IP') && (
                    <Form.Item
                      label="IP không tính"
                      tooltip="IP của proxy, NAT, mạng nội bộ Docker: mọi người cùng một IP thì luật này báo sai hàng loạt"
                      style={{ gridColumn: '1 / -1', marginBottom: 8 }}
                    >
                      <Select
                        mode="tags"
                        value={r.same_ip_ignore}
                        onChange={(v: string[]) => set((d) => void (d.same_ip_ignore = v))}
                        placeholder="Gõ IP rồi Enter"
                        tokenSeparators={[',', ' ']}
                      />
                    </Form.Item>
                  )}
                </Form>
              </Card>
            ))}
          </Space>
        )}
      </Space>
    </Card>
  )
}
