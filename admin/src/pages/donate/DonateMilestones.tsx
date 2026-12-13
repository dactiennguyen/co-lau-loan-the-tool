import { useState } from 'react'
import { Alert, Button, Card, Select, Space, Table, Tag, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined, ReloadOutlined, SortAscendingOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { Hint, IntInput } from '@/components/config/fields'
import { ItemQtyList } from '@/components/config/ItemQtyList'
import { useItemNames } from '@/components/config/ItemSelect'
import { useDonateMilestones } from '@/hooks/useDonateQueries'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { LUONG_MAIL_MAX, MILESTONE_AMOUNT_MAX, MILESTONE_ITEMS_MAX, MILESTONES_MAX, vnd } from '@/lib/donate'
import type { RewardItem } from '@/types'
import type { DonateRules, MilestoneOut, MilestonePeriod, Milestones } from '@/types/donate'
import { Luong } from './common'

const PERIODS: { value: MilestonePeriod; label: string; hint: string }[] = [
  { value: 'all', label: 'Cộng dồn mãi', hint: 'Tổng từ trước tới nay; mỗi mốc mỗi tài khoản nhận một lần.' },
  { value: 'week', label: 'Theo tuần', hint: 'Tổng từ thứ Hai 00:00 giờ Việt Nam; sang tuần mới tính lại từ 0, nhận lại được.' },
  { value: 'month', label: 'Theo tháng', hint: 'Tổng từ ngày 1 00:00 giờ Việt Nam; sang tháng mới tính lại từ 0, nhận lại được.' },
]

const EMPTY: Milestones = { period: 'all', tiers: [] }
const PAGE = 20

/** Kỳ đã ghi (`all`, `w2026-12-07`, `m2026-12`) ra chữ. */
function periodLabel(p: string): string {
  if (p === 'all') return 'Cộng dồn'
  const w = /^w(\d{4})-(\d{2})-(\d{2})$/.exec(p)
  if (w) return `Tuần từ ${w[3]}/${w[2]}/${w[1]}`
  const m = /^m(\d{4})-(\d{2})$/.exec(p)
  if (m) return `Tháng ${m[2]}/${m[1]}`
  return p
}

/** Ken + vật phẩm của một quà mốc, một dòng. */
function Gift({ luong, items, names }: { luong: number; items: RewardItem[]; names: Map<number, { name: string }> }) {
  return (
    <Space wrap size={[4, 4]}>
      {luong > 0 && <Luong v={luong} />}
      {luong > 0 && <Typography.Text type="secondary">Ken</Typography.Text>}
      {items.map(([id, qty], i) => (
        <Tag key={i} style={{ marginInlineEnd: 0 }}>
          {names.get(id)?.name ?? `#${id}`} ×{formatCount(qty)}
        </Tag>
      ))}
    </Space>
  )
}

/**
 * Tab "Mốc tích luỹ" của Donate › Cài đặt: tổng tiền ủng hộ đã gửi quà của một tài khoản trong kỳ vượt mốc thì server gửi
 * thêm một thư quà mốc (Ken + vật phẩm). Dưới là các quà mốc đã gửi.
 */
export function DonateMilestones({ r, set }: { r: DonateRules; set: (fn: (d: DonateRules) => void) => void }) {
  const ms = r.milestones ?? EMPTY
  const edit = (fn: (m: Milestones) => void) => set((d) => fn((d.milestones ??= { period: 'all', tiers: [] })))
  const period = PERIODS.find((p) => p.value === ms.period) ?? PERIODS[0]
  return (
    <>
      <Card size="small" title="Mốc tích luỹ (chỉ quản trị thấy)" style={{ marginBottom: 12 }}>
        <Space orientation="vertical" size={10} style={{ width: '100%' }}>
          <Typography.Text type="secondary">
            Mỗi lần gửi quà một giao dịch, server cộng tổng tiền các giao dịch đã gửi quà của tài khoản trong kỳ; vượt mốc nào thì
            gửi thêm một thư “Quà mốc ủng hộ” cho mốc đó (một lần vượt nhiều mốc thì nhận đủ các mốc). Không có mốc nào là tắt.
            Trang web không hiện mốc.
          </Typography.Text>
          <Space wrap align="center">
            <Typography.Text strong>Kỳ tính tổng</Typography.Text>
            <Select<MilestonePeriod>
              style={{ width: 180 }}
              value={ms.period}
              onChange={(v) => edit((m) => void (m.period = v))}
              options={PERIODS.map((p) => ({ value: p.value, label: p.label }))}
            />
            <Hint>{period.hint}</Hint>
          </Space>
          <Table
            size="small"
            rowKey={(_, i) => String(i)}
            pagination={false}
            dataSource={ms.tiers}
            locale={{ emptyText: 'Không có mốc (tắt)' }}
            scroll={{ x: 'max-content' }}
            columns={[
              {
                title: 'Tổng ủng hộ từ (đ)',
                key: 'amount',
                width: 200,
                render: (_, t, i) => (
                  <IntInput
                    min={1}
                    max={MILESTONE_AMOUNT_MAX}
                    width={170}
                    value={t.amount}
                    status={ms.tiers.some((o, j) => j !== i && o.amount === t.amount) ? 'error' : undefined}
                    onChange={(v) => edit((m) => void (m.tiers[i].amount = v))}
                  />
                ),
              },
              {
                title: 'Ken',
                key: 'luong',
                width: 150,
                render: (_, t, i) => (
                  <IntInput
                    max={LUONG_MAIL_MAX}
                    width={130}
                    value={t.luong}
                    status={t.luong === 0 && t.items.length === 0 ? 'error' : undefined}
                    onChange={(v) => edit((m) => void (m.tiers[i].luong = v))}
                  />
                ),
              },
              {
                title: `Vật phẩm (tối đa ${MILESTONE_ITEMS_MAX})`,
                key: 'items',
                render: (_, t, i) => (
                  <ItemQtyList
                    value={t.items}
                    max={MILESTONE_ITEMS_MAX}
                    selectWidth={240}
                    lockable
                    onChange={(v) => edit((m) => void (m.tiers[i].items = v))}
                  />
                ),
              },
              {
                title: '',
                key: 'del',
                width: 48,
                render: (_, __, i) => (
                  <Button aria-label="Bỏ mốc" icon={<DeleteOutlined />} onClick={() => edit((m) => void m.tiers.splice(i, 1))} />
                ),
              },
            ]}
          />
          <Space wrap>
            <Button
              type="dashed"
              icon={<PlusOutlined />}
              disabled={ms.tiers.length >= MILESTONES_MAX}
              onClick={() =>
                edit((m) => {
                  const top = m.tiers.reduce((x, t) => Math.max(x, t.amount), 0)
                  m.tiers.push({ amount: top ? top * 2 : 500_000, luong: 100, items: [] })
                })
              }
            >
              Thêm mốc
            </Button>
            <Button
              icon={<SortAscendingOutlined />}
              disabled={ms.tiers.length < 2}
              onClick={() => edit((m) => void m.tiers.sort((a, b) => a.amount - b.amount))}
            >
              Sắp xếp
            </Button>
          </Space>
          <Hint>
            Chỉ gửi khi một giao dịch làm tổng vượt mốc: tài khoản đã quá mốc từ trước khi thêm mốc thì không nhận mốc đó. Đổi kỳ
            thì tính theo kỳ mới, người đã nhận theo kỳ cũ có thể nhận lại. Mỗi mốc mỗi kỳ chỉ gửi một lần cho mỗi nhân vật, kể cả
            khi đã xoá thư. Giao dịch gửi tay ở tab Giao dịch cũng được tính; giao dịch tiền ra không tính.
          </Hint>
        </Space>
      </Card>
      <MilestoneHistory />
    </>
  )
}

/** Các quà mốc đã gửi, mới trước. */
function MilestoneHistory() {
  const [page, setPage] = useState(1)
  const q = useDonateMilestones(PAGE, (page - 1) * PAGE)
  const items = q.data?.items ?? []
  const names = useItemNames(items.flatMap((m) => m.items.map(([id]) => id)))
  return (
    <Card
      size="small"
      title="Quà mốc đã gửi"
      extra={<Button size="small" icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching} />}
    >
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không tải được quà mốc')} style={{ marginBottom: 8 }} />}
      <Table<MilestoneOut>
        size="small"
        rowKey="id"
        loading={q.isLoading}
        dataSource={items}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Chưa gửi quà mốc nào' }}
        pagination={{
          current: page,
          pageSize: PAGE,
          total: q.data?.total ?? 0,
          showSizeChanger: false,
          onChange: setPage,
          hideOnSinglePage: true,
        }}
        columns={[
          { title: 'Lúc', key: 'at', render: (_, m) => <span className="num">{formatTime(m.at)}</span> },
          {
            title: 'Tài khoản',
            key: 'who',
            render: (_, m) => (
              <Space orientation="vertical" size={0}>
                <Typography.Text strong>{m.username}</Typography.Text>
                <Link to={`/players/${m.characterId}`} style={{ fontSize: 12 }}>
                  nhân vật #{m.characterId}
                </Link>
              </Space>
            ),
          },
          { title: 'Kỳ', key: 'period', render: (_, m) => periodLabel(m.period) },
          { title: 'Mốc', key: 'amount', align: 'right', render: (_, m) => <span className="num">{vnd(m.amount)}</span> },
          { title: 'Quà', key: 'gift', render: (_, m) => <Gift luong={m.luong} items={m.items} names={names} /> },
          {
            title: 'Giao dịch',
            key: 'tx',
            render: (_, m) => (
              <Typography.Text code copyable={{ text: m.txId }}>
                {m.txId}
              </Typography.Text>
            ),
          },
        ]}
      />
    </Card>
  )
}
