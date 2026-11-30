//! Gói Khu (README.md, bảng giao thức; như `s2c/1172` và `s2c/13` khi đổi khu của game gốc).

use game_core::zones::{self, Room};

use crate::prelude::*;

/// Zones: `u8 n, n × {u8 khu, u8 độ đông, u8 số người, u8 tối đa}` (như `s2c/1172`).
pub(crate) fn zones_body(counts: &[u8]) -> Vec<u8> {
    let n = counts.len().min(u8::MAX as usize);
    counts[..n]
        .iter()
        .enumerate()
        .fold(Writer::new().u8(n as u8), |w, (z, &c)| {
            w.u8(z as u8).u8(zones::crowd(c)).u8(c).u8(zones::ZONE_MAX)
        })
        .into_bytes()
}

/// Zone: `u16 bản đồ, u8 khu, u8 số khu của bản đồ`.
pub(crate) fn zone_body(room: Room) -> Vec<u8> {
    Writer::new()
        .u16(room.0)
        .u8(room.1)
        .u8(zones::ZONES)
        .into_bytes()
}

pub mod client {
    use super::*;

    /// Một dòng Zones: `(khu, độ đông, số người, tối đa)`.
    pub fn zones(payload: &[u8]) -> Option<Vec<(u8, u8, u8, u8)>> {
        let mut rd = Reader::new(payload);
        let n = rd.u8()?;
        let v = (0..n)
            .map(|_| Some((rd.u8()?, rd.u8()?, rd.u8()?, rd.u8()?)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    /// Zone: `(bản đồ, khu, số khu)`.
    pub fn zone(payload: &[u8]) -> Option<(u16, u8, u8)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u16()?, rd.u8()?, rd.u8()?);
        rd.done().then_some(v)
    }

    pub fn switch(zone: u8) -> Vec<u8> {
        vec![zone]
    }
}
