# Kế hoạch refactor client Unity (`games/`)

Dựng từ lần review code ngày 02/12/2026 trên main `aedd869f`. Kế hoạch này chưa làm. Mỗi bước làm trong một nhánh riêng và chạy lại toàn bộ EditMode. Bước nào chạm tới màn trận hoặc bản đồ thì chạy lại cả bộ so từng tick với game. Không bước nào được đổi số đo từ binary (tick, khung, toạ độ, công thức).

## Giữ nguyên

- **Chia assembly:**
  - `Games.Core`: C# thuần, `noEngineReferences`.
  - `Games.Runtime`.
  - `Games.Dev`: chỉ biên dịch khi có `UNITY_EDITOR || CLLT_MOCK`.
  - `Games.Editor` và `Games.Tests.EditMode`.
- **Mô phỏng theo tick:**
  - Các lớp trong Core (`FighterMotion`, `PieceMotion`, `BattleFlow`, `SkillScript`, `PlatformBody`…) chạy theo `GameTicker` 40 ms.
  - Phần hiển thị chỉ gọi `Step()` mỗi tick và `Present(alpha)` mỗi khung hình.
- **Hoạt ảnh tự viết bằng code** (bảng tick → khung, đổi `uvRect`):
  - Không chuyển sang Animator hay Animation clip, vì hoạt ảnh của game là bảng khung ghép nhiều mảnh, có khung bắt đầu ngẫu nhiên và đòn chen ngang.
  - Animator sẽ phá khớp từng tick, tốn RAM cho controller và tốn CPU cho mỗi object.
- **Dựng UI bằng code** (`UiKit`, `Bu`, Spec): mọi vị trí là công thức từ binary (`BattleGeometry`, các Spec), nên không chuyển cả màn sang prefab.
- **`Services` tự viết:** không thêm thư viện DI như Zenject hay VContainer.

## Có nên chia nhỏ màn hình thêm không

Không cần chia theo độ dài file. Màn lớn nhất đã được tách:

| Màn | Hiện tại |
|---|---|
| Trận | `BattleScreen` 195 dòng, `BattleController` 239 dòng, khoảng 30 view riêng (`BoardView`, `FighterView`, `EffectsLayer`, `SkillCaster`…) |
| Thế giới | `WorldScreen` 388 dòng trong 2 file partial; `MapView` 491 dòng trong 3 file |
| HUD | 27 file cửa sổ, mỗi cửa sổ một file |

Chỉ chia khi một lớp ôm nhiều trách nhiệm khác nhau. Hiện có một chỗ như vậy là `BattleStage` (bước 6).

## Các bước

| # | Việc | Lợi ích | Rủi ro lệch game |
|---|---|---|---|
| 1 | Đo RAM trên máy Android thật bằng Memory Profiler (vào bản đồ, vào trận, thoát trận) | Có số thật trước khi sửa | Không |
| 2 | Nén texture cho Android | RAM ảnh giảm khoảng 4–8 lần | Chỉ chất lượng ảnh |
| 3 | Nạp và trả asset theo id | Chỉ giữ ảnh đang dùng | Thấp |
| 4 | Gom nguồn dữ liệu vào `Services` | Một kiểu lấy service, bản phát hành không bị `null` | Không |
| 5 | Dùng lại GameObject hiệu ứng (pool) | Hết khựng do GC trong trận | Thấp |
| 6 | Tách lớp vẽ và Canvas của màn trận | Đỡ dựng lại UI mỗi khung hình | Thứ tự vẽ |
| 7 | Bỏ rác nhỏ mỗi khung hình | Ít GC | Không |
| 8 | Huỷ màn dùng một lần trong `ScreenRouter` | Trả RAM màn đăng nhập, tạo nhân vật | Không |
| 9 | Tách `SessionState` và `AppFlow` | Gọn khi làm tiếp phần mạng | Không |

### 1. Đo RAM

Ước lượng từ kích thước PNG khi nạp thành RGBA32:

| Asset | RAM |
|---|---|
| `CharacterFxArt` | ≈ 693 MB |
| `MapEntityArt` | ≈ 343 MB |
| `CharacterSheets` | ≈ 172 MB |
| `MapArt` | ≈ 156 MB |
| `BattleArt` | ≈ 115 MB |
| `HudArt` | ≈ 49 MB |

Ảnh lớn hơn 4096 sẽ bị thu nhỏ, nên số thật thấp hơn một chút. Một trận nạp đủ `BattleArt`, `CharacterSheets`, `CharacterFxArt` và `MapEntityArt`. Phải đo trên máy để chốt số trước khi làm bước 2 và 3.

### 2. Nén texture cho Android

- **Hiện tại:** hơn 1.000 file `.meta` của PNG đều có `textureCompression: 0` ở Default và không có override cho Android, nên ảnh lên máy ở dạng RGBA32.
- **Việc cần làm:**
  - Thêm override cho Android bằng một `AssetPostprocessor` trong `Games.Editor`, không sửa tay từng file.
  - Dùng ASTC 4×4 cho UI, viên cờ, chữ số và ảnh pixel nhỏ.
  - Dùng ASTC 6×6 cho sheet hiệu ứng lớn (`CharacterFxArt`, hiệu ứng kỹ năng).
  - Giữ filter và tắt mipmap như hiện tại.
- **Kiểm tra:** dùng `mock-ui` chụp màn trận, HUD và bản đồ trước và sau khi nén, so từng phần tử. Chữ số và viền khung phải không nhoè. Phần nào nhoè thì giữ không nén.

### 3. Nạp và trả asset theo id

- **Hiện tại:**
  - Mỗi nhóm ảnh là một ScriptableObject trong `Resources`, tham chiếu thẳng tới mọi texture của nhóm, rồi được giữ trong biến static. Ví dụ: [BattleArt.cs:43-45](../../games/Assets/Games/Runtime/UI/Screens/Battle/BattleArt.cs#L43-L45), [MapEntityArt.cs:124-126](../../games/Assets/Games/Runtime/UI/Screens/World/MapEntityArt.cs#L124-L126), [HudArt.cs:28-30](../../games/Assets/Games/Runtime/UI/Screens/World/Hud/HudArt.cs#L28-L30), `CharacterExtraArt`, `AttackArt`.
  - Vì vậy nạp một ảnh là nạp cả nhóm, và không bao giờ được trả.
- **Việc cần làm:**
  - Đổi ScriptableObject sang giữ đường dẫn (hoặc khoá Addressables), không giữ thẳng `Texture2D`.
  - Tách `CharacterFxArt` theo vũ khí và `MapEntityArt` theo quái hoặc NPC.
  - Thêm một service asset trong `Services`:
    - `Acquire(id)` trả texture và tăng số chỗ đang dùng;
    - `Release(id)` giảm số đó;
    - khi đóng trận hoặc đổi bản đồ thì gọi `Resources.UnloadUnusedAssets()`.
  - Bỏ các biến static `_loaded`.
  - Nối với mục 13 của [roadmap](../remake/roadmap.md) (Addressables và CDN): nếu làm mục 13 trước thì service này dùng Addressables luôn.
- **Kiểm tra:**
  - Memory Profiler sau khi thoát trận: các texture của trận không còn trong bộ nhớ.
  - Toàn bộ EditMode và bộ so từng tick vẫn đạt.

### 4. Gom nguồn dữ liệu vào `Services`

- **Hiện tại:**
  - `Auth`, `Network`, `World` đi qua `App.Services`.
  - Nguồn trận và nguồn dữ liệu bản đồ lại là biến static toàn cục ([BattleData.cs](../../games/Assets/Games/Runtime/App/BattleData.cs), [WorldData.cs](../../games/Assets/Games/Runtime/App/WorldData.cs)), do `Games.Dev` tự gán lúc khởi động ([OfflineBattleSource.cs:14](../../games/Assets/Games/Dev/OfflineBattleSource.cs#L14), [MockWorldSource.cs:11](../../games/Assets/Games/Dev/MockWorldSource.cs#L11)).
  - Bản phát hành không có `Games.Dev` nên hai biến này là `null`, và code phải tự kiểm ở nhiều chỗ ([WorldMapWindow.cs:39](../../games/Assets/Games/Runtime/UI/Screens/World/Hud/Windows/WorldMapWindow.cs#L39)).
- **Việc cần làm:**
  - Thêm `Services.Battle` (kiểu `IBattleSource`) và `Services.WorldData` (kiểu `IWorldDataSource`).
  - `Services.Create` gán bản server khi Online.
  - Khi Offline thì `Games.Dev` đăng ký bản giả qua một điểm nối có tên rõ, không còn biến static toàn cục.
  - Bản phát hành chạy Offline thì báo rõ là không có dữ liệu.

### 5. Dùng lại GameObject hiệu ứng (pool)

- **Hiện tại:** hiệu ứng tạo GameObject mới rồi `Destroy` khi xong:
  - [EffectsLayer.cs:155](../../games/Assets/Games/Runtime/UI/Screens/Battle/EffectsLayer.cs#L155), [:189](../../games/Assets/Games/Runtime/UI/Screens/Battle/EffectsLayer.cs#L189), [:207](../../games/Assets/Games/Runtime/UI/Screens/Battle/EffectsLayer.cs#L207), [:215](../../games/Assets/Games/Runtime/UI/Screens/Battle/EffectsLayer.cs#L215);
  - [SkillEffect.cs:255](../../games/Assets/Games/Runtime/UI/Screens/Battle/SkillEffect.cs#L255), [SwordEffect.cs:59](../../games/Assets/Games/Runtime/UI/Screens/Battle/SwordEffect.cs#L59), `ChainEffect`, `OrbEffect`;
  - chữ trên nhân vật ở [FighterView.cs:131](../../games/Assets/Games/Runtime/UI/Screens/Battle/FighterView.cs#L131).
- **Việc cần làm:**
  - Một pool `SheetView` theo sheet, theo cách của `SparkPool` và `FxFrames`.
  - Khi xong thì tắt và đặt lại trạng thái, không huỷ.
  - Pool tạo sẵn theo số tối đa đo được trong trận. Có thể dùng prefab mẫu cho phần này.
- **Kiểm tra:** Profiler trong một trận dài (combo, kỹ năng, nổ viên) không còn `GC.Alloc` theo hiệu ứng. Bộ so từng tick vẫn đạt.

### 6. Tách lớp vẽ và Canvas của màn trận

- **Hiện tại:**
  - Cả màn nằm chung một Canvas.
  - Viên cờ, nhân vật và hiệu ứng di chuyển mỗi khung hình, nên Unity dựng lại cả nền, khung và panel đứng yên.
  - [BattleStage.cs](../../games/Assets/Games/Runtime/UI/Screens/Battle/BattleStage.cs) gọi tay `Step`/`Present` cho khoảng 15 view, và thứ tự vẽ phụ thuộc thứ tự tạo con.
  - Mỗi viên cờ có một `RectMask2D` riêng ([PieceView.cs:20](../../games/Assets/Games/Runtime/UI/Screens/Battle/PieceView.cs#L20)), trên bàn có 64 viên.
  - Nền bàn cờ là 64 `Image` ô vuông.
- **Việc cần làm:**
  - Một interface chung cho các view có `Step()` và `Present(alpha)`. `BattleStage` giữ một danh sách theo thứ tự cố định, theo đúng thứ tự `sqmx` vẽ trong binary.
  - Các node gốc theo lớp, mỗi node một Canvas con:
    - nền, khung và panel (tĩnh);
    - bàn cờ;
    - nhân vật và hiệu ứng;
    - số, banner và đồng hồ;
    - thanh nút và hộp thoại.
  - Thay 64 `RectMask2D` bằng một mask cho cả bàn, hoặc cắt bằng `uvRect` khi viên cờ rơi vào bàn.
  - Gộp 64 ô vuông nền thành một ảnh.
- **Kiểm tra:** `mock-ui` chụp trước và sau, khác 0 pixel. Bộ so từng tick vẫn đạt.

Nhánh `fix-lunge2` đang sửa `BattleStage` (rung chỉ vùng giữa, thanh nút đứng yên). Bước này làm sau khi nhánh đó vào main.

### 7. Bỏ rác nhỏ mỗi khung hình

- **Khoá chuỗi khi lấy khung:** [BattleArt.cs:70](../../games/Assets/Games/Runtime/UI/Screens/Battle/BattleArt.cs#L70) và [:84](../../games/Assets/Games/Runtime/UI/Screens/Battle/BattleArt.cs#L84) ghép chuỗi khoá mỗi lần lấy khung. Đổi sang mảng `Sprite` tính sẵn theo sheet, hoặc khoá số.
- **Phát âm thanh:** [BattleUi.cs:109](../../games/Assets/Games/Runtime/UI/Screens/Battle/BattleUi.cs#L109) gọi `Camera.main` mỗi lần phát. Nhánh `fix-lunge2` đã đổi sang 6 `AudioSource` giữ sẵn; kiểm lại sau khi nhánh đó vào main.
- **Chữ số:** `BattleNumbers.Layout` tạo `List` mới mỗi lần đổi chữ. Dùng một list giữ sẵn.
- **Tìm âm thanh:** `BattleArt.Sound()` tìm tuyến tính. Đổi sang `Dictionary` dựng một lần.

### 8. Huỷ màn dùng một lần trong `ScreenRouter`

- **Hiện tại:** [ScreenRouter.cs](../../games/Assets/Games/Runtime/App/ScreenRouter.cs) giữ mọi màn đã mở trong một `Dictionary` và chỉ ẩn bằng `SetActive(false)`.
- **Việc cần làm:**
  - Các màn Splash, Login, Register và CharacterCreate bị huỷ khi rời màn, và trả asset của màn đó (bước 3).
  - World và Battle giữ lại.

### 9. Tách `SessionState` và `AppFlow`

- **`SessionState`:** [Services.cs](../../games/Assets/Games/Runtime/App/Services.cs) giữ cả `Session` và `Character` lẫn các dịch vụ. Tách thành `SessionState`; khi đăng xuất chỉ cần xoá nó.
- **`AppFlow`:** [GameApp.cs](../../games/Assets/Games/Runtime/App/GameApp.cs) vừa dựng service vừa điều hướng (`EnterGame`, `Logout`, `BackToLogin`, `SwitchNet`). Tách phần điều hướng ra `AppFlow` khi làm bước 3 trở đi của [kế hoạch nối client với server](../remake/client-server-plan.md).

## Thứ tự

1 → 2 → 4 → 3 → 5 → 7 → 6 → 8 → 9.

- Bước 2 và 4 nhỏ, ít rủi ro, nên làm trước.
- Bước 3 lớn nhất. Làm cùng mục 13 của roadmap nếu mục đó sắp làm.
- Bước 6 đợi nhánh `fix-lunge2` vào main.
