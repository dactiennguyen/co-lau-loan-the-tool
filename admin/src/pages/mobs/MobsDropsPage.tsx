import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { Card, Col, Row, Space, Tag } from 'antd'
import { ConfigBar } from '@/components/config/ConfigBar'
import { PageTabs, activeTab } from '@/components/PageTabs'
import { MENU } from '@/config/pages'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { BandsEditor } from '@/pages/drops/BandsEditor'
import { GroundEditor } from '@/pages/drops/GroundEditor'
import { ItemGroupsEditor } from '@/pages/drops/ItemGroupsEditor'
import { itemGroupUses } from '@/lib/itemGroups'
import { CurveCard } from '@/pages/drops/CurveCard'
import { MobDropsEditor, QualityEditor, useDropMobs } from '@/pages/drops/MobDropsEditor'
import { PreviewCard } from '@/pages/drops/PreviewCard'
import type { EventDrop } from '@/pages/drops/EventDrop'
import { useEventRates } from '@/hooks/useEventRates'
import type { DropBand, ItemGroup, MobDropsMap, MobStats, QualityBand } from '@/types'
import type { GroundRules, LuyenNgucRules } from '@/types/rules'
import { LuyenNgucEditor, useLuyenNgucMobs } from './LuyenNgucEditor'
import { MobStatsEditor, dropSummary } from './MobsPage'

const BASE = '/mobs'
const LN_TAB = '/mobs/luyen-nguc'
const GROUPS_TAB = '/mobs/groups'
// Đọc lúc vẽ, không lúc nạp module: config/pages.ts nạp trang này trước khi MENU có giá trị.
const page = () => MENU.flatMap((g) => g.pages).find((p) => p.path === BASE)!

/**
 * Quái & đồ rơi (/mobs): tab Chỉ số quái (`mobs`), Đồ rơi riêng của quái (`mob_drops`), Bảng rơi theo cấp (`drop_bands`),
 * Nhóm vật phẩm (`item_groups`), Phẩm chất đồ rơi (`drop_quality`), Trên đất (`ground`), Luyện Ngục (`luyen_nguc`). Bảy bản nháp nằm ở đây nên chuyển tab không mất nháp; mỗi tab một thanh cấu hình
 * (mỗi khoá lưu riêng). Quái đang xem đồ rơi nằm trên URL (`?mob=`): từ dòng quái ở tab Chỉ số bấm sang là đúng quái đó.
 */
export function MobsDropsPage() {
  const { pathname } = useLocation()
  const navigate = useNavigate()
  const [sp, setSp] = useSearchParams()
  const PAGE = page()
  const tab = activeTab(PAGE, pathname)
  const stats = useConfigDraft<MobStats[]>('mobs')
  const bands = useConfigDraft<DropBand[]>('drop_bands')
  const mobDrops = useConfigDraft<MobDropsMap>('mob_drops')
  const quality = useConfigDraft<QualityBand[]>('drop_quality')
  const ground = useConfigDraft<GroundRules>('ground')
  const luyenNguc = useConfigDraft<LuyenNgucRules>('luyen_nguc')
  const itemGroups = useConfigDraft<ItemGroup[]>('item_groups')
  // Chỗ trỏ tới từng nhóm vật phẩm theo bảng rơi đang chạy (server chặn bỏ, đổi mã nhóm theo bảng đang chạy, không theo nháp).
  const runningBands = bands.info?.value
  const runningLnBands = luyenNguc.info?.value?.drop_bands
  const groupUses = useMemo(
    () =>
      itemGroupUses([
        { name: 'drop_band', bands: runningBands ?? [] },
        { name: 'luyen_nguc.drop_bands', bands: runningLnBands ?? [] },
      ]),
    [runningBands, runningLnBands],
  )
  const lnMobs = useLuyenNgucMobs(luyenNguc.draft)
  const mobs = useDropMobs()
  // Tỉ lệ rơi sự kiện để tính các cột của bảng (null: theo mức đang chạy). Chỉ để xem, không đổi sự kiện.
  const running = useEventRates()
  const [dropPct, setDropPct] = useState<number | null>(null)
  const event: EventDrop = { value: dropPct ?? running.drop, running: running.known ? running.drop : null, onChange: setDropPct }
  useLeaveGuard(stats.dirty || bands.dirty || mobDrops.dirty || quality.dirty || ground.dirty || luyenNguc.dirty || itemGroups.dirty, BASE)

  const mob = Number(sp.get('mob')) || null
  const setMob = useCallback(
    (id: number) =>
      setSp(
        (prev) => {
          const next = new URLSearchParams(prev)
          next.set('mob', String(id))
          return next
        },
        { replace: true },
      ),
    [setSp],
  )
  // Vừa vào tab Luyện Ngục mà ô Xem trước đang ở quái ngoài: chuyển sang quái Luyện Ngục cấp thấp nhất. Chỉ một lần mỗi
  // lần vào tab, để sau đó vẫn chọn được quái khác trong ô Xem trước.
  const enteredLn = useRef(false)
  useEffect(() => {
    if (tab !== LN_TAB) {
      enteredLn.current = false
      return
    }
    if (enteredLn.current || !lnMobs.size || !mobs.data?.length) return
    enteredLn.current = true
    if (mob != null && lnMobs.has(mob)) return
    const first = mobs.data.filter((m) => lnMobs.has(m.id)).sort((a, b) => a.level - b.level || a.id - b.id)[0]
    if (first) setMob(first.id)
  }, [tab, lnMobs, mobs.data, mob, setMob])
  // Chưa chọn quái: lấy quái thường đầu tiên có nhóm cấp (như màn Đồ rơi cũ). Tab Luyện Ngục có quái của nó thì để
  // effect ở trên chọn: hai lần đổi `?mob=` trong cùng một lượt thì lần sau đè lần trước.
  useEffect(() => {
    if (mob != null || tab === BASE || !mobs.data?.length) return
    if (tab === LN_TAB && lnMobs.size) return
    setMob((mobs.data.find((m) => !m.boss && m.band) ?? mobs.data[0]).id)
  }, [mob, tab, mobs.data, lnMobs, setMob])

  const drops = useCallback(
    (id: number) =>
      dropSummary(
        id,
        mobDrops.draft,
        mobs.data?.find((m) => m.id === id),
      ),
    [mobDrops.draft, mobs.data],
  )

  const dot = (cfg: ConfigDraft<unknown>) => (cfg.dirty ? <Tag color="blue">nháp</Tag> : cfg.info?.overridden ? <Tag color="gold">đã sửa</Tag> : null)
  const labels = {
    '/mobs': <span>Chỉ số quái {dot(stats as ConfigDraft<unknown>)}</span>,
    '/mobs/drops': <span>Đồ rơi riêng của quái {dot(mobDrops as ConfigDraft<unknown>)}</span>,
    '/mobs/bands': <span>Bảng rơi theo cấp {dot(bands as ConfigDraft<unknown>)}</span>,
    [GROUPS_TAB]: <span>Nhóm vật phẩm {dot(itemGroups as ConfigDraft<unknown>)}</span>,
    '/mobs/quality': <span>Phẩm chất đồ rơi {dot(quality as ConfigDraft<unknown>)}</span>,
    '/mobs/ground': <span>Trên đất {dot(ground as ConfigDraft<unknown>)}</span>,
    [LN_TAB]: <span>Luyện Ngục {dot(luyenNguc as ConfigDraft<unknown>)}</span>,
  }

  // Tab lớn chỉ báo "nháp" (có bản nháp chưa lưu ở một tab nhỏ); "đã sửa" xem ở từng tab nhỏ.
  const anyDirty = (...cs: ConfigDraft<unknown>[]) => (cs.some((c) => c.dirty) ? <Tag color="blue">nháp</Tag> : null)
  const groupLabels = {
    Quái: <span>Quái {anyDirty(stats as ConfigDraft<unknown>)}</span>,
    'Đồ rơi': (
      <span>
        Đồ rơi{' '}
        {anyDirty(
          mobDrops as ConfigDraft<unknown>,
          bands as ConfigDraft<unknown>,
          itemGroups as ConfigDraft<unknown>,
          luyenNguc as ConfigDraft<unknown>,
          quality as ConfigDraft<unknown>,
          ground as ConfigDraft<unknown>,
        )}
      </span>
    ),
  }

  const draftOf = <T,>(c: ConfigDraft<T>) => (c.dirty ? (c.draft ?? undefined) : undefined)
  const preview = <PreviewCard mob={mob} onMob={setMob} bands={draftOf(bands)} mobDrops={draftOf(mobDrops)} quality={draftOf(quality)} luyenNguc={draftOf(luyenNguc)} />
  const curve = <CurveCard bands={draftOf(bands)} mobDrops={draftOf(mobDrops)} quality={draftOf(quality)} luyenNguc={draftOf(luyenNguc)} />
  /** `wide`: bảng rộng hết màn (Bảng rơi theo cấp nhiều cột), Xem trước và đường theo cấp xuống dưới. */
  const dropTab = (body: React.ReactNode, wide = false) =>
    wide ? (
      <Row gutter={[16, 16]}>
        <Col span={24}>
          <Card>{body}</Card>
        </Col>
        <Col xs={24} xl={12}>
          {preview}
        </Col>
        <Col xs={24} xl={12}>
          {curve}
        </Col>
      </Row>
    ) : (
      <Row gutter={[16, 16]}>
        <Col xs={24} xxl={16}>
          <Card>{body}</Card>
        </Col>
        <Col xs={24} xxl={8}>
          <Space orientation="vertical" size={16} style={{ width: '100%' }}>
            {preview}
            {curve}
          </Space>
        </Col>
      </Row>
    )

  return (
    <>
      <PageTabs page={PAGE} labels={labels} groupLabels={groupLabels} />
      {tab === BASE && <MobStatsEditor cfg={stats} drops={drops} onDrops={(id) => navigate(`/mobs/drops?mob=${id}`)} luyenNguc={lnMobs} onlyLuyenNguc={sp.get('ln') === '1'} />}
      {tab === '/mobs/drops' &&
        dropTab(
          <Space orientation="vertical" style={{ width: '100%' }} size={16}>
            <ConfigBar cfg={mobDrops} />
            <MobDropsEditor cfg={mobDrops} mob={mob} onMob={setMob} event={event} />
          </Space>,
        )}
      {tab === '/mobs/bands' &&
        dropTab(
          <Space orientation="vertical" style={{ width: '100%' }} size={16}>
            <ConfigBar cfg={bands} />
            <BandsEditor cfg={bands} event={event} />
          </Space>,
          true,
        )}
      {tab === GROUPS_TAB && (
        <Card>
          <Space orientation="vertical" style={{ width: '100%' }} size={16}>
            <ConfigBar cfg={itemGroups} />
            <ItemGroupsEditor cfg={itemGroups} uses={groupUses} />
          </Space>
        </Card>
      )}
      {tab === '/mobs/quality' &&
        dropTab(
          <Space orientation="vertical" style={{ width: '100%' }} size={16}>
            <ConfigBar cfg={quality} />
            <QualityEditor cfg={quality} />
          </Space>,
          true,
        )}
      {tab === '/mobs/ground' && (
        <Card>
          <Space orientation="vertical" style={{ width: '100%' }} size={16}>
            <ConfigBar cfg={ground} />
            <GroundEditor cfg={ground} />
          </Space>
        </Card>
      )}
      {tab === LN_TAB && (
        <Row gutter={[16, 16]}>
          <Col span={24}>
            <Card>
              <Space orientation="vertical" style={{ width: '100%' }} size={16}>
                <ConfigBar cfg={luyenNguc} />
                <LuyenNgucEditor
                  cfg={luyenNguc}
                  mobs={stats.draft}
                  drops={drops}
                  event={event}
                  onStats={() => navigate('/mobs?ln=1')}
                  onDrops={(id) => navigate(`/mobs/drops?mob=${id}`)}
                  onPreview={setMob}
                />
              </Space>
            </Card>
          </Col>
          <Col xs={24} xl={12}>
            {preview}
          </Col>
        </Row>
      )}
    </>
  )
}
