import { Tag } from 'antd'
import { flagLabel, isInfoFlag, isTamperFlag, sortFlags } from '@/lib/device'

/** Cờ thiết bị (game-server/docs/rules/device.md): công cụ can thiệp đỏ, máy mở khoá cam, cờ chỉ để biết xám; `names` là tên server gửi. */
export function DeviceFlags({ codes, names }: { codes: string[]; names?: Record<string, string> }) {
  return (
    <>
      {sortFlags(codes).map((c) => (
        <Tag key={c} color={isTamperFlag(c) ? 'red' : isInfoFlag(c) ? 'default' : 'orange'}>
          {names?.[c] ?? flagLabel(c)}
        </Tag>
      ))}
    </>
  )
}
