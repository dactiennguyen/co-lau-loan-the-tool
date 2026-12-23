/**
 * Sao chép chữ còn đang tải về. Safari chỉ cho ghi clipboard ngay trong lúc bấm, chờ API xong mới ghi là bị từ chối, nên
 * đưa luôn promise cho `ClipboardItem`. `text` lỗi thì ném đúng lỗi đó và clipboard giữ nguyên.
 */
export async function copyLater(text: Promise<string>): Promise<void> {
  const refused = () => new Error('Trình duyệt không cho sao chép; hãy tải file')
  const clip = navigator.clipboard as Clipboard | undefined
  if (clip && typeof clip.write === 'function' && typeof ClipboardItem !== 'undefined') {
    const blob = text.then((t) => new Blob([t], { type: 'text/plain' }))
    blob.catch(() => {})
    const write = (async () => clip.write([new ClipboardItem({ 'text/plain': blob })]))()
    write.catch(() => {})
    await text
    await write.catch(() => Promise.reject(refused()))
    return
  }
  const t = await text
  if (!clip) throw refused()
  await clip.writeText(t).catch(() => Promise.reject(refused()))
}
