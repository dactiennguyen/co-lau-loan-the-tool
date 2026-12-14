import assert from 'node:assert/strict'
import { test } from 'node:test'
import { numberProblem, sameRules, verifyProblem } from './emailVerify.ts'

const rules = {
  enabled: false,
  required: true,
  accountsPerGmail: 1,
  resendSecs: 60,
  sendsPerHour: 5,
  sendsPerIpHour: 20,
  wrongMax: 5,
  codeMinutes: 15,
}
const bounds: Record<string, [number, number]> = {
  accountsPerGmail: [0, 100],
  resendSecs: [30, 600],
  sendsPerHour: [1, 20],
  sendsPerIpHour: [0, 1000],
  wrongMax: [3, 10],
  codeMinutes: [5, 60],
}

test('bật xác minh cần Gửi email đang chạy', () => {
  assert.equal(verifyProblem(rules, { bounds, emailActive: false }), null)
  assert.match(verifyProblem({ ...rules, enabled: true }, { bounds, emailActive: false })!, /Gửi email/)
  assert.equal(verifyProblem({ ...rules, enabled: true }, { bounds, emailActive: true }), null)
})

test('ô số ngoài ngưỡng được gọi tên', () => {
  assert.equal(numberProblem(0, [0, 100]), null)
  assert.equal(numberProblem(2.5, [0, 100]), 'Từ 0 đến 100')
  assert.equal(verifyProblem({ ...rules, wrongMax: 1 }, { bounds, emailActive: true }), 'Nhập sai tối đa: từ 3 đến 10')
})

test('so bản nháp với bản đã lưu', () => {
  assert.ok(sameRules(rules, { ...rules }))
  assert.ok(!sameRules(rules, { ...rules, required: false }))
})
