import { useMemo, useState } from 'react'
import { Alert, Button, Card, Col, Empty, Input, Popconfirm, Row, Space, Tag, Tooltip, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { ItemIcon } from '@/components/ItemIcon'
import type { ConfigDraft } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { itemName } from '@/lib/constants'
import { ITEM_GROUP_LIMITS, itemShares, keyError, keyFromName } from '@/lib/itemGroups'
import type { ItemGroup } from '@/types'
import { mutate } from './BandsEditor'

/** Phần tối đa của một món trong nhóm (mã lặp lại bấy nhiêu lần). */
const SHARE_MAX = 20

const pct = (v: number) => `${(v * 100).toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%`

/** `items` từ danh sách món và phần: mỗi mã lặp lại đúng số phần, theo thứ tự món. */
const toItems = (rows: { id: number; n: number }[]) => rows.flatMap((r) => Array<number>(r.n).fill(r.id))

/**
 * Nhóm vật phẩm (khoá `item_groups`, `[[item_group]]` của world.toml): danh sách món đặt tên mà nhóm trong rương rơi trỏ tới
 * bằng `item_group` (Nguyên liệu Bậc 1, Linh Châu…). Thêm, sửa, bỏ được; nhóm bảng rơi đang trỏ tới (`uses`, theo bảng rơi
 * đang chạy) không bỏ, không đổi mã được (server cũng chặn). Tab "Nhóm vật phẩm" của Quái & đồ rơi.
 */
export function ItemGroupsEditor({ cfg, uses }: { cfg: ConfigDraft<ItemGroup[]>; uses: Map<string, string[]> }) {
  const list = cfg.draft
  const ids = useMemo(() => (list ?? []).flatMap((g) => g.items), [list])
  const names = useItemNames(ids)
  const [addKey, setAddKey] = useState(0)
  const set = (fn: (d: ItemGroup[]) => void) => mutate(cfg, fn)
  if (cfg.query.error) return <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />
  if (list == null) return null
  const running = new Set((cfg.info?.value ?? []).map((g) => g.key))
  const nameOf = (id: number) => itemName(id, names.get(id)?.name)
  const add = () => {
    const taken = list.map((g) => g.key)
    let key = 'nhom_moi'
    for (let i = 2; taken.includes(key); i++) key = `nhom_moi_${i}`
    set((d) => void d.push({ key, name: 'Nhóm mới', items: [] }))
  }
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Nhóm vật phẩm là danh sách món đặt tên. Nhóm trong rương rơi (tab Bảng rơi theo cấp, Luyện Ngục) chọn "Nhóm vật phẩm…" thì server bốc một món trong danh sách này: sửa ở đây là mọi rương trỏ
        tới đổi theo ngay khi lưu. Lưu xong ô chọn nhóm ở các tab kia cập nhật theo.
      </Typography.Paragraph>
      <Explain title="Cách tính">
        Rương ra nhóm này thì bốc đều một phần trong danh sách: món có 2 phần ra gấp đôi món 1 phần. Số lượng, phần không khóa đặt ở nhóm trong rương. Nhóm bảng rơi đang trỏ tới không bỏ, không đổi mã
        được (đổi bảng rơi sang nhóm khác và lưu trước); mã chỉ gồm chữ thường không dấu, số, dấu _.
      </Explain>
      <Row gutter={[16, 16]}>
        {list.map((g, gi) => {
          const used = uses.get(g.key) ?? []
          // Mã của nhóm đang chạy mà bảng rơi trỏ tới: khoá ô mã (đổi mã là bỏ mã cũ).
          const lockKey = used.length > 0 && running.has(g.key)
          const err = keyError(
            g.key,
            list.filter((_, j) => j !== gi).map((x) => x.key),
          )
          const shares = itemShares(g.items)
          const edit = (fn: (x: ItemGroup) => void) => set((d) => fn(d[gi]))
          const setRows = (rows: { id: number; n: number }[]) => edit((x) => void (x.items = toItems(rows)))
          return (
            <Col key={gi} xs={24} lg={12} xxl={8}>
              <Card
                size="small"
                title={
                  <Space size={8} wrap>
                    <span>{g.name || 'Nhóm chưa có tên'}</span>
                    {used.length > 0 ? (
                      <Tooltip title={used.join(' · ')}>
                        <Tag color="blue" style={{ marginInlineEnd: 0 }}>
                          {used.length} chỗ dùng
                        </Tag>
                      </Tooltip>
                    ) : (
                      <Tag style={{ marginInlineEnd: 0 }}>chưa bảng nào dùng</Tag>
                    )}
                  </Space>
                }
                extra={
                  used.length > 0 ? (
                    <Tooltip title="Bảng rơi đang trỏ tới nhóm này: đổi bảng rơi sang nhóm khác và lưu trước">
                      <Button size="small" type="text" icon={<DeleteOutlined />} disabled aria-label="Bỏ nhóm" />
                    </Tooltip>
                  ) : (
                    <Popconfirm title={`Bỏ nhóm ${g.name || g.key}?`} onConfirm={() => set((d) => void d.splice(gi, 1))}>
                      <Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label="Bỏ nhóm" />
                    </Popconfirm>
                  )
                }
              >
                <Space orientation="vertical" size={10} style={{ width: '100%' }}>
                  <Space wrap size={8} align="start">
                    <div>
                      <div style={{ fontSize: 12, opacity: 0.7 }}>Tên</div>
                      <Input
                        value={g.name}
                        maxLength={ITEM_GROUP_LIMITS.nameMax}
                        status={g.name.trim() ? undefined : 'error'}
                        onChange={(ev) => {
                          const name = ev.target.value
                          // Nhóm mới chưa lưu, mã còn là mã tự đặt: gợi ý mã theo tên.
                          edit((x) => {
                            if (!running.has(x.key) && (x.key.startsWith('nhom_moi') || x.key === keyFromName(x.name))) x.key = keyFromName(name) || x.key
                            x.name = name
                          })
                        }}
                        style={{ width: 200 }}
                      />
                    </div>
                    <div>
                      <div style={{ fontSize: 12, opacity: 0.7 }}>Mã (item_group)</div>
                      <Tooltip title={lockKey ? 'Bảng rơi đang trỏ tới mã này' : undefined}>
                        <Input
                          value={g.key}
                          disabled={lockKey}
                          maxLength={ITEM_GROUP_LIMITS.keyMax}
                          status={err ? 'error' : undefined}
                          onChange={(ev) => edit((x) => void (x.key = ev.target.value.trim()))}
                          style={{ width: 180, fontFamily: 'monospace' }}
                        />
                      </Tooltip>
                      {err && (
                        <div style={{ fontSize: 12 }}>
                          <Typography.Text type="danger">{err}</Typography.Text>
                        </div>
                      )}
                    </div>
                  </Space>
                  {shares.length === 0 ? (
                    <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Nhóm chưa có món (server từ chối nhóm rỗng)" />
                  ) : (
                    <Space orientation="vertical" size={4} style={{ width: '100%' }}>
                      {shares.map((r, ri) => (
                        <Space key={r.id} size={8} style={{ width: '100%', justifyContent: 'space-between' }}>
                          <Space size={6}>
                            <ItemIcon id={r.id} name={names.get(r.id)?.name} />
                            <span>{nameOf(r.id)}</span>
                            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                              #{r.id}
                            </Typography.Text>
                          </Space>
                          <Space size={6}>
                            <Tooltip title="Phần của món trong nhóm (mã lặp lại bấy nhiêu lần)">
                              <IntInput
                                min={1}
                                max={SHARE_MAX}
                                width={70}
                                suffix="phần"
                                value={r.n}
                                onChange={(v) => setRows(shares.map((x, j) => ({ id: x.id, n: j === ri ? Math.max(1, v) : x.n })))}
                              />
                            </Tooltip>
                            <Tag style={{ marginInlineEnd: 0, minWidth: 54, textAlign: 'right' }}>{pct(r.share)}</Tag>
                            <Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label={`Bỏ ${nameOf(r.id)}`} onClick={() => setRows(shares.filter((_, j) => j !== ri))} />
                          </Space>
                        </Space>
                      ))}
                    </Space>
                  )}
                  <ItemSelect
                    key={`${gi}-${addKey}`}
                    money
                    names={names}
                    value={null}
                    placeholder="Thêm món…"
                    aria-label="Thêm món vào nhóm"
                    disabled={g.items.length >= ITEM_GROUP_LIMITS.itemsMax}
                    onChange={(id) => {
                      if (!shares.some((x) => x.id === id)) setRows([...shares, { id, n: 1 }])
                      setAddKey((k) => k + 1)
                    }}
                    style={{ width: '100%' }}
                  />
                </Space>
              </Card>
            </Col>
          )
        })}
      </Row>
      <Button icon={<PlusOutlined />} onClick={add} disabled={list.length >= ITEM_GROUP_LIMITS.groupsMax}>
        Thêm nhóm
      </Button>
    </Space>
  )
}
