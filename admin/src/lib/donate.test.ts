// Chạy: npm test. Chép theo server (game_core::donate: quote, memo::Template::parse, config::problems).
import { test } from 'node:test'
import assert from 'node:assert/strict'
import {
  bankName,
  crossed,
  fillMemo,
  LUONG_MAIL_MAX,
  memoProblem,
  promoState,
  quote,
  rulesProblems,
  tabProblems,
  vnd,
  webOrigin,
  words,
} from './donate.ts'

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
  assert.deepEqual(quote(RULES, 50_000), { luong: 100, bonusPercent: 0, promo: null })
  assert.deepEqual(quote(RULES, 1_999), { luong: 3, bonusPercent: 0, promo: null })
  assert.deepEqual(quote(RULES, 200_000), { luong: 440, bonusPercent: 10, promo: null })
  assert.deepEqual(quote(RULES, 500_000), { luong: 1_200, bonusPercent: 20, promo: null })
  assert.deepEqual(quote({ luong_per_thousand: 1, bonus: [{ min_amount: 1, percent: 15 }] }, 9_999), { luong: 10, bonusPercent: 15, promo: null })
  assert.equal(quote({ luong_per_thousand: 1_000_000, bonus: [] }, 1_000_000_000).luong, LUONG_MAIL_MAX)
})

// 12/12/2026 10:00 giờ Việt Nam, như `SAT` trong core/src/donate/tests.rs.
const SAT = 1_797_044_400_000
const HOUR = 3_600_000
const PROMOS = [
  { name: 'Đợt thử', start: SAT - HOUR, end: SAT + HOUR, percent: 15, first_only: false },
  { name: 'Lần đầu', start: SAT - HOUR, end: SAT + HOUR, percent: 50, first_only: true },
  { name: 'Đã hết', start: SAT - 2 * HOUR, end: SAT - HOUR, percent: 900, first_only: false },
]

test('quote: lấy mức cao hơn giữa bậc và đợt, không cộng dồn', () => {
  const r = { ...RULES, promos: PROMOS }
  // Không đưa giờ: không xét đợt.
  assert.deepEqual(quote(r, 50_000), { luong: 100, bonusPercent: 0, promo: null })
  // Lần đầu 50% thắng bậc 10%.
  assert.deepEqual(quote(r, 200_000, SAT), { luong: 600, bonusPercent: 50, promo: 'Lần đầu' })
  // Đã ủng hộ trong đợt Lần đầu: còn Đợt thử 15% > bậc 10%.
  assert.deepEqual(quote(r, 200_000, SAT, (i) => i === 1), { luong: 460, bonusPercent: 15, promo: 'Đợt thử' })
  // Bậc 20% cao hơn Đợt thử 15%: lấy bậc, không ghi đợt.
  assert.deepEqual(quote(r, 500_000, SAT, (i) => i === 1), { luong: 1_200, bonusPercent: 20, promo: null })
  // Bằng nhau tính là bậc.
  const tie = { ...RULES, promos: [{ ...PROMOS[0], percent: 10 }] }
  assert.deepEqual(quote(tie, 200_000, SAT), { luong: 440, bonusPercent: 10, promo: null })
  // Đúng giờ kết thúc là hết, đúng giờ bắt đầu là có.
  assert.equal(quote(r, 50_000, SAT + HOUR).promo, null)
  assert.equal(quote(r, 50_000, SAT - HOUR).promo, 'Lần đầu')
  // Hai đợt cùng phần trăm: giữ đợt đứng trước.
  const two = { ...RULES, promos: [PROMOS[0], { ...PROMOS[0], name: 'Sau' }] }
  assert.equal(quote(two, 50_000, SAT).promo, 'Đợt thử')
  assert.equal(promoState(PROMOS[0], SAT - 2 * HOUR), 'upcoming')
  assert.equal(promoState(PROMOS[0], SAT), 'running')
  assert.equal(promoState(PROMOS[0], SAT + HOUR), 'ended')
})

test('crossed: mọi mốc vượt qua một lần, mốc nhỏ trước', () => {
  const tiers = [
    { amount: 300_000, luong: 9, items: [] },
    { amount: 150_000, luong: 7, items: [] },
  ]
  assert.deepEqual(
    crossed(tiers, 0, 400_000).map((t) => t.amount),
    [150_000, 300_000],
  )
  assert.deepEqual(
    crossed(tiers, 150_000, 299_999).map((t) => t.amount),
    [],
  )
  assert.deepEqual(
    crossed(tiers, 100_000, 300_000).map((t) => t.amount),
    [150_000, 300_000],
  )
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

test('tabProblems: đợt khuyến mại và mốc tích luỹ báo đúng tab', () => {
  const ok = { ...RULES, promos: PROMOS, milestones: { period: 'week' as const, tiers: [{ amount: 1, luong: 5, items: [] }] } }
  assert.deepEqual(rulesProblems(ok), [])
  const bad = tabProblems({
    ...RULES,
    promos: [{ name: ' ', start: SAT, end: SAT, percent: 0, first_only: false }],
    milestones: {
      period: 'all',
      tiers: [
        { amount: 100, luong: 0, items: [] },
        { amount: 100, luong: 1, items: [[5, 0]] },
      ],
    },
  })
  assert.equal(bad.ken.length, 3)
  assert.equal(bad.milestones.length, 3)
  assert.deepEqual(bad.receive, [])
  assert.deepEqual(bad.web, [])
})

test('chữ: tên chủ tài khoản, tiền, gốc trang web', () => {
  assert.equal(bankName('Nguyễn Văn Đức'), 'NGUYEN VAN DUC')
  assert.equal(vnd(50_000), '50.000 đ')
  assert.equal(webOrigin('admin.anhhungloanthe.com'), 'https://anhhungloanthe.com')
  assert.equal(webOrigin('admin-dev.anhhungloanthe.com'), 'https://dev.anhhungloanthe.com')
  assert.equal(webOrigin('localhost'), null)
})
