import { existsSync, readdirSync, readFileSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { fileURLToPath, URL } from 'node:url'
import { defineConfig, type Plugin } from 'vite'
import react from '@vitejs/plugin-react'

// Khi phát triển, /api/v1/admin và /swagger chuyển sang cổng admin của game-server (GAME_ADMIN_ADDR; trong Docker là
// ADMIN_API_UPSTREAM, ví dụ http://game-server:7780); khi chạy thật nginx của image ahlt-admin (hay game-server với
// GAME_ADMIN_UI) phát bản build này cùng gốc với API, không cần CORS. `npm run sample` (mode sample) dùng dữ liệu mẫu,
// không cần server.
const api = process.env.ADMIN_API_UPSTREAM || 'http://127.0.0.1:7780'

/** Đường dẫn icon vật phẩm trong trang (`src/lib/itemIcons.ts`): `/game-icons/i<icon>.webp`. */
const ICON_DIR = 'game-icons'

/**
 * Icon vật phẩm của game gốc (`data/icons/i<icon>.webp`, số là mã **icon**, không phải mã món) và bảng món gốc
 * (`data/items.json`: `icon` của từng món) ở gốc repo, không chép vào admin/:
 * - `virtual:item-icons`: mã món → mã icon và tên món → mã icon (món đổi mã như 10001–10004 tìm theo tên), chỉ những icon
 *   có file;
 * - `virtual:game-items`: trang bị của bảng gốc cho dữ liệu mẫu (`src/api/sample.ts`, chỉ nạp ở mode sample);
 * - `npm run dev` phát `/game-icons/*` thẳng từ thư mục, `npm run build` chép vào `dist/game-icons/`.
 * Thư mục lấy từ `ADMIN_GAME_DATA` (image ahlt-admin: `/data`, admin/Dockerfile), mặc định `../data`. Không có thì trang
 * vẫn build, ô chọn món hiện ô trống thay icon.
 */
const SAMPLE_ICONS: Record<number, number> = {
  1: 0, // Bình máu nhỏ: Hoàn Linh Dược
  2: 1, // Bình nội lực nhỏ: Kim Đan Dược
  3: 115, // Kiếm gỗ: Kiếm Hào Kiệt
  4: 79, // Áo vải: Áo Hào Kiệt
}

function gameData(): Plugin {
  const dir = resolve(process.env.ADMIN_GAME_DATA || fileURLToPath(new URL('../data', import.meta.url)))
  const iconsDir = join(dir, 'icons')
  const icons = existsSync(iconsDir)
    ? readdirSync(iconsDir).filter((f) => /^i\d+\.webp$/.test(f))
    : []
  const have = new Set(icons.map((f) => Number(f.slice(1, -5))))
  type Raw = { id: number; name: string; type: number; icon: number; level: number; gender: number }
  const raw: Raw[] = existsSync(join(dir, 'items.json'))
    ? (JSON.parse(readFileSync(join(dir, 'items.json'), 'utf8')).items ?? [])
    : []
  const byId: Record<number, number> = {}
  const byName: Record<string, number> = {}
  for (const it of raw) {
    if (!have.has(it.icon)) continue
    byId[it.id] = it.icon
    byName[it.name] ??= it.icon
  }
  // Mã 1–4 của server là đồ mẫu, không phải món 1–4 của bảng gốc (những món đó là 10001–10004): dùng icon gần nghĩa, như
  // `ItemSpec.SampleIcon` của client.
  for (const [id, icon] of Object.entries(SAMPLE_ICONS)) {
    if (have.has(icon)) byId[Number(id)] = icon
    else delete byId[Number(id)]
  }
  // Loại trang bị của bảng gốc (`types`) → ô mặc (`EquipSlot` của server).
  const SLOT: Record<number, string> = { 0: 'hat', 1: 'armor', 2: 'weapon', 3: 'ring', 4: 'wing', 5: 'pet', 6: 'costume', 8: 'shoes', 9: 'necklace' }
  const gear = raw
    .filter((it) => SLOT[it.type])
    .map((it) => [it.id, it.name, SLOT[it.type], it.level, it.gender === 0 || it.gender === 1 ? it.gender : null])
  const modules: Record<string, string> = {
    'virtual:item-icons': `export const byId = ${JSON.stringify(byId)};\nexport const byName = ${JSON.stringify(byName)};\n`,
    'virtual:game-items': `export const gear = ${JSON.stringify(gear)};\n`,
  }
  return {
    name: 'game-data',
    configResolved(c) {
      if (!icons.length) c.logger.warn(`[game-data] không có icon vật phẩm ở ${iconsDir}: ô chọn món hiện ô trống`)
    },
    resolveId: (id) => (id in modules ? `\0${id}` : undefined),
    load: (id) => (id.startsWith('\0') ? modules[id.slice(1)] : undefined),
    configureServer(server) {
      server.middlewares.use(`/${ICON_DIR}`, (req, res, next) => {
        const f = /^\/(i\d+\.webp)$/.exec((req.url ?? '').split('?')[0])?.[1]
        if (!f || !existsSync(join(iconsDir, f))) return next()
        res.setHeader('Content-Type', 'image/webp')
        res.setHeader('Cache-Control', 'public, max-age=86400')
        res.end(readFileSync(join(iconsDir, f)))
      })
    },
    generateBundle() {
      for (const f of icons) this.emitFile({ type: 'asset', fileName: `${ICON_DIR}/${f}`, source: readFileSync(join(iconsDir, f)) })
    },
  }
}

export default defineConfig({
  plugins: [react(), gameData()],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    port: 5180,
    proxy: { '/api/v1/admin': api, '/swagger': api },
  },
  build: {
    outDir: 'dist',
    sourcemap: false,
    chunkSizeWarningLimit: 1500,
    // Thư viện nạp lúc mở trang (`$initial`) tách khỏi code của trang: deploy admin mà thư viện không đổi thì trình duyệt
    // giữ bản đã tải (tên file theo nội dung), chỉ tải lại phần code đổi. Phần thư viện chỉ trang tải sau mới dùng (bảng,
    // biểu đồ, chọn ngày) vẫn đi theo các trang đó.
    rolldownOptions: {
      output: {
        codeSplitting: {
          groups: [
            { name: 'react', test: /[\\/]node_modules[\\/](react|react-dom|react-router|scheduler)[\\/]/, tags: ['$initial'], priority: 30 },
            { name: 'antd', test: /[\\/]node_modules[\\/](antd|@ant-design|@rc-component|rc-[^\\/]+|dayjs)[\\/]/, tags: ['$initial'], priority: 20 },
            { name: 'vendor', test: /[\\/]node_modules[\\/]/, tags: ['$initial'], priority: 10 },
          ],
        },
      },
    },
  },
})
