import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { Alert, Card, Col, Row, Space, Statistic, Table, Tag, Tooltip, Typography, type TableColumnsType } from 'antd'
import { RightOutlined } from '@ant-design/icons'
import { AdminConfigService } from '@/services/adminConfig.service'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import { ExportTomlButton } from '@/components/config/ExportTomlButton'
import { pageOfKey, type PageMatch } from '@/config/pages'
import { errorMessage } from '@/lib/apiError'
import { formatTime } from '@/lib/format'
import type { ConfigInfo } from '@/types'
import { BRAND } from '@/theme'
import { ValidateWorldCard } from './ValidateWorldCard'

/** Trạng thái của một khoá, để lọc. Một khoá có thể có nhiều (đang sửa và world.toml đã đổi). */
type Status = 'overridden' | 'drift' | 'unknown' | 'invalid' | 'default'

const STATUS: { id: Status; label: string; color?: string; hint: string }[] = [
  { id: 'drift', label: 'world.toml đã đổi', color: 'red', hint: 'Đang chạy bản sửa làm trên world.toml cũ: mở màn để So với mặc định, Chép mặc định vào nháp hay Giữ bản sửa' },
  { id: 'invalid', label: 'Bản sửa lỗi', color: 'volcano', hint: 'Bản sửa đã lưu không áp dụng được lúc khởi động, đang chạy mặc định' },
  { id: 'overridden', label: 'Đang sửa', color: 'gold', hint: 'Bản đang chạy khác world.toml' },
  { id: 'unknown', label: 'Không rõ gốc', color: 'purple', hint: 'Bản sửa lưu trước khi có dấu world.toml: không biết world.toml có đổi sau đó không' },
  { id: 'default', label: 'Mặc định world.toml', hint: 'Đang chạy đúng world.toml' },
]

function statuses(c: ConfigInfo): Status[] {
  const out: Status[] = []
  if (c.defaultChanged) out.push('drift')
  if (c.invalid) out.push('invalid')
  if (c.overridden) out.push('overridden')
  if (c.baseUnknown) out.push('unknown')
  if (!out.length) out.push('default')
  return out
}

interface KeyRow extends ConfigInfo {
  page?: PageMatch
  groupLabel: string
  order: number
  status: Status[]
}

const OTHER = 'Khác'

/**
 * Tổng quan cấu hình (/config): mọi khoá `GET /config` trả (khoá mới của server tự hiện), nhóm theo phần của game như
 * menu (config/pages.ts), trạng thái so với world.toml, ai sửa lần cuối, dẫn tới màn sửa. Lọc theo trạng thái; Xuất TOML
 * cho mọi mục đang khác world.toml; Kiểm world.toml.
 */
export function ConfigOverviewPage() {
  const q = useQuery({ queryKey: [CONFIG_KEY, 'list'], queryFn: AdminConfigService.list })
  const [filter, setFilter] = useState<Status | null>(null)

  const rows: KeyRow[] = useMemo(
    () =>
      (q.data ?? [])
        .map((c, i) => {
          const page = pageOfKey(c.key)
          const keys: string[] = (page?.tab?.keys ?? page?.page.keys ?? []) as string[]
          return {
            ...c,
            page,
            groupLabel: page ? page.group.label : OTHER,
            // Thứ tự như menu: nhóm, màn, tab, rồi thứ tự khoá trong màn (khoá lạ cuối, theo thứ tự server).
            order: page ? page.order * 100 + keys.indexOf(c.key) : 1e9 + i,
            status: statuses(c),
          }
        })
        .sort((a, b) => a.order - b.order),
    [q.data],
  )
  const count = (s: Status) => rows.filter((r) => r.status.includes(s)).length
  const shown = filter ? rows.filter((r) => r.status.includes(filter)) : rows

  const columns: TableColumnsType<KeyRow> = [
    {
      title: 'Nhóm',
      dataIndex: 'groupLabel',
      width: 112,
      // Gộp ô nhóm cho các dòng liền nhau cùng nhóm.
      onCell: (r, i = 0) => {
        if (i > 0 && shown[i - 1]?.groupLabel === r.groupLabel) return { rowSpan: 0 }
        let n = 1
        while (shown[i + n]?.groupLabel === r.groupLabel) n += 1
        return { rowSpan: n }
      },
      render: (v: string) => <Typography.Text strong>{v}</Typography.Text>,
    },
    {
      title: 'Mục (bấm để mở màn sửa)',
      key: 'label',
      width: 230,
      render: (_, r) => (
        <Space orientation="vertical" size={0}>
          {r.page ? (
            <Link to={r.page.path}>
              {r.label || r.key} <RightOutlined style={{ fontSize: 10 }} />
            </Link>
          ) : (
            <Tooltip title="Server có khoá này nhưng trang quản trị chưa có màn (thêm một dòng hay một tab vào config/pages.ts)">
              <span>{r.label || r.key}</span>
            </Tooltip>
          )}
          <Typography.Text code style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
            {r.key}
          </Typography.Text>
          {r.page && (
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {r.page.page.label}
              {r.page.tab && r.page.page.tabs!.length > 1 ? ` › ${r.page.tab.label}` : ''}
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      key: 'status',
      render: (_, r) => (
        <Space size={4} wrap>
          {r.status.map((s) => {
            const d = STATUS.find((x) => x.id === s)!
            return (
              <Tooltip key={s} title={s === 'invalid' && r.invalid ? r.invalid.join('; ') : d.hint}>
                <Tag color={d.color} style={{ marginInlineEnd: 0 }}>
                  {d.label}
                </Tag>
              </Tooltip>
            )
          })}
        </Space>
      ),
    },
    {
      title: 'Sửa lần cuối',
      key: 'last',
      render: (_, r) =>
        r.version ? (
          <Space orientation="vertical" size={0} style={{ maxWidth: 320 }}>
            <span>
              {r.actor} · {formatTime(r.at)}{' '}
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                (phiên bản {r.version})
              </Typography.Text>
            </span>
            {r.note && (
              <Typography.Text type="secondary" ellipsis={{ tooltip: r.note }} style={{ fontSize: 12.5 }}>
                “{r.note}”
              </Typography.Text>
            )}
          </Space>
        ) : (
          <Typography.Text type="secondary">chưa sửa lần nào</Typography.Text>
        ),
    },
  ]

  const drift = count('drift')
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card title="Cấu hình game" extra={<ExportTomlButton />}>
        <Space orientation="vertical" size={14} style={{ width: '100%' }}>
          <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
            world.toml là mặc định; bản sửa lưu trong database thay cả mục, có hiệu lực ngay và còn sau khi khởi động lại. Mỗi
            bản sửa nhớ dấu của world.toml lúc lưu: world.toml đổi sau đó thì mục hiện “world.toml đã đổi”, mở màn của mục để xem
            khác gì rồi chọn chép số mới vào nháp hay giữ bản sửa.
          </Typography.Paragraph>
          {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được danh sách cấu hình')} />}
          {drift > 0 && (
            <Alert
              type="error"
              showIcon
              title={`${drift} mục đang chạy bản sửa làm trên world.toml cũ`}
              description="Server vẫn chạy bản sửa. Bấm “world.toml đã đổi” bên dưới để lọc, rồi mở từng mục."
            />
          )}
          <Row gutter={[16, 12]}>
            <Col xs={12} md={6}>
              <Statistic title="Mục cấu hình" value={rows.length} />
            </Col>
            <Col xs={12} md={6}>
              <Statistic title="Đang sửa" value={count('overridden')} styles={{ content: { color: BRAND.warning } }} />
            </Col>
            <Col xs={12} md={6}>
              <Statistic
                title="world.toml đã đổi"
                value={drift}
                styles={{ content: drift ? { color: BRAND.error } : undefined }}
              />
            </Col>
            <Col xs={12} md={6}>
              <Statistic title="Không rõ gốc / lỗi" value={count('unknown') + count('invalid')} />
            </Col>
          </Row>
          <Space size={[6, 6]} wrap>
            <Typography.Text type="secondary">Lọc:</Typography.Text>
            <Tag.CheckableTag checked={filter === null} onChange={() => setFilter(null)}>
              Tất cả ({rows.length})
            </Tag.CheckableTag>
            {STATUS.map((s) => (
              <Tag.CheckableTag key={s.id} checked={filter === s.id} onChange={(on) => setFilter(on ? s.id : null)}>
                {s.label} ({count(s.id)})
              </Tag.CheckableTag>
            ))}
          </Space>
          <Table
            rowKey="key"
            size="small"
            loading={q.isLoading}
            dataSource={shown}
            columns={columns}
            pagination={false}
            scroll={{ x: 680 }}
          />
        </Space>
      </Card>
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={12}>
          <ValidateWorldCard />
        </Col>
      </Row>
    </Space>
  )
}
