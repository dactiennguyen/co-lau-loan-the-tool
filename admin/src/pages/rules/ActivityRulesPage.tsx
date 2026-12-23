import type { ReactNode } from 'react'
import { Button, Card, Col, Descriptions, Form, Row, Space, Tag, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain } from '@/components/config/Explain'
import { Hint, IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { LockSelect } from '@/components/config/ItemQtyList'
import { ItemSelect, useAllItems, useItemNames } from '@/components/config/ItemSelect'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { ACTIVITY_ITEM_LIMITS, activityItemErrors, itemButton, itemExchanged, itemHelpLine, newItemRow } from '@/lib/activityItems'
import { itemName } from '@/lib/constants'
import { mutate } from '@/pages/drops/BandsEditor'
import { BRAND } from '@/theme'
import type { ActivityItem, ActivityRules } from '@/types/rules'
import { PinnedFields, RulesShell } from './parts'

/** Giới hạn kiểm của server (`activity/config.rs`). */
const NEED_MAX = 10_000
const STEPS_MAX = 10
const WINS_MAX = 1_000
const POINTS_MAX = 1_000
const SLOTS_MAX = 1_000_000
const PERCENT_MAX = 1_000
const U8_MAX = 255

/** Điểm năng động (khoá `activity`, `[activity]` của world.toml): điểm cần, suất, cách cộng điểm, hạn mức đổi Xu. */
export function ActivityRulesPage() {
  const cfg = useConfigDraft<ActivityRules>('activity')
  const set = (fn: (d: ActivityRules) => void) => mutate(cfg, fn)
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Điểm năng động của Hương Lão: hộp thoại là NpcSay của server, lời và Cách tính điểm ghép từ các số dưới (trừ câu Bảo Điển),
          nên client không cần bản mới. Số mới áp dụng ngay cho lần cộng điểm và lần mở menu sau; điểm đã cộng trong tuần giữ nguyên.
        </>
      }
    >
      {(a) => {
        const badSteps = a.win_steps.some((s, i) => s < 1 || s > WINS_MAX || (i > 0 && s <= a.win_steps[i - 1]))
        const perDay = a.quest_points * a.quest_max + a.win_points * a.win_steps.length + a.boss_points
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              Tuần bắt đầu 00:00 thứ Hai. Mỗi lần nhận thưởng nhiệm vụ ngày +{a.quest_points} (tối đa {a.quest_max} lần/ngày); thắng{' '}
              {a.win_steps.join(' / ') || '—'} trận quái trong ngày +{a.win_points} mỗi mốc; vào trận Bạch Hổ từ cấp {a.boss_level} +{a.boss_points}{' '}
              một lần/ngày. Đủ {a.need} điểm thì đổi Xu khóa lấy Xu một lần mỗi tuần, {fmt(a.slots)} người đầu tiên mỗi tuần. Điểm kiếm được
              không quá {a.need} mỗi tuần; Đổi Xu không trừ điểm. Đổi vật phẩm trừ vào điểm còn (điểm đã kiếm − điểm đã tiêu), điểm đã tiêu
              không kiếm lại được trong tuần; Đổi Xu vẫn xét điểm đã kiếm nên đổi vật phẩm trước không mất Đổi Xu.
            </Explain>
            <Row gutter={[16, 16]}>
              <Col xs={24} xl={12}>
                <Card size="small" title="Cộng điểm">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(180px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Nhiệm vụ ngày: điểm mỗi lần">
                      <IntInput max={POINTS_MAX} width={100} value={a.quest_points} onChange={(v) => set((d) => void (d.quest_points = v))} />
                    </Form.Item>
                    <Form.Item label="Tối đa mỗi ngày (lần)">
                      <IntInput max={U8_MAX} width={100} value={a.quest_max} onChange={(v) => set((d) => void (d.quest_max = v))} />
                    </Form.Item>
                    <Form.Item label="Bạch Hổ: điểm mỗi ngày">
                      <IntInput max={POINTS_MAX} width={100} value={a.boss_points} onChange={(v) => set((d) => void (d.boss_points = v))} />
                    </Form.Item>
                    <Form.Item label="Bạch Hổ: từ cấp">
                      <IntInput max={65535} width={100} value={a.boss_level} onChange={(v) => set((d) => void (d.boss_level = v))} />
                    </Form.Item>
                    <Form.Item label="Trận thắng: điểm mỗi mốc">
                      <IntInput max={POINTS_MAX} width={100} value={a.win_points} onChange={(v) => set((d) => void (d.win_points = v))} />
                    </Form.Item>
                  </Form>
                  <Typography.Text strong>Mốc trận thắng quái trong ngày</Typography.Text>
                  <Space wrap size={[8, 8]} style={{ display: 'flex', marginTop: 6 }}>
                    {a.win_steps.map((s, i) => (
                      <Space key={i} size={2}>
                        <IntInput size="small" aria-label={`Mốc ${i + 1}`} min={1} max={WINS_MAX} width={80} value={s} status={badSteps ? 'error' : undefined} onChange={(v) => set((d) => void (d.win_steps[i] = v))} />
                        <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ mốc" onClick={() => set((d) => void d.win_steps.splice(i, 1))} />
                      </Space>
                    ))}
                    <Button size="small" icon={<PlusOutlined />} disabled={a.win_steps.length >= STEPS_MAX} onClick={() => set((d) => void d.win_steps.push(Math.min(WINS_MAX, (d.win_steps[d.win_steps.length - 1] ?? 0) + 10)))}>
                      Thêm mốc
                    </Button>
                  </Space>
                  {badSteps && <Hint danger>Tăng dần, mỗi mốc 1–{fmt(WINS_MAX)}</Hint>}
                </Card>
              </Col>
              <Col xs={24} xl={12}>
                <Card size="small" title="Đổi Xu">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(180px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Điểm cần để đổi">
                      <IntInput min={1} max={NEED_MAX} width={110} value={a.need} onChange={(v) => set((d) => void (d.need = v))} />
                    </Form.Item>
                    <Form.Item label="Suất mỗi tuần (cả server)">
                      <IntInput min={1} max={SLOTS_MAX} width={130} value={a.slots} onChange={(v) => set((d) => void (d.slots = v))} />
                    </Form.Item>
                    <Form.Item label="Hạn mức mỗi 10 cấp (Xu)" tooltip="Hạn mức = ⌊cấp / 10⌋ × số này">
                      <IntInput min={1} max={XU_MAX / 1000} width={130} value={a.xu_per_10_levels} onChange={(v) => set((d) => void (d.xu_per_10_levels = v))} />
                    </Form.Item>
                    <Form.Item label="Xu khóa cần (% hạn mức)" style={{ marginBottom: 0 }}>
                      <IntInput min={1} max={PERCENT_MAX} width={110} suffix="%" value={a.cost_percent} onChange={(v) => set((d) => void (d.cost_percent = v))} />
                    </Form.Item>
                  </Form>
                </Card>
                <ItemsCard a={a} set={set} />
              </Col>
            </Row>
            <PlayerSees a={a} perDay={perDay} />
            <PinnedFields
              rows={[
                { label: 'NPC có dòng', value: a.npc === 0 ? 'tắt' : `NPC ${a.npc}`, why: 'đổi NPC phải sửa menu NPC cùng lúc' },
                { label: 'Chữ dòng menu', value: a.label, why: 'server so dòng người chơi chọn với chữ này để mở Điểm năng động' },
              ]}
            />
          </Space>
        )
      }}
    </RulesShell>
  )
}

/** Chồng tối đa của món theo bảng vật phẩm (`undefined`: không có món, hay tiền); bảng chưa tải thì 999 để khỏi báo nhầm. */
function useStackOf(): (item: number) => number | undefined {
  const all = useAllItems()
  return (item) => {
    if (item === 0) return undefined
    if (!all.data) return 999
    const d = all.data.find((x) => x.id === item && x.kind !== 'Tiền')
    return d?.stack
  }
}

/** Thẻ "Đổi vật phẩm (trừ điểm)": các dòng `[[activity.items]]`, mỗi dòng một nút trong hộp thoại Hương Lão. */
function ItemsCard({ a, set }: { a: ActivityRules; set: (fn: (d: ActivityRules) => void) => void }) {
  const rows = a.items
  const names = useItemNames(rows.map((r) => r.item))
  const stackOf = useStackOf()
  const errors = activityItemErrors(rows, a.need, stackOf)
  const edit = (i: number, fn: (r: ActivityItem) => void) => set((d) => fn(d.items[i]))
  const err = (i: number, f: keyof (typeof errors)[number]) => errors[i]?.[f]
  return (
    <Card
      size="small"
      title="Đổi vật phẩm (trừ điểm, Xu)"
      extra={
        <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
          {rows.length}/{ACTIVITY_ITEM_LIMITS.rowsMax} dòng
        </Typography.Text>
      }
      style={{ marginTop: 16 }}
    >
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        <Typography.Text type="secondary">
          Mỗi dòng một nút trong hộp thoại Hương Lão, ngay sau Đổi Xu. Đổi là trừ điểm còn của tuần (điểm đã kiếm − điểm đã tiêu); điểm đã
          tiêu không kiếm lại được trong tuần. "Lần/người/tuần" là số lần mỗi nhân vật đổi dòng đó mỗi tuần; "Suất/tuần cả server" là tổng số
          lần mọi người đổi dòng đó mỗi tuần. "Xu" là Xu thường trừ thêm mỗi lần đổi (0: không tốn Xu; thiếu Xu thì không đổi được, Xu
          khóa không thay được). Món khoá thì không bán ở Chợ trời, không gửi thư được. Giá tối đa bằng điểm cần ({a.need}).
        </Typography.Text>
        {rows.length === 0 && <Typography.Text type="secondary">Chưa có dòng nào: hộp thoại chỉ có Đổi Xu, Cách tính điểm, Đóng.</Typography.Text>}
        {rows.map((r, i) => (
          <div key={i} role="group" aria-label={`Dòng ${i + 1}`} style={{ border: `1px solid ${BRAND.border}`, borderRadius: 6, padding: '8px 10px' }}>
            <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'flex-start', columnGap: 12, rowGap: 8 }}>
              <Field label="Vật phẩm" error={r.item === 0 ? 'Chọn món' : err(i, 'item')}>
                <ItemSelect
                  names={names}
                  aria-label="Vật phẩm"
                  value={r.item || null}
                  status={r.item === 0 || err(i, 'item') ? 'error' : undefined}
                  onChange={(v) => edit(i, (x) => void (x.item = v))}
                  style={{ width: 240 }}
                />
              </Field>
              <Field label="Số lượng" error={err(i, 'qty')}>
                <IntInput aria-label="Số lượng" min={1} max={stackOf(r.item) ?? 999} width={90} value={r.qty} status={err(i, 'qty') ? 'error' : undefined} onChange={(v) => edit(i, (x) => void (x.qty = v))} />
              </Field>
              <Field label="Khóa">
                <LockSelect locked={r.locked} onChange={(l) => edit(i, (x) => void (x.locked = l))} />
              </Field>
              <Button type="text" danger icon={<DeleteOutlined />} aria-label="Bỏ món" style={{ marginLeft: 'auto', marginTop: 20 }} onClick={() => set((d) => void d.items.splice(i, 1))} />
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'flex-start', columnGap: 12, rowGap: 8, marginTop: 8 }}>
              <Field label="Điểm" error={err(i, 'points')}>
                <IntInput aria-label="Điểm" min={1} max={a.need} width={90} suffix="điểm" value={r.points} status={err(i, 'points') ? 'error' : undefined} onChange={(v) => edit(i, (x) => void (x.points = v))} />
              </Field>
              <Field label="Xu" error={err(i, 'xu')}>
                <IntInput
                  aria-label="Xu"
                  min={0}
                  max={ACTIVITY_ITEM_LIMITS.xuMax}
                  width={140}
                  suffix="Xu"
                  value={r.xu ?? 0}
                  status={err(i, 'xu') ? 'error' : undefined}
                  onChange={(v) =>
                    edit(i, (x) => {
                      // 0 thì bỏ ô: server không ghi `xu` khi 0, để So với mặc định không báo khác.
                      if (v) x.xu = v
                      else delete x.xu
                    })
                  }
                />
              </Field>
              <Field label="Lần/người/tuần" error={err(i, 'weekly')}>
                <IntInput aria-label="Lần mỗi người mỗi tuần" min={1} max={ACTIVITY_ITEM_LIMITS.weeklyMax} width={90} value={r.weekly} status={err(i, 'weekly') ? 'error' : undefined} onChange={(v) => edit(i, (x) => void (x.weekly = v))} />
              </Field>
              <Field label="Suất/tuần cả server" error={err(i, 'slots')}>
                <IntInput aria-label="Suất mỗi tuần cả server" min={1} max={ACTIVITY_ITEM_LIMITS.slotsMax} width={130} value={r.slots} status={err(i, 'slots') ? 'error' : undefined} onChange={(v) => edit(i, (x) => void (x.slots = v))} />
              </Field>
            </div>
          </div>
        ))}
        <Button icon={<PlusOutlined />} style={{ alignSelf: 'flex-start' }} disabled={rows.length >= ACTIVITY_ITEM_LIMITS.rowsMax} onClick={() => set((d) => void d.items.push(newItemRow(d.need)))}>
          Thêm món
        </Button>
      </Space>
    </Card>
  )
}

/** Ô có nhãn nhỏ phía trên và lỗi phía dưới (một dòng Đổi vật phẩm). */
function Field({ label, error, children }: { label: string; error?: string; children: ReactNode }) {
  return (
    <Space orientation="vertical" size={2}>
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        {label}
      </Typography.Text>
      {children}
      {error && <Hint danger>{error}</Hint>}
    </Space>
  )
}

/** Bảng "Người chơi thấy": lời menu, nút trong hộp thoại, câu Cách tính điểm thêm, câu báo khi đổi vật phẩm được. */
function PlayerSees({ a, perDay }: { a: ActivityRules; perDay: number }) {
  const names = useItemNames(a.items.map((r) => r.item))
  const name = (id: number) => itemName(id, names.get(id)?.name)
  const limit = (lv: number) => Math.floor(lv / 10) * a.xu_per_10_levels
  const buttons = ['Đổi Xu', ...a.items.map((r) => itemButton(r, name(r.item))), 'Cách tính điểm', 'Đóng']
  const first = a.items[0]
  return (
    <Descriptions size="small" bordered column={1} title="Người chơi thấy">
      <Descriptions.Item label="Điểm tối đa mỗi ngày">
        {perDay} điểm (chưa tính Bảo Điển) · đủ {a.need} điểm sau ít nhất {perDay > 0 ? Math.ceil(a.need / perDay) : '∞'} ngày
        {perDay > 0 && Math.ceil(a.need / perDay) > 7 && <Hint danger> (hơn một tuần: không ai đổi được)</Hint>}
      </Descriptions.Item>
      <Descriptions.Item label="Lời mở menu (cấp 79)">
        “Điểm năng động tuần này: 54/{a.need}. Hạn mức đổi (cấp 79): {fmt(limit(79))} Xu, cần{' '}
        {fmt(Math.floor((limit(79) * a.cost_percent) / 100))} Xu khóa. Tuần này còn {fmt(a.slots)}/{fmt(a.slots)} suất.
        {a.items.length > 0 && ' Điểm còn để đổi vật phẩm: 54.'}”
      </Descriptions.Item>
      <Descriptions.Item label="Nút trong hộp thoại">
        <Space wrap size={[4, 4]}>
          {buttons.map((b, i) => (
            <Tag key={i} style={{ marginInlineEnd: 0 }}>
              {b}
            </Tag>
          ))}
        </Space>
      </Descriptions.Item>
      <Descriptions.Item label="Cách tính điểm (câu thêm)">
        {a.items.length === 0 ? (
          <Typography.Text type="secondary">Không có dòng Đổi vật phẩm: giữ đúng chữ của game gốc</Typography.Text>
        ) : (
          <>
            “… Đổi vật phẩm trừ vào điểm tuần này (đổi Xu vẫn tính đủ điểm đã kiếm; điểm đã trừ không kiếm lại được trong tuần):{' '}
            {a.items.map((r) => itemHelpLine(r, name(r.item))).join(', ')}.”
          </>
        )}
      </Descriptions.Item>
      {first && (
        <Descriptions.Item label="Đổi được (dòng đầu, đang có 100 điểm)">
          “{itemExchanged(first, name(first.item), Math.max(0, a.need - first.points))}”
        </Descriptions.Item>
      )}
      <Descriptions.Item label="Hạn mức theo cấp">
        {[31, 50, 79, 105, 150].map((lv) => `cấp ${lv}: ${fmt(limit(lv))} Xu`).join(' · ')}
      </Descriptions.Item>
    </Descriptions>
  )
}
