// Chạy: npm test. Chép theo server (game_core::recover: check_from, check_api_key, is_address; tests.rs).
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { SENDER_EXAMPLE, inactiveReason, isAddress, keyProblem, senderProblem } from './email.ts'

test('địa chỉ gửi: hai dạng Resend nhận', () => {
  for (const ok of ['no-reply@anhhungloanthe.com', SENDER_EXAMPLE, '  Game <a@b.vn>  ', 'Hai Tên <x@y.z>']) {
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

test('key Resend: độ dài, ký tự', () => {
  assert.equal(keyProblem('re_123456789', 10, 200), null)
  assert.match(keyProblem('re_1', 10, 200) ?? '', /từ 10 đến 200 ký tự \(đang 4\)/)
  assert.match(keyProblem('x'.repeat(201), 10, 200) ?? '', /đang 201/)
  assert.match(keyProblem('re_12345 6789', 10, 200) ?? '', /không dấu cách/)
  assert.match(keyProblem('re_12345ăbcdef', 10, 200) ?? '', /không dấu cách/)
})

test('vì sao chưa chạy', () => {
  assert.equal(inactiveReason({ enabled: false, hasKey: false, sender: '' }), null)
  assert.equal(inactiveReason({ enabled: true, hasKey: false, sender: SENDER_EXAMPLE }), 'chưa có key Resend')
  assert.equal(inactiveReason({ enabled: true, hasKey: true, sender: 'sai' }), 'địa chỉ gửi trống hoặc sai dạng')
  assert.equal(inactiveReason({ enabled: true, hasKey: true, sender: SENDER_EXAMPLE }), null)
})
