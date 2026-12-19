// Sao chép chữ còn đang tải (clipboard.ts): `npm test`.
import { afterEach, test } from 'node:test'
import assert from 'node:assert/strict'
import { copyLater } from './clipboard.ts'

const g = globalThis as Record<string, unknown>

function browser(clipboard: unknown, item?: unknown) {
  Object.defineProperty(globalThis, 'navigator', { value: { clipboard }, configurable: true })
  g.ClipboardItem = item
}

class Item {
  data: Record<string, Promise<Blob>>
  constructor(data: Record<string, Promise<Blob>>) {
    this.data = data
  }
}

afterEach(() => browser(undefined))

test('ghi clipboard ngay lúc bấm, chưa chờ chữ tải xong (Safari)', async () => {
  let called = false
  let got = ''
  browser(
    {
      write: async ([i]: Item[]) => {
        called = true
        got = await (await i.data['text/plain']).text()
      },
    },
    Item,
  )
  let done: (t: string) => void = () => {}
  const p = copyLater(new Promise<string>((r) => (done = r)))
  assert.equal(called, true)
  done('A\nB')
  await p
  assert.equal(got, 'A\nB')
})

test('tải lỗi: ném lỗi của API, không phải lỗi clipboard', async () => {
  browser({ write: async ([i]: Item[]) => void (await i.data['text/plain']) }, Item)
  await assert.rejects(copyLater(Promise.reject(new Error('hết phiên'))), /hết phiên/)
})

test('trình duyệt từ chối: báo tải file', async () => {
  browser({ write: () => Promise.reject(new Error('NotAllowedError')) }, Item)
  await assert.rejects(copyLater(Promise.resolve('A')), /hãy tải file/)
  browser({ writeText: () => Promise.reject(new Error('NotAllowedError')) })
  await assert.rejects(copyLater(Promise.resolve('A')), /hãy tải file/)
  browser(undefined)
  await assert.rejects(copyLater(Promise.resolve('A')), /hãy tải file/)
})

test('không có ClipboardItem: dùng writeText', async () => {
  let got = ''
  browser({ writeText: async (t: string) => void (got = t) })
  await copyLater(Promise.resolve('A'))
  assert.equal(got, 'A')
})
