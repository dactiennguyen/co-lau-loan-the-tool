// Chạy: npm test. Chép theo server (game_core::recover: check_from, check_api_key, is_address; tests.rs).
import { test } from 'node:test'
import assert from 'node:assert/strict'
import {
  SENDER_EXAMPLE,
  clearKeyRequest,
  inactiveReason,
  isAddress,
  keyProblem,
  limitProblem,
  moveRow,
  orderPriorities,
  orderRows,
  pausedMinutes,
  priorityProblem,
  routeLine,
  routeSummary,
  senderProblem,
  usableProviders,
  usedPercent,
} from './email.ts'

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
const mailtrap = (enabled: boolean, hasKey: boolean) => ({ provider: 'mailtrap' as const, name: 'Mailtrap', enabled, hasKey })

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

test('thứ tự gửi theo ưu tiên', () => {
  const at = <T extends object>(p: T, priority: number) => ({ ...p, priority })
  // Khác ưu tiên: số nhỏ trước, bên sau là dự phòng.
  const ranked = [at(resend(true, true), 2), at(brevo(true, true), 3), at(mailtrap(true, true), 1)]
  assert.equal(routeLine(ranked), 'Mailtrap → Resend → Brevo')
  assert.equal(routeSummary(ranked), 'Thư gửi qua Mailtrap; lỗi hay hết lượt thì chuyển sang Resend, rồi Brevo.')
  // Cùng ưu tiên: chia lần lượt.
  const mixed = [at(resend(true, true), 1), at(brevo(true, true), 2), at(mailtrap(true, true), 1)]
  assert.equal(routeLine(mixed), 'Resend = Mailtrap → Brevo')
  assert.equal(routeSummary(mixed), 'Thư chia lần lượt cho Resend và Mailtrap; lỗi hay hết lượt thì chuyển sang Brevo.')
  // Dịch vụ tắt hay thiếu key không có trong thứ tự.
  assert.equal(routeLine([at(resend(false, true), 1), at(brevo(true, false), 1), at(mailtrap(true, true), 5)]), 'Mailtrap')
  assert.equal(routeLine([resend(false, false)]), '')
})

test('ô ưu tiên, giới hạn, phần đã dùng', () => {
  assert.equal(priorityProblem(1, 9), null)
  assert.equal(priorityProblem(9, 9), null)
  assert.equal(priorityProblem(0, 9), 'Từ 1 đến 9')
  assert.equal(priorityProblem(null, 9), 'Từ 1 đến 9')
  assert.equal(priorityProblem(2.5, 9), 'Từ 1 đến 9')
  assert.equal(limitProblem(0, 1_000_000), null)
  assert.equal(limitProblem(150, 1_000_000), null)
  assert.notEqual(limitProblem(-1, 1_000_000), null)
  assert.notEqual(limitProblem(1_000_001, 1_000_000), null)
  assert.notEqual(limitProblem(null, 1_000_000), null)
  assert.equal(usedPercent(5, 0), null)
  assert.equal(usedPercent(75, 150), 50)
  assert.equal(usedPercent(200, 150), 100)
})

test('xoá key: tắt dịch vụ đó, hết dịch vụ dùng được thì tắt cả công tắc chung', () => {
  const extra = { pausedSecs: 0, lastError: null, lastOkAt: null, priority: 1, dayLimit: 0, monthLimit: 0, sentToday: 0, sentMonth: 0, state: 'ready' as const }
  const both = { enabled: true, sender: SENDER_EXAMPLE, providers: [{ ...resend(true, true), keyHint: '6789', ...extra }, { ...brevo(true, true), keyHint: 'cdef', ...extra }] }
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

test('kéo thả thứ tự gửi: dòng, gộp lượt, ưu tiên', () => {
  const rows = orderRows([
    { provider: 'resend', priority: 2 },
    { provider: 'brevo', priority: 2 },
    { provider: 'mailtrap', priority: 1 },
  ])
  assert.deepEqual(rows, [
    { provider: 'mailtrap', tied: false },
    { provider: 'resend', tied: false },
    { provider: 'brevo', tied: true },
  ])
  assert.deepEqual(orderPriorities(rows), { mailtrap: 1, resend: 2, brevo: 2 })
  // Kéo Mailtrap xuống cuối: Resend lên đầu, Brevo vẫn cùng lượt với Resend, Mailtrap đứng riêng.
  const down = moveRow(rows, 0, 2)
  assert.deepEqual(orderPriorities(down), { resend: 1, brevo: 1, mailtrap: 2 })
  // Kéo Brevo lên đầu: nó đứng riêng, Resend lên dòng 2 cũng riêng.
  assert.deepEqual(orderPriorities(moveRow(rows, 2, 0)), { brevo: 1, mailtrap: 2, resend: 3 })
  // Ưu tiên cách quãng (1, 5, 9) vẫn ra các bậc liền nhau.
  assert.deepEqual(orderPriorities(orderRows([{ provider: 'resend', priority: 9 }, { provider: 'brevo', priority: 1 }, { provider: 'mailtrap', priority: 5 }])), { brevo: 1, mailtrap: 2, resend: 3 })
  // Gộp lượt giữ chỗ đang hiện: Mailtrap trên Resend vẫn đứng trên dù server xếp Resend trước.
  const shown = ['brevo', 'mailtrap', 'resend'] as const
  assert.deepEqual(
    orderRows([{ provider: 'resend', priority: 2 }, { provider: 'brevo', priority: 1 }, { provider: 'mailtrap', priority: 2 }], [...shown]).map((r) => r.provider),
    [...shown],
  )
})
