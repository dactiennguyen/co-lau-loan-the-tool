import { useQuery } from '@tanstack/react-query'
import { Alert, Button, Card, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { UndoOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { useItemNames } from '@/components/config/ItemSelect'
import { CONFIG_KEY, useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { itemName } from '@/lib/constants'
import { EXP_POTION_MAX, expPotionsProblems, levelsFrom } from '@/lib/expPotions'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminConfigService } from '@/services/adminConfig.service'
import type { ExpPotion, LevelExpRow } from '@/types'

/** Cấp mẫu để cho biết một bình đủ lên bao nhiêu cấp. */
const SAMPLE_LEVELS = [1, 30, 60, 100, 150]

/** Bình Kinh Nghiệm (khoá `exp_potions`): số EXP người chơi nhận ngay khi dùng từng bình. */
export function ExpPotionsPage() {
  const cfg = useConfigDraft<ExpPotion[]>('exp_potions')
  useLeaveGuard(cfg.dirty)
  const levels = useQuery({ queryKey: [CONFIG_KEY, 'level_exp'], queryFn: () => AdminConfigService.get<LevelExpRow[]>('level_exp') })
  const list = cfg.draft
  const defaults = cfg.info?.default ?? []
  const names = useItemNames((list ?? []).map((p) => p.id))
  const defOf = (id: number) => defaults.find((p) => p.id === id)
  const bad = list ? expPotionsProblems(list, defaults) : []
  // Ô i là EXP từ cấp i lên i + 1; ô cuối là thanh EXP của cấp tối đa.
  const rows = levels.data?.value ?? []
  const table: number[] = [0]
  for (const r of rows) table[r.level] = r.exp
  const maxLevel = rows.length
  const shown = SAMPLE_LEVELS.filter((l) => l < maxLevel)

  const columns: TableColumnsType<ExpPotion> = [
    {
      title: 'Bình',
      key: 'item',
      width: 220,
      render: (_, p) => (
        <Space orientation="vertical" size={2}>
          <Typography.Text strong>{itemName(p.id, names.get(p.id)?.name)}</Typography.Text>
          <Space size={4}>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              #{p.id}
            </Typography.Text>
            {defOf(p.id) && defOf(p.id)?.exp !== p.exp && <Tag color="orange">khác mặc định</Tag>}
          </Space>
        </Space>
      ),
    },
    {
      title: 'EXP nhận khi dùng',
      key: 'exp',
      render: (_, p, i) => (
        <IntInput
          aria-label={`${itemName(p.id, names.get(p.id)?.name)}: EXP`}
          min={1}
          max={EXP_POTION_MAX}
          width={180}
          suffix="EXP"
          status={p.exp < 1 || p.exp > EXP_POTION_MAX ? 'error' : undefined}
          value={p.exp}
          onChange={(v) => mutate(cfg, (d) => void (d[i].exp = v))}
        />
      ),
    },
    {
      title: 'Đủ lên mấy cấp (từ đầu cấp)',
      key: 'levels',
      render: (_, p) =>
        shown.length === 0 ? (
          <Typography.Text type="secondary">—</Typography.Text>
        ) : (
          <Space size={[12, 2]} wrap>
            {shown.map((l) => (
              <span key={l}>
                cấp {l}: <b>{levelsFrom(table, l, p.exp)}</b>
              </span>
            ))}
          </Space>
        ),
    },
    {
      title: 'Mặc định (world.toml)',
      key: 'default',
      render: (_, p, i) => {
        const d = defOf(p.id)
        if (!d) return <Typography.Text type="secondary">—</Typography.Text>
        return (
          <Space size={8}>
            <Typography.Text type="secondary">{d.exp.toLocaleString('vi-VN')} EXP</Typography.Text>
            {d.exp !== p.exp && (
              <Button size="small" icon={<UndoOutlined />} onClick={() => mutate(cfg, (x) => void (x[i].exp = d.exp))}>
                Về mặc định
              </Button>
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
          Người chơi dùng bình ngoài trận là nhận ngay số EXP ở đây, đủ thì lên cấp (cộng điểm tiềm năng, kỹ năng, thư quà lên cấp như EXP nhiệm vụ). Lưu xong lần
          dùng kế tiếp theo số mới. Không thêm bình ở đây (game vẽ món theo bảng vật phẩm của nó); bán bình ở <Link to="/shops">Cửa hàng</Link>, tặng qua quà, mã quà
          tặng hay thư.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {list != null && (
          <>
            <Explain title="Cách tính">
              EXP của bình cộng thẳng, không nhân với x2 EXP (Tăng Kinh Nghiệm), % EXP của thú cưng hay sự kiện. Ẩn Binh Phù không chặn bình (phù chỉ bỏ EXP khi đánh).
              Đã ở cấp tối đa thì EXP dừng ở đầy thanh; đầy rồi thì game báo không nhận thêm được và giữ bình. Mỗi bình 1–{EXP_POTION_MAX.toLocaleString('vi-VN')}{' '}
              EXP. Cột "Đủ lên mấy cấp" tính theo <Link to="/level">Bảng EXP</Link> đang chạy, cho người bắt đầu ở đầu cấp đó.
            </Explain>
            {bad.length > 0 && <Alert type="error" showIcon title="Ô sai" description={bad.join(' · ')} />}
            <Table<ExpPotion> size="small" bordered pagination={false} rowKey="id" dataSource={list} columns={columns} scroll={{ x: 'max-content' }} />
          </>
        )}
      </Space>
    </Card>
  )
}
