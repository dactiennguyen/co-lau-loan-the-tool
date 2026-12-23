import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { ReferralRules } from '@/types/referral'
import { characterCode, referralProblems, referralReward } from './referral.ts'

const rules = (o: Partial<ReferralRules> = {}): ReferralRules => ({
  enabled: true,
  percent: 10,
  invitee_percent: 5,
  days: 0,
  cap: 0,
  entry_days: 7,
  block_same_device: true,
  via_mail: true,
  ...o,
})

test('số hợp lệ: 0 tới trần, số nguyên', () => {
  assert.deepEqual(referralProblems(rules()), [])
  assert.deepEqual(referralProblems(rules({ percent: 0, invitee_percent: 100, days: 3650, cap: 1_000_000_000 })), [])
  assert.deepEqual(referralProblems(rules({ percent: 101 })), ['referral: percent tối đa 100'])
  assert.equal(referralProblems(rules({ percent: 1.5, days: -1, cap: 1e12 })).length, 3)
})

test('Kim thưởng làm tròn xuống, dừng ở mức tối đa', () => {
  assert.deepEqual(referralReward(rules(), 100_000, 2), { base: 200, inviter: 20, invitee: 10 })
  assert.deepEqual(referralReward(rules(), 9_999, 1), { base: 9, inviter: 0, invitee: 0 })
  assert.deepEqual(referralReward(rules({ percent: 50, cap: 30 }), 100_000, 2), { base: 200, inviter: 30, invitee: 10 })
})

test('ID hiện trong game', () => assert.equal(characterCode(51), 100_000_051))
