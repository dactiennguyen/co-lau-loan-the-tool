import { Alert, Card, Space, Typography } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import type { SmithRules } from '@/types'
import { PLUS_MAX } from './smithMath'
import { SmithStepsTable } from './SmithStepsTable'
import { SmithRulesForm } from './SmithRulesForm'

/** Pháp sư (khoá `smith`): bảng nâng cấp 16 dòng, hệ số theo loại, Cẩn thận, luyện đá, tách đá. */
export function SmithPage() {
  const cfg = useConfigDraft<SmithRules>('smith')
  useLeaveGuard(cfg.dirty)
  const s = cfg.draft
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
            Nâng cấp, Luyện đá, Tách đá ở Pháp sư. Số mặc định đo trên game gốc (phí tới +6→+7, tách đá tới +7; cấp trên là ước
            lượng theo cùng tỉ lệ). Áp dụng xong có hiệu lực ngay cho lần nâng tiếp theo; phí trả bằng Xu khóa, thiếu thì lấy cả Xu.
          </Typography.Paragraph>
          <ConfigBar cfg={cfg} />
          {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
          {s && s.steps.length !== PLUS_MAX && (
            <Alert type="error" showIcon title={`Bảng nâng cấp cần đúng ${PLUS_MAX} dòng, đang có ${s.steps.length}`} />
          )}
          <SmithStepsTable cfg={cfg} />
        </Space>
      </Card>
      <SmithRulesForm cfg={cfg} />
    </Space>
  )
}
