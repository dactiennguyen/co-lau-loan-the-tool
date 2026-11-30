# Refactor game-server thành workspace nhiều crate

Kế hoạch chia lại `game-server/` (khoảng 23.800 dòng Rust, một crate) thành các crate có ranh giới rõ. Viết ngày 30/11/2026. Mốc trước refactor: commit `e7c5f38`. **Đã làm xong cả 6 bước (30/11)**; README của `game-server/` có cấu trúc và cách thêm tính năng mới.

## Mục tiêu

- Mỗi crate một việc; compiler chặn tầng dưới gọi ngược tầng trên.
- Không đổi hành vi: gói tin giữ nguyên từng byte, database giữ nguyên migration, mọi test cũ vẫn qua.
- Comment chỉ còn những gì code không tự nói được; luật và số đo của game gốc chuyển sang tài liệu.
- Test tách khỏi code: unit test ở file riêng, test TCP ở crate test riêng.
- README hướng dẫn thêm một tính năng mới theo cấu trúc này.

## Cấu trúc

```
game-server/
  Cargo.toml          workspace
  data/               world.toml, maps/ (giữ nguyên chỗ)
  docs/rules/         luật và số đo của game gốc, mỗi tính năng một file
  crates/
    protocol/         game-protocol: Reader, Writer, opcode c2s/s2c, khung gói; đọc/ghi khung bằng tokio sau feature "io"
    core/             game-core: luật thuần, không tokio, sqlx hay giao thức
      model/          Character, BagItem, Equipped, Player… (kiểu dữ liệu chung)
      data/           Catalog đọc world.toml, chia theo phần, mỗi phần tự kiểm dữ liệu
      <tính năng>/    battle, match3, movement, layout, items, inventory, wallet, stats, quests, daily,
                      boss, ground, smith, shops, mail, market, chat, rules, rng, mobs, limits
    storage/          game-storage: trait lưu trữ theo nhóm, memory/, postgres/, migrations/
    server/           game-server (bin + lib): net, phiên, router theo opcode, handlers/<tính năng>,
                      packets/<tính năng> (tạo gói + client đọc gói cho test), tasks/, presence
  tests/              game-tests: mọi test TCP, common/, sample-world.toml
  tools/              script sinh dữ liệu (giữ nguyên)
```

Hướng phụ thuộc:

```
protocol      core
    \        /    \
     \      /    storage
      server  ----/
        |
      tests
```

`core` không phụ thuộc crate nào của project. `storage` dùng `core`. `server` dùng cả ba. `tests` chỉ dùng API công khai của `server`, `storage`, `core`, `protocol`.

## Cắt các vòng phụ thuộc hiện có

| Vòng | Cách cắt |
|---|---|
| `world.rs` cần kiểu cấu hình của boss, ground, smith, shops, daily | Kiểu cấu hình nằm trong `core/<tính năng>/config.rs`; `core/data` dùng chúng. Cùng một crate nên không thành vòng crate |
| `store.rs` cần trait của mail, market; mail, market chứa code Postgres | Luật nhận thư, mua bán ở `core/mail`, `core/market`; trait và bản bộ nhớ, Postgres ở `storage` |
| Module luật tạo gói tin (`boss`, `daily`, `ground`, `mail`, `market`, `layout`) | Phần tạo và đọc gói chuyển sang `server/packets/<tính năng>.rs`; `core` trả dữ liệu thuần |
| `boss.rs` dùng `tokio::sync::watch` | Kênh theo dõi chuyển sang `server/tasks/boss.rs`; `core/boss` chỉ còn luật và bể quà |
| `accounts.rs`, `characters.rs` gọi Store bất đồng bộ | Phần luật (kiểm form, tạo nhân vật) ở `core`; phần gọi Store ở `server/handlers` |

## Comment

| Loại | Làm gì |
|---|---|
| Luật, số đo của game gốc ("R = 6 cho +0→+1 [Đo J2]") | Chuyển sang `docs/rules/<tính năng>.md`, giữ nhãn [Đo]/[Suy luận]/[Đoán]; trong code còn một dòng trỏ tới mục đó, hay hằng số có tên rõ |
| Bất biến khó thấy (thứ tự khoá, chống trả quà hai lần, vì sao không trả món về đất khi lỗi database) | Giữ, viết ngắn |
| Kể lại code đang làm gì | Xoá; đặt tên rõ hơn nếu cần |

Doc comment của API công khai giữ một câu ngắn.

## Test

- Unit test: mỗi module có `tests.rs` riêng (`#[cfg(test)] mod tests;`), không để test trong file luật.
- Test TCP: crate `tests/` (game-tests), dùng `game_server::client` làm client.
- Trước khi dời code: thêm test chụp byte các gói chính, để chắc gói không đổi.

## Các bước

1. Test chụp byte gói tin (trên crate cũ).
2. Dựng workspace, chuyển code sang 4 crate + crate test; cắt các vòng ở bảng trên. Mọi test qua.
3. Tách unit test ra `tests.rs`.
4. Dọn comment theo bảng trên, viết `docs/rules/`.
5. Viết lại `README.md`: cấu trúc, cách chạy, giao thức, cách thêm một tính năng mới.
6. fmt, clippy, toàn bộ test (bộ nhớ và PostgreSQL), review.
