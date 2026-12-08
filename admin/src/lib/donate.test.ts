// Chạy: npm test. Chép theo server (game_core::donate: quote, memo::Template::parse, config::problems).
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { bankName, fillMemo, LUONG_MAIL_MAX, memoProblem, quote, rulesProblems, vnd, webOrigin, words } from './donate.ts'

const RULES = {
  enabled: true,
  bank: { name: 'MB Bank', bin: '970422', account_number: '0123456789', account_name: 'NGUYEN VAN A' },
  memo_template: 'AHLT {username}',
  min_amount: 10_000,
  step_amount: 1_000,
  presets: [20_000, 50_000],
  luong_per_thousand: 2,
  bonus: [
    { min_amount: 500_000, percent: 20 },
    { min_amount: 200_000, percent: 10 },
  ],
}

test('quote: làm tròn xuống, lấy bậc thưởng có mốc cao nhất đạt được', () => {
  assert.deepEqual(quote(RULES, 50_000), { luong: 100, bonusPercent: 0 })
  assert.deepEqual(quote(RULES, 1_999), { luong: 3, bonusPercent: 0 })
  assert.deepEqual(quote(RULES, 200_000), { luong: 440, bonusPercent: 10 })
  assert.deepEqual(quote(RULES, 500_000), { luong: 1_200, bonusPercent: 20 })
  assert.deepEqual(quote({ luong_per_thousand: 1, bonus: [{ min_amount: 1, percent: 15 }] }, 9_999), { luong: 10, bonusPercent: 15 })
  assert.equal(quote({ luong_per_thousand: 1_000_000, bonus: [] }, 1_000_000_000).luong, LUONG_MAIL_MAX)
})

test('memo: đúng một {username}, ít nhất 2 chữ hay số trước nó', () => {
  assert.equal(memoProblem('AHLT {username}'), null)
  assert.equal(memoProblem('Ủng hộ {username}'), null)
  assert.equal(memoProblem('AHLT_{username}'), null)
  assert.notEqual(memoProblem('AHLT {username}UH'), null)
  assert.ok(memoProblem('{username}'))
  assert.ok(memoProblem('A {username}'))
  assert.ok(memoProblem('_ _ {username}'))
  assert.ok(memoProblem('AHLT {username} {username}'))
  assert.ok(memoProblem('AHLT'))
  assert.deepEqual(words('MBVCB.123.AHLT Đức_99'), ['mbvcb', '123', 'ahlt', 'duc_99'])
  assert.equal(fillMemo('AHLT {username}', 'tieuho_99'), 'AHLT tieuho_99')
})

test('rulesProblems: như server', () => {
  assert.deepEqual(rulesProblems(RULES), [])
  assert.ok(rulesProblems({ ...RULES, bank: { ...RULES.bank, bin: '' } }).some((p) => p.includes('Bật ủng hộ')))
  assert.deepEqual(rulesProblems({ ...RULES, enabled: false, bank: { ...RULES.bank, bin: '', account_number: '' } }), [])
  assert.ok(rulesProblems({ ...RULES, bank: { ...RULES.bank, bin: '97042' } }).length)
  assert.ok(rulesProblems({ ...RULES, presets: [5_000] }).length)
  assert.ok(rulesProblems({ ...RULES, bonus: [{ min_amount: 1, percent: 5 }, { min_amount: 1, percent: 6 }] }).length)
  assert.ok(rulesProblems({ ...RULES, bonus: [{ min_amount: 1, percent: 1_001 }] }).length)
  assert.ok(rulesProblems({ ...RULES, min_amount: 0 }).length)
})

test('chữ: tên chủ tài khoản, tiền, gốc trang web', () => {
  assert.equal(bankName('Nguyễn Văn Đức'), 'NGUYEN VAN DUC')
  assert.equal(vnd(50_000), '50.000 đ')
  assert.equal(webOrigin('admin.anhhungloanthe.com'), 'https://anhhungloanthe.com')
  assert.equal(webOrigin('admin-dev.anhhungloanthe.com'), 'https://dev.anhhungloanthe.com')
  assert.equal(webOrigin('localhost'), null)
})
