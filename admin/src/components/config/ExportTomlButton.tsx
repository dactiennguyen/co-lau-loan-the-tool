import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Alert, App, Button, Modal, Skeleton, Space, Tag, Typography } from 'antd'
import { CopyOutlined, DownloadOutlined, ExportOutlined } from '@ant-design/icons'
import { AdminHistoryService } from '@/services/adminHistory.service'
import { errorMessage } from '@/lib/apiError'
import { Guarded } from '@/components/Guarded'

/**
 * "Xuất TOML": các mục cấu hình đang khác world.toml, để chép vào repo khi muốn giữ lâu dài (không đổi gì). Bản xuất có cả
 * mã quà tặng dùng chung nên cần Cấu hình game (Xem) + Tặng đồ/tiền.
 */
export function ExportTomlButton() {
  const { message } = App.useApp()
  const [open, setOpen] = useState(false)
  const q = useQuery({
    queryKey: ['admin-config', 'export'],
    queryFn: AdminHistoryService.exportToml,
    enabled: open,
    staleTime: 0,
  })

  async function copy() {
    if (!q.data) return
    try {
      await navigator.clipboard.writeText(q.data.toml)
      message.success('Đã chép TOML')
    } catch {
      message.error('Trình duyệt không cho chép; hãy tải file')
    }
  }

  function download() {
    if (!q.data) return
    const url = URL.createObjectURL(new Blob([q.data.toml], { type: 'text/plain;charset=utf-8' }))
    const a = document.createElement('a')
    a.href = url
    a.download = 'world-overrides.toml'
    a.click()
    URL.revokeObjectURL(url)
  }

  return (
    <>
      <Guarded need={['config.view', 'gift']}>
        <Button icon={<ExportOutlined />} onClick={() => setOpen(true)}>
          Xuất TOML
        </Button>
      </Guarded>
      <Modal
        open={open}
        onCancel={() => setOpen(false)}
        title="Xuất TOML"
        width={760}
        footer={
          <Space>
            <Button icon={<DownloadOutlined />} disabled={!q.data} onClick={download}>
              Tải file
            </Button>
            <Button type="primary" icon={<CopyOutlined />} disabled={!q.data} onClick={copy}>
              Chép
            </Button>
          </Space>
        }
      >
        <Space orientation="vertical" size={10} style={{ width: '100%' }}>
          <Typography.Text type="secondary">
            Các mục đang khác world.toml, theo bản đang chạy. Mỗi mục thay cả mục cùng tên trong data/world.toml; chép
            vào rồi commit để giữ lâu dài, sau đó "Về mặc định" trên trang này.
          </Typography.Text>
          {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không xuất được')} />}
          {q.isLoading && <Skeleton active />}
          {q.data && (
            <>
              <Space size={4} wrap>
                {q.data.keys.length ? q.data.keys.map((k) => <Tag key={k}>{k}</Tag>) : <Tag>không có mục nào</Tag>}
              </Space>
              <pre className="json-block" style={{ maxHeight: 420 }}>
                {q.data.toml}
              </pre>
            </>
          )}
        </Space>
      </Modal>
    </>
  )
}
