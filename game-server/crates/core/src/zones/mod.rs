//! Khu của bản đồ (`docs/rules/zones.md`): mỗi bản đồ chia thành nhiều khu, mỗi khu có người chơi, quái và đồ
//! trên đất riêng. Luật thuần.
//!
//! Đo trên game gốc ([08-server-map-zone](../../../../docs/app/events/08-server-map-zone.md#zone-list)): M1 và M2 đều
//! 100 khu, mỗi khu tối đa 20 người; đăng nhập lại về khu đầu còn chỗ; danh sách khu `{khu, độ đông, số người, 20}`.

mod messages;
pub use messages::ZonesError;

/// Số khu mỗi bản đồ. [Đo M1, M2; các bản đồ khác chưa đo, dùng cùng số]
pub const ZONES: u8 = 100;
/// Số người tối đa mỗi khu. [Đo M1, M2]
pub const ZONE_MAX: u8 = 20;

/// Khoảng cách tối thiểu giữa hai lần đổi khu của một kết nối. [project: game gốc chưa đo; chặn đổi khu liên tục
/// làm ngập gói PlayerLeave/PlayerEnter của hai khu]
pub const SWITCH_GAP: std::time::Duration = std::time::Duration::from_secs(3);

/// Khu Công thành của 12 châu (docs/rules/clan.md#12-châu) [project đặt]: khu từ [`ZONES`] trở lên, mỗi sứ quân khởi binh
/// một khu ở bản đồ của châu; không có trong danh sách khu, không đổi khu tới được, boss bản đồ / thế giới không xuất hiện.
pub const SIEGE_ZONE_FIRST: u8 = ZONES;

pub fn is_siege_zone(zone: u8) -> bool {
    zone >= SIEGE_ZONE_FIRST
}

/// Một bản đồ và một khu: nơi người chơi thấy nhau, đánh cùng quái, nhặt cùng đồ.
pub type Room = (u16, u8);

/// Độ đông của một khu: 0 vắng, 1 vừa, 2 đông (chữ đỏ). [Đo: 0–7 người là 0, 10–13 là 1, 15–20 là 2;
/// ngưỡng ở 8, 9, 14 người chưa thấy, đặt 8 và 14 là project]
pub fn crowd(players: u8) -> u8 {
    match players {
        0..=7 => 0,
        8..=14 => 1,
        _ => 2,
    }
}

/// Khu khi vào bản đồ: khu đầu tiên còn chỗ; mọi khu đều đầy thì khu ít người nhất.
/// [Đo: đăng nhập lại về khu 0, qua cổng vào khu 1 khi khu 0 đông; "khu đầu còn chỗ" là suy từ hai lần đó]
pub fn pick(counts: &[u8]) -> u8 {
    let n = counts.len().min(ZONES as usize);
    (0..n)
        .find(|&z| counts[z] < ZONE_MAX)
        .or_else(|| (0..n).min_by_key(|&z| counts[z]))
        .unwrap_or(0) as u8
}

#[cfg(test)]
mod tests;
