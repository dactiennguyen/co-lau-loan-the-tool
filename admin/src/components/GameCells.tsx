import type { ComponentType, CSSProperties, ReactNode } from 'react'
import { Space, Tag, Tooltip, Typography } from 'antd'
import { DollarCircleFilled, GoldFilled } from '@ant-design/icons'
import type { Item } from '@/types'
import { ELEMENTS, EQUIP_SLOTS, QUALITY_NAMES, SPIRIT_LEVEL_MAX } from '@/lib/constants'
import { formatCount, formatTime } from '@/lib/format'
import { termText } from '@/lib/term'
import { gemShortName, holeList, holesText, plusText, starsText } from '@/lib/gems'
import { BRAND, GAME, tint } from '@/theme'

/** Thẻ màu theo một tông của theme: chữ màu, nền và viền mờ cùng màu (chữ đạt AA trên nền thẻ). */
export function ToneTag({ tone, children, title }: { tone: string; children: ReactNode; title?: string }) {
  return (
    <Tag title={title} style={{ color: tone, background: tint(tone, 0.14), borderColor: tint(tone, 0.4), marginInlineEnd: 0 }}>
      {children}
    </Tag>
  )
}

function StatusTag({ tone, text }: { tone: string; text: string }) {
  return (
    <ToneTag tone={tone}>
      <span className="tone-dot" style={{ background: tone }} aria-hidden />
      {text}
    </ToneTag>
  )
}

export function OnlineTag({ online, battle }: { online: boolean; battle?: boolean }) {
  if (online && battle) return <StatusTag tone={BRAND.warning} text="Đang đánh" />
  return online ? <StatusTag tone={BRAND.success} text="Online" /> : <StatusTag tone={BRAND.textMuted} text="Offline" />
}

/** Thẻ khoá tài khoản / món. */
export function LockedTag({ children = 'Đang khoá' }: { children?: ReactNode }) {
  return <ToneTag tone={BRAND.error}>{children}</ToneTag>
}

/** Hệ của nhân vật, quái, món; 0 là "Không hệ" (đồ cửa hàng, nhiệm vụ, quà không có hệ, chỉ đồ rơi mới có). */
export function ElementTag({ element }: { element: number }) {
  const e = ELEMENTS[element]
  return <ToneTag tone={GAME.element[element] ?? GAME.element[0]}>{e ? e.label : 'Không hệ'}</ToneTag>
}

export function qualityColor(quality: number): string {
  return GAME.quality[quality] ?? GAME.quality[0]
}

export function QualityTag({ quality, name }: { quality: number; name?: string }) {
  return <ToneTag tone={qualityColor(quality)}>{name || QUALITY_NAMES[quality] || `Phẩm chất ${quality}`}</ToneTag>
}

/** Thẻ sao, lỗ và từng viên bảo thạch đã khảm của món (docs/rules/smith.md#bảo-thạch); món chưa đục lỗ, chưa có sao thì không có gì. */
export function ItemGemTags({ it }: { it: Pick<Item, 'holes' | 'stars' | 'gems'> }) {
  const stars = starsText(it)
  const holes = holesText(it)
  if (!stars && !holes) return null
  const list = holeList(it)
  return (
    <Space size={4} wrap>
      {stars && (
        <ToneTag tone={GAME.star} title={`${it.stars} sao: mọi dòng chỉ số của món cộng thêm % theo bảng Nâng sao (Pháp sư › Bảo thạch)`}>
          {stars}
        </ToneTag>
      )}
      {holes && (
        <Tooltip
          title={list.map((g, h) => (
            <div key={h}>
              Lỗ {h + 1}: {g ? `${g.kindName} cấp ${g.level} (+${formatCount(g.value)} ${g.stat})` : 'trống'}
            </div>
          ))}
        >
          <span>
            <ToneTag tone={GAME.gem}>{holes}</ToneTag>
          </span>
        </Tooltip>
      )}
      {(it.gems ?? []).map((g) => (
        <ToneTag key={g.hole} tone={GAME.gem} title={`Lỗ ${g.hole + 1}: ${g.kindName} cấp ${g.level}, +${formatCount(g.value)} ${g.stat} (chưa tính % sao)`}>
          ◆ {gemShortName(g)}
        </ToneTag>
      ))}
    </Space>
  )
}

/** Tên món tô theo phẩm chất như trong game, kèm +cường hoá (cấp của bảo thạch rời), số lượng, thẻ phẩm chất (cả Thường), Khai Linh, sao, lỗ, bảo thạch. */
export function ItemNameCell({ it }: { it: Item }) {
  const term = termText(it.term, formatTime)
  const equip = it.equipSlot != null
  return (
    <Space size={4} wrap>
      <Typography.Text strong style={{ color: qualityColor(it.quality) }}>
        {it.name}
        {plusText(it.itemId, it.plus)}
      </Typography.Text>
      {it.qty > 1 && <Typography.Text type="secondary">×{formatCount(it.qty)}</Typography.Text>}
      {(equip || it.quality > 0) && <QualityTag quality={it.quality} name={it.qualityName} />}
      {it.spiritLevel != null && (
        <ToneTag tone={GAME.spirit} title="Số lần Khai Linh (mỗi lần thêm % một chỉ số)">
          Khai Linh {it.spiritLevel}/{SPIRIT_LEVEL_MAX}
        </ToneTag>
      )}
      {term && (
        <ToneTag tone={it.term === -1 ? BRAND.error : BRAND.goldSoft} title="Hạn dùng của cải trang, đếm từ lần mặc đầu">
          {term}
        </ToneTag>
      )}
      <ItemGemTags it={it} />
    </Space>
  )
}

/** Loại món: ô mặc (Vũ khí, Áo…) hay loại (Đá, Bùa…), cấp cần và giới tính. */
export function ItemKindCell({ it }: { it: Item }) {
  const slot = it.equipSlot != null ? (EQUIP_SLOTS[it.equipSlot] ?? `Ô ${it.equipSlot}`) : null
  return (
    <Space size={4} wrap>
      {slot ? <ToneTag tone={BRAND.goldSoft}>{slot}</ToneTag> : <Typography.Text type="secondary">{it.kind || '—'}</Typography.Text>}
      {it.level > 0 && <Typography.Text style={{ fontSize: 12.5 }}>Cấp {it.level}</Typography.Text>}
      {it.gender != null && <Typography.Text type="secondary" style={{ fontSize: 12.5 }}>{it.gender === 1 ? 'Nữ' : 'Nam'}</Typography.Text>}
    </Space>
  )
}

/** Hệ của một món và thưởng hệ so với nhân vật: đúng hệ (+% khi mặc), bộ cùng hệ đang chạy. */
export function ItemElementCell({ it }: { it: Item }) {
  if (it.equipSlot == null && !it.element) return <Typography.Text type="secondary">—</Typography.Text>
  return (
    <Space size={4} wrap>
      <ElementTag element={it.element} />
      {it.elementMatch && (
        <ToneTag tone={BRAND.success} title="Cùng hệ với nhân vật: khi mặc, mỗi dòng chỉ số được cộng thêm % theo phẩm chất">
          Đúng hệ{it.matchPercent ? ` +${it.matchPercent}%` : ''}
        </ToneTag>
      )}
      {it.setActive && (
        <ToneTag tone={BRAND.primary} title="Món này nằm trong bộ cùng hệ đang chạy (cộng % tấn công và sinh lực)">
          Bộ cùng hệ
        </ToneTag>
      )}
    </Space>
  )
}

const STAT_GROUPS: [string, string[]][] = [
  [GAME.stat.attack, ['tấn công', 'chí mạng', 'chính xác', 'xuyên giáp', 'sát thương', 'cường lực']],
  [GAME.stat.defense, ['phòng thủ', 'né tránh', 'cản đòn', 'hấp thu', 'thân pháp']],
  [GAME.stat.hp, ['sinh lực', 'thể lực', 'hp']],
  [GAME.stat.other, ['nội lực', 'kinh nghiệm']],
]

/** Màu tên một chỉ số theo nhóm (đánh, thủ, sinh lực, còn lại); tên do server gửi bằng tiếng Việt. */
export function statColor(name: string): string {
  const n = name.toLowerCase()
  return STAT_GROUPS.find(([, keys]) => keys.some((k) => n.includes(k)))?.[0] ?? BRAND.textSoft
}

export function ItemLinesCell({ it }: { it: Item }) {
  if (!it.lines.length) return <Typography.Text type="secondary">—</Typography.Text>
  return (
    <Space size={[10, 2]} wrap style={{ fontSize: 12.5 }}>
      {it.lines.map((l, i) => {
        const value = (
          <span key={i}>
            <span style={{ color: statColor(l.stat) }}>{l.stat}</span> {formatCount(l.base)}
            {l.pct ? '%' : ''}
            {l.plus ? <span style={{ color: GAME.plus }}> +{formatCount(l.plus)}</span> : null}
            {l.gem ? (
              <span style={{ color: GAME.gem }} title="Phần bảo thạch và % sao">
                {' '}+{formatCount(l.gem)}
              </span>
            ) : null}
          </span>
        )
        return l.spirit ? (
          <Tooltip key={i} title="Dòng thêm của Khai Linh">
            <span style={{ borderBottom: `1px dashed ${GAME.spirit}` }}>{value}</span>
          </Tooltip>
        ) : (
          value
        )
      })}
    </Space>
  )
}

export type MoneyKind = 'xu' | 'kim'

/** Hai loại tiền: cùng màu, cùng icon ở mọi trang. */
export const MONEY: Record<MoneyKind, { label: string; tone: string; icon: ComponentType<{ style?: CSSProperties }> }> = {
  xu: { label: 'Xu', tone: GAME.currency.xu, icon: DollarCircleFilled },
  kim: { label: 'Kim', tone: GAME.currency.kim, icon: GoldFilled },
}

/** Một số tiền: icon và số cùng màu loại tiền; `label` thêm tên tiền sau số. */
export function Money({ kind, value, label }: { kind: MoneyKind; value: number; label?: boolean }) {
  const m = MONEY[kind]
  const Icon = m.icon
  return (
    <span style={{ color: m.tone, whiteSpace: 'nowrap' }} title={m.label}>
      <Icon style={{ marginRight: 4 }} aria-hidden />
      <span className="num">{formatCount(value)}</span>
      {label ? ` ${m.label}` : ''}
    </span>
  )
}

export function JsonBlock({ value }: { value: unknown }) {
  return <pre className="json-block">{JSON.stringify(value, null, 2)}</pre>
}
