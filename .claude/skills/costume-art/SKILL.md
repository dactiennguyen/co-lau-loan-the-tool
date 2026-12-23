---
name: costume-art
description: Draw, redraw or fix costumes (cải trang, whole-character sheets of 27 frames such as 140700 Hải Tặc, 140800 Ninja, 140900 Samurai) for the Unity remake so they match the original costumes 140200–140600. Use when the user asks to "vẽ cải trang", adds a costume, or says a costume looks "nhựa", "nhìn AI", "mờ", "răng cưa", has a wrong hand, leg, climbing or slash pose, or the hand does not hold the weapon. Covers the frame list and when the game plays each frame, the measured line / colour / shading targets, the Codex pose grids, soft.py (outline, colours, soft shading, smooth edge), weapon grip, the checks and the owner's feedback so far.
---

# Vẽ cải trang (tấm cả người)

Cải trang thay cả người: một tấm 27 khung, vũ khí và cánh vẫn vẽ thêm lên trên. Công cụ: `design/costume-art/`. Định dạng tấm và thứ tự
vẽ: [character-sprites.md](../../../docs/app/character-sprites.md). Ba bộ đã làm: 140700 Hải Tặc, 140800 Ninja, 140900 Samurai.

**Chuẩn để so là cải trang gốc 140200–140600**, không phải câu STYLE của [art-style](../art-style/SKILL.md). Câu đó đòi "highly
saturated, polished gold, bold outline"; dùng cho người thì ra đồ nhựa. Chủ đề không lấy huyền sử Việt (chủ game chọn chủ đề nước ngoài).

## 1. Nét, màu, bóng: không được "nhựa"

Chủ game chê 3 bộ đầu "các nét và màu sắc nhìn nó hơi nhựa nhựa", "nét ngoài răng cưa quá" (16/12). Số đo khung đứng:

| | Gốc 140200–140600 | Bản bị chê | Phải làm |
|---|---|---|---|
| Viền ngoài | một nét mảnh, nâu đen ấm `270704`, có bộ đỏ thẫm `450505` | đen lạnh `18141A`, hai lớp | một nét, nâu đen. Không thêm vòng viền ngoài viền đã có |
| Điểm tối (V < 0,22) | 9–26 % hình | 28–42 % | tóc, vải đen ngả xanh than, có lọn sáng |
| Độ rực trung vị | 0,27–0,61 | tới 0,74 | vàng kim ấm thay vàng chanh; tím, hồng, chàm, đỏ bớt chói |
| Bóng | chuyển mềm trong từng mảng; da có bóng đỏ nâu | mảng phẳng 31–38 % (gốc 16–28 %), da nhợt | mỗi mảng có bóng mềm một góc, sáng nhẹ góc kia |
| Mép ngoài | ~1,2 điểm bán trong suốt cho mỗi điểm viền | 0–0,76: bậc thang | làm mượt đường bao, mép chuyển dưới 1 điểm rồi để game lọc mượt |

Mềm quá cũng sai: chủ game từng chê "các nét hơi bị mờ" (13/12) và hỏi "nét có bị mượt không" khi so với 3 bộ gốc (16/12). Đo độ dốc sáng
tối (p90) **sau khi phóng 1,08 lần như trên màn**, trung bình 4 dáng: gốc viền 114–129, nét trong 99–140; bản mềm quá 79–81 và 74–87; bản
đang dùng 102–106 và 80–92. Viền nhỉnh kém gốc là giá của việc hết bậc thang (gốc lọc điểm nên sắc mà có bậc). Mốc "không dưới 100 ở viền" là mốc cũ, trước bản A dưới đây.

**Mốc mới (chủ game chọn "bản A", 16/12 tối):** cửa sổ PC nhỏ (cao ~660) thu tấm còn 0,66 lần, nét gần đen trên nền sáng lộ bậc thang, trong khi
icon i278 thu cùng mức vẫn mượt vì nét nâu xám (điểm tối 45, nhân vật 12). `warm()` trong soft.py chạy cuối: nét sang nâu ấm, mờ 0,5 điểm. Chụp trong
Unity ở bảng Bản thân, độ dốc mép p97: cửa sổ 662 từ 122–128 còn 110–113, màn 1080 từ 107–113 còn 93–95. Mờ 0,7 (bản B) thì màn 1080 nhìn mờ, không dùng.
Muốn thử thêm thì chụp cả hai cỡ: `CLLT_MOCK_SIZE=1414x662` và mặc định, kịch bản `mock-self-costume`, `-ninja`, `-samurai`.

Răng cưa có **hai** nguyên nhân, phải chữa cả hai: mép tấm cắt cứng (soft.py), và game lọc điểm (`filterMode: 0`) trong lúc phóng tấm 1,08 lần trên màn 1080. Tấm cải
trang mới phải có tên trong `LinearInPointFolders` của `TextureFilterSpec.cs` và `filterMode: 1` (`install.py` tự ghi). Soi ảnh chụp trong Unity phóng ×5, không chỉ soi tấm.

**[soft.py](../../../design/costume-art/soft.py) làm hết bảng trên bằng code**, sau khi tấm đã ghép, nên cả 27 khung cùng một cách tô. Các số:
`peel` bỏ vòng viền thừa, `shade` / `light` độ bóng và sáng, `EDGE` độ mượt đường bao, `CRISP` mép gọn lại, `SHARP` làm sắc nét trong (chặn theo màu quanh nó, không thì vàng kim thành vàng chanh);
bảng đổi màu theo sắc nằm dưới dòng `# màu`. Đừng nhờ Codex tô lại từng khung: mỗi lượt một màu, tay chân lại sai.

Vải chàm, tím sẫm có độ sáng sát ngưỡng của nét (V 0,2–0,36): phải nhận theo sắc là mảng màu (`dyed`), không thì loang đốm. Khe đen nhỏ cạnh
tai, nách không được có vệt sáng.

Luật tránh nhấp nháy giữa các khung: chỉnh màu và độ sáng **từ chính điểm ảnh** (sắc, độ sáng có sẵn), không theo cỡ hay chỗ của mảng.
Dải bóng đặt theo chiều cao mảng đã hỏng: mũ cướp biển một khung xanh, khung kế đen.

## 2. 27 khung và lúc game dùng

| Động tác | Khung | Game dùng khi | Dễ sai |
|---|---|---|---|
| 0 đứng | 0–1 | đứng yên, thở | 0.1 = 0.0 nhô 3 điểm phía trên eo (code dựng, không vẽ) |
| 1 chạy | 2–7 | chạy | vẽ 6 bước **chung một lưới**; đủ hai bàn chân ở mọi bước; tay phải duỗi ra sau nắm cán |
| 2 chém | 8–11 | chém | 2.0 vung kiếm tay giơ cạnh đầu; đúng tay phải chém; người đổ về trước |
| 3 | 12–13 | thủ, hạ người | |
| 4 nhảy, rơi, chạm đất | 14–16 | trên không | khăn, tóc không che nắm tay |
| 5 leo | 17–20 | 5.0 **bám yên**; leo lặp 5.1 → 5.2 → 5.3 | 5.0 hai tay cùng bám; 5.1 và 5.3 phải đổi tay rõ |
| 6 đứng trận | 21–23 | chờ lượt | cán vũ khí liền khối, chỗ nắm đo bằng mắt |
| 7, 8, 9 | 24, 25, 26 | bị đánh, gục, lướt | giữ đầu Codex vẽ, không dán đầu mẫu |

Nhân vật quay **trái**; tay cầm vũ khí là tay phải (tay xa người xem). Giáp vai, vòng tay chỉ có ở một bên phải theo đúng tay đó ở mọi
khung, kể cả khung quay lưng.

## 3. Quy trình

```bash
cd design/costume-art
/usr/bin/python3 pose.py ...                  # lưới dáng từ hình mẫu đứng → codex_pose.sh (chạy tối đa 4 lượt một lúc, 12 thì lỗi 504)
/usr/bin/python3 redo_pose.py tpl KEY FI      # vẽ lại một khung theo dáng tay chân của khung gốc + vòng đỏ chỗ nắm cán → codex → merge
/usr/bin/python3 posesheet.py KEY TẤM 0=.. .. # cắt lưới, ghép tấm + .meta (lưới đang dùng ghi ở đầu install.py)
/opt/homebrew/bin/python3.13 soft.py          # nét, màu, bóng, mép
/usr/bin/python3 icon.py                      # icon túi cắt từ khung đứng
/usr/bin/python3 install.py                   # chép vào games/ và data/icons
npm run export:characters
```

1. Hình mẫu đứng trước, đưa chủ game chọn. Đầu to 40–45 % chiều cao, mảng to, bỏ chi tiết dưới 3 điểm ở cỡ thật (xích, khuy, sợi tóc rời).
2. Trong prompt, tả cách tô theo cải trang gốc và gửi kèm ảnh 140200 + 140600 làm mẫu: "thin dark brown-black outline, one single line; soft
   airbrushed shadows inside every shape, warm reddish-brown shade on skin; warm antique gold, never lemon yellow; no flat plastic fills, no
   neon, no vinyl gloss".
3. Nền tách: xanh lá khi bộ có hồng hay tím, hồng khi có xanh lá. Sau khi tách, điểm mép lấy màu viền tối, không để ánh nền.
4. Codex vẽ mỗi khung hơi khác màu (viền vạt, đai, quần). Màu chuẩn là khung đứng; sửa phần lệch bằng vùng ghi trong `touch.py`.
5. Muốn đổi màu một phần: theo thang tối, giữa, sáng như `recolour.py`, giữ nét và bóng.

**Bộ mới từ 22/12 (Titan Lò Lửa 141000, Thợ Săn Rồng 141100): làm thẳng, không qua pose.py.**
```bash
/usr/bin/python3 stand.py KEY desc/KEY.txt --fierce   # hình mẫu đứng, vẽ thẳng ở mức gọn của gốc → codex_ref.sh KEY n → post.py KEY n
/usr/bin/python3 tplgrid.py KEY n                    # 5 lưới: chạy | chém + nhảy | trên không + bị đánh | đứng + đứng trận | leo
# codex_pose.sh KEY 0..4 1 (tối đa 4 một lúc) → posesheet.py KEY TẤM → soft.py KEY (chế độ nhẹ) → icon.py KEY → install.py
```
- Chủ game chê hình mẫu "hiền quá, không có nét gì đặc sắc": dùng `--fierce` (mắt sắc, một điểm nhận ra ngay). Chê "điểm nhấn ít về màu": 3 màu
  nhấn rõ, không mảng đen lớn, tóc không đen. Đổi màu một bộ đã chọn: Codex tô lại trên chính hình đó, giữ nét (ai/robot_6a–c).
- `tplgrid.py`: mọi ô lấy khung cùng số của cải trang gốc làm mẫu dáng, vòng đỏ ở khe cán (cách đã duyệt cho 3 bộ đầu, nay làm ngay từ đầu). Khung 0.1
  posesheet dựng từ 0.0 (`STAB`), đầu Codex giữ nguyên (`TPLGRID`). Sau đó đo nắm tay so với khe cán, dời bằng `NUDGE` (Titan chạy −15).
- `soft.py` đủ bước làm hỏng bộ đã vẽ theo cách tô của gốc (sắt xám ngả tím, giáp trắng ngả hồng, nhạt cả tấm): bộ trong `LIGHT` chỉ chạy `edge()`
  (bỏ vòng viền thừa, mượt đường bao) + `warm()`.
- Món đeo sau lưng (ống xả, bao kiếm, cánh nhỏ) mặt trước chỉ ló một góc: lưới leo (quay lưng) hay quên vẽ. Ghi nó vào `BACK` của
  `tplgrid.py`. Đã vẽ rồi mới thấy thiếu: cho Codex sửa thẳng trên lưới đã chốt (chỉ thêm món đó, giữ nguyên mọi thứ khác), không vẽ lưới mới
  (lưới mới mất đường nứt cam trên mũ Titan), không vẽ bằng code (ra như que pháo dán vào). Soát: đặt từng khung cạnh khung cùng số của 140200.
- Tấm chưa có món: thêm mã vào `NOT_YET` của `src/cli/export-character-sheets.ts` trước khi commit (cả asset nạp một lần, tốn RAM iOS).

## 4. Kiểm trước khi đưa chủ game

1. **Đặt cạnh đồ cũ**: 140200, 140300, 140600 và một nhân vật mặc đồ thường, cùng cỡ, trên nền xanh của map. Nhìn một lượt, bộ mới không
   được chói, đen hay phẳng hơn.
2. Phóng ×5 (NEAREST) 5 khung mỗi bộ, gồm chạy, nhảy, leo, đứng trận: mép không bậc thang, tóc đen không loang nâu, không đốm vụn.
3. Đủ 27 khung trên một bảng: cùng màu, cùng cỡ đầu, đủ hai tay hai chân, không viền đôi ở mũ và khăn.
4. Nắm tay: `gripcheck.py` đo từng khung so với khe cán kiếm gỗ 89900. Đừng nhìn bảng nhỏ rồi nói "khớp".
5. Trong Unity (bản sao `unity-mirror-pet`, không chạy ở `games/`): kịch bản `world:…+costume=TẤM`, thêm `climb=1..3` cho leo thang; cửa sổ
   `mock-self-costume`, `mock-item-costume`.

## 5. Đưa vào game

Món loại 6, ô Cải trang (`EquipSlot::Costume`), `graphic` là mã tấm trong khoảng 140000–149999. Máy chủ gửi mã tấm ở chỗ của áo, client tách ra
bằng `CostumeSpec.IsSheet`, nên không tăng giao thức. Chi tiết: [items.md](../../../game-server/docs/rules/items.md#cải-trang). Deploy máy chủ, admin và bản game.
