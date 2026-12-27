import assert from 'node:assert/strict'
import { test } from 'node:test'
import {
  IOS_SCHEMES,
  PACKAGE_GUARD_DEFAULT,
  PG_CHECK_BYTES_MAX,
  PG_GROUPS_MAX,
  PG_MESSAGE_LINES_MAX,
  PG_MESSAGE_MAX,
  PG_NAME_MAX,
  PG_PACKAGES_MAX,
  checkBytes,
  groupErrors,
  groupMessageError,
  groupNameError,
  groupPackageErrors,
  newGroup,
  packageGuardProblems,
  parsePackages,
  platformErrorCount,
  unknownSchemes,
  validAndroid,
  validScheme,
} from './packageGuard.ts'

const g = (name: string, message: string, packages: string[] = [], allow = true) => ({ name, allow, message, packages })

test('mặc định như world.toml: tắt, không lỗi, gói iOS đều có trong bản game', () => {
  assert.equal(PACKAGE_GUARD_DEFAULT.enabled, false)
  assert.deepEqual(packageGuardProblems(PACKAGE_GUARD_DEFAULT), [])
  for (const x of PACKAGE_GUARD_DEFAULT.ios) assert.deepEqual(unknownSchemes(x), [])
  assert.equal(IOS_SCHEMES.length, 20)
  assert.equal(new Set(IOS_SCHEMES).size, IOS_SCHEMES.length)
  assert.ok(IOS_SCHEMES.every(validScheme))
})

test('tên gói Android', () => {
  assert.ok(validAndroid('com.cih.game_cih'))
  assert.ok(validAndroid('catch_.me_.if_.you_.can_'))
  assert.ok(validAndroid('com.android.vending.billing.InAppBillingService.LUCK'))
  assert.ok(!validAndroid('cydia'))
  assert.ok(!validAndroid('com..x'))
  assert.ok(!validAndroid('.com.x'))
  assert.ok(!validAndroid('com.x.'))
  assert.ok(!validAndroid('com.x-y'))
  assert.ok(!validAndroid('com.việt'))
  assert.ok(validAndroid(`a.${'b'.repeat(98)}`))
  assert.ok(!validAndroid(`a.${'b'.repeat(99)}`))
})

test('tên đường dẫn iOS', () => {
  assert.ok(validScheme('apple-magnifier'))
  assert.ok(validScheme('a1+.-'))
  assert.ok(!validScheme('Cydia'))
  assert.ok(!validScheme('1cydia'))
  assert.ok(!validScheme('cydia://'))
  assert.ok(!validScheme(''))
  assert.ok(validScheme('a'.repeat(64)))
  assert.ok(!validScheme('a'.repeat(65)))
})

test('ô gói: mỗi dòng một gói, iOS chữ thường và bỏ ://', () => {
  assert.deepEqual(parsePackages('android', ' com.a.b \r\n\n com.C.d\n'), ['com.a.b', 'com.C.d'])
  assert.deepEqual(parsePackages('ios', 'Cydia://\n sileo \n\n'), ['cydia', 'sileo'])
  assert.deepEqual(parsePackages('android', 'com.a.b\ncom.a.b'), ['com.a.b', 'com.a.b'])
})

test('tên nhóm: bắt buộc, tối đa 40 ký tự, một dòng', () => {
  assert.equal(groupNameError(g('ơ'.repeat(PG_NAME_MAX), 'x')), undefined)
  assert.equal(groupNameError(g('  Hack  ', 'x')), undefined)
  assert.ok(groupNameError(g('   ', 'x')))
  assert.ok(groupNameError(g('a'.repeat(PG_NAME_MAX + 1), 'x')))
  assert.ok(groupNameError(g('a\nb', 'x')))
  assert.equal(groupNameError(g(' Hack ', 'x'), [g('Hack', 'y')]), 'tên nhóm "Hack" trùng')
  assert.equal(groupNameError(g('Hack', 'x'), [g('Khác', 'y')]), undefined)
})

test('lời nhắn: bắt buộc, tối đa 200 ký tự, 6 dòng, không ký tự điều khiển', () => {
  assert.equal(groupMessageError(g('n', 'ở'.repeat(PG_MESSAGE_MAX))), undefined)
  assert.ok(groupMessageError(g('n', 'x'.repeat(PG_MESSAGE_MAX + 1))))
  assert.ok(groupMessageError(g('n', ' \n ')))
  const lines = Array(PG_MESSAGE_LINES_MAX).fill('dòng').join('\n')
  assert.equal(groupMessageError(g('n', lines)), undefined)
  assert.equal(groupMessageError(g('n', `\n${lines.replace(/\n/g, '\r\n')}\n\n`)), undefined)
  assert.ok(groupMessageError(g('n', `${lines}\nthêm`)))
  assert.ok(groupMessageError(g('n', 'a\tb')))
  assert.ok(groupMessageError(g('n', 'a\u0085b')))
})

test('gói: tối đa 50, sai dạng, trùng trong nhóm', () => {
  assert.deepEqual(groupPackageErrors('android', g('n', 'm', ['com.a.b', 'com.a.c'])), [])
  assert.deepEqual(groupPackageErrors('android', g('n', 'm', ['com.a.b', 'cydia', 'com.a.b'])), ['gói "cydia" sai dạng', 'gói "com.a.b" trùng'])
  assert.deepEqual(groupPackageErrors('ios', g('n', 'm', ['cydia', 'com.a.b'])), [])
  assert.deepEqual(groupPackageErrors('ios', g('n', 'm', ['Cydia'])), ['gói "Cydia" sai dạng'])
  const many = Array.from({ length: PG_PACKAGES_MAX + 1 }, (_, i) => `com.app.n${i}`)
  assert.deepEqual(groupPackageErrors('android', g('n', 'm', many)), [`tối đa ${PG_PACKAGES_MAX} gói`])
  assert.deepEqual(groupPackageErrors('android', g('n', 'm', many.slice(1))), [])
})

test('nhóm không gói nào vẫn hợp lệ, nhóm mới thiếu tên và lời', () => {
  assert.deepEqual(groupErrors('android', g('Trống', 'Lời')), [])
  assert.deepEqual(groupErrors('ios', newGroup()), ['cần tên nhóm', 'cần lời nhắn'])
})

test('cảnh báo đường dẫn iOS bản game chưa khai, bỏ qua gói sai dạng', () => {
  assert.deepEqual(unknownSchemes(g('n', 'm', ['cydia', 'checkra1n', 'Bad', 'esign'])), ['checkra1n'])
})

test('lỗi cả cấu hình như server, đếm theo nền tảng', () => {
  const r = {
    enabled: true,
    android: [g('', 'm', ['com.a.b']), g('Ok', 'm', ['bad'])],
    ios: Array.from({ length: PG_GROUPS_MAX + 1 }, (_, i) => g(`N${i}`, 'm', ['cydia'])),
  }
  assert.deepEqual(packageGuardProblems(r), [
    'package_guard.android[1]: cần tên nhóm',
    'package_guard.android[2]: gói "bad" sai dạng',
    `package_guard.ios: tối đa ${PG_GROUPS_MAX} nhóm`,
  ])
  assert.equal(platformErrorCount(r, 'android'), 2)
  assert.equal(platformErrorCount(r, 'ios'), 1)
})

test('cả danh sách tối đa 48 KiB như server, đếm byte UTF-8', () => {
  // "Gỡ" là 4 byte UTF-8 (G một byte, ỡ ba byte); nhóm không gói nào không tính.
  assert.equal(checkBytes([g('A', ' Gỡ ', ['com.a.b']), g('B', 'x', [])]), 1 + 2 + 4 + 2 + 2 + 7)
  const long = Array.from({ length: PG_PACKAGES_MAX }, (_, i) => `com.${'a'.repeat(PG_PACKAGES_MAX + 40)}.p${String(i).padStart(2, '0')}`)
  const r = { enabled: true, android: Array.from({ length: PG_GROUPS_MAX }, (_, i) => g(`G${i}`, 'x', long)), ios: [] }
  assert.ok(checkBytes(r.android) > PG_CHECK_BYTES_MAX)
  const out = packageGuardProblems(r)
  assert.equal(out.length, 1)
  assert.match(out[0], /^package_guard\.android: danh sách dài \d+ byte/)
  assert.equal(platformErrorCount(r, 'android'), 1)
})
