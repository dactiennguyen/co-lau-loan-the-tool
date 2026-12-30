//! Thân gói server gửi xuống theo tính năng, và `client` cho test, client thử (README.md, bảng giao thức).

pub(crate) mod arena;
pub(crate) mod auth;
pub(crate) mod auto;
pub(crate) mod battle;
pub(crate) mod boss;
pub(crate) mod character;
pub(crate) mod clan;
pub(crate) mod clan_info;
pub(crate) mod clan_war;
pub(crate) mod craft;
pub(crate) mod daily;
pub(crate) mod device;
pub(crate) mod donate;
pub(crate) mod friends;
pub(crate) mod gear;
pub(crate) mod giftcode;
pub(crate) mod ground;
pub(crate) mod lucky;
pub(crate) mod mail;
pub(crate) mod mailsend;
pub(crate) mod map;
pub(crate) mod market;
pub(crate) mod open;
pub(crate) mod package_guard;
pub(crate) mod pin_lock;
pub(crate) mod players;
pub(crate) mod profile;
pub(crate) mod quests;
pub(crate) mod ranking;
pub(crate) mod referral;
pub(crate) mod security;
pub(crate) mod smith;
pub(crate) mod snow;
pub(crate) mod social;
pub(crate) mod spend;
pub(crate) mod stash;
pub(crate) mod titles;
pub(crate) mod topup;
pub(crate) mod trials;
pub(crate) mod verify;
pub(crate) mod welfare;
pub(crate) mod zones;

#[cfg(test)]
mod snapshots;
#[cfg(test)]
mod vectors;
