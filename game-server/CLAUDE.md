# game-server

Trước khi thêm hoặc sửa code Rust ở đây, đọc và làm theo:

- [docs/rules/code.md](docs/rules/code.md): tầng, hàm nghiệp vụ trả `GameError`, lời cho người chơi là enum (không viết câu
  trong code), số có nghĩa là enum, hàm dùng chung ở đâu, cách chuyển một nghiệp vụ cũ.
- [docs/rules/i18n.md](docs/rules/i18n.md): câu nằm ở `crates/i18n/locales/<nghiệp vụ>/vi.toml`, khoá và tham số, test.
- README.md mục "Thêm một tính năng mới": các bước cụ thể.

Xong thì chạy `cargo fmt --all --check`, `cargo clippy --workspace --all-targets -- -D warnings`, `cargo test --workspace`.
