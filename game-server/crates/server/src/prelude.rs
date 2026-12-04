//! Tên dùng chung cho các module xử lý gói (kiểu của game-core, giao thức, phiên).

pub(crate) use std::net::SocketAddr;
pub(crate) use std::sync::atomic::{AtomicU64, Ordering};
pub(crate) use std::sync::Arc;
pub(crate) use std::time::{Duration, Instant};

pub(crate) use tokio::io::AsyncWrite;

pub(crate) use game_core::action::{CommonError, GameError, Msg, Outcome};
pub(crate) use game_core::battle::Battle;
pub(crate) use game_core::common::Date;
pub(crate) use game_core::data::Catalog;
pub(crate) use game_core::layout::{Layouts, MapLayout};
pub(crate) use game_core::mobs::Mobs;
pub(crate) use game_core::model::{Account, Appearance, BagItem, Character, Player};
pub(crate) use game_core::quests;
pub(crate) use game_core::rules::RegisterForm;
pub(crate) use game_core::{characters, common, daily, inventory, items, movement, stats};
pub(crate) use game_protocol::{c2s, s2c, Frame, FrameError, Reader, Writer, PROTOCOL_VERSION};
pub(crate) use game_storage::Store;

pub(crate) use crate::error::{SessionError, SessionResult};
pub(crate) use crate::net::{bad_layout, fail, fail_with, send, unknown_opcode};
pub(crate) use crate::presence;
pub(crate) use crate::session::*;
