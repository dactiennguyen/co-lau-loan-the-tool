import { useState } from 'react'
import { Card, Col, Form, Input, Row, Select, Space, Switch, Tag, Typography } from 'antd'
import { Explain } from '@/components/config/Explain'
import { IntInput, XU_MAX, fmt } from '@/components/config/fields'
import { useConfigDraft } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import type { BossReward, ClanRules } from '@/types/rules'
import { RulesShell } from './parts'

/** Giới hạn kiểm của server (`chat/filter.rs`, `clan/rules.rs`). */
const WORDS_MAX = 500
const WORD_CHARS_MAX = 30
const MERIT_MAX = 1_000_000

/** Mỗi phiên với `n` người được tính: số sau khi chặn (max 0 là không chặn). */
const capped = (per: number, n: number, max: number) => (max === 0 ? per * n : Math.min(per * n, max))

/** Ký tự thuộc một từ (chữ cái, chữ số, dấu kết hợp), như `wordy` của `chat/filter.rs`. */
const WORDY = /^[\p{L}\p{N}\p{M}]$/u

/** Dạng so của một ký tự: chữ thường; `tones` thì bỏ dấu (đ → d). */
function fold(c: string, tones: boolean): string {
  const l = c.toLowerCase()
  return tones ? l.replace(/đ/g, 'd').normalize('NFD').replace(/\p{M}/gu, '') : l
}

/** Mỗi ký tự chữ của `cps`: vị trí, đoạn trong chuỗi dạng so, từ chứa nó. */
interface Flat {
  at: number
  from: number
  to: number
  token: number
}

function flatten(cps: string[], tones: boolean): { chars: Flat[]; flat: string } {
  const chars: Flat[] = []
  let flat = ''
  let token = 0
  let open = false
  cps.forEach((c, at) => {
    if (!WORDY.test(c)) {
      if (open) token++
      open = false
      return
    }
    open = true
    const from = flat.length
    flat += fold(c, tones)
    chars.push({ at, from, to: flat.length, token })
  })
  return { chars, flat }
}

/** Các từ (dạng so) của một từ cấm. */
function normOf(word: string, tones: boolean): string[] {
  const { chars, flat } = flatten([...word.normalize('NFC')], tones)
  const out: string[] = []
  chars.forEach((c) => (out[c.token] = (out[c.token] ?? '') + flat.slice(c.from, c.to)))
  return out.filter(Boolean)
}

/** Đoạn chữ thành các từ để kiểm dữ liệu (chữ cái, chữ số liền nhau). */
const words = (s: string) => normOf(s, false)

/** Thử chữ trên máy, cùng cách so với server (`chat/filter.rs`): cả từ, bỏ dấu, viết tách; mỗi ký tự bị cấm thành `*`. */
function preview(f: ClanRules['filter'], text: string): string {
  const cps = [...text.normalize('NFC')]
  const { chars, flat } = flatten(cps, f.fold_tones)
  const toks: { first: number; last: number; norm: string }[] = []
  chars.forEach((c) => {
    const t = (toks[c.token] ??= { first: c.at, last: c.at, norm: '' })
    t.last = c.at
    t.norm += flat.slice(c.from, c.to)
  })
  const hit = new Set<number>()
  const mark = (a: number, b: number) => {
    for (let i = a; i <= b; i++) hit.add(i)
  }
  for (const e of f.words.map((w) => normOf(w, f.fold_tones)).filter((x) => x.length)) {
    for (let k = 0; k + e.length <= toks.length; k++) {
      if (e.every((x, j) => toks[k + j].norm === x)) mark(toks[k].first, toks[k + e.length - 1].last)
    }
    if (!f.joined) continue
    const word = e.join('')
    for (let off = flat.indexOf(word); off >= 0; off = flat.indexOf(word, off + word.length)) {
      const a = chars.findIndex((c) => c.from === off)
      const b = chars.findIndex((c) => c.to === off + word.length)
      if (a < 0 || b < 0 || chars[a].token === chars[b].token) continue
      const starts = a === 0 || chars[a - 1].token !== chars[a].token
      const ends = b + 1 === chars.length || chars[b + 1].token !== chars[b].token
      if (starts && ends) mark(chars[a].at, chars[b].at)
    }
  }
  return cps.map((c, i) => (hit.has(i) ? '*' : c)).join('')
}

/** Từ cấm của sứ quân và thưởng Bạch Hổ (khoá `clan_rules`, `[clan_rules]` của world.toml). */
export function ClanRulesPage() {
  const cfg = useConfigDraft<ClanRules>('clan_rules')
  const set = (fn: (d: ClanRules) => void) => mutate(cfg, fn)
  const setBoss = (fn: (b: BossReward) => void) => set((d) => fn(d.boss))
  const [sample, setSample] = useState('Tối nay VCL đánh boss')
  return (
    <RulesShell
      cfg={cfg}
      intro={
        <>
          Từ cấm của tên sứ quân, cáo thị và kênh sứ quân; thưởng sứ quân sau mỗi phiên boss thế giới (Bạch Hổ). Server đọc lại mỗi lần dùng:
          lưu xong có tác dụng ngay với lần lập, sửa cáo thị, lời chat và phiên boss hết sau đó (không cần khởi động lại, không cần client mới).
        </>
      }
    >
      {(r) => {
        const b = r.boss
        const bad = r.filter.words.filter((w) => !words(w).length || [...w].length > WORD_CHARS_MAX)
        return (
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            <Explain title="Cách tính">
              Tên sứ quân, cáo thị có từ cấm thì bị từ chối kèm từ đó; lời chat kênh sứ quân có từ cấm thì mỗi ký tự của đoạn đó thành * (lời không dài thêm). So cả từ, không
              phân biệt hoa thường. Hết phiên boss: mỗi thành viên {b.reached_only ? 'đủ ngưỡng tham gia của bậc mình' : 'đã gây sát thương'} cho
              sứ quân +{fmt(b.prestige)} Thanh thế, +{fmt(b.fund)} quân lương (mỗi phiên tối đa {b.prestige_max ? fmt(b.prestige_max) : 'không chặn'} /{' '}
              {b.fund_max ? fmt(b.fund_max) : 'không chặn'}) và chính người đó +{b.merit} quân công. Sứ quân tổng sát thương cao nhất thêm +
              {fmt(b.lead_prestige)} Thanh thế, kênh hệ thống báo “Sứ quân … dẫn đầu Bạch Hổ hôm nay”.{' '}
              {b.on_escape ? 'Boss tẩu thoát cũng thưởng (không có dẫn đầu).' : 'Boss tẩu thoát thì không thưởng.'} Mỗi sứ quân được thưởng một lần
              mỗi phiên.
            </Explain>
            <Row gutter={[16, 16]}>
              <Col xs={24} xl={12}>
                <Card
                  size="small"
                  title={
                    <Space>
                      Từ cấm
                      <Tag className="num">{`${r.filter.words.length} / ${WORDS_MAX}`}</Tag>
                    </Space>
                  }
                >
                  <Select
                    mode="tags"
                    aria-label="Từ cấm"
                    style={{ width: '100%' }}
                    value={r.filter.words}
                    tokenSeparators={[',', '\n']}
                    placeholder="Gõ từ rồi Enter; nhiều từ (cụm) cách nhau bằng dấu cách"
                    onChange={(v: string[]) => set((d) => void (d.filter.words = v.map((x) => x.trim()).filter(Boolean)))}
                    status={bad.length || r.filter.words.length > WORDS_MAX ? 'error' : undefined}
                    open={false}
                  />
                  {bad.length > 0 && (
                    <Typography.Text type="danger">{`Cần có chữ cái hay chữ số, tối đa ${WORD_CHARS_MAX} ký tự: ${bad.join(', ')}`}</Typography.Text>
                  )}
                  <Form layout="vertical" style={{ marginTop: 12 }}>
                    <Form.Item label="Bỏ dấu khi so" tooltip="“dit” bắt cả “địt”, nhưng “đĩ” cũng bắt “đi”: dễ bắt nhầm từ lành" style={{ marginBottom: 8 }}>
                      <Switch checked={r.filter.fold_tones} onChange={(v) => set((d) => void (d.filter.fold_tones = v))} />
                    </Form.Item>
                    <Form.Item label="So cả khi viết tách (v.c.l, v c l)" tooltip="Từ ngắn dễ bắt nhầm giữa hai từ lành" style={{ marginBottom: 8 }}>
                      <Switch checked={r.filter.joined} onChange={(v) => set((d) => void (d.filter.joined = v))} />
                    </Form.Item>
                    <Form.Item label="Thử chữ (xem ngay trên máy, cùng cách so với server)" style={{ marginBottom: 0 }}>
                      <Input value={sample} onChange={(e) => setSample(e.target.value)} />
                      <Typography.Text className="num" style={{ display: 'block', marginTop: 6 }}>
                        {preview(r.filter, sample)}
                      </Typography.Text>
                    </Form.Item>
                  </Form>
                </Card>
              </Col>
              <Col xs={24} xl={12}>
                <Card size="small" title="Thưởng sứ quân sau phiên boss thế giới">
                  <Form layout="vertical" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', columnGap: 16 }}>
                    <Form.Item label="Thanh thế mỗi người">
                      <IntInput max={XU_MAX} width={130} value={b.prestige} onChange={(v) => setBoss((x) => void (x.prestige = v))} />
                    </Form.Item>
                    <Form.Item label="Thanh thế tối đa mỗi phiên" tooltip="0: không chặn">
                      <IntInput max={XU_MAX} width={130} value={b.prestige_max} onChange={(v) => setBoss((x) => void (x.prestige_max = v))} />
                    </Form.Item>
                    <Form.Item label="Quân lương mỗi người (Xu)">
                      <IntInput max={XU_MAX} width={130} value={b.fund} onChange={(v) => setBoss((x) => void (x.fund = v))} />
                    </Form.Item>
                    <Form.Item label="Quân lương tối đa mỗi phiên" tooltip="0: không chặn">
                      <IntInput max={XU_MAX} width={130} value={b.fund_max} onChange={(v) => setBoss((x) => void (x.fund_max = v))} />
                    </Form.Item>
                    <Form.Item label="Quân công mỗi người">
                      <IntInput max={MERIT_MAX} width={130} value={b.merit} onChange={(v) => setBoss((x) => void (x.merit = v))} />
                    </Form.Item>
                    <Form.Item label="Dẫn đầu: Thanh thế thêm">
                      <IntInput max={XU_MAX} width={130} value={b.lead_prestige} onChange={(v) => setBoss((x) => void (x.lead_prestige = v))} />
                    </Form.Item>
                    <Form.Item label="Chỉ tính người đủ ngưỡng" tooltip="Tắt: mọi người đã gây sát thương">
                      <Switch checked={b.reached_only} onChange={(v) => setBoss((x) => void (x.reached_only = v))} />
                    </Form.Item>
                    <Form.Item label="Boss tẩu thoát cũng thưởng">
                      <Switch checked={b.on_escape} onChange={(v) => setBoss((x) => void (x.on_escape = v))} />
                    </Form.Item>
                  </Form>
                  <Typography.Text strong>Một sứ quân nhận mỗi phiên</Typography.Text>
                  <Space orientation="vertical" size={2} style={{ display: 'flex', marginTop: 6 }}>
                    {[1, 5, 20].map((n) => (
                      <Typography.Text key={n} className="num">
                        {`${n} người: Thanh thế +${fmt(capped(b.prestige, n, b.prestige_max))}, quân lương +${fmt(capped(b.fund, n, b.fund_max))} Xu, mỗi người +${b.merit} quân công`}
                      </Typography.Text>
                    ))}
                  </Space>
                </Card>
              </Col>
            </Row>
          </Space>
        )
      }}
    </RulesShell>
  )
}
