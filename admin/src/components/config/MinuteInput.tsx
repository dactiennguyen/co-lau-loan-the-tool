import { useState } from 'react'
import { Input } from 'antd'
import { hhmm, parseHhmm } from '@/lib/weekTime'

/** Ô giờ HH:MM, lưu số phút trong ngày; gõ dở (sai dạng) thì giữ số cũ và tô đỏ. */
export function MinuteInput({ value, onChange, label }: { value: number; onChange: (v: number) => void; label: string }) {
  const [text, setText] = useState(hhmm(value))
  const [shown, setShown] = useState(value)
  if (shown !== value) {
    // Số đổi từ ngoài (Hoàn tác, tải lại): hiện lại theo số.
    setShown(value)
    setText(hhmm(value))
  }
  const bad = parseHhmm(text) == null
  return (
    <Input
      aria-label={label}
      className="num"
      value={text}
      maxLength={5}
      status={bad ? 'error' : undefined}
      style={{ width: 90, fontSize: 16 }}
      onChange={(e) => {
        setText(e.target.value)
        const m = parseHhmm(e.target.value)
        if (m != null) {
          setShown(m)
          onChange(m)
        }
      }}
    />
  )
}
