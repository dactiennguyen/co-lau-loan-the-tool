import { test } from 'node:test'
import assert from 'node:assert/strict'
import { chooseProblem, PICK_MAX, pickProblem, setChoose, setPick, setSimple, simpleBox } from './chooseBox.ts'
import type { GearInfo } from './dropGroups.ts'
import type { OpenDef, OpenGift } from '@/types'

const gear: OpenGift = { weight: 1, min: 1, max: 1, gear: { plus: 14, quality: 1, pools: [{ min_level: 101, items: [84] }] } }
const box = (gifts: OpenGift[]): OpenDef => ({ item: 837, fee: 0, currency: 0, level: 101, gifts })

test('bật tắt chọn loại', () => {
  const o = box([gear])
  setChoose(o, true)
  assert.equal(o.choose, true)
  assert.equal(chooseProblem(o), null)
  setChoose(o, false)
  assert.deepEqual(o, box([gear]), 'tắt thì không còn khoá choose')
})

test('hộp chọn loại đồ cần đúng một quà trang bị', () => {
  const stone: OpenGift = { weight: 1, item: 416, min: 1, max: 1 }
  for (const gifts of [[], [stone], [gear, stone], [gear, gear]]) {
    const o = box(gifts)
    assert.equal(chooseProblem(o), null, 'bốc ngẫu nhiên thì tuỳ ý')
    setChoose(o, true)
    assert.ok(chooseProblem(o))
  }
})

const piece = (id: number, slot: string, level = 101): GearInfo => ({ id, kind: 'Trang bị', level, slot, rollable: true })
const all = [piece(84, 'hat'), piece(87, 'hat'), piece(183, 'armor'), piece(282, 'weapon'), piece(738, 'weapon', 151), piece(750, 'hat', 151)]
const chooser = (items: number[]): OpenDef => {
  const o = box([{ weight: 1, min: 1, max: 1, gear: { plus: 14, quality: 1, pools: [{ min_level: 101, items }] } }])
  setChoose(o, true)
  return o
}
const items = (o: OpenDef) => o.gifts[0].gear!.pools[0].items

test('form gọn: đọc cấp đồ và các loại', () => {
  assert.deepEqual(simpleBox(chooser([282, 84, 87]), all), { level: 101, kinds: ['hat', 'weapon'], items: [282, 84, 87] })
  assert.equal(simpleBox(chooser([84, 738]), all), null, 'lẫn cấp thì phải sửa chi tiết')
  assert.equal(simpleBox(chooser([84, 999]), all), null, 'món lạ')
  assert.equal(simpleBox(chooser([]), all), null)
  assert.equal(simpleBox(box([gear]), all), null, 'hộp thường')
})

test('form gọn: bật tắt loại giữ món đã chọn, đổi cấp lấy cả bảng của cấp', () => {
  const o = chooser([84, 84, 282])
  setSimple(o, all, 101, ['weapon', 'armor', 'hat'])
  assert.deepEqual(items(o), [84, 84, 183, 282], 'nón giữ nguyên số phần, áo thêm đủ')
  setSimple(o, all, 101, ['hat'])
  assert.deepEqual(items(o), [84, 84])
  setSimple(o, all, 101, [])
  assert.deepEqual(items(o), [84, 84], 'luôn còn ít nhất một loại')
  setSimple(o, all, 151, ['hat', 'weapon'])
  assert.deepEqual([items(o), o.level, o.gifts[0].gear!.pools[0].min_level], [[750, 738], 151, 151])
})

const pet = (item: number): OpenGift => ({ weight: 1, item, min: 1, max: 1 })

test('bật chọn món thì tắt chọn loại, và ngược lại', () => {
  const o = box([pet(423), pet(424)])
  setChoose(o, true)
  setPick(o, true)
  assert.equal(o.pick, true)
  assert.equal(o.choose, undefined)
  assert.equal(pickProblem(o), null)
  setChoose(o, true)
  assert.equal(o.pick, undefined)
  setChoose(o, false)
  setPick(o, true)
  setPick(o, false)
  assert.deepEqual(o, box([pet(423), pet(424)]), 'tắt thì không còn khoá pick')
})

test('hộp chọn món: chỉ quà món, không tiền, không lặp, tối đa 15 quà, như server', () => {
  const on = (gifts: OpenGift[]) => {
    const o = box(gifts)
    assert.equal(pickProblem(o), null, 'chưa bật thì không kiểm')
    setPick(o, true)
    return pickProblem(o)
  }
  assert.equal(on([pet(423), pet(424)]), null)
  assert.match(on([pet(423), gear])!, /trang bị/)
  assert.match(on([pet(423), pet(40)])!, /tiền/)
  assert.equal(on([pet(423), pet(423)]), 'hộp chọn món lặp quà #423')
  assert.equal(on(Array.from({ length: PICK_MAX + 1 }, (_, i) => pet(300 + i))), `hộp chọn món tối đa ${PICK_MAX} quà`)
  const both = box([pet(423)])
  both.pick = true
  both.choose = true
  assert.match(pickProblem(both)!, /không bật cùng lúc/)
})
