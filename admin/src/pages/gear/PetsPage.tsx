import { Alert, Button, Card, Select, Space, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined, UndoOutlined } from '@ant-design/icons'
import { Link } from 'react-router-dom'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Explain } from '@/components/config/Explain'
import { IntInput } from '@/components/config/fields'
import { useItemNames } from '@/components/config/ItemSelect'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { itemName } from '@/lib/constants'
import { PET_LIMITS, PET_STATS, freeStats, isPercent, lineMax, lineText, petProblems, petStatLabel, sameLines } from '@/lib/pets'
import { mutate } from '@/pages/drops/BandsEditor'
import type { PetStats, StatKey } from '@/types'

const STAT_OPTIONS = PET_STATS.map((s) => ({ value: s.value, label: s.percent ? `% ${s.label}` : s.label }))

/** Thú cưng (khoá `pets`): dòng chỉ số gốc của từng loài thú, không tăng theo +N; dòng Khai Linh ở Pháp sư › Linh thú. */
export function PetsPage() {
  const cfg = useConfigDraft<PetStats[]>('pets')
  useLeaveGuard(cfg.dirty)
  const list = cfg.draft
  const defaults = cfg.info?.default ?? []
  const names = useItemNames((list ?? []).map((p) => p.id))
  const set = (i: number, fn: (p: PetStats) => void) => mutate(cfg, (d) => fn(d[i]))
  const defOf = (id: number) => defaults.find((p) => p.id === id)
  const bad = (list ?? []).flatMap(petProblems)

  const columns: TableColumnsType<PetStats> = [
    {
      title: 'Thú',
      key: 'pet',
      width: 220,
      render: (_, p) => (
        <Space orientation="vertical" size={2}>
          <Typography.Text strong>{itemName(p.id, names.get(p.id)?.name)}</Typography.Text>
          <Space size={4}>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              #{p.id}
            </Typography.Text>
            {!sameLines(p, defOf(p.id)) && <Tag color="orange">khác mặc định</Tag>}
          </Space>
        </Space>
      ),
    },
    {
      title: 'Dòng gốc',
      key: 'lines',
      render: (_, p, i) => {
        const free = freeStats(p)
        const errs = petProblems(p)
        return (
          <Space orientation="vertical" size={6}>
            {p.lines.map((l, j) => {
              const max = lineMax(l.stat)
              const dupStat = p.lines.some((x, k) => k !== j && x.stat === l.stat)
              return (
                <Space key={j} size={6}>
                  <Select<StatKey>
                    aria-label={`${itemName(p.id, names.get(p.id)?.name)}: chỉ số dòng ${j + 1}`}
                    size="small"
                    showSearch={{ optionFilterProp: 'label' }}
                    style={{ width: 250 }}
                    status={dupStat ? 'error' : undefined}
                    value={l.stat}
                    options={STAT_OPTIONS.filter((o) => o.value === l.stat || free.includes(o.value))}
                    onChange={(v) =>
                      set(i, (x) => {
                        x.lines[j].stat = v
                        x.lines[j].value = Math.min(x.lines[j].value, lineMax(v))
                      })
                    }
                  />
                  <IntInput
                    aria-label={`${itemName(p.id, names.get(p.id)?.name)}: số dòng ${j + 1}`}
                    size="small"
                    min={1}
                    max={max}
                    width={110}
                    suffix={isPercent(l.stat) ? '%' : undefined}
                    status={l.value < 1 || l.value > max ? 'error' : undefined}
                    value={l.value}
                    onChange={(v) => set(i, (x) => void (x.lines[j].value = v))}
                  />
                  <Tooltip title={p.lines.length <= 1 ? 'Thú cần ít nhất một dòng' : 'Bỏ dòng'}>
                    <Button
                      type="text"
                      danger
                      size="small"
                      icon={<DeleteOutlined />}
                      aria-label={`Bỏ dòng ${j + 1}`}
                      disabled={p.lines.length <= 1}
                      onClick={() => set(i, (x) => void x.lines.splice(j, 1))}
                    />
                  </Tooltip>
                </Space>
              )
            })}
            {p.lines.length < PET_LIMITS.linesMax && free.length > 0 && (
              <Button size="small" icon={<PlusOutlined />} onClick={() => set(i, (x) => void x.lines.push({ stat: free[0], value: 1 }))}>
                Thêm dòng
              </Button>
            )}
            {errs.length > 0 && (
              <Typography.Text type="danger" style={{ fontSize: 12 }}>
                {errs.map((e) => e.replace(/^pets: thú \d+ /, '')).join(' · ')}
              </Typography.Text>
            )}
          </Space>
        )
      },
    },
    {
      title: 'Người chơi thấy (+0, chưa Khai Linh)',
      key: 'seen',
      render: (_, p) => (
        <Space orientation="vertical" size={0}>
          {p.lines.map((l, j) => (
            <span key={j}>{lineText(l.stat, l.value)}</span>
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
          <Space orientation="vertical" size={4}>
            <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>
              {d.lines.map((l) => lineText(l.stat, l.value)).join(', ')}
            </Typography.Text>
            {!sameLines(p, d) && (
              <Button size="small" icon={<UndoOutlined />} onClick={() => set(i, (x) => void (x.lines = structuredClone(d.lines)))}>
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
          Mỗi loài thú có vài dòng chỉ số gốc cố định (không bốc ngẫu nhiên, không tăng theo +N). Server tính chỉ số thú: dòng đi trong bản ghi món, chỉ số
          nhân vật trong CharacterInfo. Lưu xong mọi người đang online nhận lại túi, đồ đang mặc và chỉ số; thú người chơi đã có (kể cả đang đeo) đổi theo ngay.
          Không thêm, bớt loài thú ở đây (client vẽ thú theo mã hình). % cộng thêm mỗi lần Khai Linh sửa ở <Link to="/smith/spirit">Pháp sư › Linh thú</Link>.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {list != null && (
          <>
            <Explain title="Cách tính">
              Chỉ số của thú = các dòng gốc ở đây + các dòng Khai Linh (mỗi lần Khai Linh thêm % một chỉ số). Mỗi thú 1–{PET_LIMITS.linesMax} dòng gốc, mỗi chỉ số
              một dòng. Dòng % (chí mạng, hấp thu, cản đòn, % sinh lực…) tối đa {PET_LIMITS.percentMax}%; dòng số thẳng (cường lực, sinh lực…) tối đa{' '}
              {PET_LIMITS.valueMax.toLocaleString('vi-VN')}. {petStatLabel('absorb')} cao làm người đeo gần như không mất máu: nên giữ vài %.
            </Explain>
            {bad.length > 0 && <Alert type="error" showIcon title="Ô sai" description={bad.join(' · ')} />}
            <Table<PetStats> size="small" bordered pagination={false} rowKey="id" dataSource={list} columns={columns} scroll={{ x: 'max-content' }} />
          </>
        )}
      </Space>
    </Card>
  )
}
