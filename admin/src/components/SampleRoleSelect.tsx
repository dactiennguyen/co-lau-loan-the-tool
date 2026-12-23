import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Select, Space, Typography } from 'antd'
import { SAMPLE_VIEWS, sampleView, setSampleView } from '@/api/sampleRole'

/** Chỉ ở chế độ mẫu: đổi bộ quyền của tài khoản mẫu (`quantri`) để xem menu, nút theo quyền. */
export function SampleRoleSelect() {
  const queryClient = useQueryClient()
  const [view, setView] = useState(sampleView().id)
  return (
    <Space size={6}>
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        Xem như
      </Typography.Text>
      <Select
        size="small"
        value={view}
        style={{ width: 150 }}
        aria-label="Bộ quyền của tài khoản mẫu"
        options={SAMPLE_VIEWS.map((r) => ({ value: r.id, label: r.name }))}
        onChange={(v) => {
          setSampleView(v)
          setView(v)
          void queryClient.invalidateQueries()
        }}
      />
    </Space>
  )
}
