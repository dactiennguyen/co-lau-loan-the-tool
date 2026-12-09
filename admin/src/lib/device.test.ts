// Tên cờ, nền tảng của Kiểm tra thiết bị (device.ts): `npm test`.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { cleanFlags, deviceLine, flagLabel, foundFlags, isInfoFlag, isTamperFlag, platformLabel, sortFlags } from './device.ts'

test('tên cờ như server, mã lạ giữ nguyên', () => {
  assert.equal(flagLabel('frida'), 'Frida')
  assert.equal(flagLabel('injected_lib'), 'Thư viện lạ')
  assert.equal(flagLabel('emulator'), 'Giả lập')
  assert.equal(flagLabel('new_flag'), 'new_flag')
})

test('nhóm cờ: can thiệp và máy mở khoá', () => {
  for (const c of ['frida', 'hook', 'debugger', 'injected_lib', 'cheat_process']) assert.ok(isTamperFlag(c), c)
  for (const c of ['root', 'jailbreak', 'emulator', 'sip_off', 'system_debuggable']) assert.ok(!isTamperFlag(c), c)
  assert.deepEqual(sortFlags(['root', 'frida', 'emulator', 'debugger']), ['frida', 'debugger', 'root', 'emulator'])
})

test('cờ đã kiểm mà không thấy', () => {
  assert.deepEqual(cleanFlags(['root'], ['root', 'frida', 'debugger']), ['frida', 'debugger'])
  assert.deepEqual(cleanFlags([], []), [])
})

test('cờ lần kiểm trước bị dừng: chỉ để biết, cuối danh sách, không tính là sạch', () => {
  assert.equal(flagLabel('check_crashed'), 'Lần kiểm trước bị dừng giữa chừng')
  assert.ok(isInfoFlag('check_crashed'))
  assert.deepEqual(foundFlags(['check_crashed']), [])
  assert.deepEqual(foundFlags(['root', 'check_crashed', 'frida']), ['root', 'frida'])
  assert.ok(!isTamperFlag('check_crashed'))
  assert.deepEqual(sortFlags(['check_crashed', 'root', 'hook']), ['hook', 'root', 'check_crashed'])
  assert.deepEqual(cleanFlags(['root'], ['root', 'frida', 'check_crashed']), ['frida'])
})

test('dòng tóm tắt thiết bị', () => {
  assert.equal(deviceLine('android', 'Pixel 7', '0.1.118'), 'Android · Pixel 7 · bản 0.1.118')
  assert.equal(deviceLine('macos', '', ''), 'macOS')
  assert.equal(platformLabel(undefined), 'Không rõ')
  assert.equal(platformLabel('beos'), 'beos')
})
