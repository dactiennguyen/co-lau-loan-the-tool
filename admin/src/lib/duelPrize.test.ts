import { test } from 'node:test'
import assert from 'node:assert/strict'
import { PRIZE_DEFAULT, STAKE_MAX, noCurrency, prizeFee, prizePayout, rangeOk } from './duelPrize.ts'

test('prizePayout: phí tính trên tổng hai bên, làm tròn xuống (như Prize::payout của server)', () => {
  assert.equal(prizeFee(10_000, 10), 2_000)
  assert.equal(prizePayout(10_000, 10), 18_000)
  assert.equal(prizePayout(11, 10), 20)
  assert.equal(prizePayout(11, 0), 22)
  assert.equal(prizePayout(STAKE_MAX, 50), STAKE_MAX)
})

test('rangeOk, noCurrency: cùng luật với arena::prize::problems', () => {
  assert.ok(rangeOk(PRIZE_DEFAULT.xu_min, PRIZE_DEFAULT.xu_max))
  assert.ok(rangeOk(5, 5))
  assert.ok(!rangeOk(0, 5))
  assert.ok(!rangeOk(6, 5))
  assert.ok(!rangeOk(1, STAKE_MAX + 1))
  assert.ok(!noCurrency({ ...PRIZE_DEFAULT, xu: false, ken: false }), 'đang ẩn thì không sao')
  assert.ok(noCurrency({ ...PRIZE_DEFAULT, enabled: true, xu: false, ken: false }))
  assert.ok(!noCurrency({ ...PRIZE_DEFAULT, enabled: true, ken: false }))
})
