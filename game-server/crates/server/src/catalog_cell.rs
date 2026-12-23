//! Dữ liệu thế giới đang chạy, đổi được lúc chạy khi quản trị viên áp dụng một bản sửa (`game_core::tuning`,
//! docs/rules/admin.md#cấu-hình).
//!
//! Ai cần dữ liệu thì gọi `Shared::cat()` (clone một `Arc`) rồi dùng bản đó tới hết việc đang làm: một lần mua, một gói
//! xử lý, một bước trận luôn thấy một bản thống nhất. Bản sửa chỉ đổi đồ rơi, cửa hàng, Đổi Kim, nên những thứ giữ
//! lâu từ lúc khởi động (bản đồ, quái, lịch boss) không phải đọc lại. `Ground` giữ bản `[ground]` riêng: server đặt lại
//! bằng `Ground::set_rules` sau khi nạp bản sửa đã lưu và khi admin lưu khoá `ground`.

use std::collections::BTreeMap;
use std::sync::{Arc, Mutex, OnceLock, RwLock};

use game_core::data::Catalog;
use game_core::gear::{GearRules, WingRules};
use game_core::tuning::{self, Patch};
use game_storage::{ConfigVersion, Store, StoreError};
use sha2::{Digest, Sha256};

pub struct CatalogCell {
    /// `world.toml`, không đổi.
    default: Arc<Catalog>,
    /// Bản đang chạy và phiên bản cửa hàng của nó, đổi cùng nhau dưới một khoá: phiên bản tăng mỗi lần cửa hàng hay
    /// Đổi Kim đổi; Buy so với bản lúc gửi gói Shop (`load_versioned`).
    cur: RwLock<(Arc<Catalog>, u64)>,
    /// Bản sửa đã lưu mà không áp dụng được lúc khởi động, theo `key`.
    invalid: Mutex<BTreeMap<String, Vec<String>>>,
    /// Hash SHA-256 (hex) của JSON chuẩn từng mục trong `default` (`tuning::default_canonical`), tính lần đầu cần.
    hashes: OnceLock<BTreeMap<&'static str, String>>,
}

/// Bảng dòng cánh (`costume` false) hay cải trang của `g`.
fn table_mut(g: &mut GearRules, costume: bool) -> &mut WingRules {
    if costume {
        &mut g.costume
    } else {
        &mut g.wing
    }
}

impl CatalogCell {
    pub fn new(catalog: Catalog) -> Self {
        let c = Arc::new(catalog);
        Self {
            default: c.clone(),
            cur: RwLock::new((c, 1)),
            invalid: Mutex::default(),
            hashes: OnceLock::new(),
        }
    }

    /// Dấu của mục `key` trong `world.toml` đang nạp (báo lệch world.toml, docs/rules/admin.md#báo-lệch-worldtoml):
    /// lưu kèm mỗi bản sửa (`config_versions.base_hash`); khác dấu đã lưu thì `world.toml` đã đổi sau bản sửa đó.
    /// `None` khi `key` không phải mục sửa được.
    pub fn default_hash(&self, key: &str) -> Option<String> {
        let all = self.hashes.get_or_init(|| {
            tuning::KEYS
                .into_iter()
                .filter_map(|k| {
                    let text = tuning::default_canonical(k, &self.default)?;
                    let sum = Sha256::digest(text.as_bytes());
                    Some((k, sum.iter().map(|b| format!("{b:02x}")).collect()))
                })
                .collect()
        });
        all.get(key).cloned()
    }

    /// Bản sửa đã lưu `row` (dòng mới nhất của mục) được làm trên một `world.toml` khác bản đang nạp: có dấu và dấu
    /// khác. Dòng "về mặc định" và dòng chưa có dấu (`base_hash` NULL) không tính.
    pub fn default_changed(&self, row: &ConfigVersion) -> bool {
        row.value.is_some()
            && row
                .base_hash
                .as_ref()
                .is_some_and(|h| Some(h) != self.default_hash(&row.key).as_ref())
    }

    pub fn load(&self) -> Arc<Catalog> {
        self.cur.read().unwrap_or_else(|e| e.into_inner()).0.clone()
    }

    /// Bản đang chạy cùng phiên bản cửa hàng của đúng bản đó.
    pub fn load_versioned(&self) -> (Arc<Catalog>, u64) {
        self.cur.read().unwrap_or_else(|e| e.into_inner()).clone()
    }

    pub fn default_catalog(&self) -> Arc<Catalog> {
        self.default.clone()
    }

    /// Thay bản đang chạy (đã kiểm) sau khi sửa mục `key`.
    pub fn replace(&self, next: Catalog, key: &str) {
        let mut cur = self.cur.write().unwrap_or_else(|e| e.into_inner());
        let shops = key == tuning::SHOPS || key == tuning::KIM_EXCHANGE;
        *cur = (Arc::new(next), cur.1 + u64::from(shops));
        drop(cur);
        self.invalid
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .remove(key);
    }

    /// Bản sửa `gear` đã lưu bị bỏ lúc khởi động (docs/rules/items.md#sửa-bảng-dòng): `wing`, `costume` của bản đó đọc riêng,
    /// không cần cả bản đọc được. Bảng nào tự nó hợp lệ thì server vẫn chạy đúng bảng đó (cùng số, cùng các bảng cũ); bảng tự
    /// nó lỗi thì chạy bảng của world.toml với số mới (`gear::carry`), các bảng cũ vẫn giữ để món đã có không đổi dòng. Phần
    /// không đọc được cả phần thì vẫn giữ số và các bảng cũ đọc được (`gear::salvage_history`).
    fn keep_wing_tables(&self, saved: &str) {
        let Ok(v) = serde_json::from_str::<serde_json::Value>(saved) else {
            return;
        };
        let parts = [("wing", false), ("costume", true)].map(|(k, costume)| (v.get(k), costume));
        if parts.iter().all(|(w, _)| w.is_none()) {
            return;
        }
        let mut was = self.default.gear.clone();
        let mut next = (*self.load()).clone();
        for (part, costume) in parts {
            let Some(part) = part else { continue };
            match serde_json::from_value::<WingRules>(part.clone()) {
                Ok(saved) => {
                    *table_mut(&mut was, costume) = saved.clone();
                    let mut alone = next.clone();
                    *table_mut(&mut alone.gear, costume) = saved.clone();
                    let mut out = Vec::new();
                    game_core::gear::problems(&alone, &mut out);
                    if out.is_empty() {
                        *table_mut(&mut next.gear, costume) = saved;
                    }
                }
                // Bảng đang chạy lúc lưu không đọc được: không biết dòng của nó, nhưng số của nó và các bảng cũ đọc
                // được vẫn giữ, để lần sửa sau không cấp lại số đã có món dùng.
                Err(_) => {
                    let (version, former) = game_core::gear::salvage_history(part);
                    let w = table_mut(&mut was, costume);
                    w.version = version;
                    w.former = former;
                }
            }
        }
        game_core::gear::carry(&was, &mut next.gear);
        self.replace(next, tuning::GEAR);
    }

    pub fn shop_version(&self) -> u64 {
        self.cur.read().unwrap_or_else(|e| e.into_inner()).1
    }

    pub fn invalid(&self) -> BTreeMap<String, Vec<String>> {
        self.invalid
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .clone()
    }

    /// Áp dụng các bản sửa đã lưu (dòng mới nhất mỗi mục, theo thứ tự `tuning::KEYS`). Bản nào không đọc được hay
    /// làm dữ liệu có lỗi (ví dụ món đã bị xoá khỏi `world.toml`) thì thử lại một lần sau khi các mục khác đã áp dụng
    /// (bảng EXP hạ cấp tối đa chỉ hợp lệ khi bản sửa nhiệm vụ, quái đi sau đã bỏ nội dung cấp cao); vẫn lỗi thì bỏ qua,
    /// nhớ lỗi để `GET /config` báo (trang quản trị hiện băng đỏ trên mọi trang) và ghi một dòng `error!` liệt kê các
    /// mục đang chạy mặc định; trả các câu cảnh báo để ghi log. Bản sửa áp dụng được nhưng làm trên một
    /// `world.toml` cũ hơn (`default_changed`) cũng có một câu cảnh báo: server vẫn chạy bản sửa đó, admin xem ở trang
    /// quản trị.
    pub async fn apply_saved(&self, store: &dyn Store) -> Result<Vec<String>, StoreError> {
        let rows = store.config_latest().await?;
        let mut warnings = Vec::new();
        let mut failed = Vec::new();
        for pass in 0..2 {
            let keys: Vec<&'static str> = if pass == 0 {
                tuning::KEYS.to_vec()
            } else {
                std::mem::take(&mut failed)
            };
            for key in keys {
                let Some(row) = rows.iter().find(|r| r.key == key) else {
                    continue;
                };
                let Some(text) = &row.value else { continue };
                let r = serde_json::from_str(text)
                    .map_err(|e| vec![format!("JSON sai: {e}")])
                    .and_then(|v| Patch::from_json(key, &v).map_err(|e| vec![e]))
                    .and_then(|p| tuning::patched(&self.load(), &self.default, &p));
                match r {
                    Ok(next) => {
                        self.replace(next, key);
                        if self.default_changed(row) {
                            warnings.push(format!(
                                "Bản sửa {key} (phiên bản {}) làm trên world.toml cũ: mục {} của world.toml đã đổi \
                                 sau bản sửa này, server vẫn chạy bản sửa; xem \"So với mặc định\" trên trang quản trị",
                                row.id,
                                tuning::section(key)
                            ));
                        }
                    }
                    Err(_) if pass == 0 => failed.push(key),
                    Err(problems) => {
                        if key == tuning::GEAR {
                            self.keep_wing_tables(text);
                        }
                        warnings.push(format!(
                            "Bỏ qua bản sửa {key} (phiên bản {}): {}",
                            row.id,
                            problems.join("; ")
                        ));
                        self.invalid
                            .lock()
                            .unwrap_or_else(|e| e.into_inner())
                            .insert(key.to_string(), problems);
                    }
                }
            }
        }
        // Bản sửa bị bỏ qua là server đang chạy số khác số quản trị viên đã đặt (giá cửa hàng, tỉ lệ rơi… về mặc định): một
        // dòng `error!` có đủ các mục, không lẫn trong các câu cảnh báo; trang quản trị hiện băng đỏ trên mọi trang.
        let skipped = self.invalid();
        if !skipped.is_empty() {
            let keys: Vec<&str> = skipped.keys().map(String::as_str).collect();
            tracing::error!(
                "Cấu hình: {} bản sửa đã lưu không còn hợp lệ nên bị bỏ qua, server đang chạy giá trị mặc định của \
                 world.toml cho: {}. Mở từng mục ở trang quản trị (băng đỏ đầu trang), sửa rồi Áp dụng lại.",
                keys.len(),
                keys.join(", ")
            );
        }
        let cat = self.load();
        if cat.snow_event.events_on() {
            let found = game_core::snow::limit_warnings(&cat);
            warnings.extend(found.into_iter().map(|w| format!("snow_event: {w}")));
        }
        Ok(warnings)
    }
}
