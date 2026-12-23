import { useState } from 'react'
import { itemIconUrl } from '@/lib/itemIcons'
import { BRAND } from '@/theme'

/**
 * Icon của một món (`lib/itemIcons.ts`) trong ô cố định `size` px, tải khi cuộn tới (`loading="lazy"`). Không có icon hay
 * tải hỏng thì ô trống có viền mờ, để các dòng vẫn thẳng hàng.
 */
export function ItemIcon({ id, name, size = 22 }: { id: number; name?: string; size?: number }) {
  const url = itemIconUrl(id, name)
  const [broken, setBroken] = useState<string>()
  const box = {
    width: size,
    height: size,
    flex: 'none',
    display: 'inline-flex',
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 4,
    verticalAlign: 'middle',
  } as const
  if (!url || broken === url) {
    return <span aria-hidden style={{ ...box, background: BRAND.muted, border: `1px dashed ${BRAND.borderStrong}` }} />
  }
  return (
    <span aria-hidden style={{ ...box, background: 'rgba(148,163,184,0.08)' }}>
      <img
        src={url}
        alt=""
        loading="lazy"
        decoding="async"
        width={size}
        height={size}
        onError={() => setBroken(url)}
        style={{ width: size, height: size, objectFit: 'contain' }}
      />
    </span>
  )
}
