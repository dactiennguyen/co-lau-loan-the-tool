import { test } from 'node:test'
import assert from 'node:assert/strict'
import { FIRST_DEFAULT, firstChance } from './firstTurn.ts'

const near = (a: number, b: number) => assert.ok(Math.abs(a - b) < 1e-9, `${a} ≈ ${b}`)
const side = (level: number, agility: number) => ({ level, agility })

test('firstChance: Thân Pháp chia tỉ lệ, chặn trong 100 − cap .. cap (như server)', () => {
  near(firstChance('agility', 80, side(1, 300), side(200, 100)), 0.75)
  near(firstChance('agility', 80, side(1, 100), side(200, 300)), 0.25)
  near(firstChance('agility', 80, side(1, 1000), side(1, 10)), 0.8)
  near(firstChance('agility', 80, side(1, 10), side(1, 1000)), 0.2)
  near(firstChance('agility', 80, side(1, 0), side(1, 0)), 0.5)
  near(firstChance('agility', 100, side(1, 5), side(1, 0)), 1)
  near(firstChance('agility', 30, side(1, 5), side(1, 0)), 0.5)
  near(firstChance(FIRST_DEFAULT.duel, FIRST_DEFAULT.cap, side(1, 300), side(1, 100)), 0.75)
})

test('firstChance: cấp và 50/50 không nhìn Thân Pháp', () => {
  near(firstChance('level', 80, side(121, 0), side(105, 999)), 1)
  near(firstChance('level', 80, side(105, 999), side(121, 0)), 0)
  near(firstChance('level', 80, side(50, 1), side(50, 9)), 0.5)
  near(firstChance('coin', 80, side(150, 999), side(10, 0)), 0.5)
})
