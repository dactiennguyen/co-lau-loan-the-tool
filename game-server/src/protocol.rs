//! Khung gói và cách ghi/đọc dữ liệu trong gói (bảng opcode ở README.md).
//!
//! Một gói trên TCP: `[u32 BE độ dài N][u16 BE opcode][N - 2 byte dữ liệu]`, N tính cả 2 byte opcode.
//! Trong dữ liệu: số nguyên big-endian; chuỗi là `u16 BE số byte` rồi các byte UTF-8.

use tokio::io::{AsyncRead, AsyncReadExt, AsyncWrite, AsyncWriteExt};

/// Phiên bản giao thức, client gửi trong Hello.
pub const PROTOCOL_VERSION: u16 = 1;
/// Độ dài N lớn nhất của một gói (opcode + dữ liệu).
pub const MAX_FRAME: u32 = 64 * 1024;

/// Opcode client gửi lên.
pub mod c2s {
    pub const HELLO: u16 = 1;
    pub const REGISTER: u16 = 2;
    pub const LOGIN: u16 = 3;
    pub const PING: u16 = 4;
    /// Từ đây trở xuống cần đăng nhập trước.
    pub const ENTER_GAME: u16 = 5;
    pub const CHARACTER_OPTIONS: u16 = 6;
    pub const CREATE_CHARACTER: u16 = 7;
    /// Cần đã vào game (EnterGame có nhân vật).
    pub const TALK_NPC: u16 = 8;
    pub const MOVE: u16 = 9;
    pub const USE_PORTAL: u16 = 10;
    pub const CHALLENGE: u16 = 11;
    pub const BATTLE_MOVE: u16 = 12;
    pub const FLEE: u16 = 13;
    pub const USE_ITEM: u16 = 14;
    pub const EQUIP: u16 = 15;
    pub const UNEQUIP: u16 = 16;
    pub const ADD_POINTS: u16 = 17;
    pub const OPEN_SHOP: u16 = 18;
    pub const BUY: u16 = 19;
    pub const SELL: u16 = 20;
    pub const LEARN_SKILL: u16 = 21;
    pub const BATTLE_SKILL: u16 = 22;
    /// Vật phẩm, trang bị (40–49): sửa đồ bằng búa, vứt bỏ, sắp xếp túi.
    pub const REPAIR: u16 = 40;
    pub const DROP_ITEM: u16 = 41;
    pub const SORT_BAG: u16 = 42;
    /// Nhiều người chơi (50–59).
    pub const CHAT: u16 = 50;
    /// Nhiệm vụ hằng ngày (60–69).
    pub const DAILY_MENU: u16 = 60;
    pub const DAILY_ACTION: u16 = 61;
    /// Boss thế giới nhiều người (70–79): hỏi bảng công trạng.
    pub const BOSS_BOARD: u16 = 70;
    /// Hòm thư (80–89, `mail.rs`): xem, mở, nhận, nhận hết, xoá, xoá thư không còn quà.
    pub const MAIL_LIST: u16 = 80;
    pub const MAIL_OPEN: u16 = 81;
    pub const MAIL_CLAIM: u16 = 82;
    pub const MAIL_CLAIM_ALL: u16 = 83;
    pub const MAIL_DELETE: u16 = 84;
    pub const MAIL_DELETE_SPENT: u16 = 85;
    /// Chợ trời (90–99, `market.rs`): mở, xem trang, đăng bán, mua, thu hồi, gia hạn.
    pub const MARKET_OPEN: u16 = 90;
    pub const MARKET_PAGE: u16 = 91;
    pub const MARKET_SELL: u16 = 92;
    pub const MARKET_BUY: u16 = 93;
    pub const MARKET_CANCEL: u16 = 94;
    pub const MARKET_EXTEND: u16 = 95;
    /// Đồ rơi trên đất (100–109): nhặt theo mã.
    pub const PICK_UP: u16 = 100;
    /// Pháp sư và Đổi lượng (110–119): mỗi gói mang đủ món, `u8 việc` 0 hỏi giá, 1 bắt đầu (`server/smith.rs`).
    pub const SMITH_UPGRADE: u16 = 110;
    pub const SMITH_FUSE: u16 = 111;
    pub const SMITH_SPLIT: u16 = 112;
    pub const SMITH_TRANSMUTE: u16 = 113;
    pub const LUONG_MENU: u16 = 114;
    pub const LUONG_EXCHANGE: u16 = 115;
}

/// Opcode server gửi xuống.
pub mod s2c {
    pub const WELCOME: u16 = 1;
    pub const REGISTER_RESULT: u16 = 2;
    pub const LOGIN_RESULT: u16 = 3;
    pub const PONG: u16 = 4;
    pub const ENTER_RESULT: u16 = 5;
    pub const CHARACTER_OPTIONS: u16 = 6;
    pub const CREATE_RESULT: u16 = 7;
    /// Server tự gửi sau EnterResult có nhân vật.
    pub const CHARACTER_INFO: u16 = 8;
    pub const BAG: u16 = 9;
    pub const QUESTS: u16 = 10;
    pub const NPC_SAY: u16 = 11;
    pub const QUEST_DONE: u16 = 12;
    pub const NOTICE: u16 = 13;
    pub const MAP: u16 = 14;
    pub const POSITION: u16 = 15;
    pub const MOBS: u16 = 16;
    pub const BATTLE_START: u16 = 17;
    pub const BATTLE_TURN: u16 = 18;
    pub const BATTLE_SKIP: u16 = 19;
    pub const BATTLE_END: u16 = 20;
    pub const EQUIPMENT: u16 = 21;
    pub const SHOP: u16 = 22;
    pub const BATTLE_ITEM: u16 = 23;
    pub const SKILLS: u16 = 24;
    pub const BATTLE_CAST: u16 = 25;
    /// Vật phẩm, trang bị (40–49): hiệu ứng có hạn giờ (x2 EXP), độ bền đồ.
    pub const EFFECTS: u16 = 40;
    pub const DURABILITY: u16 = 41;
    /// Chỉ các ô túi vừa đổi (thay cho gửi lại cả túi).
    pub const BAG_SLOTS: u16 = 42;
    /// Nhiều người chơi (50–59): người chơi khác cùng bản đồ, chat, bị đẩy ra.
    pub const PLAYERS: u16 = 50;
    pub const PLAYER_ENTER: u16 = 51;
    pub const PLAYER_LEAVE: u16 = 52;
    pub const PLAYER_MOVE: u16 = 53;
    pub const PLAYER_UPDATE: u16 = 54;
    pub const CHAT: u16 = 55;
    pub const KICKED: u16 = 56;
    /// Nhiệm vụ hằng ngày (60–69).
    pub const DAILY_MENU: u16 = 60;
    pub const DAILY_QUEST: u16 = 61;
    /// Boss thế giới nhiều người (70–79): máu chung, bảng công trạng, quà.
    pub const BOSS_HP: u16 = 70;
    pub const BOSS_BOARD: u16 = 71;
    pub const BOSS_REWARD: u16 = 72;
    /// Hòm thư (80–89): danh sách, nội dung, kết quả nhận, thư mới, kết quả xoá, còn thư chưa đọc.
    pub const MAIL_LIST: u16 = 80;
    pub const MAIL_CONTENT: u16 = 81;
    pub const MAIL_CLAIMED: u16 = 82;
    pub const MAIL_NEW: u16 = 83;
    pub const MAIL_DELETED: u16 = 84;
    pub const MAIL_UNREAD: u16 = 85;
    /// Chợ trời (90–99): mục và luật, một trang, đã đăng bán, đã mua, đã thu hồi.
    pub const MARKET_INFO: u16 = 90;
    pub const MARKET_PAGE: u16 = 91;
    pub const MARKET_LISTED: u16 = 92;
    pub const MARKET_BOUGHT: u16 = 93;
    pub const MARKET_CANCELLED: u16 = 94;
    /// Đồ rơi trên đất (100–109): danh sách lúc vào bản đồ, món vừa rơi, món vừa mất.
    pub const GROUND_LIST: u16 = 100;
    pub const GROUND_ADD: u16 = 101;
    pub const GROUND_REMOVE: u16 = 102;
    /// Pháp sư và Đổi lượng (110–119): giá và tỉ lệ, kết quả, menu Đổi lượng.
    pub const SMITH_QUOTE: u16 = 110;
    pub const SMITH_RESULT: u16 = 111;
    pub const LUONG_MENU: u16 = 114;
    pub const ERROR: u16 = 255;
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Frame {
    pub opcode: u16,
    pub payload: Vec<u8>,
}

#[derive(Debug)]
pub enum FrameError {
    /// Kết nối đóng đúng chỗ giữa hai gói.
    Closed,
    /// Độ dài N ngoài khoảng 2..=MAX_FRAME.
    BadLength(u32),
    Io(std::io::Error),
}

impl From<std::io::Error> for FrameError {
    fn from(e: std::io::Error) -> Self {
        FrameError::Io(e)
    }
}

pub async fn read_frame<R: AsyncRead + Unpin>(r: &mut R) -> Result<Frame, FrameError> {
    let mut head = [0u8; 4];
    match r.read_exact(&mut head).await {
        Ok(_) => {}
        Err(e) if e.kind() == std::io::ErrorKind::UnexpectedEof => return Err(FrameError::Closed),
        Err(e) => return Err(e.into()),
    }
    let n = u32::from_be_bytes(head);
    if !(2..=MAX_FRAME).contains(&n) {
        return Err(FrameError::BadLength(n));
    }
    let mut body = vec![0u8; n as usize];
    r.read_exact(&mut body).await?;
    let opcode = u16::from_be_bytes([body[0], body[1]]);
    body.drain(..2);
    Ok(Frame {
        opcode,
        payload: body,
    })
}

pub async fn write_frame<W: AsyncWrite + Unpin>(
    w: &mut W,
    opcode: u16,
    payload: &[u8],
) -> std::io::Result<()> {
    let n = 2 + payload.len();
    if n > MAX_FRAME as usize {
        return Err(std::io::Error::new(
            std::io::ErrorKind::InvalidInput,
            "gói quá lớn",
        ));
    }
    let mut buf = Vec::with_capacity(4 + n);
    buf.extend_from_slice(&(n as u32).to_be_bytes());
    buf.extend_from_slice(&opcode.to_be_bytes());
    buf.extend_from_slice(payload);
    w.write_all(&buf).await?;
    w.flush().await
}

/// Ghi dữ liệu của một gói.
#[derive(Default)]
pub struct Writer(pub Vec<u8>);

impl Writer {
    pub fn new() -> Self {
        Self::default()
    }
    pub fn u8(mut self, v: u8) -> Self {
        self.0.push(v);
        self
    }
    pub fn u16(mut self, v: u16) -> Self {
        self.0.extend_from_slice(&v.to_be_bytes());
        self
    }
    pub fn u32(mut self, v: u32) -> Self {
        self.0.extend_from_slice(&v.to_be_bytes());
        self
    }
    pub fn u64(mut self, v: u64) -> Self {
        self.0.extend_from_slice(&v.to_be_bytes());
        self
    }
    /// Chuỗi dài hơn 65.535 byte bị cắt ở ranh giới ký tự gần nhất.
    pub fn str(mut self, s: &str) -> Self {
        let mut end = s.len().min(u16::MAX as usize);
        while !s.is_char_boundary(end) {
            end -= 1;
        }
        self.0.extend_from_slice(&(end as u16).to_be_bytes());
        self.0.extend_from_slice(&s.as_bytes()[..end]);
        self
    }
    /// Các byte nguyên trạng, không có độ dài đứng trước (người đọc phải biết trước số byte).
    pub fn raw(mut self, bytes: &[u8]) -> Self {
        self.0.extend_from_slice(bytes);
        self
    }
    pub fn into_bytes(self) -> Vec<u8> {
        self.0
    }
}

/// Đọc dữ liệu của một gói; mọi lỗi (thiếu byte, chuỗi không phải UTF-8) trả `None`.
pub struct Reader<'a> {
    buf: &'a [u8],
    at: usize,
}

impl<'a> Reader<'a> {
    pub fn new(buf: &'a [u8]) -> Self {
        Self { buf, at: 0 }
    }
    fn take(&mut self, n: usize) -> Option<&'a [u8]> {
        let end = self.at.checked_add(n)?;
        let s = self.buf.get(self.at..end)?;
        self.at = end;
        Some(s)
    }
    pub fn u8(&mut self) -> Option<u8> {
        Some(self.take(1)?[0])
    }
    pub fn u16(&mut self) -> Option<u16> {
        let b = self.take(2)?;
        Some(u16::from_be_bytes([b[0], b[1]]))
    }
    pub fn u32(&mut self) -> Option<u32> {
        let b = self.take(4)?;
        Some(u32::from_be_bytes([b[0], b[1], b[2], b[3]]))
    }
    pub fn u64(&mut self) -> Option<u64> {
        Some(u64::from_be_bytes(self.take(8)?.try_into().ok()?))
    }
    pub fn str(&mut self) -> Option<String> {
        let n = self.u16()? as usize;
        String::from_utf8(self.take(n)?.to_vec()).ok()
    }
    /// `n` byte nguyên trạng (cặp với `Writer::raw`).
    pub fn raw(&mut self, n: usize) -> Option<Vec<u8>> {
        Some(self.take(n)?.to_vec())
    }
    /// Đã đọc hết dữ liệu chưa (gói thừa byte bị coi là sai).
    pub fn done(&self) -> bool {
        self.at == self.buf.len()
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[tokio::test]
    async fn a_frame_round_trips() {
        let payload = Writer::new().str("Nguyễn Văn An").u16(7).into_bytes();
        let mut wire = Vec::new();
        write_frame(&mut wire, c2s::LOGIN, &payload).await.unwrap();
        assert_eq!(&wire[..4], &((2 + payload.len()) as u32).to_be_bytes());
        let f = read_frame(&mut wire.as_slice()).await.unwrap();
        assert_eq!(f.opcode, c2s::LOGIN);
        let mut r = Reader::new(&f.payload);
        assert_eq!(r.str().as_deref(), Some("Nguyễn Văn An"));
        assert_eq!(r.u16(), Some(7));
        assert!(r.done());
    }

    #[tokio::test]
    async fn bad_lengths_are_refused() {
        let wire = 1u32.to_be_bytes();
        assert!(matches!(
            read_frame(&mut &wire[..]).await,
            Err(FrameError::BadLength(1))
        ));
        let wire = (MAX_FRAME + 1).to_be_bytes();
        assert!(matches!(
            read_frame(&mut &wire[..]).await,
            Err(FrameError::BadLength(_))
        ));
        assert!(matches!(
            read_frame(&mut &[][..]).await,
            Err(FrameError::Closed)
        ));
    }

    #[test]
    fn a_short_string_reads_as_none() {
        let mut r = Reader::new(&[0, 5, b'a', b'b']);
        assert_eq!(r.str(), None);
    }
}
