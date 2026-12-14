# Nhiệm vụ hằng ngày

Thay mục "Nhiệm vụ hằng ngày" của README cũ. Luật thuần ở `crates/core/src/daily/`, gói ở `crates/server/src/handlers/daily.rs` và `crates/server/src/packets/daily/`, cấu hình ở bảng `[daily]` của `data/world.toml`.

Như game gốc ([14-npc](../../../docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày)).

## Luật

- Nhận ở **Hương Lão Trần Bá** (NPC 102, Làng Thanh Khê): dòng "Nhiệm vụ hàng ngày" của hộp thoại NPC (NpcChoose) mở menu con trong cùng hộp thoại như `s2c/57` của game gốc, chọn là làm ngay ([npc-menu.md](npc-menu.md#dòng-server-tự-làm)); client Unity đi lối này. Gói riêng DailyMenu rồi DailyAction làm cùng việc. Phải đứng gần NPC (3 ô) như nói chuyện, không trong trận.
- Client Unity hiện nhiệm vụ đang giữ ở tab Phụ của khung nhiệm vụ (tên, dòng mục tiêu "Sử dụng 0/3 vật phẩm trong trận đấu" theo DailyQuest), và báo "Hoàn thành ‹tên›: ‹phần thưởng›" khi trả.
- Menu như game gốc: chưa giữ nhiệm vụ thì Nhận nhiệm vụ; đang giữ thì Hủy nhiệm vụ hiện tại, và Hoàn thành nhiệm vụ đứng trước khi đã đủ tiến độ.
- Tối đa **3 lượt mỗi ngày**, **hủy vẫn tính lượt**, mỗi lần giữ một nhiệm vụ. Ngày tính theo **giờ Việt Nam**, sang ngày mới lúc 0 giờ (`Date::today_vn`). Database lưu ngày của các lượt đã nhận, nên không cần việc chạy lúc 0 giờ. Nhiệm vụ đang giữ qua ngày vẫn giữ, chỉ số lượt về 0 (game gốc chưa đo).
- Làm xong thì về Hương Lão chọn **Hoàn thành nhiệm vụ**: nhận EXP (có thể lên cấp) và **Xu khóa** (như game gốc, dòng thưởng "590 xu khóa" của `s2c/1195` loại 2), DailyQuest loại 2. Mốc nào có `plain_xu` > 0 thì trả thêm **Xu** thường, dòng "N xu" sau dòng Xu khóa [chủ game thêm 12/12; game gốc chỉ có Xu khóa; mặc định 0 nên như gốc].
- Loại nhiệm vụ bốc đều trong các loại đang bật, theo mã nhân vật, ngày và số lượt: hủy rồi nhận lại là lượt khác, không chọn lại được lượt cũ.
- Tiến độ do server tự đếm (móc ở trận, dùng bình, nhặt đồ trên đất, Pháp sư), không quá mục tiêu. Mọi thay đổi chạy trong `Store::update_player`, nên tiến độ, EXP, Xu khóa lưu cùng một transaction.

| Loại (`kind`) | Game gốc | Tiến độ | Bộ hiện có |
|---|---|---|---|
| `xu` | 113 Nhặt xu, "Thu thập %d xu khóa từ đánh quái" | cộng Xu khóa nhặt từ đồ quái rơi trên đất ([Đồ rơi](drops.md)); Xu của trận, đồ khác không tính | bật, 500 + 50 × cấp như game gốc |
| `use_item` | 116 Sử dụng vật phẩm, "Sử dụng %d vật phẩm trong trận đấu" | mỗi lần dùng bình trong trận | bật, 3 |
| `boss` | Tiêu diệt Boss, "Tiêu diệt %d Boss" | thắng quái `boss = true` | bật, 1 (mã tạm 114) |
| `kill` | không có trong dữ liệu đã ghi; project thêm để cấu hình được | thắng quái còn cho thưởng (không thấp hơn mình quá `reward_max_gap` cấp) | không dùng |
| `upgrade` | Nâng cấp trang bị, "Nâng cấp thành công trang bị %d lần" | mỗi lần nâng cấp thành công ở [Pháp sư](smith.md) | bật, 1 (mã tạm 115) |

Mục tiêu = `count + per_level × cấp lúc nhận`. Phần thưởng theo bậc cấp lúc nhận (cấp làm tròn xuống bội số của `reward_step`, ít nhất một bậc), nội suy thẳng giữa các mốc `rewards`, ngoài khoảng thì kéo dài theo đoạn gần nhất (không âm). Mục tiêu và cấp lúc nhận lưu cùng tiến độ, nên lên cấp giữa chừng hay đổi cấu hình không làm đổi nhiệm vụ đang làm.

## Số đo

Trên nhật ký app (`captures/f3-2026-11-23`, `app/cllt.db`), chi tiết ở [14-npc](../../../docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày):

- **Phần thưởng**: nhận ở cấp 31–32 (trả ở cấp 33–36) được 727 EXP, 590 Xu khóa (3 lần); cấp 45 (trả ở 47) được 993, 700; trả ở cấp 85 được 1.740, 1.010. Bảng `rewards` là ba mốc này ở bậc 30, 40, 80 (`xu` là Xu khóa): cấp 10–19 được 195 EXP, 370 Xu khóa; cấp 60–69 được 1.367, 855; cấp 100 được 2.114, 1.165. Bậc 10 cấp và phần ngoài 30–80 là [Suy luận]; mốc 80 là của Sử dụng vật phẩm, hai mốc kia của Nhặt xu.
- **Nhặt xu** của game gốc cần `500 + 50 × cấp` Xu khóa (5 lần nhận đều khớp: cấp 31: 2.050, 32: 2.100, 44: 2.700, 45: 2.750, 70: 4.000), đếm Xu khóa nhặt từ quái (NP1: mỗi lần nhặt tiến độ tăng đúng số đó; nhặt Áo Chiến, Đá cấp 3 không tính), tức 9–22 trận thắng vì Xu khóa rơi tăng theo cấp. Server làm đúng như vậy với bảng đồ rơi ở [Đồ rơi](drops.md) (khoảng 6–16 trận thắng khi đánh quái cùng cấp).
- Sử dụng vật phẩm 3, Tiêu diệt Boss 1, Nâng cấp trang bị 1 ở mọi cấp đã gặp.

## Cấu hình

Sửa lúc chạy: khoá cấu hình `daily` của trang quản trị (cả `[daily]`, màn **Nhiệm vụ hằng ngày**, [admin.md](admin.md#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)); số dưới đây là mặc định.

```toml
[daily]
npc = 102                  # 0: không có nhiệm vụ ngày
per_day = 3
reward_step = 10
rewards = [{ level = 30, exp = 727, xu = 590 }, { level = 40, exp = 993, xu = 700 }, { level = 80, exp = 1740, xu = 1010 }]   # xu: Xu khóa; plain_xu: Xu (thiếu = 0)

[[daily.quest]]
id = 116
name = "Sử dụng vật phẩm"
text = "Sử dụng %d vật phẩm trong trận đấu"   # phải có %d, chỗ của "tiến độ/mục tiêu"
kind = "use_item"          # xu, use_item, boss, kill, upgrade
count = 3
# per_level = 0; enabled = true
```

Lúc khởi động server kiểm: NPC có thật, `per_day` 1–100, `reward_step` > 0, `rewards` tăng dần và không quá `XU_MAX`, mã trùng, `text` có `%d`, mục tiêu khác 0 và vừa cột database, có NPC thì phải có ít nhất một loại bật và một mốc thưởng.
