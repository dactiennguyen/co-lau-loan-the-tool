// sqlx::migrate! nhúng thư mục migrations/ lúc biên dịch: thêm file migration mới thì phải biên dịch lại.
fn main() {
    println!("cargo:rerun-if-changed=migrations");
}
