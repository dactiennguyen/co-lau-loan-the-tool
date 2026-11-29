//! Danh sách máy chủ (khu chơi). Tạm khai trong code, giống `GameApp.Servers` bên Unity; sau này đọc từ database.

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct ServerInfo {
    pub id: &'static str,
    pub name: &'static str,
    /// 0 bảo trì, 1 vắng, 2 đông, 3 đầy.
    pub load: u8,
    pub is_new: bool,
}

pub const SERVERS: [ServerInfo; 4] = [
    ServerInfo {
        id: "s1",
        name: "Máy chủ 1",
        load: 2,
        is_new: false,
    },
    ServerInfo {
        id: "s2",
        name: "Máy chủ 2",
        load: 1,
        is_new: false,
    },
    ServerInfo {
        id: "s3",
        name: "Máy chủ 3",
        load: 1,
        is_new: true,
    },
    ServerInfo {
        id: "s0",
        name: "Máy chủ bảo trì",
        load: 0,
        is_new: false,
    },
];

pub fn find(id: &str) -> Option<&'static ServerInfo> {
    SERVERS.iter().find(|s| s.id == id)
}
