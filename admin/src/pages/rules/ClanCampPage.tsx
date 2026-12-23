import { Card, Descriptions, Form, Input, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { Explain } from '@/components/config/Explain'
import { useItemNames } from '@/components/config/ItemSelect'
import { Hint, IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft, type ConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { keyed, type Keyed } from '@/lib/keyed'
import type { CampRules, SupplyDef, TacticDef, TacticEffect } from '@/types/rules'
import { PinnedFields, RulesShell } from './parts'

/** Giới hạn kiểm của server (`clan/camp.rs`, `clan::MAX_LEVEL`). */
const TEXT_MAX = 200
const BONUS_PERCENT_MAX = 1_000
const BONUS_TURNS_MAX = 10
const CLAN_LEVEL_MAX = 10
const U8_MAX = 255

const EFFECT: Record<TacticEffect, string> = {
  none: 'chưa có tác dụng (chỉ lưu cấp)',
  mob_exp: '+% EXP trận thắng quái',
  map_xu_khoa: '+% Xu khóa nhặt trên bản đồ',
  raid_power: '+% sát thương, sinh lực ở Tiễu phỉ, Phỉ tướng',
  raid_turns: '+ lượt Tiễu phỉ mỗi tuần',
  raid_merit: '+% quân công, Xu khóa cuối Tiễu phỉ',
  warlord_merit: '+% quân công khi hạ Phỉ tướng (+ lượt Phỉ tướng ở cột lượt)',
  renown: 'cờ viền vàng trên thẻ sứ quân, Chủ soái có danh hiệu Danh tướng (số > 0 là có)',
}

function TacticLevels({ t, onChange }: { t: TacticDef; onChange: (fn: (x: TacticDef) => void) => void }) {
  const turns = t.effect === 'raid_turns'
  const bonusMax = turns ? BONUS_TURNS_MAX : BONUS_PERCENT_MAX
  return (
    <Space orientation="vertical" size={4}>
      {t.costs.map((c, k) => (
        <Space key={k} size={6} wrap>
          <Tag style={{ marginInlineEnd: 0, minWidth: 52, textAlign: 'center' }}>Cấp {k + 1}</Tag>
          <IntInput size="small" aria-label={`Quân lương lên cấp ${k + 1}`} min={1} max={XU_MAX} width={130} prefix="lương" value={c} onChange={(v) => onChange((x) => void (x.costs[k] = v))} />
          {t.effect !== 'none' && (
            <IntInput
              size="small"
              aria-label={`Tác dụng cấp ${k + 1}`}
              max={bonusMax}
              width={96}
              prefix="+"
              suffix={turns ? 'lượt' : '%'}
              value={t.bonus[k] ?? 0}
              onChange={(v) => onChange((x) => void (x.bonus[k] = v))}
            />
          )}
          {t.warlord_turns && t.warlord_turns.length > 0 && (
            <IntInput
              size="small"
              aria-label={`Lượt Phỉ tướng thêm cấp ${k + 1}`}
              max={BONUS_TURNS_MAX}
              width={150}
              prefix="Phỉ tướng +"
              suffix="lượt"
              value={t.warlord_turns[k] ?? 0}
              onChange={(v) => onChange((x) => void (x.warlord_turns![k] = v))}
            />
          )}
          <Input
            size="small"
            aria-label={`Chữ hiệu ứng cấp ${k + 1}`}
            maxLength={TEXT_MAX}
            style={{ width: 260 }}
            value={t.effects[k]}
            onChange={(e) => onChange((x) => void (x.effects[k] = e.target.value))}
          />
        </Space>
      ))}
    </Space>
  )
}

function TacticsTable({ cfg, rows }: { cfg: ConfigDraft<CampRules>; rows: TacticDef[] }) {
  const set = (i: number, fn: (x: TacticDef) => void) => mutate(cfg, (d) => fn(d.tactic[i]))
  const columns: TableColumnsType<Keyed<TacticDef>> = [
    {
      title: 'Binh pháp',
      key: 'name',
      width: 220,
      render: (_, t) => (
        <Space orientation="vertical" size={2}>
          <Typography.Text strong>{t.name}</Typography.Text>
          <Hint>{EFFECT[t.effect]}</Hint>
        </Space>
      ),
    },
    {
      title: 'Cấp sứ quân cần',
      key: 'lv',
      width: 110,
      render: (_, t, i) => <IntInput size="small" aria-label="Cấp sứ quân cần" min={1} max={CLAN_LEVEL_MAX} width={70} value={t.clan_level} onChange={(v) => set(i, (x) => void (x.clan_level = v))} />,
    },
    {
      title: 'Mô tả',
      key: 'desc',
      render: (_, t, i) => (
        <Input.TextArea size="small" aria-label="Mô tả" maxLength={TEXT_MAX} autoSize={{ minRows: 2, maxRows: 4 }} style={{ width: 240 }} value={t.desc} onChange={(e) => set(i, (x) => void (x.desc = e.target.value))} />
      ),
    },
    {
      title: 'Từng cấp: quân lương để lên cấp, tác dụng, chữ hiệu ứng',
      key: 'levels',
      render: (_, t, i) => <TacticLevels t={t} onChange={(fn) => set(i, fn)} />,
    },
  ]
  return <Table<Keyed<TacticDef>> rowKey="_key" size="small" pagination={false} dataSource={keyed(rows)} columns={columns} scroll={{ x: 'max-content' }} />
}

function SuppliesTable({ cfg, rows }: { cfg: ConfigDraft<CampRules>; rows: SupplyDef[] }) {
  const names = useItemNames(rows.map((s) => s.item))
  const set = (i: number, fn: (x: SupplyDef) => void) => mutate(cfg, (d) => fn(d.supply[i]))
  const columns: TableColumnsType<Keyed<SupplyDef>> = [
    { title: 'Mục', key: 'row', width: 60, render: (_, s) => <span className="num">{s.row}</span> },
    { title: 'Vật phẩm (khoá giao dịch)', key: 'item', render: (_, s) => names.get(s.item)?.name ?? `#${s.item}` },
    {
      title: 'Giá (quân công)',
      key: 'price',
      render: (_, s, i) => <IntInput size="small" aria-label="Giá" min={1} max={4_294_967_295} width={110} value={s.price} onChange={(v) => set(i, (x) => void (x.price = v))} />,
    },
    {
      title: 'Mỗi người mỗi tuần',
      key: 'week',
      render: (_, s, i) => <IntInput size="small" aria-label="Mỗi tuần" min={1} max={U8_MAX} width={80} value={s.week} onChange={(v) => set(i, (x) => void (x.week = v))} />,
    },
    {
      title: 'Cấp sứ quân cần',
      key: 'lv',
      render: (_, s, i) => <IntInput size="small" aria-label="Cấp sứ quân cần" min={1} max={CLAN_LEVEL_MAX} width={70} value={s.clan_level} onChange={(v) => set(i, (x) => void (x.clan_level = v))} />,
    },
  ]
  return <Table<Keyed<SupplyDef>> rowKey="_key" size="small" pagination={false} dataSource={keyed(rows)} columns={columns} scroll={{ x: 'max-content' }} />
}

/** Doanh Trại sứ quân (khoá `clan_camp`, `[clan_camp]` của world.toml): Binh pháp, Quân nhu, ngày ở tối thiểu. */
export function ClanCampPage() {
  const cfg = useConfigDraft<CampRules>('clan_camp')
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Hậu cần của Doanh Trại: bảng Binh pháp và Quân nhu đi trong gói của server (tên, mô tả, giá, chữ hiệu ứng) nên client không
          cần bản mới. Tác dụng Binh pháp tính lúc dùng (trận, nhặt, Tiễu phỉ) nên đổi % là theo ngay; cấp Binh pháp sứ quân đã nghiên
          cứu giữ nguyên. Mã, tên, loại tác dụng, <b>số cấp</b> của Binh pháp và mục, món của Quân nhu chỉ sửa trong world.toml (sứ quân
          đã lưu cấp và lượt mua theo mã).
        </>
      }
    >
      {(c) => (
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Explain title="Cách tính">
            Sứ quân tiêu quân lương để nâng từng Binh pháp (đủ cấp sứ quân); tác dụng của cấp đang có áp cho mọi thành viên. Thành viên ở
            sứ quân từ {c.stay_days} ngày mua Quân nhu bằng quân công của mình, mỗi mục giới hạn mỗi tuần; món mua về khoá giao dịch.
          </Explain>
          <Form layout="vertical">
            <Form.Item label="Ngày ở sứ quân tối thiểu để mua Quân nhu" extra="0–255 (gửi cho client bằng một byte)" style={{ marginBottom: 0 }}>
              <IntInput max={U8_MAX} width={100} suffix="ngày" value={c.stay_days} onChange={(v) => mutate(cfg, (d) => void (d.stay_days = v))} />
            </Form.Item>
          </Form>
          <Card size="small" title={`${c.tactics_label} (${c.tactic.length})`}>
            <TacticsTable cfg={cfg} rows={c.tactic} />
          </Card>
          <Card size="small" title={`${c.supplies_label} (${c.supply.length})`}>
            <SuppliesTable cfg={cfg} rows={c.supply} />
          </Card>
          <Descriptions size="small" bordered column={1} title="Người chơi thấy">
            {c.tactic
              .filter((t) => t.effect !== 'none')
              .map((t) => (
                <Descriptions.Item key={t.id} label={t.name}>
                  {t.effects.join(' → ')} · tổng quân lương {fmt(t.costs.reduce((a, b) => a + b, 0))}
                </Descriptions.Item>
              ))}
          </Descriptions>
          <PinnedFields
            rows={[
              { label: 'Bản đồ Doanh Trại', value: c.map === 0 ? 'tắt' : `M${c.map} (${c.enter_x}, ${c.enter_y})`, why: 'bản đồ, chỗ đứng theo dữ liệu bản đồ của client' },
              { label: 'Vào', value: `NPC ${c.enter_npc}: “${c.enter_label}”`, why: 'server so dòng người chơi chọn với chữ này' },
              { label: 'Ra', value: `NPC ${c.leave_npc}: “${c.leave_label}” → M${c.leave_map} (${c.leave_x}, ${c.leave_y})`, why: 'server so dòng người chơi chọn với chữ này' },
              { label: 'Hậu cần', value: `NPC ${c.logistics_npc}: “${c.tactics_label}”, “${c.supplies_label}”`, why: 'chữ dòng menu server định tuyến' },
              { label: 'Bản đồ không đổi khu', value: c.fixed_maps.map((m) => `M${m}`).join(', ') || 'không', why: 'theo danh sách bản đồ của client' },
            ]}
          />
        </Space>
      )}
    </RulesShell>
  )
}
