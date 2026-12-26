import assert from 'node:assert/strict'
import { test } from 'node:test'
import { LOGIN_NOTICE_DEFAULT, LOGIN_NOTICE_LINES_MAX, LOGIN_NOTICE_TEXT_MAX, LOGIN_NOTICE_TITLE_MAX, loginNoticeProblems, loginNoticeShown } from './loginNotice.ts'

const r = (show: boolean, title: string, text: string) => ({ show, title, text })

test('mặc định tắt, không lỗi', () => {
  assert.deepEqual(loginNoticeProblems(LOGIN_NOTICE_DEFAULT), [])
  assert.equal(loginNoticeShown(LOGIN_NOTICE_DEFAULT), false)
})

test('chỉ hiện khi bật và có lời', () => {
  assert.equal(loginNoticeShown(r(true, 'OPEN TEST', '8h ngày 27')), true)
  assert.equal(loginNoticeShown(r(true, 'OPEN TEST', '  \n ')), false)
  assert.equal(loginNoticeShown(r(false, 'OPEN TEST', '8h ngày 27')), false)
  assert.equal(loginNoticeShown(r(true, '', 'Bảo trì')), true)
})

test('giới hạn như server', () => {
  assert.deepEqual(loginNoticeProblems(r(true, 'ơ'.repeat(LOGIN_NOTICE_TITLE_MAX), 'ở'.repeat(LOGIN_NOTICE_TEXT_MAX))), [])
  assert.equal(loginNoticeProblems(r(false, 'a'.repeat(LOGIN_NOTICE_TITLE_MAX + 1), '')).length, 1)
  assert.equal(loginNoticeProblems(r(false, 'a\nb', '')).length, 1)
  assert.equal(loginNoticeProblems(r(false, '', 'x'.repeat(LOGIN_NOTICE_TEXT_MAX + 1))).length, 1)
  assert.equal(loginNoticeProblems(r(false, '', 'a\tb')).length, 1)
  const lines = Array(LOGIN_NOTICE_LINES_MAX).fill('dòng').join('\n')
  assert.deepEqual(loginNoticeProblems(r(true, '', lines)), [])
  assert.deepEqual(loginNoticeProblems(r(true, '', lines.replace(/\n/g, '\r\n'))), [])
  assert.equal(loginNoticeProblems(r(true, '', `${lines}\nthêm`)).length, 1)
  assert.equal(loginNoticeProblems(r(true, 'Tiêu đề', ' ')).length, 1)
})
