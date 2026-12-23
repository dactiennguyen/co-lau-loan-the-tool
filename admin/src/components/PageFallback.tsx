import { Flex, Spin } from 'antd'

/** Chờ tải chunk của một trang (`React.lazy`, config/pages.ts): vòng quay giữa vùng nội dung, khung và menu vẫn hiện. */
export function PageFallback() {
  return (
    <Flex align="center" justify="center" style={{ minHeight: 240 }}>
      <Spin description="Đang tải trang…" />
    </Flex>
  )
}
