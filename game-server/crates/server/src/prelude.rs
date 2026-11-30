//! Tên dùng chung cho các module xử lý gói (kiểu của game-core, giao thức, phiên).

pub(crate) use std::net::SocketAddr;
pub(crate) use std::sync::atomic::{AtomicU64, Ordering};
pub(crate) use std::sync::Arc;
pub(crate) use std::time::{Duration, Instant};

pub(crate) use tokio::io::AsyncWrite;

pub(crate) use game_core::battle::Battle;
pub(crate) use game_core::data::{near, Catalog, PORTAL_RANGE};
pub(crate) use game_core::items::BAG_CAPACITY;
pub(crate) use game_core::layout::{Layouts, MapLayout};
pub(crate) use game_core::mobs::Mobs;
pub(crate) use game_core::model::{Account, Appearance, BagItem, Character, Player};
pub(crate) use game_core::quests::{self, Outcome};
pub(crate) use game_core::rules::{Date, RegisterForm};
pub(crate) use game_core::{characters, daily, inventory, items, movement, stats};
pub(crate) use game_protocol::{c2s, s2c, Frame, FrameError, Reader, Writer, PROTOCOL_VERSION};
pub(crate) use game_storage::Store;

pub(crate) use crate::accounts::SERVER_ERROR;
pub(crate) use crate::net::{fail, send};
pub(crate) use crate::presence;
pub(crate) use crate::session::*;
