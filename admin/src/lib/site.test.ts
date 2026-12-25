import assert from 'node:assert/strict'
import { test } from 'node:test'
import {
  noticeTextProblem,
  noticeTitleProblem,
  shownNotice,
  SITE_DEFAULT,
  SITE_NOTICE_MAX,
  SITE_NOTICE_TITLE_MAX,
  SITE_URL_KEYS,
  SITE_URL_MAX,
  siteProblems,
  siteTabProblems,
  urlProblem,
} from './site.ts'

test('site: mặc định hợp lệ, mở hết và báo OPEN BETA', () => {
  assert.deepEqual(siteProblems(SITE_DEFAULT), [])
  assert.ok(SITE_DEFAULT.login && SITE_DEFAULT.register && SITE_DEFAULT.downloads)
  assert.deepEqual(shownNotice(SITE_DEFAULT), { title: 'OPEN BETA', text: 'Mở cửa lúc 12h ngày 27/12' })
  // Telegram chưa có link: kênh vẫn hiện trên web, ghi "Sắp ra mắt".
  assert.ok(SITE_DEFAULT.telegram_show && SITE_DEFAULT.telegram_url === '')
  // TikTok thêm sau: mặc định ẩn, như server.
  assert.ok(!SITE_DEFAULT.tiktok_show && SITE_DEFAULT.tiktok_url === '')
})

test('site: bản của server cũ chưa có ô TikTok vẫn kiểm được', () => {
  const old = { ...SITE_DEFAULT } as Partial<typeof SITE_DEFAULT>
  delete old.tiktok_show
  delete old.tiktok_url
  assert.equal(urlProblem(old.tiktok_url), undefined)
  assert.deepEqual(siteTabProblems(old as typeof SITE_DEFAULT), { account: 0, downloads: 0, community: 0, notice: 0 })
})

test('site: lỗi đếm theo tab của ô', () => {
  const bad = 'http://x.com'
  assert.deepEqual(siteTabProblems(SITE_DEFAULT), { account: 0, downloads: 0, community: 0, notice: 0 })
  assert.deepEqual(siteTabProblems({ ...SITE_DEFAULT, android_url: bad, mac_url: bad }), { account: 0, downloads: 2, community: 0, notice: 0 })
  assert.deepEqual(siteTabProblems({ ...SITE_DEFAULT, tiktok_url: bad }), { account: 0, downloads: 0, community: 1, notice: 0 })
  assert.deepEqual(siteTabProblems({ ...SITE_DEFAULT, notice_url: bad, notice_title: '' }), { account: 0, downloads: 0, community: 0, notice: 2 })
})

test('site: link trống hay https thì được, còn lại là lỗi như server', () => {
  for (const ok of ['', 'https://zalo.me/g/abc', 'https://www.facebook.com/profile.php?id=1', 'https://testflight.apple.com/join/ABC#x']) {
    assert.equal(urlProblem(ok), undefined, ok)
  }
  for (const bad of [
    'http://zalo.me/g/abc',
    'javascript:alert(1)',
    'data:text/html,x',
    '//zalo.me',
    'zalo.me/g/abc',
    'https://',
    'https:///path',
    'https://a b.com',
    'https://a.com/"><script>',
    'https://user@evil.com',
    'https://a.com/\n',
  ]) {
    assert.ok(urlProblem(bad), bad)
  }
  assert.ok(urlProblem(`https://a.com/${'x'.repeat(SITE_URL_MAX)}`))
})

test('site: mọi ô link đều được kiểm', () => {
  for (const k of SITE_URL_KEYS) {
    assert.deepEqual(siteProblems({ ...SITE_DEFAULT, [k]: 'javascript:alert(1)' }), [`site: ${k} phải bắt đầu bằng https://`])
  }
})

test('site: hộp thông báo cần tiêu đề ngắn, lời một đoạn', () => {
  assert.equal(noticeTitleProblem({ notice_show: true, notice_title: 'x'.repeat(SITE_NOTICE_TITLE_MAX) }), undefined)
  assert.ok(noticeTitleProblem({ notice_show: false, notice_title: 'x'.repeat(SITE_NOTICE_TITLE_MAX + 1) }))
  assert.ok(noticeTitleProblem({ notice_show: true, notice_title: 'a\nb' }))
  assert.ok(noticeTitleProblem({ notice_show: true, notice_title: '   ' }))
  assert.equal(noticeTitleProblem({ notice_show: false, notice_title: '' }), undefined)
  assert.equal(noticeTextProblem({ notice_text: 'x'.repeat(SITE_NOTICE_MAX) }), undefined)
  assert.equal(noticeTextProblem({ notice_text: '' }), undefined)
  assert.ok(noticeTextProblem({ notice_text: 'x'.repeat(SITE_NOTICE_MAX + 1) }))
  assert.ok(noticeTextProblem({ notice_text: 'a\nb' }))
  assert.equal(shownNotice({ notice_show: false, notice_title: 'Mở cửa', notice_text: '' }), undefined)
  assert.deepEqual(shownNotice({ notice_show: true, notice_title: '  Mở cửa  ', notice_text: ' 12h ' }), { title: 'Mở cửa', text: '12h' })
  assert.equal(shownNotice({ notice_show: true, notice_title: '  ', notice_text: '12h' }), undefined)
  assert.deepEqual(siteProblems({ ...SITE_DEFAULT, notice_title: '' }), ['site: bật thông báo cần có notice_title'])
  assert.deepEqual(siteProblems({ ...SITE_DEFAULT, notice_text: '' }), [])
})
