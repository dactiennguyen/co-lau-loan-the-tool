import { useEffect, useState } from 'react'
import { Alert, Badge, Button, Card, Col, Form, Input, Popconfirm, Row, Space, Switch, Tabs, Tag, Tooltip, Typography } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { useSearchParams } from 'react-router-dom'
import { Explain } from '@/components/config/Explain'
import { Hint } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import {
  IOS_SCHEMES,
  PG_CHECK_BYTES_MAX,
  PG_GROUPS_MAX,
  PG_MESSAGE_LINES_MAX,
  PG_MESSAGE_MAX,
  PG_NAME_MAX,
  PG_PACKAGES_MAX,
  checkBytes,
  groupMessageError,
  groupNameError,
  groupPackageErrors,
  groupSent,
  messageOf,
  newGroup,
  parsePackages,
  platformErrorCount,
  unknownSchemes,
  type GuardPlatform,
} from '@/lib/packageGuard'
import { sameValue } from '@/lib/sameValue'
import { mutate } from '@/pages/drops/BandsEditor'
import { RulesShell } from '@/pages/rules/parts'
import { BRAND } from '@/theme'
import type { PackageGroup, PackageGuardRules } from '@/types/rules'

/** Màu hộp trong game (nền sáng, cố định cả khi trang quản trị đang ở theme tối), như xem trước Thông báo lúc vào game. */
const GAME_BOX = { bg: '#eef6fb', edge: '#9aa6b2', text: '#111', muted: '#6b7280', button: '#8c8c8c', onButton: '#fff' }

const PLATFORMS: { key: GuardPlatform; label: string }[] = [
  { key: 'android', label: 'Android' },
  { key: 'ios', label: 'iOS' },
]

/** Dòng game thêm dưới lời nhắn khi có nhóm không cho vào (games vi.json `login.package.blocked`). */
const BLOCKED_HINT = 'Gỡ ứng dụng rồi quay lại game để tiếp tục.'

/**
 * Hộp cảnh báo như game sẽ hiện khi máy chỉ có gói của nhóm này: tiêu đề "Cảnh báo", lời nhắn căn giữa; cho vào game thì nút OK,
 * không cho vào thì thêm dòng nhắc gỡ app, không nút. Máy khớp nhiều nhóm thì game ghép lời các nhóm, cách nhau một dòng trống.
 */
function Preview({ g }: { g: PackageGroup }) {
  const m = messageOf(g.message)
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      <Card
        size="small"
        style={{ maxWidth: 380, margin: '0 auto', textAlign: 'center', background: GAME_BOX.bg, borderColor: GAME_BOX.edge, borderWidth: 2, borderRadius: 14 }}
      >
        <Typography.Text strong style={{ display: 'block', marginBottom: 6, color: GAME_BOX.text }}>Cảnh báo</Typography.Text>
        <Typography.Paragraph style={{ whiteSpace: 'pre-wrap', margin: 0, color: m ? GAME_BOX.text : GAME_BOX.muted, fontStyle: m ? undefined : 'italic' }}>
          {m || 'Chưa có lời nhắn'}
        </Typography.Paragraph>
        {!g.allow && (
          <Typography.Paragraph style={{ whiteSpace: 'pre-wrap', margin: '12px 0 0', color: GAME_BOX.text }}>{BLOCKED_HINT}</Typography.Paragraph>
        )}
        {g.allow && (
          <span
            style={{ display: 'inline-block', marginTop: 12, padding: '4px 28px', borderRadius: 6, background: GAME_BOX.button, color: GAME_BOX.onButton, fontWeight: 600 }}
          >
            OK
          </span>
        )}
      </Card>
      <div style={{ textAlign: 'center' }}>
        <Hint danger={!g.allow}>
          {g.allow ? 'Bấm OK là vào game tiếp.' : 'Không có nút: người chơi không đăng nhập, không vào game được tới khi gỡ app.'}
        </Hint>
      </div>
    </Space>
  )
}

/**
 * Ô gói, mỗi dòng một gói. Giữ chữ đang gõ (dòng trống, chữ hoa của iOS) cho tới khi rời ô; danh sách trong bản nháp là bản đã
 * tách (`parsePackages`). Bản nháp đổi từ ngoài (đổi chỗ nhóm, Hoàn tác) thì chữ theo bản nháp.
 */
function PackagesInput({
  platform,
  value,
  onChange,
  status,
  label,
}: {
  platform: GuardPlatform
  value: string[]
  onChange: (v: string[]) => void
  status?: 'error'
  label: string
}) {
  const [text, setText] = useState(value.join('\n'))
  useEffect(() => setText((t) => (sameValue(parsePackages(platform, t), value) ? t : value.join('\n'))), [platform, value])
  return (
    <Input.TextArea
      value={text}
      status={status}
      onChange={(e) => {
        setText(e.target.value)
        onChange(parsePackages(platform, e.target.value))
      }}
      onBlur={() => setText(value.join('\n'))}
      placeholder={platform === 'ios' ? 'cydia\nsileo' : 'com.example.hack\ncom.example.cheat'}
      autoSize={{ minRows: 3, maxRows: 14 }}
      spellCheck={false}
      className="num"
      aria-label={label}
    />
  )
}

/** Một nhóm: tên, cho vào game, lời nhắn, gói; bên phải xem trước. */
function GroupCard({
  platform,
  g,
  before,
  index,
  count,
  onChange,
  onMove,
  onRemove,
}: {
  platform: GuardPlatform
  g: PackageGroup
  /** Các nhóm đứng trước (báo tên trùng). */
  before: PackageGroup[]
  index: number
  count: number
  onChange: (fn: (g: PackageGroup) => void) => void
  onMove: (to: number) => void
  onRemove: () => void
}) {
  const nameWhy = groupNameError(g, before)
  const messageWhy = groupMessageError(g)
  const packageWhy = groupPackageErrors(platform, g)
  const unknown = platform === 'ios' ? unknownSchemes(g) : []
  const title = g.name.trim() || `Nhóm ${index + 1}`
  const unit = platform === 'ios' ? 'đường dẫn' : 'gói'
  return (
    <Card
      size="small"
      title={
        <Space size={8} wrap>
          <Tag color={g.allow ? 'gold' : 'red'} style={{ marginInlineEnd: 0 }}>
            {g.allow ? 'Cho vào' : 'Chặn'}
          </Tag>
          <span>{title}</span>
          <Typography.Text type="secondary" style={{ fontSize: 12, fontWeight: 400 }}>
            {g.packages.length} {unit}
          </Typography.Text>
        </Space>
      }
      extra={
        <Space size={4}>
          <Tooltip title="Lên trên">
            <Button size="small" icon={<ArrowUpOutlined />} disabled={index === 0} onClick={() => onMove(index - 1)} aria-label={`Đưa ${title} lên trên`} />
          </Tooltip>
          <Tooltip title="Xuống dưới">
            <Button size="small" icon={<ArrowDownOutlined />} disabled={index === count - 1} onClick={() => onMove(index + 1)} aria-label={`Đưa ${title} xuống dưới`} />
          </Tooltip>
          <Popconfirm title={`Xoá nhóm ${title}?`} description="Bấm Áp dụng mới lưu lên server." okText="Xoá" cancelText="Thôi" onConfirm={onRemove}>
            <Button size="small" danger icon={<DeleteOutlined />} aria-label={`Xoá ${title}`} />
          </Popconfirm>
        </Space>
      }
    >
      <Row gutter={[24, 0]}>
        <Col xs={24} lg={14}>
          <Form layout="vertical">
            <Row gutter={[16, 0]}>
              <Col flex="auto">
                <Form.Item
                  label="Tên nhóm"
                  validateStatus={nameWhy ? 'error' : undefined}
                  help={nameWhy ? `Tên nhóm: ${nameWhy}` : undefined}
                  extra={nameWhy ? undefined : 'Chỉ trang quản trị thấy, người chơi không thấy'}
                >
                  <Input
                    value={g.name}
                    onChange={(e) => onChange((d) => void (d.name = e.target.value.replace(/[\r\n]+/g, ' ')))}
                    placeholder="Hack bộ nhớ"
                    maxLength={PG_NAME_MAX}
                    showCount
                    aria-label="Tên nhóm"
                  />
                </Form.Item>
              </Col>
              <Col>
                <Form.Item label="Cho vào game">
                  <Switch
                    checked={g.allow}
                    onChange={(v) => onChange((d) => void (d.allow = v))}
                    checkedChildren="Cho vào"
                    unCheckedChildren="Chặn"
                    aria-label={`Cho máy có app của ${title} vào game`}
                  />
                </Form.Item>
              </Col>
            </Row>
            <Form.Item
              label="Lời nhắn"
              validateStatus={messageWhy ? 'error' : undefined}
              help={messageWhy ? `Lời nhắn: ${messageWhy}` : undefined}
              extra={messageWhy ? undefined : `Game hiện cho người chơi. Xuống dòng được, tối đa ${PG_MESSAGE_LINES_MAX} dòng`}
            >
              <Input.TextArea
                value={g.message}
                onChange={(e) => onChange((d) => void (d.message = e.target.value))}
                placeholder={'Máy của bạn có cài phần mềm sửa bộ nhớ game.\nHãy gỡ ra rồi mở lại game.'}
                maxLength={PG_MESSAGE_MAX}
                showCount
                autoSize={{ minRows: 2, maxRows: PG_MESSAGE_LINES_MAX + 1 }}
                aria-label="Lời nhắn"
              />
            </Form.Item>
            <Form.Item
              label={platform === 'ios' ? 'Tên đường dẫn (mỗi dòng một)' : 'Tên gói (mỗi dòng một)'}
              validateStatus={packageWhy.length ? 'error' : undefined}
              help={
                packageWhy.length ? (
                  <ul style={{ margin: 0, paddingLeft: 18 }}>
                    {packageWhy.slice(0, 6).map((p) => (
                      <li key={p}>{p}</li>
                    ))}
                    {packageWhy.length > 6 && <li>… và {packageWhy.length - 6} lỗi nữa</li>}
                  </ul>
                ) : undefined
              }
              extra={
                packageWhy.length
                  ? undefined
                  : platform === 'ios'
                    ? `Tên trước "://", chữ thường; dán "cydia://" cũng được. Tối đa ${PG_PACKAGES_MAX}`
                    : `Ví dụ com.cih.game_cih. Phân biệt hoa thường. Tối đa ${PG_PACKAGES_MAX}`
              }
            >
              <PackagesInput
                platform={platform}
                value={g.packages}
                onChange={(v) => onChange((d) => void (d.packages = v))}
                status={packageWhy.length ? 'error' : undefined}
                label={platform === 'ios' ? 'Tên đường dẫn của nhóm' : 'Tên gói của nhóm'}
              />
            </Form.Item>
            {unknown.length > 0 && (
              <Alert
                type="warning"
                showIcon
                style={{ marginBottom: 16 }}
                title={`Bản game hiện tại chưa khai đường dẫn này: iOS luôn trả lời không có (${unknown.join(', ')})`}
              />
            )}
            {!groupSent(g) && <Alert type="info" showIcon style={{ marginBottom: 16 }} title={`Nhóm chưa có ${unit} nào: game không nhận nhóm này.`} />}
          </Form>
        </Col>
        <Col xs={24} lg={10}>
          <Form layout="vertical">
            <Form.Item label="Xem trước">
              <Preview g={g} />
            </Form.Item>
          </Form>
        </Col>
      </Row>
    </Card>
  )
}

/** Các nhóm của một nền tảng: thêm, xoá, đổi chỗ. */
function PlatformGroups({ platform, groups, set }: { platform: GuardPlatform; groups: PackageGroup[]; set: (fn: (d: PackageGuardRules) => void) => void }) {
  const full = groups.length >= PG_GROUPS_MAX
  const bytes = checkBytes(groups)
  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      {platform === 'ios' ? (
        <Explain title="Đường dẫn iOS">
          iOS không cho app xem danh sách app trong máy, chỉ hỏi được "có app mở được đường dẫn này không" (ví dụ <code>cydia://</code>), và chỉ với
          đường dẫn đã khai sẵn trong bản game. Bản game hiện tại khai {IOS_SCHEMES.length} đường dẫn:
          <div style={{ marginTop: 6 }}>
            {IOS_SCHEMES.map((s) => (
              <Tag key={s} style={{ marginBottom: 4 }} className="num">
                {s}
              </Tag>
            ))}
          </div>
          Đường dẫn khác vẫn lưu được nhưng phải ra bản game mới khai thêm thì mới quét được.
        </Explain>
      ) : (
        <Explain title="Tên gói Android">
          Tên gói là mã của app (ví dụ <code>com.cih.game_cih</code>), xem trong link Google Play (<code>?id=…</code>) hay bằng app xem thông tin app. Game so
          đúng từng chữ với các app đang cài trong máy.
        </Explain>
      )}
      {groups.map((g, i) => (
        <GroupCard
          // Nhóm không có mã riêng: khoá theo vị trí, ô gói tự theo bản nháp khi đổi chỗ.
          key={i}
          platform={platform}
          g={g}
          before={groups.slice(0, i)}
          index={i}
          count={groups.length}
          onChange={(fn) => set((d) => fn(d[platform][i]))}
          onMove={(to) =>
            set((d) => {
              const list = d[platform]
              ;[list[i], list[to]] = [list[to], list[i]]
            })
          }
          onRemove={() => set((d) => void d[platform].splice(i, 1))}
        />
      ))}
      {!groups.length && <Typography.Text type="secondary">Chưa có nhóm nào: game {platform === 'ios' ? 'iOS' : 'Android'} không quét gì.</Typography.Text>}
      <Space size={12} wrap>
        <Button type="dashed" icon={<PlusOutlined />} disabled={full} onClick={() => set((d) => void d[platform].push(newGroup()))}>
          Thêm nhóm
        </Button>
        <Hint danger={groups.length > PG_GROUPS_MAX}>
          {groups.length}/{PG_GROUPS_MAX} nhóm
        </Hint>
        {bytes > PG_CHECK_BYTES_MAX && (
          <Hint danger>
            Danh sách dài {bytes} byte, tối đa {PG_CHECK_BYTES_MAX}: bớt gói hay lời nhắn
          </Hint>
        )}
      </Space>
    </Space>
  )
}

/** Cảnh báo › Nhóm app (khoá `package_guard`, `[package_guard]` của world.toml): công tắc chung và nhóm của từng nền tảng. */
export function PackageGuardRulesPage() {
  const cfg = useConfigDraft<PackageGuardRules>('package_guard')
  const [sp, setSp] = useSearchParams()
  const os: GuardPlatform = sp.get('os') === 'ios' ? 'ios' : 'android'
  const pick = (k: string) =>
    setSp(
      (prev) => {
        const n = new URLSearchParams(prev)
        n.set('os', k)
        return n
      },
      { replace: true },
    )
  return (
    <RulesShell
      cfg={cfg}
      intro="Game quét app trong máy ở màn Đăng nhập. Máy có app thuộc một nhóm thì game hiện lời nhắn của nhóm; nhóm Chặn thì người chơi không vào được game."
    >
      {(r) => {
        const set = (fn: (d: PackageGuardRules) => void) => mutate(cfg, fn)
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách hoạt động">
              Mỗi lần game nối server ở màn Đăng nhập, server gửi danh sách nhóm của đúng nền tảng (Android hay iOS); game tự so với máy và chỉ báo lên các
              gói khớp. Nhóm Cho vào: hộp cảnh báo có nút OK, bấm là vào game tiếp. Nhóm Chặn: hộp không có nút, server từ chối đăng nhập và vào game. Máy
              có gói của nhiều nhóm thì chỉ cần một nhóm Chặn là không vào được. Máy có gói khớp được ghi ở tab App nguy hiểm. Bản game cũ chưa có tính năng
              này vẫn vào game bình thường.
            </Explain>
            <Card
              size="small"
              title="Kiểm tra app nguy hiểm"
              extra={
                <Switch checked={r.enabled} onChange={(v) => set((d) => void (d.enabled = v))} checkedChildren="Bật" unCheckedChildren="Tắt" aria-label="Bật kiểm tra app nguy hiểm" />
              }
            >
              <Typography.Text type={r.enabled ? undefined : 'secondary'}>
                {r.enabled
                  ? 'Đang bật: game quét theo các nhóm dưới đây.'
                  : 'Đang tắt: game không quét, không chặn ai, không ghi máy nào. Nhóm vẫn giữ, bật lên là dùng.'}
              </Typography.Text>
            </Card>
            <Tabs
              activeKey={os}
              onChange={pick}
              items={PLATFORMS.map((p) => {
                const errors = platformErrorCount(r, p.key)
                return {
                  key: p.key,
                  label: (
                    <Badge count={errors} size="small" offset={[8, -2]} color={BRAND.error}>
                      <span>
                        {p.label} <span className="num">({r[p.key].length})</span>
                      </span>
                    </Badge>
                  ),
                  children: <PlatformGroups platform={p.key} groups={r[p.key]} set={set} />,
                }
              })}
            />
          </Space>
        )
      }}
    </RulesShell>
  )
}
