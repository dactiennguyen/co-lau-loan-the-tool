# Anh Hùng Loạn Thế

Kho này chứa bản làm lại của game (client Unity, server Rust, trang quản trị, trang web) và kết quả điều tra game gốc mà bản làm lại lấy làm chuẩn.

| Thư mục | Nội dung | Tài liệu |
|---|---|---|
| `games/` | Client Unity | [games/README.md](games/README.md) |
| `game-server/` | Server Rust: luật, giao thức, lưu trữ, API quản trị và API web | [game-server/README.md](game-server/README.md) |
| `admin/` | Trang quản trị (React) | [admin/README.md](admin/README.md) |
| `web/` | Trang web: giới thiệu, tài khoản, ủng hộ | [web/README.md](web/README.md) |
| `android-games/` | App Android Cẩm nang | [android-games/README.md](android-games/README.md) |
| `docs/app/` | Điều tra game gốc: binary, giao thức, event, dữ liệu nhân vật | [Điều tra app](docs/app/README.md) |
| `docs/remake/` | Kế hoạch và ghi chép của bản làm lại | [docs](docs/README.md) |
| `src/`, `test/`, `data/` | Mã TypeScript đọc giao thức game gốc và các lệnh xuất dữ liệu vào game | [test](test/README.md) |
| `design/` | Nguồn và công cụ vẽ art | |

Mốc app gốc là `colauloanthe.1.0.3.apk`, được nhận diện bằng hash trong [artifact](docs/app/artifact.md).

## Lệnh ở gốc repo

Cần Node.js ≥ 22.6; `npm install` một lần.

| Lệnh | Việc |
|---|---|
| `npm test` | kiểm kiểu và chạy test của `src/` |
| `npm run export:maps` | xuất bản đồ đã bắt được sang `game-server/data/maps` và client |
| `npm run export:entities` | xuất NPC, cổng, quái của bản đồ |
| `npm run export:characters` | xuất bảng tấm nhân vật cho client |
| `npm run export:items` | xuất icon và tên món |
| `npm run mob-ai`, `npm run battles` | đo cách quái chọn nước và xem lại trận đã ghi của game gốc |

App desktop nhiều nick (`app/`), server giữ key của app (`server/`) và các lệnh bot chạy nick trên game gốc đã bỏ khỏi kho ngày 23/12/2026; mã cũ nằm ở nhánh `v1`.
