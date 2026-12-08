import { Link } from 'react-router-dom'
import { Alert, Descriptions, Form, Space, Typography } from 'antd'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { useEventRates } from '@/hooks/useEventRates'
import { errorMessage } from '@/lib/apiError'
import { PinnedFields, num } from '@/pages/rules/parts'
import type { GroundRules } from '@/types/rules'
import { mutate } from './BandsEditor'

/** Giới hạn kiểm của server (`ground::problems`). */
const EXPIRE_MAX = 86_400
const MAP_MAX = 1_000
const SPACING_MAX = 1_000

/** "45 giây", "10 phút", "1 giờ 30 phút". */
export function duration(secs: number): string {
  if (secs < 60) return `${secs} giây`
  const h = Math.floor(secs / 3600)
  const m = Math.floor((secs % 3600) / 60)
  const s = secs % 60
  const parts = [h ? `${h} giờ` : '', m ? `${m} phút` : '', s ? `${s} giây` : ''].filter(Boolean)
  return parts.join(' ')
}

/**
 * Đồ rơi trên đất (khoá `ground`, `[ground]` của world.toml): giữ cho người đánh, hạn, số đống mỗi bản đồ, khoảng cách. Tab
 * "Trên đất" của Quái & đồ rơi; bản nháp nằm ở `MobsDropsPage` như các tab khác. `xu_khoa_percent` chỉ hiện: mức Xu khóa đang
 * chạy do trang Sự kiện sửa.
 */
export function GroundEditor({ cfg }: { cfg: ConfigDraft<GroundRules> }) {
  const events = useEventRates()
  const set = (fn: (d: GroundRules) => void) => mutate(cfg, fn)
  if (cfg.query.error) return <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />
  const g = cfg.draft
  if (g == null) return null
  const badProtect = g.protect_secs > g.expire_secs
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Đồ quái rơi nằm trên đất tới khi có người nhặt hay hết hạn. Server đọc các số này mỗi lần rơi, nhặt và dọn đồ nên lưu xong
        là có tác dụng ngay, không cần khởi động lại server hay bản client mới; hạn và thời gian giữ tính lại cho cả đồ đang nằm
        trên đất (tính từ lúc rơi).
      </Typography.Paragraph>
      <Explain title="Người chơi thấy">
        Đánh thắng quái, đồ rơi xuống đất, các món cách nhau {g.spacing} điểm ảnh. {duration(g.protect_secs)} đầu chỉ người đánh thắng
        nhặt được (người khác nhặt thì báo chưa nhặt được); sau đó ai cũng nhặt được. Không ai nhặt thì sau {duration(g.expire_secs)}{' '}
        đồ biến mất. Mỗi khu của một bản đồ giữ tối đa {num(g.max_per_map, 0)} đống: rơi thêm thì đống cũ nhất mất.
      </Explain>
      <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(240px, 1fr))', columnGap: 24 }}>
        <Form.Item
          label="Giữ cho người đánh"
          validateStatus={badProtect ? 'error' : undefined}
          help={badProtect ? 'Không quá thời gian đồ nằm trên đất' : undefined}
          extra={`= ${duration(g.protect_secs)}; 0 là ai cũng nhặt được ngay`}
        >
          <IntInput max={EXPIRE_MAX} width={130} suffix="giây" status={badProtect ? 'error' : undefined} value={g.protect_secs} onChange={(v) => set((d) => void (d.protect_secs = v))} />
        </Form.Item>
        <Form.Item label="Đồ mất sau" extra={`= ${duration(g.expire_secs)}; 1 giây tới 24 giờ`}>
          <IntInput min={1} max={EXPIRE_MAX} width={130} suffix="giây" value={g.expire_secs} onChange={(v) => set((d) => void (d.expire_secs = v))} />
        </Form.Item>
        <Form.Item label="Tối đa mỗi khu một bản đồ" extra={`1–${num(MAP_MAX, 0)} đống; giữ bộ nhớ server`}>
          <IntInput min={1} max={MAP_MAX} width={130} suffix="đống" value={g.max_per_map} onChange={(v) => set((d) => void (d.max_per_map = v))} />
        </Form.Item>
        <Form.Item label="Khoảng cách giữa các món" extra={`Đồ của một trận xếp hàng ngang; tối đa ${num(SPACING_MAX, 0)}`}>
          <IntInput max={SPACING_MAX} width={130} suffix="điểm ảnh" value={g.spacing} onChange={(v) => set((d) => void (d.spacing = v))} />
        </Form.Item>
      </Form>
      <PinnedFields
        title="Sửa ở trang Sự kiện"
        rows={[
          {
            label: '% Xu khóa mỗi đống (world.toml)',
            value: `${num(g.xu_khoa_percent, 0)}%`,
            why: 'Chỉ là mức gốc khi server chưa lưu cấu hình sự kiện. Mức đang chạy do trang Sự kiện sửa, nên không sửa ở đây để khỏi có hai chỗ cùng một số.',
          },
        ]}
      />
      <Descriptions size="small" bordered column={1}>
        <Descriptions.Item label="Xu khóa đang chạy">
          {events.known ? (
            <Space size={8} wrap>
              <Typography.Text strong className="num">
                {num(events.xuKhoa, 0)}%
              </Typography.Text>
              <Typography.Text type="secondary">
                mỗi đống Xu khóa của bảng rơi theo cấp nhân {num(events.xuKhoa / 100)} (ví dụ đống 200 thành {num(Math.max(1, Math.floor((200 * events.xuKhoa) / 100)), 0)})
              </Typography.Text>
              <Link to="/events">Sửa ở trang Sự kiện</Link>
            </Space>
          ) : (
            <Space size={8} wrap>
              <Typography.Text type="secondary">{events.can ? 'Đang đọc sự kiện…' : 'Không có quyền xem Sự kiện'}</Typography.Text>
              {events.can && <Link to="/events">Trang Sự kiện</Link>}
            </Space>
          )}
        </Descriptions.Item>
      </Descriptions>
    </Space>
  )
}
