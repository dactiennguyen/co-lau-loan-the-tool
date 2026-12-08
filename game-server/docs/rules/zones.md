# Khu của bản đồ

Luật thuần ở `crates/core/src/zones/`; ai ở khu nào ở `crates/server/src/presence/`; gói ở
`crates/server/src/handlers/zones.rs`. Quái (`game_core::mobs::Mobs`) và đồ trên đất (`game_core::ground::Ground`) giữ
riêng cho từng cặp (bản đồ, khu) (`zones::Room`).

Mẫu là game gốc ([08-server-map-zone](../../../docs/app/events/08-server-map-zone.md#zone-list),
[06-map-mobs](../../../docs/app/events/06-map-mobs.md#đổi-khu-vực-trong-cùng-map)): `c2s/1172` → `s2c/1172`
`{khu, độ đông, số người, tối đa}`, đổi khu `c2s/1173 u8 khu`. Giao thức (c2s 180–181, s2c 180–181) là của project.

## Luật

| Việc | Luật | Nguồn |
|---|---|---|
| Số khu | 100 khu mỗi bản đồ (`ZONES`), khu 0–99 | [Đo M1, M2]; các bản đồ khác chưa đo, dùng cùng số |
| Người mỗi khu | Tối đa 20 (`ZONE_MAX`) | [Đo M1, M2] |
| Thấy nhau | Chỉ người cùng bản đồ, cùng khu: Players, PlayerEnter, PlayerLeave, PlayerMove, PlayerUpdate, PlayerLook, chat kênh bản đồ | [Đo: `s2c/1263` là người trong khu] |
| Quái | Mỗi khu một bản của mọi con quái trên bản đồ (cùng loại, cùng số con, cùng mã spawn); đánh, chết, hồi sinh riêng từng khu | [Đo: cùng loại, cùng số con mỗi khu]; giữ mã spawn thay cho mã quái theo khu: project |
| Đồ trên đất | Riêng từng khu; mỗi khu tối đa `max_per_map` món | [Đo P3: danh sách `s2c/1184` riêng từng khu] |
| Vào bản đồ (đăng nhập, qua cổng) | Khu đầu tiên còn chỗ (từ khu 0); mọi khu đầy thì khu ít người nhất. Không nhớ khu giữa hai lần đăng nhập | [Đo: đăng nhập lại về khu 0; qua cổng vào khu 1 khi khu 0 đông]; "khu đầu còn chỗ" là suy từ hai lần đó |
| Độ đông | 0 khi 0–7 người, 1 khi 8–14, 2 khi 15–20 | [Đo: 0–7 là 0, 10–13 là 1, 15–20 là 2]; ngưỡng 8 và 14: project |
| Đổi khu | Trong cùng bản đồ, giữ nguyên chỗ đứng. Khu đầy: "Khu vực này đã đủ người"; đang ở khu đó: "Bạn đang ở khu vực này"; khu không có: "Không có khu vực này"; đổi tiếp trong vòng 3 giây: "Đổi khu quá nhanh, vui lòng chờ một lát" | gói [Đo]; câu và 3 giây chờ: project |
| Trong trận | Không đổi khu ("Đang trong trận"); xem danh sách được | project |
| Boss thế giới | Một thanh máu chung cả bản đồ (không chia khu); khi boss ra hay chết, mỗi khu có người nhận Mobs của khu mình | project |
| Khu Công thành (giao thức 13) | Khu 100–255 (`SIEGE_ZONE_FIRST`) ở bản đồ của 12 châu, mỗi sứ quân khởi binh một khu, chỉ vào / ra qua NPC châu; không có trong ZoneList, không đổi khu được ("Đang trong Công thành, không thể đổi khu…"), chỉ có quái thủ thành, boss không ra ([12 châu](clan.md#12-châu)) | câu [Đo code `sqc`]; khu: project |

Sau khi đổi khu server gửi: Zone, Mobs (của khu mới), Players (người trong khu mới), GroundList (khi khu có đồ). Người ở
khu cũ nhận PlayerLeave, người ở khu mới nhận PlayerEnter. Lúc vào game và sau khi qua cổng, gói Zone đi ngay sau Map.

## Chưa có

Số khu thật của các bản đồ khác M1, M2; boss chỉ ở khu 0–9 như thông báo của game gốc ([Suy luận] trong 08); điều gì
xảy ra khi đổi vào khu đầy trên game gốc (chưa đo).
