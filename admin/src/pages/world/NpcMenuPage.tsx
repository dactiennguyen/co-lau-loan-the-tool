import { useState } from 'react'
import { Alert, Button, Empty, Flex, Grid, Select, Space, Switch, Tag, Typography } from 'antd'
import { Explain } from '@/components/config/Explain'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { isOff, isShown, menuRows, npcsWithMenu, plainLabel, setOff, staleOff, type NpcMenuRules } from '@/lib/npcMenu'
import { mutate } from '@/pages/drops/BandsEditor'
import { RulesShell } from '@/pages/rules/parts'
import type { NpcDef, NpcMenuRow } from '@/types'

/** Tắt, bật từng nút của hộp thoại NPC (khoá `npc_menu`). Cây nút đọc từ khoá `npcs`, ở đây không sửa. */
export function NpcMenuPage() {
  const cfg = useConfigDraft<NpcMenuRules>('npc_menu')
  const npcs = useConfigDraft<NpcDef[]>('npcs')
  const [picked, setPicked] = useState<number>()
  const narrow = !Grid.useBreakpoint().md
  const list = npcsWithMenu(npcs.info?.value)
  const npc = list.find((n) => n.id === picked) ?? list[0]

  return (
    <RulesShell cfg={cfg} intro="Mỗi nút trong hộp thoại NPC có một công tắc. Áp dụng xong là có hiệu lực ngay, người chơi không phải cập nhật app; ai đang mở hộp thoại thì lần nói chuyện sau mới thấy.">
      {(rules) => {
        const offOf = (id: number) => rules.off.filter((o) => o.npc === id).length
        const stale = staleOff(rules, npcs.info?.value)
        const toggle = (label: string, on: boolean) => npc && mutate(cfg, (d) => void (d.off = setOff(d, npc.id, label, !on)))
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Tắt một nút thì sao">
              Người chơi không thấy nút đó nữa. Tắt một nhóm là tắt cả các nút bên trong; nhóm không còn nút nào thì tự ẩn. Việc của Pháp sư
              (nâng cấp, chế tạo, bảo thạch, linh thú...) và Đổi Kim bị server từ chối thật khi tắt. Cửa hàng, Chợ trời, Kho đồ chỉ ẩn nút:
              muốn dừng hẳn thì sửa ở trang của tính năng đó.
            </Explain>
            {npcs.query.error && <Alert type="error" showIcon title={errorMessage(npcs.query.error, 'Không đọc được danh sách NPC')} />}
            {stale.length > 0 && (
              <Alert
                type="warning"
                showIcon
                title={`${stale.length} dòng tắt không khớp nút nào: ${stale.map((o) => `${o.label} (NPC ${o.npc})`).join(', ')}`}
                action={
                  <Button size="small" onClick={() => mutate(cfg, (d) => void (d.off = d.off.filter((o) => !stale.some((s) => s.npc === o.npc && s.label === o.label))))}>
                    Dọn
                  </Button>
                }
              />
            )}
            {!npc && !npcs.query.isLoading && !npcs.query.error && <Empty description="Không NPC nào có menu" />}
            {npc && (
              <Flex gap={20} vertical={narrow} align={narrow ? 'stretch' : 'flex-start'}>
                {narrow ? (
                  <Select
                    aria-label="Chọn NPC"
                    value={npc.id}
                    onChange={setPicked}
                    options={list.map((n) => ({ value: n.id, label: offOf(n.id) ? `${n.name} (tắt ${offOf(n.id)})` : n.name }))}
                  />
                ) : (
                  <Flex vertical gap={4} style={{ width: 240, flex: 'none' }}>
                    {list.map((n) => (
                      <Button key={n.id} type={n.id === npc.id ? 'primary' : 'text'} onClick={() => setPicked(n.id)} style={{ justifyContent: 'space-between' }}>
                        <span>{n.name}</span>
                        {offOf(n.id) > 0 && <Tag style={{ margin: 0 }}>tắt {offOf(n.id)}</Tag>}
                      </Button>
                    ))}
                  </Flex>
                )}
                <Flex vertical style={{ flex: 1, minWidth: 0 }}>
                  {menuRows(npc.menu).map((row) => (
                    <MenuNode key={row.label} rules={rules} npc={npc.id} row={row} depth={0} parentOff={false} onToggle={toggle} />
                  ))}
                </Flex>
              </Flex>
            )}
          </Space>
        )
      }}
    </RulesShell>
  )
}

/** Một nút và các nút con của nó, thụt vào theo tầng. */
function MenuNode({
  rules,
  npc,
  row,
  depth,
  parentOff,
  onToggle,
}: {
  rules: NpcMenuRules
  npc: number
  row: NpcMenuRow
  depth: number
  parentOff: boolean
  onToggle: (label: string, on: boolean) => void
}) {
  const label = plainLabel(row.label)
  const off = isOff(rules, npc, row.label)
  const rows = menuRows(row.menu)
  const emptied = !off && !parentOff && rows.length > 0 && !isShown(rules, npc, row)
  return (
    <>
      <Flex align="center" justify="space-between" gap={12} style={{ padding: '7px 0', paddingInlineStart: depth * 26, borderBottom: '1px solid rgba(128, 128, 128, 0.18)' }}>
        <Space size={8} wrap>
          <Typography.Text strong={rows.length > 0} type={off || parentOff ? 'secondary' : undefined}>
            {label}
          </Typography.Text>
          {rows.length > 0 && <Typography.Text type="secondary">nhóm {rows.length} nút</Typography.Text>}
          {emptied && <Tag color="warning">ẩn vì mọi nút con đang tắt</Tag>}
        </Space>
        <Switch aria-label={label} checked={!off} disabled={parentOff} checkedChildren="Bật" unCheckedChildren="Tắt" onChange={(on) => onToggle(row.label, on)} />
      </Flex>
      {rows.map((r) => (
        <MenuNode key={r.label} rules={rules} npc={npc} row={r} depth={depth + 1} parentOff={off || parentOff} onToggle={onToggle} />
      ))}
    </>
  )
}
