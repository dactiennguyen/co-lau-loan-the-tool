// Tìm không dấu của mọi ô tìm trong trang quản trị (text.ts): `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { fold, matchesFolded, searchFilter, startsWithFolded } from './text.ts'

const f = searchFilter.filterOption

test('fold: đ/Đ, dấu, hoa thường', () => {
  assert.equal(fold('Đường Đi'), 'duong di')
  assert.equal(fold('đá Hỏa'), 'da hoa')
  assert.equal(fold('  NGUYỄN  '), 'nguyen')
})

test('searchFilter: khớp không dấu, không phân biệt hoa thường', () => {
  assert.equal(f('dao', { label: 'Đao Hỏa Long · #12' }), true)
  assert.equal(f('ĐAO', { label: 'đao hỏa long' }), true)
  assert.equal(f('hoa long', { label: 'Đao Hỏa Long' }), true)
  assert.equal(f('long hỏa', { label: 'Đao Hỏa Long' }), true)
  assert.equal(f('kiem', { label: 'Đao Hỏa Long' }), false)
  assert.equal(f('12', { label: 'Đao · #12' }), true)
  assert.equal(f('5', { label: 5 }), true)
})

test('searchFilter: chuỗi rỗng khớp mọi lựa chọn', () => {
  assert.equal(f('', { label: 'Bất kỳ' }), true)
  assert.equal(f('   ', { label: 'Bất kỳ' }), true)
  assert.equal(f('', undefined), true)
})

test('searchFilter: nhãn ReactNode dùng searchText', () => {
  assert.equal(f('thien', { label: { type: 'span' }, searchText: 'Thiên Môn' }), true)
  assert.equal(f('thien', { label: { type: 'span' } }), false)
  assert.equal(f('x', undefined), false)
})

test('startsWithFolded, matchesFolded', () => {
  assert.equal(startsWithFolded('Nguyễn Văn A', 'nguyen'), true)
  assert.equal(startsWithFolded('Nguyễn Văn A', 'van'), false)
  assert.equal(startsWithFolded('abc', ''), true)
  assert.equal(matchesFolded('Áo Giáp Đồng', 'dong ao'), true)
})
