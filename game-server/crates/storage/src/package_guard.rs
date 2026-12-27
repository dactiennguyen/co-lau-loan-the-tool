//! App nguy hiểm (migration 0006, docs/rules/package-guard.md): mỗi máy có gói khớp một dòng `package_hits`. Luật, giới hạn:
//! `core::package_guard`.

use game_core::package_guard::PackageHit;

use crate::{BoxFuture, StoreError};

/// Số dòng nhiều nhất của một trang `package_hits`.
pub const PACKAGE_HITS_PAGE_MAX: u32 = 200;

/// Lọc danh sách máy (trang quản trị).
#[derive(Debug, Clone, Default)]
pub struct PackageHitFilter {
    /// `Some(true)`: chỉ máy lần gần nhất bị chặn; `Some(false)`: chỉ máy vẫn được vào.
    pub blocked: Option<bool>,
    /// Chuỗi con (không phân biệt hoa thường) của tài khoản, tên máy, mã máy, IP hay tên gói, tên nhóm; rỗng: mọi máy.
    pub query: String,
    pub limit: u32,
    pub offset: u32,
}

pub trait PackageHitStore: Send + Sync {
    /// Ghi máy `hit.device_key` lúc `now`: thay nền tảng, máy, IP, nhóm, chặn; tài khoản rỗng thì giữ tài khoản cũ; giữ lúc
    /// đầu tiên; `bump` thì cộng một vào số lần thấy (`first_at`, `at`, `hits` của `hit` bị bỏ qua).
    fn package_hit_save<'a>(
        &'a self,
        hit: &'a PackageHit,
        bump: bool,
        now: u64,
    ) -> BoxFuture<'a, Result<(), StoreError>>;
    /// Một trang máy, mới thấy trước (cùng lúc thì theo khoá), và tổng số máy khớp bộ lọc.
    fn package_hits<'a>(
        &'a self,
        filter: &'a PackageHitFilter,
    ) -> BoxFuture<'a, Result<(Vec<PackageHit>, u64), StoreError>>;
}

/// Máy khớp chuỗi tìm (đã viết thường) không: chung cho bộ nhớ và test.
pub(crate) fn matches(h: &PackageHit, query: &str) -> bool {
    if query.is_empty() {
        return true;
    }
    let has = |s: &str| s.to_lowercase().contains(query);
    has(&h.username)
        || has(&h.model)
        || has(&h.device_key)
        || has(&h.ip)
        || h.groups
            .iter()
            .any(|g| has(&g.name) || g.packages.iter().any(|p| has(p)))
}
