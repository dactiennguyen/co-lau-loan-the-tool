//! Lời của boss thế giới và boss bản đồ. Câu: `crates/i18n/locales/boss/vi.toml`.
//!
//! `BossError`: từ chối vào trận; `BossNotice`: Notice và lời báo cả server; `BossText`: mẩu câu trong thân gói (tên quà
//! ở BossReward, dòng quà, người đứng đầu bậc) và trong thư quà (tiêu đề, nội dung).

use strum::EnumIter;

use crate::action::Msg;
use crate::clan::thousands;

/// Tên boss, bản đồ, người chơi là chuỗi (world.toml, database).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum BossError {
    /// Boss thế giới chưa mở phiên; `at`: giờ mở tới ("21:00", giờ Việt Nam).
    NotOpen {
        boss: String,
        at: String,
    },
    TooLow {
        level: u16,
        boss: String,
    },
    NoSuchBoss {
        spawn: u32,
    },
    /// Lịch sử phiên (BossSession): không có phiên mang mã này.
    NoSuchSession {
        id: u64,
    },
    /// Boss bản đồ không có con nào ở khu này.
    NotHere {
        boss: String,
    },
}

impl Msg for BossError {
    fn key(&self) -> &'static str {
        match self {
            Self::NotOpen { .. } => "boss.not_open",
            Self::TooLow { .. } => "boss.too_low",
            Self::NoSuchBoss { .. } => "boss.no_such_boss",
            Self::NoSuchSession { .. } => "boss.no_such_session",
            Self::NotHere { .. } => "boss.not_here",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NotOpen { boss, at } => vec![("boss", boss.clone()), ("at", at.clone())],
            Self::TooLow { level, boss } => {
                vec![("level", level.to_string()), ("boss", boss.clone())]
            }
            Self::NoSuchBoss { spawn } => vec![("spawn", spawn.to_string())],
            Self::NoSuchSession { id } => vec![("id", id.to_string())],
            Self::NotHere { boss } => vec![("boss", boss.clone())],
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum BossNotice {
    /// Phiên hết vì tẩu thoát lúc đang đánh.
    Escaped { boss: String },
    /// Một thư quà boss đã vào hộp thư; `title`: tiêu đề thư.
    MailSent { title: String },
    /// Báo cả server: boss thế giới mở phiên.
    Opened { boss: String, map: String },
    /// Báo cả server: boss thế giới chết, không bậc nào có người đánh.
    Killed { boss: String, killer: String },
    /// Như `Killed`; `leaders`: các `BossText::Leader…` đã dịch, nối bằng `BossText::LeaderSep`.
    KilledLeaders {
        boss: String,
        killer: String,
        leaders: String,
    },
    /// Báo cả server: boss thế giới hết giờ.
    EscapedFrom { boss: String, map: String },
    /// Báo cả server: boss bản đồ lang thang vẫn còn.
    MapBossStill { boss: String, map: String, zone: u8 },
    /// Báo cả server: boss bản đồ lang thang vừa xuất hiện.
    MapBossAppeared { boss: String, map: String, zone: u8 },
    /// Báo cả server: boss bản đồ vừa xuất hiện ở các khu `zones`.
    MapBossZones {
        boss: String,
        map: String,
        zones: Vec<u8>,
    },
    /// Báo cả server: boss lang thang bị hạ, `items` phần quà chia cho `players` người gây từ `min` sát thương.
    RoamKilled {
        boss: String,
        map: String,
        items: usize,
        players: usize,
        min: u64,
    },
    /// Đủ ngưỡng sát thương mà không được bốc phần quà nào.
    RoamNoItem { boss: String, damage: u64 },
    /// Bình Huyết Linh (`vial`: tên bình rỗng, `sword`: tên Băng Kiếm): mang bình mà không mặc Băng Kiếm.
    VialNeedSword { sword: String, vial: String },
    /// Trận vừa rồi làm đầy `count` bình; `filled`/`max` bình trong lần boss xuất hiện này.
    VialFilled {
        vial: String,
        count: u8,
        filled: u8,
        max: u8,
    },
    /// Chưa đủ một bình: `percent` của bình kế tiếp.
    VialProgress { vial: String, percent: u8 },
    /// Đã làm đầy đủ `max` bình trong lần boss xuất hiện này.
    VialsDone { vial: String, max: u8 },
    /// Đủ sát thương mà túi không còn chỗ cho bình đầy.
    VialBagFull { vial: String },
}

impl Msg for BossNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Escaped { .. } => "boss.escaped",
            Self::MailSent { .. } => "boss.mail_sent",
            Self::Opened { .. } => "boss.opened",
            Self::Killed { .. } => "boss.killed",
            Self::KilledLeaders { .. } => "boss.killed_leaders",
            Self::EscapedFrom { .. } => "boss.escaped_from",
            Self::MapBossStill { .. } => "boss.map_boss_still",
            Self::MapBossAppeared { .. } => "boss.map_boss_appeared",
            Self::MapBossZones { .. } => "boss.map_boss_zones",
            Self::RoamKilled { .. } => "boss.roam_killed",
            Self::RoamNoItem { .. } => "boss.roam_no_item",
            Self::VialNeedSword { .. } => "boss.vial_need_sword",
            Self::VialFilled { .. } => "boss.vial_filled",
            Self::VialProgress { .. } => "boss.vial_progress",
            Self::VialsDone { .. } => "boss.vials_done",
            Self::VialBagFull { .. } => "boss.vial_bag_full",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Escaped { boss } => vec![("boss", boss.clone())],
            Self::MailSent { title } => vec![("title", title.clone())],
            Self::Opened { boss, map } | Self::EscapedFrom { boss, map } => {
                vec![("boss", boss.clone()), ("map", map.clone())]
            }
            Self::Killed { boss, killer } => {
                vec![("boss", boss.clone()), ("killer", killer.clone())]
            }
            Self::KilledLeaders {
                boss,
                killer,
                leaders,
            } => vec![
                ("boss", boss.clone()),
                ("killer", killer.clone()),
                ("leaders", leaders.clone()),
            ],
            Self::MapBossStill { boss, map, zone } | Self::MapBossAppeared { boss, map, zone } => {
                vec![
                    ("boss", boss.clone()),
                    ("map", map.clone()),
                    ("zone", zone.to_string()),
                ]
            }
            Self::MapBossZones { boss, map, zones } => {
                let zones: Vec<String> = zones.iter().map(|z| z.to_string()).collect();
                vec![
                    ("boss", boss.clone()),
                    ("map", map.clone()),
                    ("zones", zones.join(", ")),
                ]
            }
            Self::RoamKilled {
                boss,
                map,
                items,
                players,
                min,
            } => vec![
                ("boss", boss.clone()),
                ("map", map.clone()),
                ("items", items.to_string()),
                ("players", players.to_string()),
                ("min", thousands(*min)),
            ],
            Self::RoamNoItem { boss, damage } => {
                vec![("boss", boss.clone()), ("damage", thousands(*damage))]
            }
            Self::VialNeedSword { sword, vial } => {
                vec![("sword", sword.clone()), ("vial", vial.clone())]
            }
            Self::VialFilled {
                vial,
                count,
                filled,
                max,
            } => vec![
                ("vial", vial.clone()),
                ("count", count.to_string()),
                ("filled", filled.to_string()),
                ("max", max.to_string()),
            ],
            Self::VialProgress { vial, percent } => {
                vec![("vial", vial.clone()), ("percent", percent.to_string())]
            }
            Self::VialsDone { vial, max } => vec![("vial", vial.clone()), ("max", max.to_string())],
            Self::VialBagFull { vial } => vec![("vial", vial.clone())],
        }
    }
}

/// Mẩu câu trong thân gói và trong thư. Bậc cuối không giới hạn cấp trên có biến thể riêng (không `max`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum BossText {
    /// Tên quà ở BossReward.
    TitleJoin {
        tier: u8,
        min: u16,
    },
    TitleJoinRange {
        tier: u8,
        min: u16,
        max: u16,
    },
    TitleTop {
        rank: u32,
        tier: u8,
    },
    TitleKiller,
    /// Người đứng đầu một bậc trong lời báo boss chết.
    Leader {
        name: String,
        min: u16,
    },
    LeaderRange {
        name: String,
        min: u16,
        max: u16,
    },
    /// Giữa hai `Leader…`.
    LeaderSep,
    /// Thư quà; `range`: bậc viết bằng số ("30-50", "151+"), ngày giờ Việt Nam.
    MailJoinTitle {
        boss: String,
    },
    MailJoinBody {
        boss: String,
        day: u32,
        month: u32,
        year: i32,
        range: String,
    },
    MailTopTitle {
        rank: u32,
        boss: String,
    },
    MailTopBody {
        rank: u32,
        range: String,
        boss: String,
        day: u32,
        month: u32,
        year: i32,
    },
    MailKillerTitle {
        boss: String,
    },
    MailKillerBody {
        boss: String,
        day: u32,
        month: u32,
        year: i32,
    },
    /// Thư quà chia của boss lang thang: hạng `rank` trong `players` người đủ sát thương.
    MailRoamTitle {
        boss: String,
    },
    MailRoamBody {
        boss: String,
        rank: usize,
        players: usize,
        damage: u64,
        day: u32,
        month: u32,
        year: i32,
    },
    /// Dòng quà ở BossReward.
    PrizeXu {
        amount: u64,
    },
    PrizeXuKhoa {
        amount: u64,
    },
    PrizeItem {
        qty: u16,
        item: String,
    },
}

fn date(day: u32, month: u32, year: i32) -> [(&'static str, String); 3] {
    [
        ("day", format!("{day:02}")),
        ("month", format!("{month:02}")),
        ("year", year.to_string()),
    ]
}

impl Msg for BossText {
    fn key(&self) -> &'static str {
        match self {
            Self::TitleJoin { .. } => "boss.title_join",
            Self::TitleJoinRange { .. } => "boss.title_join_range",
            Self::TitleTop { .. } => "boss.title_top",
            Self::TitleKiller => "boss.title_killer",
            Self::Leader { .. } => "boss.leader",
            Self::LeaderRange { .. } => "boss.leader_range",
            Self::LeaderSep => "boss.leader_sep",
            Self::MailJoinTitle { .. } => "boss.mail_join_title",
            Self::MailJoinBody { .. } => "boss.mail_join_body",
            Self::MailTopTitle { .. } => "boss.mail_top_title",
            Self::MailTopBody { .. } => "boss.mail_top_body",
            Self::MailKillerTitle { .. } => "boss.mail_killer_title",
            Self::MailKillerBody { .. } => "boss.mail_killer_body",
            Self::MailRoamTitle { .. } => "boss.mail_roam_title",
            Self::MailRoamBody { .. } => "boss.mail_roam_body",
            Self::PrizeXu { .. } => "boss.prize_xu",
            Self::PrizeXuKhoa { .. } => "boss.prize_xu_khoa",
            Self::PrizeItem { .. } => "boss.prize_item",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::TitleJoin { tier, min } => {
                vec![("tier", tier.to_string()), ("min", min.to_string())]
            }
            Self::TitleJoinRange { tier, min, max } => vec![
                ("tier", tier.to_string()),
                ("min", min.to_string()),
                ("max", max.to_string()),
            ],
            Self::TitleTop { rank, tier } => {
                vec![("rank", rank.to_string()), ("tier", tier.to_string())]
            }
            Self::Leader { name, min } => vec![("name", name.clone()), ("min", min.to_string())],
            Self::LeaderRange { name, min, max } => vec![
                ("name", name.clone()),
                ("min", min.to_string()),
                ("max", max.to_string()),
            ],
            Self::MailJoinTitle { boss }
            | Self::MailKillerTitle { boss }
            | Self::MailRoamTitle { boss } => {
                vec![("boss", boss.clone())]
            }
            Self::MailJoinBody {
                boss,
                day,
                month,
                year,
                range,
            } => {
                let mut v = vec![("boss", boss.clone()), ("range", range.clone())];
                v.extend(date(*day, *month, *year));
                v
            }
            Self::MailTopTitle { rank, boss } => {
                vec![("rank", rank.to_string()), ("boss", boss.clone())]
            }
            Self::MailTopBody {
                rank,
                range,
                boss,
                day,
                month,
                year,
            } => {
                let mut v = vec![
                    ("rank", rank.to_string()),
                    ("range", range.clone()),
                    ("boss", boss.clone()),
                ];
                v.extend(date(*day, *month, *year));
                v
            }
            Self::MailKillerBody {
                boss,
                day,
                month,
                year,
            } => {
                let mut v = vec![("boss", boss.clone())];
                v.extend(date(*day, *month, *year));
                v
            }
            Self::MailRoamBody {
                boss,
                rank,
                players,
                damage,
                day,
                month,
                year,
            } => {
                let mut v = vec![
                    ("boss", boss.clone()),
                    ("rank", rank.to_string()),
                    ("players", players.to_string()),
                    ("damage", thousands(*damage)),
                ];
                v.extend(date(*day, *month, *year));
                v
            }
            Self::PrizeXu { amount } | Self::PrizeXuKhoa { amount } => {
                vec![("amount", amount.to_string())]
            }
            Self::PrizeItem { qty, item } => {
                vec![("qty", qty.to_string()), ("item", item.clone())]
            }
            Self::TitleKiller | Self::LeaderSep => Vec::new(),
        }
    }
}
