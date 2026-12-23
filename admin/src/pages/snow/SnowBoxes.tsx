import { Space } from 'antd'
import { recipeBox } from '@/lib/snowEvent'
import { BoxEditor, useBoxes } from '@/pages/open/BoxEditor'
import type { SnowRecipe } from '@/types'

/** Quà trong từng loại hộp của sự kiện (`gifts` của công thức), sửa như một hộp ở màn Mở hộp; phí và cấp không có vì phí trả lúc chế. */
export function SnowBoxes({ list, defaults, set }: { list: SnowRecipe[]; defaults?: SnowRecipe[]; set: (fn: (d: SnowRecipe[]) => void) => void }) {
  const boxes = useBoxes(list.map(recipeBox), defaults?.map(recipeBox), (at, fn) =>
    set((d) => {
      const box = recipeBox(d[at])
      fn(box)
      d[at].gifts = box.gifts
    }),
  )
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      {list.map((_, i) => (
        <BoxEditor key={i} b={boxes} at={i} giftsOnly />
      ))}
    </Space>
  )
}
