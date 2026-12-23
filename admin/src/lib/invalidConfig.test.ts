// Băng "bản sửa cấu hình lỗi, đang chạy mặc định" (invalidConfig.ts). Chạy: `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import {
  CONFIG_OVERVIEW_PATH,
  invalidConfigItems,
  invalidConfigProblems,
  invalidConfigTitle,
  type InvalidConfigSource,
} from './invalidConfig.ts'

const LIST: InvalidConfigSource[] = [
  { key: 'drops', label: 'Đồ rơi', invalid: null },
  { key: 'shops', label: 'Cửa hàng', invalid: ['shops[2].items[0]: không có vật phẩm 9999'] },
  { key: 'smith', label: 'Cường hoá', invalid: null },
  { key: 'moi_them', label: 'Khoá mới của server', invalid: [] },
]

const PATHS: Record<string, string> = { drops: '/drops/bands', shops: '/shops', smith: '/smith' }
const pathOf = (key: string) => PATHS[key]

test('invalidConfigItems: không có bản sửa lỗi thì không có mục nào (băng ẩn)', () => {
  assert.deepEqual(invalidConfigItems(undefined, pathOf), [])
  assert.deepEqual(invalidConfigItems([], pathOf), [])
  assert.deepEqual(invalidConfigItems([LIST[0], LIST[2]], pathOf), [])
})

test('invalidConfigItems: chỉ các khoá có invalid, giữ thứ tự server, kèm đường tới màn sửa', () => {
  assert.deepEqual(invalidConfigItems(LIST, pathOf), [
    { key: 'shops', label: 'Cửa hàng', path: '/shops', problems: ['shops[2].items[0]: không có vật phẩm 9999'] },
    // Khoá chưa có màn riêng: không có đường (băng dẫn về Tổng quan cấu hình); danh sách lỗi rỗng vẫn là bản sửa lỗi.
    { key: 'moi_them', label: 'Khoá mới của server', path: undefined, problems: [] },
  ])
  assert.equal(CONFIG_OVERVIEW_PATH, '/config')
})

test('invalidConfigTitle: nói rõ server đang chạy mặc định world.toml và số mục', () => {
  const title = invalidConfigTitle(2)
  assert.match(title, /đang chạy giá trị mặc định của world\.toml/)
  assert.match(title, /2 mục cấu hình/)
})

test('invalidConfigProblems: vài lỗi đầu, còn lại ghi số', () => {
  assert.equal(invalidConfigProblems([]), 'không rõ lỗi')
  assert.equal(invalidConfigProblems(['a']), 'a')
  assert.equal(invalidConfigProblems(['a', 'b']), 'a; b')
  assert.equal(invalidConfigProblems(['a', 'b', 'c', 'd']), 'a; b; và 2 lỗi khác')
  assert.equal(invalidConfigProblems(['a', 'b', 'c'], 1), 'a; và 2 lỗi khác')
})
