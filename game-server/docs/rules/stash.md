# Kho đồ

Mỗi nhân vật có một kho 30 ô, mở ở Ngọc Nga (NPC 104, Làng Thanh Khê), để cất bớt đồ trong túi. Không mất phí.

Luật thuần ở `crates/core/src/stash/`, gói ở `crates/server/src/packets/stash.rs`, xử lý ở `crates/server/src/handlers/stash.rs`.
Cửa sổ của client: [docs/app/hud-windows.md](../../../docs/app/hud-windows.md#kho-đồ).

Mẫu là Kho đồ của game gốc 1.2.1 (`com.g.u.sqa`, gói `c2s/1294`, `s2c/1294`). Nhãn: **[Code]** đọc ở client gốc, **[Đo-ảnh]**
thấy trên ảnh máy, **[project đặt]** phần server mà client không cho biết.

## Luật

| Việc | Cách làm | Nguồn |
|---|---|---|
| Sức chứa | 30 ô (`stash::CAPACITY`), không mở rộng được | [Đo-ảnh] "16 / 30"; mở rộng: chưa thấy |
| Mở | Dòng "Kho đồ" của hộp thoại NPC ([npc-menu.md](npc-menu.md#dòng-server-tự-làm)). NPC nào có dòng này thì NPC đó giữ kho | NPC: [project đặt, chủ game duyệt 17/12] |
| Chỗ đứng | Cất, lấy, sắp xếp đều phải đứng cạnh NPC giữ kho, cùng khoảng cách với nói chuyện. Đi xa: "Hãy đứng cạnh NPC giữ Kho đồ" | [project đặt] |
| Món cất được | Mọi món trong túi, kể cả đồ khoá, đồ đã cường hoá, cải trang. Món giữ nguyên khoá, cấp cường hoá, hệ, phẩm chất, chỉ số, độ bền, hạn dùng. Đồ đang mặc phải tháo ra trước | [project đặt, chủ game duyệt 17/12] |
| Cất vào, Lấy ra | Dồn vào chồng cùng loại còn chỗ, rồi ô trống đầu tiên. Đủ chỗ cho cả số lượng mới làm, không thì không dời gì: "Kho đồ không đủ chỗ", hay câu túi đầy | [project đặt] |
| Chồng nhiều món | Client hỏi số lượng | [Code] |
| Sắp xếp | Chỉ kho: gộp các chồng dở, rồi dồn món về các ô đầu, giữ thứ tự, như Sắp xếp của túi. Kho trống: "Kho đồ đang trống" | [Code] nút và câu báo; cách xếp: [project đặt] |
| Món đã đổi | Gói mang mã món client đang thấy; ô không còn đúng món, hay không đủ số lượng: "Vật phẩm đã thay đổi, hãy thử lại" | [project đặt] |
| Trong trận | Không dùng được | [project đặt] |
| Phí | Không có | [project đặt, chủ game duyệt 17/12] |

Đồ trong kho không tính cho nhiệm vụ, chế tạo, Pháp sư, Chợ trời, gửi thư: lấy về túi rồi mới dùng.

Người chơi đặt mã [Khoá đồ](pin-lock.md) thì lúc đang khoá không lấy ra được; xem, cất vào và sắp xếp vẫn được.

Hạn của [cải trang](items.md#hạn-cải-trang) vẫn chạy trong kho; hết hạn thì món ở lại kho với trạng thái hết hạn, như trong túi.

## Gói

| Chiều | Opcode | Nội dung |
|---|---|---|
| C2S | 280 Stash | `u8 việc`: 1 cất vào `u8 ô túi, u32 mã món, u16 số lượng`; 2 lấy ra `u8 ô kho, u32 mã món, u16 số lượng`; 3 sắp xếp |
| S2C | 280 Stash | `u8 mở, u8 sức chứa, u8 n, n × {u8 ô, bản ghi món như Bag, u32 độ bền, u32 độ bền tối đa, u8 trạng thái hạn, u64 số}` |

- `mở` = 1: client mở cửa sổ (ngay sau dòng "Kho đồ"); server gửi thêm NpcClose để tắt hộp chờ. `mở` = 0: chỉ cập nhật.
- Trạng thái hạn: 0 đã hết hạn; 1 số ngày, chưa bắt đầu đếm; 2 hết hạn lúc `số` (ms Unix); 3 vĩnh viễn.
- Làm được: gói túi như mọi thay đổi túi khác, rồi Stash. Bị từ chối: Notice, rồi Stash đúng như server đang giữ.
- Chỉ số riêng của món trong kho: ItemDetail (150) với nơi 2, server trả ItemDetail rồi GearBonus.
- Không tăng phiên bản giao thức. Client cũ bỏ qua Stash, nên bấm dòng "Kho đồ" chỉ đóng hộp thoại. Client chỉ gửi gói 280 sau khi
  đã nhận Stash, nên không gửi nó tới server cũ.

## Lưu trữ

Bảng `stash_items` (migration 0076), cùng cột với `bag_items`. Đọc, ghi trong cùng transaction với túi (`update_player`), nên không
có lúc nào món nằm ở cả hai nơi hay mất ở giữa. Xoá nhân vật thì kho xoá theo.

## Lịch sử và trang quản trị

- Lịch sử đồ tính túi, kho và đồ đang mặc chung, nên cất vào hay lấy ra không ghi dòng nào. Nguồn của gói là `stash`.
- `GET /players/{id}` có `stash`. Tab Túi và trang bị hiện bảng Kho đồ chỉ để xem: xoá, khoá một món thì người chơi phải lấy
  về túi trước.

## Deploy

Server trước, rồi admin, rồi bản game mới. Nếu production đã lưu cấu hình `npcs` trong admin thì bản lưu thay cả mục, dòng "Kho đồ"
của `data/world.toml` không tới người chơi: thêm một dòng menu chữ đúng là `Kho đồ` cho Ngọc Nga ở màn NPC.

## Kiểm

`crates/core/src/stash/tests.rs` (luật), `tests/stash_tcp.rs` (qua TCP), `tests/stash_store.rs` (kho bộ nhớ và PostgreSQL),
`tests/vectors/protocol.txt` (byte của gói, client đọc cùng file).
