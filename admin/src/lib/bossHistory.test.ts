// Nhãn của màn Boss thế giới, tab Lịch sử (bossHistory.ts): `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { hpPercent, outcomeTag, tierRange } from './bossHistory.ts'

test('tierRange: có trần và không trần', () => {
  assert.equal(tierRange({ minLevel: 30, maxLevel: 50 }), 'Cấp 30–50')
  assert.equal(tierRange({ minLevel: 151, maxLevel: 0 }), 'Cấp 151+')
})

test('outcomeTag: hai kết quả dùng chữ của bảng trạng thái, giá trị lạ giữ nguyên', () => {
  assert.deepEqual(outcomeTag('killed'), { label: 'Đã bị hạ', color: 'gold' })
  assert.deepEqual(outcomeTag('escaped'), { label: 'Tẩu thoát', color: 'red' })
  assert.deepEqual(outcomeTag('draw'), { label: 'draw', color: 'default' })
})

test('hpPercent: bị hạ 0, còn chút máu ít nhất 1, không quá 100', () => {
  assert.equal(hpPercent(0, 1_000_000), 0)
  assert.equal(hpPercent(100, 1_000_000), 1)
  assert.equal(hpPercent(612_400, 1_000_000), 61)
  assert.equal(hpPercent(5, 0), 0)
  assert.equal(hpPercent(2_000, 1_000), 100)
})
