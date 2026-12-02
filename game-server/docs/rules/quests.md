# Nhiệm vụ chính

Thay cho mục **Nhiệm vụ** của `README.md` (trừ đoạn Kiểm tra lúc khởi động, nay ở
[world-data.md](world-data.md#kiểm-tra-lúc-khởi-động)). Code: `crates/core/src/quests/`, `data/quests.rs`. Định dạng
`[[quest]]`: [world-data.md](world-data.md#nhiệm-vụ). Nhiệm vụ hằng ngày: [daily.md](daily.md).

Nhãn: **[Đo]** số đo trên game gốc, **[Suy luận]**, **[Đoán]**; "project đặt" là luật riêng của server này.

## Dữ liệu

Bộ hiện có là **Nhiệm vụ tân thủ (1)** và **nhiệm vụ chính 2–62** (Trở Về Thanh Khê … Công Thành Cổ Phong):
2–50, 59–62 của game gốc, 51–58 có phần điền (dưới), dựng lại từ dữ liệu đã ghi:

- `tools/quests-from-logs.py` đọc mọi gói `s2c/39` trong `captures/` và `test/fixtures*.ts` (tên, mô tả, các bước với
  tham số, số cần, NPC), cùng nhật ký của app trong `cllt.db` (lời NPC từng bước, số con, mã NPC, phần thưởng), rồi ghi
  `data/quests.json`: 45 nhiệm vụ, 204 bước, 25 bước chưa biết (phần lớn là bước 1 "Đạt cấp độ N" mà server gốc bỏ qua
  vì bot đã đủ cấp).
- 02/12: thêm `cllt.db` của app desktop (nhật ký tới nhiệm vụ 52) và trace của bot TS (`s2c/39` 0.0.7, lời NPC `s2c/34`,
  thưởng `s2c/35`); `data/quests.json` có 2–52, 55, 59–62; danh sách đọc được: `docs/app/quest-list.md`.
- `tools/world-from-data.py` nạp nhiệm vụ 2–62. Chuỗi phải liền mà 51–58 chưa bắt đủ (không nick nào đang ở đoạn đó),
  nên người dùng cho điền (02/12 tối): `FILL` của tool, `data/quests.json` vẫn chỉ có dữ liệu thật; trong `world.toml`
  mỗi nhiệm vụ có điền mang dòng chú thích "Có phần điền … bịa/đoán". Bắt được bản thật thì xoá mục trong `FILL`.
  - [Đoán] 51 (bước cuối "Báo cáo với Tướng Quân Lê Viễn"), 52 (bước 1 cấp 115, mỗi loại 20 con, bước cuối báo cáo),
    thưởng của 51, 52, 55, 62: theo khuôn các nhiệm vụ cùng vùng. Thưởng thường EXP = 7.370 + 88 × (cấp − 103), Xu khóa
    = 3.480 + 28 × (cấp − 103); nhiệm vụ kết vùng (45, 50, 59) ≈ 2,48 lần.
  - [Bịa] 53 "Phá Thủy Trại Tân Trạch", 54 "Lôi Tướng Tân Trạch" (kết vùng Tân Trạch như 49–50 kết Nguyệt Đàm: tỷ thí
    Lính Tân Trạch ×3 và Đội Trưởng Hà Bá, hạ boss Lôi Tướng, gặp Thống Lĩnh Thiết Phong), 56 "Lòng Dân Lam Lĩnh", 57 "Thú
    Dữ Núi An Viễn", 58 "Người Đứng Đầu Lam Lĩnh" (dẫn vào 59 "Sau nhiều ngày quan sát, Nguyễn Bá Dực…").
  - Tên quái trong bước khác tên trên bản đồ: `QUEST_MOB` ("Lão Thỏ Tinh" của 61 là Thỏ Tím [Đo: tham số = loại − 1];
    "Mầm Xanh" của 52 là Mầm Yêu [Đoán]).
- NPC tỷ thí chưa đánh (Lính Nguyệt Đàm, Phó tướng Trác Nham, Tướng Quân Nguyệt Đàm) có cấp, hệ đoán
  trong `GUESS`. Mã quái đã có trong `world.toml` được giữ khi nhiệm vụ mới cho mã thật của game. Bước 1 "Đạt cấp độ N" chưa thấy của 23 nhiệm vụ
  lấy cấp nội suy giữa các nhiệm vụ đã biết cấp (sau nhiệm vụ 38 thì ngoại suy) [Suy luận]; kiểm lại được với nhiệm vụ
  15: ra cấp 24 đúng như tài liệu.
- Lời NPC sau mỗi bước (`say`) là lời game gốc (`s2c/34`) [Đo]: lời của NPC trong bước (nói chuyện, đưa đồ, tỷ thí),
  không thì của người giao nhiệm vụ.

## Nhiệm vụ tân thủ

Nhiệm vụ đầu tiên của nhân vật mới trong game 1.2.0, đi kèm lớp hướng dẫn của client. "Trở Về Thanh Khê" chỉ mở khi
xong nhiệm vụ này.
Lớp hướng dẫn (lời chào, ba màn giới thiệu, bàn tay chỉ) chạy hoàn toàn trên client: [docs/app/newbie-guide.md](../../../docs/app/newbie-guide.md).

| Bước | Chữ trên khung nhiệm vụ | Xong khi (client gửi OpenPanel) |
|---|---|---|
| 0 | "Mở bảng thông tin hướng dẫn" [Đo] | mở Cẩm nang (`panel = "guide"`, byte 0) |
| 1 | "Mở bảng thông tin nhân vật" [Đo] | mở bảng Bản thân (`character`, 1) |
| 2 | "Mở bảng t…" (ảnh chỉ thấy chừng này; đang ghi "Mở bảng thông tin nhân vật") | bảng Bản thân ở tab Chỉ số (`stats`, 2) |
| 3 | "Mở bảng t…" (như trên) | bảng Bản thân ở tab Kỹ năng (`skills`, 3) |

- **Thưởng 88 kinh nghiệm, 630 Xu khóa, không có đồ** [Đo 02/12, nick phamnguyen, `captures/pn1-2026-12-02/t10.png`:
  "Bạn vừa hoàn thành nhiệm vụ: Nhiệm vụ tân thủ"]. Nhân vật cấp 1 lên cấp 2.
- Bốn bước và điều kiện từng bước: REA 1.2.0 (`com.g.u.sqe` chọn bước, `sqe.c` 0x37880ac là điều kiện xong;
  `captures/evidence-newbie-guide/report.md`). Client gốc gửi **`c2s/1194` rỗng** một lần mỗi bước (cờ bit `sqa.v`);
  bản làm lại gửi gói riêng **OpenPanel `u8 bảng`** để server kiểm đúng bảng của bước. Bảng khác bước hiện tại, mở
  lại bảng cũ hay nhiệm vụ đã xong: không đổi gì.
- Project đặt: mã nhiệm vụ 1, người giao Hương Lão Trần Bá (102). Thưởng của "Trở Về Thanh Khê" vẫn là 88 kinh
  nghiệm, 630 Xu khóa và một vũ khí, đo ở các bản trước 1.2.0 (log 14 nick: "Xong nhiệm vụ Trở Về Thanh Khê: 88 kinh
  nghiệm, 630 Xu khóa, 1 Ngư Tinh Kiếm"); bản 1.2.0 có đổi thưởng này không thì chưa đo.
- **Còn mở:** chữ đầy đủ của bước 2, 3; server gốc trả gì sau mỗi `c2s/1194` (chưa bắt gói nhiệm vụ 1); EXP trên máy
  là 37,6% sau khi lên cấp 2, còn bảng EXP của server (cấp 2: 50 → 150) cho 38/100 = 38%.

## Phần thưởng

- EXP và Xu khoá (ở đây là Xu) như game gốc [Đo].
- Nhiệm vụ 2 cho một vũ khí trong 7 loại (`one_of`). Món ngẫu nhiên chọn theo mã nhân vật và nhiệm vụ, để lần nhận lại
  sau khi túi đầy ra cùng món.
- Nhiệm vụ 3 cho bộ Hào Kiệt và Nón Lá với nhân vật nam, bộ Áo Lụa, Giày Lụa, Khăn Vòng với nhân vật nữ (`female`).
- Nhiệm vụ 4 cho Nhẫn Trơn và Dây Chuyền Trơn.
- Chỉ số đồ là giá trị hay gặp nhất trên đồ thật; game gốc có thêm một chỉ số phụ bốc ngẫu nhiên.
- **Không có thưởng điểm tiềm năng hay điểm kỹ năng.** Game gốc chỉ cho điểm khi lên cấp; 620 lần trả nhiệm vụ đều chỉ
  có EXP, Xu khoá, đồ [Đo] ([characters.md](characters.md#cấp-và-exp)).

## Các bước

| Loại bước | Chữ trong game | Xong khi |
|---|---|---|
| `level` | "Đạt cấp độ N" | nhân vật đạt cấp `level` (tự bỏ qua nếu đã đủ); giữ nhiệm vụ chờ tới khi đủ cấp, như game gốc |
| `talk` | "Nói chuyện với X", "Báo cáo với X" | nói chuyện với NPC `npc` (đứng gần) |
| `give` | "Đưa 5 Bình máu nhỏ cho Thợ Rèn" (bộ mẫu) | nói chuyện với NPC `npc` khi trong túi có đủ `count` món `item`; số đó bị trừ. Chưa đủ thì NPC nói "Cậu mới có a/b X. Đủ rồi hãy quay lại nhé." |
| `kill` | "Tiêu diệt X" | thắng `count` trận với quái `mob` |
| `reach` | "Trinh sát X", "Đến vùng đất X" | vào bản đồ `map` qua cổng (tự bỏ qua nếu đang ở đó) |
| `stat` | "Nâng điểm tiềm năng" | cộng ít nhất 1 điểm tiềm năng |
| `skill` | "Sử dụng điểm kỹ năng" | học hay nâng một kỹ năng; như game gốc, đã học kỹ năng nào từ trước thì xong ngay [Đo] |
| `damage` | "Gây 500 sát thương lên Thủ Lĩnh Sơn Tặc" | gây đủ `amount` sát thương lên quái `mob`, cộng dồn qua các trận, thắng hay thua. Boss chưa dùng chung HP giữa nhiều người như game gốc |
| `open` | "Mở bảng thông tin hướng dẫn" | client báo đã mở bảng `panel` (gói OpenPanel); chỉ Nhiệm vụ tân thủ dùng |
| `duel` | "Tỷ thí với Võ Quan Đinh Mộc", "Đánh bại X" | nói chuyện với NPC `npc` thì vào trận với quái `mob` của NPC (BattleStart có mã spawn 0); thắng `count` lần là xong (mặc định 1; nhiệm vụ 59 "Đánh bại Lính Lam Lĩnh" 3 lần [Đo]). Game gốc hỏi "Cậu đã sẵn sàng chiến đấu chưa." trước, ở đây vào trận ngay |

Quái tỷ thí không được đứng trên bản đồ: thắng quái đó ở đâu cũng tính là thắng tỷ thí (và ngược lại tính vào bước
diệt quái).

## Cách tính

Server quyết định hết; client chỉ báo việc mình làm (TalkNpc, UsePortal, OpenPanel), không bao giờ báo "đã xong".

1. Mỗi sự kiện (nói chuyện, thắng trận, vào bản đồ, lên cấp, cộng điểm, học kỹ năng) đi qua các nhiệm vụ đang làm:
   bước hiện tại khớp thì cộng tiến độ, đủ thì sang bước sau.
2. Bước đã thoả sẵn (`level` đủ cấp, `reach` đang ở bản đồ đó, `skill` đã học kỹ năng) được bỏ qua ngay.
3. Hết bước thì trả thưởng: EXP (có thể lên cấp), Xu, đồ vào túi. Túi không đủ chỗ thì nhiệm vụ chờ nhận thưởng,
   server báo "Túi đầy…"; dọn túi rồi nói chuyện với NPC giao nhiệm vụ để nhận.
4. Sau đó tự nhận các nhiệm vụ vừa đủ điều kiện (cấp, nhiệm vụ trước), như nhiệm vụ chính trong game; lặp tới khi
   không còn gì đổi (tối đa 64 vòng, phòng dữ liệu có chuỗi nhiệm vụ tự xong quá dài).
5. Nói chuyện với NPC thì phải đứng gần NPC ([movement.md](movement.md#không-có-báo-cáo-từ-xa)). Nói chuyện mà không
   khớp bước nào thì NPC trả lời và menu của mình như game gốc ([npc-menu.md](npc-menu.md)); lời nhiệm vụ có một nút OK.
6. Nhiệm vụ đã bị xoá khỏi dữ liệu thì giữ nguyên tiến độ, không làm gì.

Mỗi thao tác chạy trong `Store::update_player`: đọc nhân vật, túi, tiến độ nhiệm vụ, xử lý, rồi lưu phần đã đổi
**trong một transaction**, có khoá dòng nhân vật (`SELECT … FOR UPDATE`). Mỗi nhân vật chỉ một kết nối trong game;
khoá dòng vẫn giữ cho hai thao tác cùng lúc trên một nhân vật không mất cái nào (có test trên PostgreSQL).
