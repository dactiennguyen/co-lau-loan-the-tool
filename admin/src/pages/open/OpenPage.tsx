import { useState } from 'react'
import { Alert, App, Button, Card, Space, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PlayerActionsLink } from '@/components/PlayerActionsLink'
import { ActionStatsCard } from '@/pages/stats/actionStats'
import { fmt } from '@/components/config/fields'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { OpenDef } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { BoxEditor, useBoxes } from './BoxEditor'
import { CURRENCIES, expectedValue, feeValue, usesMarket } from './openMath'
import { MARKET_NOTE, dropKey, money, pct, withMissing } from './openText'

const EMPTY: OpenDef[] = []

/** Mở hộp (khoá `open`): trứng, rương, Bình Huyết Linh (Đầy). Danh sách hộp ở trên, bấm một hộp để sửa phí và bảng quà. */
export function OpenPage() {
  const { modal } = App.useApp()
  const cfg = useConfigDraft<OpenDef[]>('open')
  useLeaveGuard(cfg.dirty)
  const boxes = useBoxes(cfg.draft ?? EMPTY, cfg.info?.default, (i, fn) => mutate(cfg, (d) => fn(d[i])))
  const { rows, defaults, absent, names, itemName, dupBoxes, prices, kim, missing, setOpenPools } = boxes
  const [picked, setPicked] = useState(0)
  const at = Math.min(picked, Math.max(rows.length - 1, 0))
  const box = rows[at]

  const listColumns: TableColumnsType<Keyed<OpenDef>> = [
    {
      title: 'Hộp',
      key: 'item',
      render: (_, o) => (
        <Space size={4} wrap>
          <span>{itemName(o.item)}</span>
          <Typography.Text type="secondary">#{o.item}</Typography.Text>
          {!defaults.has(o.item) ? (
            <Tag color="blue">mới</Tag>
          ) : JSON.stringify(defaults.get(o.item)) !== JSON.stringify(rows.find((x) => x.item === o.item)) ? (
            <Tag color="gold">sửa</Tag>
          ) : null}
          {o.choose && <Tag color="purple">chọn loại</Tag>}
          {o.pick && <Tag color="cyan">chọn món</Tag>}
          {dupBoxes.has(o.item) && <Tag color="red">trùng</Tag>}
        </Space>
      ),
    },
    { title: 'Phí', key: 'fee', align: 'right', render: (_, o) => (o.fee ? `${fmt(o.fee)} ${CURRENCIES[o.currency] ?? '?'}` : <Typography.Text type="secondary">miễn phí</Typography.Text>) },
    { title: 'Cấp', key: 'level', align: 'right', render: (_, o) => (o.level ? o.level : '') },
    { title: 'Số quà', key: 'gifts', align: 'right', render: (_, o) => o.gifts.length },
    {
      title: 'Kỳ vọng / lần',
      key: 'ev',
      align: 'right',
      className: 'col-computed',
      render: (_, o) => {
        const ev = withMissing(expectedValue(o, names, prices), missing)
        const fee = feeValue(o, kim)
        const over = o.fee > 0 && ev.value > fee
        return (
          <Space size={4}>
            <span className="num">
              {ev.rough ? 'ước ' : ''}
              {money(ev.value)} Xu
            </span>
            {o.fee > 0 && fee > 0 && ev.rough && !over && (
              <Tooltip title={missing ? 'Thiếu quyền xem Cửa hàng/Đổi Kim/Chợ trời: Kim, giá cửa hàng NPC hay giá Chợ trời tính 0, chưa biết người chơi lời hay lỗ' : 'Có quà chưa có giá (tính 0) nên kỳ vọng thật cao hơn: chưa biết người chơi lời hay lỗ'}>
                <Tag>chưa so được ({pct((ev.value * 100) / fee)} phí trở lên)</Tag>
              </Tooltip>
            )}
            {usesMarket(o, names, prices) && (
              <Tooltip title={MARKET_NOTE}>
                <Tag>có giá Chợ trời</Tag>
              </Tooltip>
            )}
            {o.fee > 0 && fee > 0 && !(ev.rough && !over) && (
              <Tooltip title={over ? 'Trung bình người chơi được nhiều hơn phí bỏ ra' : 'Trung bình phí lớn hơn quà: server thu về'}>
                <Tag color={over ? 'orange' : 'green'}>
                  {over ? 'người chơi lời' : 'server thu'} {money(Math.abs(ev.value - fee))} Xu ({pct((ev.value * 100) / fee)} phí)
                </Tag>
              </Tooltip>
            )}
          </Space>
        )
      },
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Đập trứng, mở rương: mỗi lần mở trừ phí rồi ra đúng <b>một</b> phần quà chọn theo weight (số lượng bốc đều trong khoảng;
          quà trang bị bốc một món theo cấp, giới tính của nhân vật, mang hệ nhân vật). Quà ra khóa giao dịch theo cột Khóa: mặc định luôn khóa, đặt Không khóa hay Ngẫu nhiên % thì mỗi món bốc riêng. Hộp <b>chọn loại</b> (Hộp Như Ý) thì người chơi chọn loại đồ trước, món trong loại đó vẫn bốc. Hộp <b>chọn món</b> (Hộp Như Ý Thú Cưng, Phi Vũ…) thì người chơi chạm chọn đúng một quà trong bảng, weight không dùng. Server bốc quà, client chỉ nhận
          kết quả, nên đổi ở đây là người chơi thấy ngay (bảng phí OpenFees cũng theo bản mới). Số trong world.toml: Trứng Gà,
          Linh Điểu đo trên game gốc, còn lại suy luận (docs/rules/open.md). Hộp của sự kiện Noel sửa ở Sự kiện mùa lễ › Noel.
        </Typography.Paragraph>
        <ConfigBar
          cfg={cfg}
          extra={
            <>
              <Typography.Text type="secondary">{rows.length} hộp</Typography.Text>
              <PlayerActionsLink kinds={[{ kind: 'open', label: 'Mở hộp' }]} />
            </>
          }
        />
        <ActionStatsCard kinds={['open']} title="Mở hộp" />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        <Table<Keyed<OpenDef>>
          rowKey="_key"
          size="small"
          columns={listColumns}
          dataSource={keyed(rows)}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          rowClassName={(_, i) => (i === at ? 'ant-table-row-selected' : '')}
          onRow={(_, i) => ({ onClick: () => setPicked(i ?? 0), style: { cursor: 'pointer' } })}
        />
        <Space wrap>
          <Button
            icon={<PlusOutlined />}
            onClick={() => {
              mutate(cfg, (d) => void d.push({ item: 1, fee: 0, currency: 0, level: 0, gifts: [{ weight: 1, item: 40, min: 100, max: 100 }] }))
              setPicked(rows.length)
            }}
          >
            Thêm hộp
          </Button>
          {absent.map((o) => (
            <Tooltip key={o.item} title="Hộp này có trong mặc định nhưng bản đang chạy chưa có nên chưa mở được. Bấm để thêm với bảng quà mặc định, rồi sửa và lưu.">
              <Button
                icon={<PlusOutlined />}
                onClick={() => {
                  mutate(cfg, (d) => void d.push(structuredClone(o)))
                  setPicked(rows.length)
                }}
              >
                {itemName(o.item)} #{o.item} (mặc định)
              </Button>
            </Tooltip>
          ))}
        </Space>
        {box && (
          <BoxEditor
            b={boxes}
            at={at}
            extra={
                <Button
                  danger
                  size="small"
                  icon={<DeleteOutlined />}
                  onClick={() =>
                    modal.confirm({
                      title: `Bỏ hộp ${itemName(box.item)}?`,
                      content: 'Món này sẽ không mở được nữa ("không mở được"). Chỉ đổi bản nháp; bấm Áp dụng mới có hiệu lực.',
                      okText: 'Bỏ',
                      okButtonProps: { danger: true },
                      cancelText: 'Thôi',
                      onOk: () => {
                        mutate(cfg, (d) => void d.splice(at, 1))
                        setOpenPools((o) => dropKey(o, [], at))
                        setPicked(0)
                      },
                    })
                  }
                >
                  Bỏ hộp
                </Button>
            }
          />
        )}
      </Space>
    </Card>
  )
}
