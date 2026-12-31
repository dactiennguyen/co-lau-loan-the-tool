//! Gói nhiệm vụ (README.md, bảng giao thức).

use crate::prelude::*;
use game_core::data::{QuestDef, Step};
use game_core::model::QuestProgress;

pub(crate) fn npc_say_body(npc: u32, name: &str, text: &str, rows: &[(u8, String)]) -> Vec<u8> {
    rows.iter()
        .fold(
            Writer::new()
                .u32(npc)
                .str(name)
                .str(text)
                .u8(rows.len() as u8),
            |w, (id, label)| w.u8(*id).str(label),
        )
        .into_bytes()
}

pub(crate) fn quest_done_body(id: u32, name: &str, rewards: &[String]) -> Vec<u8> {
    rewards
        .iter()
        .fold(
            Writer::new().u32(id).str(name).u8(rewards.len() as u8),
            |w, l| w.str(l),
        )
        .into_bytes()
}

pub(crate) fn notice_body(text: &str) -> Vec<u8> {
    Writer::new().str(text).into_bytes()
}

/// Refused (254): `u16 opcode c2s của gói bị từ chối` (`docs/rules/protocol.md#từ-chối-một-yêu-cầu`).
pub(crate) fn request_refused_body(opcode: u16) -> Vec<u8> {
    Writer::new().u16(opcode).into_bytes()
}

/// Bước không gắn NPC: như `npcId = -1` (ffffffff) của s2c/39 game gốc.
pub const NO_PLACE: u32 = u32::MAX;

pub const GOAL_NONE: u8 = 0;
pub const GOAL_NPC: u8 = 1;
pub const GOAL_MOB: u8 = 2;
pub const GOAL_BOSS: u8 = 3;
pub const GOAL_MAP: u8 = 4;

/// Loại đích tìm đường của bước như `com.mh.b.sqz` (0 không tự tìm, 1 NPC, 2 quái, 3 boss, 4 bản đồ) và đích: mã NPC,
/// mã quái hay mã bản đồ (`com.mh.b.sqa.a(sqlp, sqs)` 0x1a4649c đọc `sqpo.g` cho NPC, `sqpo.c` cho quái và boss). Diệt
/// quái mà quái là boss (`boss = true`) là loại 3 như bước 3 "Đánh bại Nguyễn Bá Dực" của nhiệm vụ 59 trong gói s2c/39 thật
/// (`captures/evidence-questpath-0512/targets/scan39.out`).
pub fn goal(cat: &Catalog, step: &Step) -> (u8, u32) {
    match step {
        Step::Talk { npc, .. } | Step::Give { npc, .. } | Step::Duel { npc, .. } => {
            (GOAL_NPC, *npc)
        }
        Step::Kill { mob, .. } if cat.mob(*mob).is_some_and(|m| m.boss) => (GOAL_BOSS, *mob),
        Step::Kill { mob, .. } => (GOAL_MOB, *mob),
        Step::Damage { mob, .. } => (GOAL_BOSS, *mob),
        Step::Reach { map, .. } => (GOAL_MAP, u32::from(*map)),
        _ => (GOAL_NONE, NO_PLACE),
    }
}

/// Các bản đồ có đích của bước (như `sqpo.h` của game gốc, `sqh.a(sqf, hiện tại, h, cấp)` 0x1a78060 tìm đường tới một
/// trong các bản đồ này): bản đồ của NPC (nói chuyện, giao đồ, tỷ thí), mọi bản đồ có `[[spawn]]` của quái (diệt quái, gây
/// sát thương boss; theo thứ tự spawn, không lặp), chính bản đồ đó (tới bản đồ). Bước không tự tìm đường: rỗng.
pub fn step_maps(cat: &Catalog, step: &Step) -> Vec<u16> {
    match step {
        Step::Talk { npc, .. } | Step::Give { npc, .. } | Step::Duel { npc, .. } => {
            cat.npc(*npc).map(|n| vec![n.map]).unwrap_or_default()
        }
        Step::Kill { mob, .. } | Step::Damage { mob, .. } => cat
            .spawns
            .iter()
            .filter(|s| s.mob == *mob)
            .fold(Vec::new(), |mut maps, s| {
                if !maps.contains(&s.map) {
                    maps.push(s.map);
                }
                maps
            }),
        Step::Reach { map, .. } => vec![*map],
        _ => Vec::new(),
    }
}

/// Bước "Đạt cấp N" của nhân vật này: quái gợi ý để lên cấp và bản đồ của nó ([`game_core::quests::level_step_mob`]), gửi
/// như bước diệt quái (loại 2) để bấm nhiệm vụ thì tự tìm đường tới quái (khác gốc có chủ ý: gốc gửi loại 0, "Bước này không
/// tự tìm đường được"). Bước khác: `None`.
fn level_goal(cat: &Catalog, p: &Player, s: &Step) -> Option<(u32, Vec<u16>)> {
    if !matches!(s, Step::Level { .. }) {
        return None;
    }
    game_core::quests::level_step_mob(cat, p)
}

fn active<'a>(cat: &'a Catalog, p: &'a Player) -> Vec<(&'a QuestProgress, &'a QuestDef)> {
    p.quests
        .iter()
        .filter(|q| !q.done)
        .filter_map(|q| Some((q, cat.quest(q.quest_id)?)))
        .collect()
}

pub(crate) fn quests_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let active = active(cat, p);
    let mut w = Writer::new().u16(active.len() as u16);
    for (q, def) in active {
        w = w
            .u32(def.id)
            .str(&def.name)
            .str(&def.description)
            .u8(q.step)
            .u32(q.progress)
            .u8(def.steps.len() as u8);
        w = def
            .steps
            .iter()
            .fold(w, |w, s| w.str(s.text()).u32(s.need()));
    }
    w.into_bytes()
}

/// QuestGoals (gửi ngay sau mỗi Quests, cùng thứ tự nhiệm vụ): `u16 n`; mỗi nhiệm vụ `u32 mã, u8 số bước`; mỗi bước
/// `u32 chỗ` (mã NPC cho dấu hỏi, như `sqpo.e` của s2c/39; `ffffffff` khi không có), `u8 loại đích, u32 đích` ([`goal`]).
/// Gói riêng để Quests giữ nguyên bố cục cho client cũ (client cũ không đăng ký opcode này nên bỏ qua):
/// docs/app/quest-pathfind.md#dấu-hỏi-online.
pub(crate) fn quest_goals_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let active = active(cat, p);
    let mut w = Writer::new().u16(active.len() as u16);
    for (_, def) in active {
        w = w.u32(def.id).u8(def.steps.len() as u8);
        w = def.steps.iter().fold(w, |w, s| {
            let (kind, target) =
                level_goal(cat, p, s).map_or_else(|| goal(cat, s), |(mob, _)| (GOAL_MOB, mob));
            w.u32(s.npc().unwrap_or(NO_PLACE)).u8(kind).u32(target)
        });
    }
    w.into_bytes()
}

/// QuestMaps (gửi ngay sau mỗi QuestGoals, cùng thứ tự nhiệm vụ): `u16 n`; mỗi nhiệm vụ `u32 mã, u8 số bước`; mỗi bước
/// `u8 m, m × u16 bản đồ` ([`step_maps`]). Gói riêng để QuestGoals giữ nguyên bố cục cho client đã phát hành (client đọc
/// QuestGoals tới hết gói nên không thêm đuôi được): docs/app/quest-pathfind.md#bản-làm-lại.
pub(crate) fn quest_maps_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let active = active(cat, p);
    let mut w = Writer::new().u16(active.len() as u16);
    for (_, def) in active {
        w = w.u32(def.id).u8(def.steps.len() as u8);
        w = def.steps.iter().fold(w, |w, s| {
            let maps = level_goal(cat, p, s).map_or_else(|| step_maps(cat, s), |(_, maps)| maps);
            maps.iter().fold(w.u8(maps.len() as u8), |w, m| w.u16(*m))
        });
    }
    w.into_bytes()
}

pub mod client {
    use super::*;

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct QuestRow {
        pub id: u32,
        pub name: String,
        pub description: String,
        pub step: u8,
        pub progress: u32,
        /// `(nội dung, cần)` của từng bước.
        pub steps: Vec<(String, u32)>,
    }

    pub fn quests(payload: &[u8]) -> Option<Vec<QuestRow>> {
        let mut rd = Reader::new(payload);
        let rows = (0..rd.u16()?)
            .map(|_| {
                let (id, name, description) = (rd.u32()?, rd.str()?, rd.str()?);
                let (step, progress) = (rd.u8()?, rd.u32()?);
                let steps = (0..rd.u8()?)
                    .map(|_| Some((rd.str()?, rd.u32()?)))
                    .collect::<Option<Vec<_>>>()?;
                Some(QuestRow {
                    id,
                    name,
                    description,
                    step,
                    progress,
                    steps,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(rows)
    }

    /// Đích của một bước trong QuestGoals: mã NPC (dấu hỏi), loại đích, đích ([`super::goal`]).
    #[derive(Debug, Clone, Copy, PartialEq, Eq)]
    pub struct StepGoal {
        pub place: Option<u32>,
        pub kind: u8,
        pub target: u32,
    }

    /// QuestGoals: `(mã nhiệm vụ, đích từng bước)`.
    pub fn quest_goals(payload: &[u8]) -> Option<Vec<(u32, Vec<StepGoal>)>> {
        let mut rd = Reader::new(payload);
        let rows = (0..rd.u16()?)
            .map(|_| {
                let id = rd.u32()?;
                let steps = (0..rd.u8()?)
                    .map(|_| {
                        let (place, kind, target) = (rd.u32()?, rd.u8()?, rd.u32()?);
                        Some(StepGoal {
                            place: (place != NO_PLACE).then_some(place),
                            kind,
                            target,
                        })
                    })
                    .collect::<Option<Vec<_>>>()?;
                Some((id, steps))
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(rows)
    }

    /// QuestMaps: `(mã nhiệm vụ, bản đồ có đích của từng bước)`.
    pub fn quest_maps(payload: &[u8]) -> Option<Vec<(u32, Vec<Vec<u16>>)>> {
        let mut rd = Reader::new(payload);
        let rows = (0..rd.u16()?)
            .map(|_| {
                let id = rd.u32()?;
                let steps = (0..rd.u8()?)
                    .map(|_| (0..rd.u8()?).map(|_| rd.u16()).collect::<Option<Vec<_>>>())
                    .collect::<Option<Vec<_>>>()?;
                Some((id, steps))
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(rows)
    }

    /// NpcSay: `(mã NPC, tên NPC, lời, các nút (mã dòng, chữ))`.
    pub type NpcSay = (u32, String, String, Vec<(u8, String)>);

    pub fn npc_say(payload: &[u8]) -> Option<NpcSay> {
        let mut rd = Reader::new(payload);
        let (npc, name, text) = (rd.u32()?, rd.str()?, rd.str()?);
        let rows = rd.list_u8(|rd| Some((rd.u8()?, rd.str()?)))?;
        rd.done().then_some((npc, name, text, rows))
    }

    /// QuestDone: `(mã, tên, các dòng phần thưởng)`.
    pub fn quest_done(payload: &[u8]) -> Option<(u32, String, Vec<String>)> {
        let mut rd = Reader::new(payload);
        let (id, name) = (rd.u32()?, rd.str()?);
        let lines = rd.list_u8(|rd| rd.str())?;
        rd.done().then_some((id, name, lines))
    }

    /// OpenPanel: `u8 bảng` (0 Cẩm nang, 1 Bản thân, 2 tab Chỉ số, 3 tab Kỹ năng).
    pub fn open_panel(panel: u8) -> Vec<u8> {
        Writer::new().u8(panel).into_bytes()
    }

    pub fn notice(payload: &[u8]) -> Option<String> {
        let mut rd = Reader::new(payload);
        let s = rd.str()?;
        rd.done().then_some(s)
    }

    /// Refused: opcode c2s của gói bị từ chối.
    pub fn request_refused(payload: &[u8]) -> Option<u16> {
        let mut rd = Reader::new(payload);
        let opcode = rd.u16()?;
        rd.done().then_some(opcode)
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn step(cat: &Catalog, quest: u32, index: usize) -> &Step {
        &cat.quest(quest).unwrap().steps[index]
    }

    #[test]
    fn a_kill_step_on_a_boss_is_kind_3_and_carries_the_boss_maps() {
        let cat = Catalog::builtin();
        // Nhiệm vụ 59 bước 3 "Đánh bại Nguyễn Bá Dực": loại 3 như gói s2c/39 thật (targets/scan39.out).
        let s = step(&cat, 59, 3);
        assert_eq!(goal(&cat, s), (GOAL_BOSS, 270));
        assert_eq!(step_maps(&cat, s), [9]);
        // Bước nói chuyện: bản đồ của NPC.
        let talk = cat
            .quests
            .iter()
            .flat_map(|q| q.steps.iter())
            .find(|s| matches!(s, Step::Talk { .. }))
            .unwrap();
        let npc = talk.npc().unwrap();
        assert_eq!(goal(&cat, talk), (GOAL_NPC, npc));
        assert_eq!(step_maps(&cat, talk), [cat.npc(npc).unwrap().map]);
    }

    /// Chuỗi Thiên Môn – Mẫu Sơn (63–80): mọi bước có đích đều có bản đồ; boss Vệ Xích Hóa Ma là loại 3 ở M17. M16, M17 có
    /// cổng thật từ M3 và giữa nhau (cạnh MapGraph: packets/map/tests.rs).
    #[test]
    fn the_thien_mon_mau_son_chain_has_maps_for_every_goal() {
        let cat = Catalog::builtin();
        for id in 63..=80 {
            for (i, s) in cat.quest(id).unwrap().steps.iter().enumerate() {
                let (kind, _) = goal(&cat, s);
                assert_eq!(
                    kind == GOAL_NONE,
                    step_maps(&cat, s).is_empty(),
                    "nhiệm vụ {id} bước {i}"
                );
            }
        }
        assert_eq!(goal(&cat, step(&cat, 80, 2)), (GOAL_BOSS, 310));
        assert_eq!(step_maps(&cat, step(&cat, 80, 2)), [17]);
        assert_eq!(goal(&cat, step(&cat, 67, 1)), (GOAL_MAP, 16));
        assert_eq!(step_maps(&cat, step(&cat, 70, 1)), [16]);
        assert_eq!(step_maps(&cat, step(&cat, 64, 1)), [3]);
        let into = |map: u16| {
            cat.portals
                .iter()
                .filter(|p| p.kind.is_map() && p.to_map == map)
                .map(|p| p.map)
                .collect::<Vec<_>>()
        };
        assert_eq!((into(16), into(17)), (vec![3, 17], vec![16, 30]));
        assert_eq!(into(30), [17, 31]);
    }

    /// Chuỗi Tuyết Lĩnh (81–88): mọi bước có đích đều có bản đồ; boss Hàn Băng Long là loại 3 ở M30, chỉ vào M30 bằng cổng
    /// xoáy ở M17.
    #[test]
    fn the_tuyet_linh_chain_has_maps_for_every_goal() {
        let cat = Catalog::builtin();
        for id in 81..=88 {
            for (i, s) in cat.quest(id).unwrap().steps.iter().enumerate() {
                let (kind, _) = goal(&cat, s);
                assert_eq!(
                    kind == GOAL_NONE,
                    step_maps(&cat, s).is_empty(),
                    "nhiệm vụ {id} bước {i}"
                );
            }
        }
        assert_eq!(goal(&cat, step(&cat, 88, 2)), (GOAL_BOSS, 322));
        assert_eq!(step_maps(&cat, step(&cat, 88, 2)), [30]);
        assert_eq!(goal(&cat, step(&cat, 81, 1)), (GOAL_MAP, 30));
        assert_eq!(step_maps(&cat, step(&cat, 82, 1)), [30]);
    }

    /// Chuỗi Hỏa Diệm Sơn (89–96): mọi bước có đích đều có bản đồ; boss Hắc Viêm Ma là loại 3 ở M31.
    #[test]
    fn the_hoa_diem_son_chain_has_maps_for_every_goal() {
        let cat = Catalog::builtin();
        for id in 89..=96 {
            for (i, s) in cat.quest(id).unwrap().steps.iter().enumerate() {
                let (kind, _) = goal(&cat, s);
                assert_eq!(
                    kind == GOAL_NONE,
                    step_maps(&cat, s).is_empty(),
                    "nhiệm vụ {id} bước {i}"
                );
            }
        }
        assert_eq!(goal(&cat, step(&cat, 96, 2)), (GOAL_BOSS, 330));
        assert_eq!(step_maps(&cat, step(&cat, 96, 2)), [31]);
        assert_eq!(goal(&cat, step(&cat, 89, 1)), (GOAL_MAP, 31));
        assert_eq!(step_maps(&cat, step(&cat, 90, 1)), [31]);
    }

    #[test]
    fn the_van_doc_trach_chain_has_maps_for_every_goal() {
        let cat = Catalog::builtin();
        for id in 97..=104 {
            for (i, s) in cat.quest(id).unwrap().steps.iter().enumerate() {
                let (kind, _) = goal(&cat, s);
                assert_eq!(
                    kind == GOAL_NONE,
                    step_maps(&cat, s).is_empty(),
                    "nhiệm vụ {id} bước {i}"
                );
            }
        }
        assert_eq!(goal(&cat, step(&cat, 104, 2)), (GOAL_BOSS, 346));
        assert_eq!(step_maps(&cat, step(&cat, 104, 2)), [33]);
        assert_eq!(goal(&cat, step(&cat, 97, 1)), (GOAL_MAP, 33));
        assert_eq!(step_maps(&cat, step(&cat, 98, 1)), [33]);
    }

    #[test]
    fn the_bich_hai_dao_chain_has_maps_for_every_goal() {
        let cat = Catalog::builtin();
        for id in 105..=112 {
            for (i, s) in cat.quest(id).unwrap().steps.iter().enumerate() {
                let (kind, _) = goal(&cat, s);
                assert_eq!(
                    kind == GOAL_NONE,
                    step_maps(&cat, s).is_empty(),
                    "nhiệm vụ {id} bước {i}"
                );
            }
        }
        assert_eq!(goal(&cat, step(&cat, 112, 2)), (GOAL_BOSS, 356));
        assert_eq!(step_maps(&cat, step(&cat, 112, 2)), [34]);
        assert_eq!(goal(&cat, step(&cat, 105, 1)), (GOAL_MAP, 34));
        assert_eq!(step_maps(&cat, step(&cat, 106, 1)), [34]);
    }

    #[test]
    fn quest_maps_follow_the_quest_goals_order_and_steps() {
        let cat = Catalog::sample();
        let p = super::super::snapshots::player(&cat);
        let goals = client::quest_goals(&quest_goals_body(&cat, &p)).unwrap();
        let maps = client::quest_maps(&quest_maps_body(&cat, &p)).unwrap();
        assert_eq!(
            goals
                .iter()
                .map(|(id, s)| (*id, s.len()))
                .collect::<Vec<_>>(),
            maps.iter()
                .map(|(id, s)| (*id, s.len()))
                .collect::<Vec<_>>()
        );
        // Bước có loại đích 1–4 thì có ít nhất một bản đồ; loại 0 thì rỗng.
        for ((_, g), (_, m)) in goals.iter().zip(&maps) {
            for (g, m) in g.iter().zip(m) {
                assert_eq!(g.kind == GOAL_NONE, m.is_empty(), "{g:?} {m:?}");
            }
        }
    }

    /// Người chơi thử 08/12: cấp 5 ở nhiệm vụ 5 bước "Đạt cấp độ 6" bấm nhiệm vụ thì báo "Bước này không tự tìm đường được".
    /// Giờ bước chờ cấp đi như bước diệt quái: Heo Mọi (mã 1, cấp 7) ở M1; M2 có Heo Mọi nhưng cần cấp 10 nên không gửi.
    #[test]
    fn a_level_step_is_sent_as_a_mob_goal_on_a_map_the_player_can_enter() {
        let cat = Catalog::builtin();
        let p = Player {
            character: Character {
                level: 5,
                ..Default::default()
            },
            quests: (1..=5)
                .map(|id| QuestProgress {
                    quest_id: id,
                    step: 0,
                    progress: 0,
                    done: id < 5,
                })
                .collect(),
            ..Default::default()
        };
        let goals = client::quest_goals(&quest_goals_body(&cat, &p)).unwrap();
        let maps = client::quest_maps(&quest_maps_body(&cat, &p)).unwrap();
        assert_eq!((goals[0].0, maps[0].0), (5, 5));
        assert_eq!((goals[0].1[0].kind, goals[0].1[0].target), (GOAL_MOB, 1));
        assert_eq!(maps[0].1[0], [1]);
        // Bước sau (nói chuyện với Vệ Binh Lê Dũng) không đổi.
        assert_eq!(goals[0].1[1].kind, GOAL_NPC);
    }
}
