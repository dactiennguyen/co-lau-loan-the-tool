import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { RouterProvider } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { App as AntdApp, ConfigProvider } from 'antd'
import viVN from 'antd/locale/vi_VN'
import './index.css'
import '@/lib/format'
import { theme } from '@/theme'
import { router } from '@/routes/router'
import { setOnForbidden, setOnUnauthorized } from '@/api/http'
import { ME_KEY } from '@/hooks/usePerms'
import { useAuthStore } from '@/store/authStore'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: 1, refetchOnWindowFocus: false },
  },
})

setOnUnauthorized(() => {
  useAuthStore.getState().clear()
  queryClient.clear()
  void router.navigate('/login')
})

// Bị từ chối 403: quyền có thể vừa bị đổi, đọc lại quyền để menu và nút theo kịp.
setOnForbidden(() => {
  void queryClient.invalidateQueries({ queryKey: ME_KEY })
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <ConfigProvider locale={viVN} theme={theme}>
        <AntdApp>
          <RouterProvider router={router} />
        </AntdApp>
      </ConfigProvider>
    </QueryClientProvider>
  </StrictMode>,
)
