// Chạy: npm test. Chép theo server (game_core::recover: check_from, check_api_key, is_address; tests.rs).
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { SENDER_EXAMPLE, clearKeyRequest, inactiveReason, isAddress, keyProblem, pausedMinutes, routeSummary, senderProblem, usableProviders } from './email.ts'

test('địa chỉ gửi: hai dạng được nhận', () => {
  for (const ok of ['no-reply@thapnhisuquan.com', SENDER_EXAMPLE, '  Game <a@b.vn>  ', 'Hai Tên <x@y.z>']) {
    assert.equal(senderProblem(ok), null, ok)
  }
  for (const bad of ['', '   ', 'no-reply', 'no-reply@', '@a.com', 'a@b', 'a@.com', 'a@b.', 'a b@c.com', 'a@b@c.com', '<a@b.com>', ' <a@b.com>', 'Tên <a@b.com', 'Tên <a@b.com> x', 'Tên <a b@c.com>', 'á@b.com', 'a@b.com,c@d.com', 'x'.repeat(195) + '@b.com']) {
    assert.notEqual(senderProblem(bad), null, bad)
  }
})

test('địa chỉ nhận thư thử', () => {
  assert.ok(isAddress('ban@gmail.com'))
  assert.ok(!isAddress('ban@gmail'))
  assert.ok(!isAddress('Ban <ban@gmail.com>'))
})

test('key gửi thư: độ dài, ký tự', () => {
  assert.equal(keyProblem('re_123456789', 10, 200), null)
  assert.equal(keyProblem('xkeysib-123456789', 10, 200), null)
  assert.match(keyProblem('re_1', 10, 200) ?? '', /từ 10 đến 200 ký tự \(đang 4\)/)
  assert.match(keyProblem('x'.repeat(201), 10, 200) ?? '', /đang 201/)
  assert.match(keyProblem('re_12345 6789', 10, 200) ?? '', /không dấu cách/)
  assert.match(keyProblem('re_12345ăbcdef', 10, 200) ?? '', /không dấu cách/)
})

const resend = (enabled: boolean, hasKey: boolean) => ({ provider: 'resend' as const, name: 'Resend', enabled, hasKey })
const brevo = (enabled: boolean, hasKey: boolean) => ({ provider: 'brevo' as const, name: 'Brevo', enabled, hasKey })

test('vì sao chưa chạy', () => {
  const off = [resend(false, false), brevo(false, false)]
  assert.equal(inactiveReason({ enabled: false, sender: '', providers: off }), null)
  assert.equal(inactiveReason({ enabled: true, sender: SENDER_EXAMPLE, providers: off }), 'chưa bật dịch vụ gửi thư nào có key')
  // Có key mà chưa bật, hay bật mà chưa có key: đều chưa dùng được.
  assert.equal(inactiveReason({ enabled: true, sender: SENDER_EXAMPLE, providers: [resend(false, true), brevo(true, false)] }), 'chưa bật dịch vụ gửi thư nào có key')
  assert.equal(inactiveReason({ enabled: true, sender: 'sai', providers: [resend(true, true), brevo(false, false)] }), 'địa chỉ gửi trống hoặc sai dạng')
  assert.equal(inactiveReason({ enabled: true, sender: SENDER_EXAMPLE, providers: [resend(false, false), brevo(true, true)] }), null)
})

test('thư đi qua dịch vụ nào', () => {
  assert.match(routeSummary([resend(false, true), brevo(false, false)]), /không gửi được thư/)
  assert.equal(routeSummary([resend(true, true), brevo(false, true)]), 'Mọi thư gửi qua Resend.')
  assert.equal(routeSummary([resend(true, false), brevo(true, true)]), 'Mọi thư gửi qua Brevo.')
  assert.match(routeSummary([resend(true, true), brevo(true, true)]), /chia lần lượt cho Resend và Brevo/)
  assert.deepEqual(usableProviders([resend(true, true), brevo(true, false)]).map((p) => p.provider), ['resend'])
})

test('xoá key: tắt dịch vụ đó, hết dịch vụ dùng được thì tắt cả công tắc chung', () => {
  const both = { enabled: true, sender: SENDER_EXAMPLE, providers: [{ ...resend(true, true), keyHint: '6789', pausedSecs: 0, lastError: null }, { ...brevo(true, true), keyHint: 'cdef', pausedSecs: 0, lastError: null }] }
  assert.deepEqual(clearKeyRequest(both, 'brevo'), { enabled: true, sender: SENDER_EXAMPLE, providers: [{ provider: 'brevo', enabled: false, apiKey: '' }] })
  const one = { ...both, providers: [both.providers[0], { ...both.providers[1], enabled: false }] }
  assert.deepEqual(clearKeyRequest(one, 'resend'), { enabled: false, sender: SENDER_EXAMPLE, providers: [{ provider: 'resend', enabled: false, apiKey: '' }] })
})

test('xếp sau bao lâu', () => {
  assert.equal(pausedMinutes(0), 0)
  assert.equal(pausedMinutes(1), 1)
  assert.equal(pausedMinutes(600), 10)
  assert.equal(pausedMinutes(601), 11)
})
