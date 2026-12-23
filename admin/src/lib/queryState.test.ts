// Trang chi tiết khi làm mới lỗi (queryState.ts): `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { detailView } from './queryState.ts'

test('detailView: chỉ báo không có khi chưa có dữ liệu', () => {
  assert.equal(detailView(undefined, null), 'missing')
  assert.equal(detailView(undefined, new Error('404')), 'missing')
  assert.equal(detailView(null, new Error('mạng')), 'missing')
})

test('detailView: lỗi làm mới mà còn dữ liệu cũ thì giữ trang, kèm cảnh báo', () => {
  assert.equal(detailView({ id: 1 }, new Error('mạng')), 'stale')
  assert.equal(detailView({ id: 1 }, null), 'ok')
})
