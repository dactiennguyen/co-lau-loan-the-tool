import { useMemo, type ReactNode } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Alert, Badge, Card, Form, Input, Select, Space, Switch, Tabs, Tag, Typography } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { EventRange, MilestoneTable, type MilestoneFields } from '@/components/config/MilestoneTable'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { itemName } from '@/lib/constants'
import { formatTime } from '@/lib/format'
import { SNOW_BOX_KIND, SNOW_BUILD_KIND, eventError } from '@/lib/luckyMilestones'
import {
  PHASE_LABEL,
  SNOW_LIMITS,
  SNOW_TABS,
  boxTables,
  boxTrack,
  closeAt,
  isSnowTab,
  setBoxTrack,
  snowPhase,
  tabProblems,
  tokensPerDay,
  type SnowPhase,
  type SnowTab,
} from '@/lib/snowEvent'
import { mutate } from '@/pages/drops/BandsEditor'
import { unitValue } from '@/pages/open/openMath'
import { usePrices } from '@/pages/open/usePrices'
import type { SnowRules } from '@/types'
import { SnowBoxes } from './SnowBoxes'
import { SnowDrops } from './SnowDrops'
import { SnowNpc } from './SnowNpc'
import { CURRENCY_OPTIONS } from '@/pages/open/openMath'
import { SnowRecipes } from './SnowRecipes'
import { SnowStatsCard } from './SnowStatsCard'

const PHASE_COLOR: Record<SnowPhase, string> = { off: 'default', upcoming: 'blue', running: 'green', cleanup: 'gold', ended: 'orange' }

function Part({ title, children }: { title: string; children: ReactNode }) {
  return (
    <Card title={title}>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        {children}
      </Space>
    </Card>
  )
}

/** Bảng mốc đắp đọc, ghi như `MilestoneFields` (giờ chung của cả sự kiện). */
function buildTrack(r: SnowRules): MilestoneFields {
  return { event_start: r.event_start, event_end: r.event_end, milestone_seq: r.build_seq, milestones: r.build_milestones }
}

function setBuildTrack(d: SnowRules, fn: (f: MilestoneFields) => void) {
  const f = buildTrack(d)
  fn(f)
  d.build_milestones = f.milestones
  d.build_seq = f.milestone_seq ?? 0
}

/** Bảng mốc của một hộp (`item` 0: mọi hộp) đọc như `MilestoneFields`. */
function boxFields(r: SnowRules, item: number): MilestoneFields {
  return { event_start: r.event_start, event_end: r.event_end, ...boxTrack(r, item) }
}

/** Cho `MilestoneTable` sửa bảng của một hộp (chỉ mốc và `seq`; giờ sửa ở ô Thời gian). */
function editBox(d: SnowRules, f: Pick<MilestoneFields, 'milestones' | 'milestone_seq'>, fn: (f: MilestoneFields) => void) {
  const full: MilestoneFields = { event_start: d.event_start, event_end: d.event_end, ...f }
  fn(full)
  f.milestones = full.milestones
  f.milestone_seq = full.milestone_seq
}

/**
 * Sự kiện Noel (khoá `snow_event`): mọi thứ của sự kiện trên một trang, chia tab (`?tab=`). Một nháp, một nút Áp dụng cho mọi
 * tab; công tắc và trạng thái luôn hiện ở trên, tab có lỗi hiện số lỗi.
 */
export function SnowEventPage() {
  const cfg = useConfigDraft<SnowRules>('snow_event')
  useLeaveGuard(cfg.dirty)
  const [sp, setSp] = useSearchParams()
  const tab: SnowTab = isSnowTab(sp.get('tab')) ? (sp.get('tab') as SnowTab) : 'general'
  const r = cfg.draft
  const set = (fn: (d: SnowRules) => void) => mutate(cfg, fn)
  const ids = useMemo(
    () =>
      r
        ? [
            r.snow_item,
            r.token.item,
            ...r.map_drops.items.map((x) => x.item),
            ...r.ln_drops.items.map((x) => x.item),
            ...r.recipes.flatMap((x) => [x.item, ...x.materials.map((m) => m.item)]),
            ...[...r.box_milestones, ...r.build_milestones].flatMap((m) => m.items.map((it) => it.item)),
          ]
        : [],
    [r],
  )
  const names = useItemNames(ids)
  const { prices } = usePrices()
  const price = (id: number) => unitValue(id, names, prices)

  if (!r)
    return (
      <Card loading={!cfg.query.error}>
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
      </Card>
    )

  const evError = eventError(r.event_start, r.event_end)
  const phase = snowPhase(r, Date.now())
  const tokens = tokensPerDay(r.token)
  const t = r.token
  const problems = tabProblems(r, (id) => itemName(id, names.get(id)?.name))
  const broken = SNOW_TABS.filter((x) => problems[x.key].length > 0)

  const panes: Record<SnowTab, ReactNode> = {
    general: (
      <Part title="Tên và thời gian">
        <Space size={[16, 8]} wrap>
          <Space size={8}>
            <span>Tên sự kiện</span>
            <Input
              value={r.name}
              maxLength={SNOW_LIMITS.labelMax}
              status={r.name.trim() ? undefined : 'error'}
              onChange={(e) => set((d) => void (d.name = e.target.value))}
              style={{ width: 260 }}
              aria-label="Tên sự kiện"
            />
          </Space>
          <Space size={8}>
            <span>Thu dọn thêm</span>
            <IntInput value={r.cleanup_days} max={SNOW_LIMITS.cleanupMax} suffix="ngày" width={120} onChange={(v) => set((d) => void (d.cleanup_days = v))} />
          </Space>
        </Space>
        <EventRange r={buildTrack(r)} set={(fn) => set((d) => {
          const f = buildTrack(d)
          fn(f)
          d.event_start = f.event_start
          d.event_end = f.event_end
        })} />
        <Hint>
          Hết giờ thì ngừng rơi đồ, ngừng phát và bán Hoa Tuyết; NPC ở lại thêm số ngày thu dọn để người chơi dùng nốt đồ
          {r.event_end > 0 && !evError ? ` (tới ${formatTime(closeAt(r))})` : ''}, rồi quà mốc chưa nhận gửi vào Hòm thư. Sửa giờ, mốc hay quà
          khi đợt chưa hết vẫn là đợt đó, người chơi giữ tiến độ. Xoá giờ là kết thúc ngay.
        </Hint>
        {evError && <Alert type="error" showIcon title={evError} />}
      </Part>
    ),
    npc: (
      <Part title="NPC và lời thoại">
        <SnowNpc r={r} set={set} />
      </Part>
    ),
    drops: (
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        <Part title="Bản đồ thường">
          <SnowDrops title="Bản đồ thường" rule={r.map_drops} names={names} set={(fn) => set((d) => fn(d.map_drops))} />
        </Part>
        <Part title="Luyện Ngục">
          <SnowDrops title="Luyện Ngục" rule={r.ln_drops} names={names} set={(fn) => set((d) => fn(d.ln_drops))} />
        </Part>
      </Space>
    ),
    token: (
      <Part title="Hoa Tuyết">
        <Form layout="vertical">
          <Space wrap align="start" size={[16, 0]}>
            <Form.Item label="Món">
              <ItemSelect names={names} value={t.item} onChange={(v) => set((d) => void (d.token.item = v))} style={{ width: 240 }} />
            </Form.Item>
            <Form.Item label="Phát mỗi ngày ở NPC">
              <IntInput value={t.free} max={SNOW_LIMITS.qtyMax} suffix="bông" width={130} onChange={(v) => set((d) => void (d.token.free = v))} />
            </Form.Item>
            <Form.Item label="Mỗi nhiệm vụ ngày">
              <IntInput value={t.per_quest} max={SNOW_LIMITS.qtyMax} suffix="bông" width={130} onChange={(v) => set((d) => void (d.token.per_quest = v))} />
            </Form.Item>
            <Form.Item label="Số nhiệm vụ được thưởng">
              <IntInput value={t.quests_per_day} max={SNOW_LIMITS.qtyMax} suffix="mỗi ngày" width={150} onChange={(v) => set((d) => void (d.token.quests_per_day = v))} />
            </Form.Item>
            <Form.Item label="Giá mua thêm một bông">
              <Space.Compact>
                <IntInput value={t.price} max={SNOW_LIMITS.moneyMax} width={120} status={t.buy_per_day > 0 && t.price === 0 ? 'error' : undefined} onChange={(v) => set((d) => void (d.token.price = v))} />
                <Select value={t.currency} options={CURRENCY_OPTIONS} onChange={(v) => set((d) => void (d.token.currency = v))} style={{ width: 110 }} aria-label="Loại tiền mua Hoa Tuyết" />
              </Space.Compact>
            </Form.Item>
            <Form.Item label="Mua nhiều nhất mỗi ngày">
              <IntInput value={t.buy_per_day} max={SNOW_LIMITS.dailyMax} suffix="bông" width={140} onChange={(v) => set((d) => void (d.token.buy_per_day = v))} />
            </Form.Item>
          </Space>
        </Form>
        <Hint>
          Mỗi người có {fmt(tokens.free)} bông miễn phí mỗi ngày{tokens.bought > 0 ? `, mua thêm được ${fmt(tokens.bought)} bông` : ', không mua thêm được'}. Hoa Tuyết
          nhận về luôn khoá.
        </Hint>
      </Part>
    ),
    recipes: (
      <Part title="Công thức hộp quà">
        {r.recipes.length === 0 && <Alert type="warning" showIcon title="Chưa có loại hộp nào: sự kiện không mở được" />}
        <SnowRecipes list={r.recipes} milestones={r.box_milestones} names={names} set={(fn) => set((d) => fn(d.recipes))} />
        <Space size={8} wrap>
          <span>Khối Tuyết ra thêm khi mở hộp</span>
          <ItemSelect names={names} value={r.snow_item} onChange={(v) => set((d) => void (d.snow_item = v))} style={{ width: 240 }} />
        </Space>
      </Part>
    ),
    gifts: (
      <Part title="Quà trong hộp">
        <SnowBoxes list={r.recipes} defaults={cfg.info?.default.recipes} set={(fn) => set((d) => fn(d.recipes))} />
      </Part>
    ),
    milestones: (
      <Space orientation="vertical" size={16} style={{ width: '100%' }}>
        {boxTables(r).map((item) => {
          const known = item === 0 || r.recipes.some((x) => x.item === item)
          return (
            <Part key={`box-${item}`} title={item === 0 ? 'Mốc mở hộp (mọi hộp)' : `Mốc sử dụng ${names.get(item)?.name ?? `hộp ${item}`}`}>
              {item === 0 && <Hint>Các mốc này đếm mọi loại hộp cộng lại. Mốc mới nên thêm vào bảng của từng hộp.</Hint>}
              {!known && <Alert type="error" showIcon title={`Hộp ${item} không còn trong công thức: bỏ các mốc này hoặc thêm lại công thức`} />}
              <MilestoneTable
                r={boxFields(r, item)}
                set={(fn) => set((d) => setBoxTrack(d, item, (f) => editBox(d, f, fn)))}
                kind={SNOW_BOX_KIND}
                names={names}
                value={price}
                itemsTitle="Quà (bấm Nhận trong game)"
                emptyText="Chưa có mốc cho hộp này"
              />
            </Part>
          )
        })}

        <Part title="Quà mốc đắp Người Tuyết">
          <Hint>Người Tuyết trong game lớn dần theo các mốc này. Đắp tới mốc cuối là xong.</Hint>
          <MilestoneTable
            r={buildTrack(r)}
            set={(fn) => set((d) => setBuildTrack(d, fn))}
            kind={SNOW_BUILD_KIND}
            names={names}
            value={price}
            itemsTitle="Quà (bấm Nhận trong game)"
            emptyText="Chưa có mốc: không đắp được Người Tuyết"
          />
        </Part>
      </Space>
    ),
    stats: <SnowStatsCard names={names} />,
  }

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
            Người chơi đánh quái nhặt nguyên liệu, tới NPC của sự kiện chế hộp quà rồi mở trong Hành trang. Dùng đủ số hộp (mỗi loại hộp một bảng mốc riêng) hay đắp đủ số Khối Tuyết
            thì nhận quà mốc. Mọi số, chữ, món ở đây sửa xong bấm Áp dụng là người đang chơi thấy ngay.
          </Typography.Paragraph>
          <ConfigBar cfg={cfg} />
          <Space size={12} align="center" wrap>
            <Switch
              checked={r.enabled}
              checkedChildren="Bật"
              unCheckedChildren="Tắt"
              onChange={(v) => set((d) => void (d.enabled = v))}
              aria-label="Bật sự kiện"
            />
            <Typography.Title level={5} style={{ margin: 0 }}>
              Sự kiện trong game
            </Typography.Title>
            <Tag color={PHASE_COLOR[phase]}>{PHASE_LABEL[phase]}</Tag>
          </Space>
          <Hint>
            Người chơi chỉ thấy NPC khi công tắc bật <b>và</b> đang trong giờ. Tắt giữa chừng thì NPC ẩn ngay, người chơi giữ số đã làm, bật lại là chơi
            tiếp; giờ kết thúc vẫn tính như cũ.
          </Hint>
          {!evError && r.event_start === 0 && <Alert type="info" showIcon title="Chưa đặt giờ: NPC không hiện trong game dù công tắc đang bật" />}
          {!evError && r.event_start > 0 && !r.enabled && <Alert type="warning" showIcon title="Đã đặt giờ nhưng công tắc đang tắt: tới giờ NPC vẫn không hiện" />}
          {broken.length > 0 && (
            <Alert
              type="warning"
              showIcon
              title="Server sẽ từ chối bản này"
              description={
                <ul style={{ margin: 0, paddingInlineStart: 18 }}>
                  {broken.flatMap((x) =>
                    problems[x.key].map((p, i) => (
                      <li key={`${x.key}-${i}`}>
                        {x.label}: {p}
                      </li>
                    )),
                  )}
                </ul>
              }
            />
          )}
        </Space>
      </Card>

      <Tabs
        activeKey={tab}
        onChange={(k) =>
          setSp(
            (prev) => {
              const n = new URLSearchParams(prev)
              n.set('tab', k)
              return n
            },
            { replace: true },
          )
        }
        items={SNOW_TABS.map((x) => ({
          key: x.key,
          label: (
            <Badge count={problems[x.key].length} size="small" offset={[8, -2]}>
              <span>{x.label}</span>
            </Badge>
          ),
          children: panes[x.key],
        }))}
      />
    </Space>
  )
}
