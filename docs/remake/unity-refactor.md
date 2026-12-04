# Refactor code Unity (`games/`) và đưa chữ ra JSON (i18n)

Kế hoạch dọn code C# của bản Unity: chia theo nghiệp vụ, bỏ trạng thái toàn cục, đặt tên rõ, kiểu dữ liệu rõ, tách các class quá to, và đưa mọi chữ hiển thị ra file JSON theo ngôn ngữ. Viết ngày 04/12/2026, từ một lượt review ba phần (Core, giao diện, server). Chỉ sửa `games/`; server Rust không thuộc kế hoạch này.

Quy tắc viết code mới (áp dụng ngay, kể cả trước khi refactor xong) nằm ở [games/README.md](../../games/README.md#quy-tắc-viết-code). Khi một giai đoạn xong, cập nhật cột Trạng thái dưới đây và phần Cấu trúc của README.

## Mục tiêu

- Mỗi nghiệp vụ (Thợ rèn, Chợ, Thư, Phúc lợi, Auto…) nằm trong một thư mục, giữ cả luật, gói tin, hằng số và chữ của nó.
- Không còn biến `static` đọc/ghi dùng làm trạng thái; phụ thuộc truyền qua constructor hay `App.Services`.
- Không còn tên dịch ngược (`Q`, `_w`, `S0`, `D()`) làm tên trường, hàm; tên gốc chỉ nằm trong comment.
- Trạng thái và mã là `enum`, lỗi là `enum`, không phải `int` trần hay câu tiếng Việt.
- Mỗi cửa sổ HUD là một class riêng; giao diện dựng bằng một bộ hàm chung trong `Kit`.
- Mọi chữ người chơi thấy lấy từ `Resources/i18n/<ngôn ngữ>.json` qua `L.T` / `L.F`.
- **Không đổi hành vi.** Màn hình giữ nguyên từng điểm ảnh, gói tin giữ nguyên từng byte, mọi test cũ vẫn qua.

## Hiện trạng (đo 04/12)

| Mục | Số đo |
|---|---|
| Code `Core/` + `Runtime/` (không tính test) | khoảng 66.500 dòng C# |
| `HudWindows`: một class `partial` | 37 file, 7.957 dòng; mọi cửa sổ dùng chung trường private |
| `Core/World/` | 46 file trộn Thợ rèn, Chế tạo, Phúc lợi, Quà, Thư, Chợ, Nhiệm vụ, Thú, vật lý đi lại |
| Tính năng Auto | rải ở 5 thư mục: `Ai/`, `Battle/` (AutoPlay, AutoClock, AutoSettings, MapAutoFarm), `World/AutoSeek`, `Net/` (RemoteAuto, AutoMessages), `Specs/` |
| `MapAutoFarm` | `static class`, khoảng 20 trường public đọc/ghi (`Q`, `I`, `Send`, `Toast`, `KeyUp`…) |
| Vòng phụ thuộc trong Core | Battle ↔ Ai (`BattleFlow` tự `new AutoAi()`), Battle ↔ Net (`BattleReward.Read(PacketReader)`), Battle → World, Battle → Auth |
| Trạng thái dạng `int` | `BattleFlow` 13 trạng thái `const int` + 13 cờ `bool`; cả Core chỉ có 18 `enum` |
| Lỗi dạng câu chữ | ví dụ `SmithBench.Put` trả `$"Tối đa {GridSize} viên đá"` |
| Bộ dựng UI | ba bộ song song: `UiKit`, `Hu` (`HudUi.cs`), `Bu` (`BattleUi.cs`); `Hu.Txt` 14 tham số, gọi 144 lần; `Kit` gọi ngược lên `Screens` |
| Bố cục dọc/ngang | 104 chỗ `portrait ?` và 72 chỗ `StageMode.Portrait` trong cửa sổ |
| Chữ tiếng Việt viết trong code | 1.184 chuỗi (906 câu khác nhau) ở 140 file của `Core/` + `Runtime/`; khoảng 480 trong `Specs` (đa số `const string`), khoảng 200 câu có `$"…{x}"`. `Dev/` và `Editor/` thêm khoảng 900 chuỗi dữ liệu giả, không chuyển |
| Chuỗi so khớp với chữ server | `CraftMenu.cs:57` (`"Bậc " + Roman[i]`), `AutoActions.cs:151` (`"Được đi tiếp"`), `ClanWindow.cs:198` (`"Chủ soái"`): **không được dịch** |
| Test | 145 file, khoảng 1.115 `[Test]`; `dotnet/Tests` (test không cần Unity) **đang hỏng**: 423 lỗi biên dịch vì 68 file test dùng `UnityEngine`/`Runtime`. `dotnet/Core` vẫn biên dịch được |

## Nguyên tắc khi làm

- **Mỗi giai đoạn một worktree** dưới `.claude/worktrees/`, gộp vào main sớm. Chỉ gộp khi người dùng bảo; chỉ commit khi người dùng nói commit.
- **Test Unity chạy trên mirror** bằng `.claude/skills/mock-ui/scripts/unity-tests.sh` (xem `.claude/skills/mock-ui/REA.md`), không bao giờ chạy trong project `games/` đang mở.
- **Mốc so sánh**: trước giai đoạn đầu, chụp UiMock mọi màn ở cả dọc và ngang (giai đoạn A). Mỗi giai đoạn sau chụp lại và so từng điểm ảnh; khác ở đâu phải giải thích được hoặc sửa.
  - Ảnh: `captures/refactor-baseline/{ngang,doc}`, danh sách kịch bản `screens.txt`, mặt nạ nhiễu `mask-{ngang,doc}` (gộp các lần chụp cùng logic). So: `pixdiff.py check <mốc> <mặt nạ> <ảnh mới>` (skill `mock-ui`). Dáng nhân vật trong trận (khung động tác) và viền sáng chạy quanh ô đồ (`ItemSlotFx`) không ổn định giữa các lần chạy: các vùng đó nằm trong mặt nạ. Có commit khác đổi giao diện trên `main` thì chụp lại `main` làm mốc mới (giữ lần chụp cũ làm `{ngang,doc}-*` và gộp vào mặt nạ). Unity đôi khi crash native ở luồng vẽ UI giữa lượt chụp (thiếu `mock.txt`): chạy lại lượt đó. Chụp một phần danh sách thì màn sau mang trạng thái của màn trước: luôn chụp đủ `screens.txt`.
  - Logic: `games/dotnet/IlCompare/ilcmp.sh <rev-trước>` so IL của Core, Runtime, Dev theo vị trí; đổi tên thuần ra `differences: 0`. Bước dời file, đổi namespace (giai đoạn D) dùng `ilcmp.sh --ignore-namespace <rev-trước>`: ghép kiểu theo tên đơn giản (kiểu lồng `Ngoài+Trong`), thành viên theo tên + chữ ký, kiểu trong IL và chữ ký cũng so theo tên; thứ tự file, thứ tự kiểu không còn quan trọng, đổi tên thì hiện ra là khác.
- **Dời file luôn kèm `.meta`** (`git mv a.cs b.cs; git mv a.cs.meta b.cs.meta`) để giữ GUID. Không tạo file `.meta` tay.
- **Namespace theo thư mục**: `Core/Smith/` → `Games.Core.Smith`. Đổi namespace trong cùng bước dời file.
- **Đụng độ với session khác**: giai đoạn D và H chạm rất nhiều file. Làm lúc không có session nào đang sửa HUD/Core, giữ nhánh sống ngắn, gộp ngay.
- **Không đổi**: mọi số đo đã đối chiếu với binary (chỉ dời chỗ, không đổi giá trị); `MobSpeedScale` 0,75; byte gói tin.
- **Mỗi bước nhỏ phải biên dịch và qua test** trước khi sang bước tiếp; không gom nhiều giai đoạn vào một lần gộp.

## Cấu trúc đích

```text
Assets/Games/
  Core/                         C# thuần, noEngineReferences
    Common/                     Rng, Clock, GameText, kiểu dùng chung (Element, Quality, ItemId…)
    Text/                       L (bảng chữ), TextTable (đọc JSON), ServerTextSpec (chữ của server, không dịch)
    Net/                        chỉ phần chung: NetClient, Transport, Packet, PacketRouter, Opcodes, Frame
    Items/                      ItemCatalog, ItemKinds (phân loại đá, trang bị…), WornLook
    Map/                        PlatformBody.*, MapData, MapSpawn, PathPlanner, MoveState, GroundDrop
    Battle/
      Rules/                    BattleFlow + các phần tách ra, BattleModels, SkillTargets, BattleResult
      Presentation/             BattleFx, BoardFx, OrbSwarm, ScreenShake, SoundMixer, CritVibration…
      Net/                      BattleMessages, RemoteBattleSession, BattleWireMapper
    Match3/  Ai/  Auth/  Skills/  Art/
    <Nghiệp vụ>/                Smith, Craft, Mail, Market, Welfare, Quest, Pet, AutoFarm, Shop, Lucky,
                                GiftCode, Friends, Privilege, Chat…; mỗi thư mục:
      <Tên>.cs                  luật thuần (vd. SmithBench, chia strategy theo chế độ)
      <Tên>Spec.cs              hằng số, số đo (không có chữ hiển thị)
      <Tên>Messages.cs          đọc/ghi gói
      Remote<Tên>.cs            phiên Online (đăng ký handler, giữ state)
      <Tên>Error.cs             enum lỗi (nếu có)
  Runtime/
    App/                        GameApp, Services, NetConfig, nạp bảng chữ
    UI/
      Kit/                      MỘT bộ dựng UI (TextStyle, Img, Nine, Txt), TabStrip, ScrollList<T>, UiNode
      Framework/                UiScreen
      Screens/<Màn>/            màn lớn (World, Battle, Login…)
        World/Hud/              HudWindows (router), HudWindowBase, HudChrome (HudWindowBase cần WorldHud/HudState
                                của Screens, Framework không được phụ thuộc Screens nên không đặt ở Framework/)
        World/Hud/Windows/<Nghiệp vụ>/
                                <Tên>Window.cs (class riêng, kế thừa HudWindowBase), <Tên>Geo.cs (bố cục
                                dọc/ngang), <Tên>ViewModel.cs
      Specs/                    chỉ số đo dùng chung nhiều màn
  Tests/EditMode/<Nghiệp vụ>/   test theo nghiệp vụ, tên <Class>Tests.cs
  Resources/i18n/vi.json        bảng chữ tiếng Việt (gốc)
```

Hướng phụ thuộc: `Runtime → Core`; trong Core, nghiệp vụ → `Common`, `Text`, `Net`, `Items`; `Battle/Rules` không biết `Ai` (nhận `IBattleAdvisor`), không biết `Net`. `Kit` không biết `Screens`.

## Các giai đoạn

| # | Giai đoạn | Rủi ro | Cần xong trước | Trạng thái |
|---|---|---|---|---|
| A | Lưới an toàn | thấp | — | xong 04/12 |
| B | Đổi tên cho dễ đọc | thấp | A | xong 04/12 |
| C | Bỏ trạng thái static | vừa | A | xong 04/12 |
| D | Chia Core theo nghiệp vụ, cắt vòng phụ thuộc | vừa (nhiều file) | B, C | xong 04/12 (D1 dời file, D2 cắt vòng) |
| E | Kiểu rõ (enum trạng thái, enum lỗi, Element, Quality) | vừa | D | xong 04/12 (E1 kiểu, E2 lỗi/SmithBench/nullable) |
| F | i18n: chữ ra JSON | thấp–vừa | D, E | xong 04/12 (F1 hạ tầng + Specs, F2 màn + test chặn) |
| G | Một bộ dựng UI, component dùng chung | vừa | F | xong 04/12 |
| H | Tách HudWindows, mỗi cửa sổ một class | cao | G | đang làm (H1a xong) |
| I | Tách BattleFlow, RemoteBattle | cao | A, E | xong 04/12 (3 trận thật bằng battle-probe) |

### A. Lưới an toàn

1. Sửa `games/dotnet/Tests`: chỉ include các file test không dùng `UnityEngine`/`Runtime`/`Dev`/`Editor` (hay chuyển test thuần Core vào `Tests/EditMode/Core/` và include thư mục đó). `dotnet test` phải chạy xanh.
2. Gom fake `IBattleStage` đang viết lại ở 5 file (`BattleFlowTests:26`, `AutoAiTests:432`, `NetBattleTests:24`, `NetAutoTests:32`, `BattleBoardFix03Tests:16`) thành `Tests/EditMode/Support/FakeStage.cs`.
3. Chụp UiMock mọi màn, cả dọc và ngang, lưu làm mốc (ngoài repo, ví dụ `captures/refactor-baseline/`, gitignore).

Xong khi: `dotnet test` xanh, Unity EditMode xanh, có bộ ảnh mốc.

### B. Đổi tên

- Trường, hàm dịch ngược → tên theo nghĩa: `ResultDialogModel` (`_w, _x, _y, _z, Q, R, S0, T, U, V, N, K, L` ở `BattleResult.cs:146-154`), `PieceMotion.A/B/P/Q`, `SkillStage.D()/E()`, biến `w24` (`SkillScript.cs`), `MapEntities` A/B/C/D, `GroundDrop` A/B. Tên gốc giữ trong `/// <c>sqxx.Q</c>`.
- Bỏ 31 alias một chữ (`using T = …Spec.Text`).
- Viết tắt khó hiểu: `Hu`, `Bu`, `_mk`, tham số `s/c/f/w` trong hàm dài.
- Test đặt tên theo đợt sửa → theo nghiệp vụ: `Fix789*Tests`, `VerifyFixV2/V3`, `BattleAreaCFixTests`, `HudFix02Tests`, `BattleBoardFix03Tests` → gộp vào `<Class>Tests` tương ứng.
- Partial `UiMock.Fix07/Fix08b/Board03/Hud02/Map01` → tên theo màn.
- Sửa 9 link chết tới `docs/rules/*.md` và `HudCheckinSpec.cs:5` (trỏ `HudPanels.cs` không còn). Comment dài toàn địa chỉ `0x…`: chuyển bằng chứng sang docs, comment giữ một câu "vì sao" và một link.

Chỉ đổi tên, không đổi logic. Xong khi: test xanh, ảnh khớp mốc.

### C. Bỏ trạng thái static

- `MapAutoFarm` → `sealed class AutoFarmController` (instance), nhận `IAutoTransport` (thay `Send`, `Toast`, `KeyUp`, `PathWalking`, `StopPathWalk`). Không cần `IClock`: mọi hàm đã nhận `now`. `GameApp` giữ một bộ cho cả tiến trình (như biến static cũ, `EndSession` reset); `WorldScreen.Auto.cs` cắm transport của mình vào (`GameApp.PlugAuto`) thay vì gán delegate.
- Tương tự: `AutoPlay.Settings` (→ `AutoFarmController.Play`, `HudState.AutoConfig`, tham số `BattleFlow`), `AutoAi.Tree`/bộ nhớ (→ `AiMemory` của `BattleScreen`), `MapSpawn.Saved/FacingRight` (→ `ReturnPose` của `WorldScreen`), `PathPlanner.LastFailure` (→ `out`), `MapAttack.Frame` (→ `MapTicks` của `GameTicker.Main`), `WorldScreen.OfflineElder` và các nguồn giả khác (→ `OfflineMocks`), `WelfareWindow._welfareScroll`, `WelfarePortraitTabs._welfarePageW`.
- `WorldData.Source` (service locator, 31 chỗ dùng), `BattleData.Source`, `ShopData`, `SmithSource`, `CraftSource`, `MapEvents.Source` → `GameApp.Services` (`WorldData`, `BattleSource`, `Offline`).
- Test không còn ghi đè biến toàn cục: dùng `FakeAutoTransport` (`Tests/EditMode/Support/`) và instance riêng mỗi test.

Xong khi: trong `Core/`, `Runtime/` không còn trường `public static` thiếu `const`/`readonly` (trừ bảng chữ `L` và `App.Services`); test xanh.

### D. Chia Core theo nghiệp vụ

1. Dời file theo [Cấu trúc đích](#cấu-trúc-đích), mỗi nghiệp vụ một lần (Smith, rồi Craft, Mail/Market, Welfare, Quest, Pet, AutoFarm, Map, Battle). `Spec`, `Messages`, `Remote*` của nghiệp vụ dời theo. Namespace đổi theo thư mục. Đã làm (D1, một lần cho mọi nghiệp vụ): bảng dời file ở [unity-refactor-d-map.md](unity-refactor-d-map.md).
2. Cắt vòng phụ thuộc:

   | Vòng | Cách cắt |
   |---|---|
   | Battle → Ai (`BattleFlow.cs:68` `new AutoAi()`) | `Battle/Rules` định nghĩa `IBattleAdvisor`; `Ai` cài đặt; `BattleFlow` nhận qua constructor |
   | Battle → Net (`BattleReward.Read(PacketReader)`, `BattleResult.cs:27`) | Đọc gói chuyển sang `Battle/Net/BattleMessages` |
   | Luật chọn ô kỹ năng trong `RemoteBattle.cs:501-546` | Chuyển sang `Battle/Rules/SkillTargets` |
   | `MapAutoFarm` dùng `Net.AutoMessages` | Qua `IAutoTransport` (giai đoạn C) |
   | Battle → World (`BattlePet`), Battle → Auth (`BattleModels`) | Kiểu dùng chung chuyển xuống `Common` hay `Items` |
   | `CharacterInfo` (`Character/CharacterMessages.cs:6`) dùng như model khắp nơi | Tách `Character` (model) khỏi bản đọc gói |
   | `SmithBench.IsStone` | Chuyển sang `Items/ItemKinds` |

   Đã làm (D2): cách cắt từng vòng, bảng phụ thuộc giữa các thư mục và các vòng còn lại ở [unity-refactor-d-map.md](unity-refactor-d-map.md#giai-đoạn-d2-cắt-vòng-phụ-thuộc).

3. Tuỳ chọn khi đã ổn: mỗi nghiệp vụ lớn một `.asmdef` để trình biên dịch chặn phụ thuộc ngược.

Xong khi: không còn `Core/World/`; không file nào trong `Battle/Rules` `using Games.Core.Ai` hay `Games.Core.Net`; test xanh.

### E. Kiểu rõ

- Trạng thái: `enum BattleState` (thay `const int Fill = 0, Swap = 1…` ở `BattleFlow.cs:42`), `enum AutoFarmPhase` (gộp `BattleFlowSpec.AutoStop.Idle` và `AutoFarmSpec.Phase.Off` đang trùng nghĩa), các chỗ "state là int" còn lại.
- Dữ liệu game: `enum Element` (Hỏa 1, Lôi 2, Thủy 4; giá trị giữ đúng số trên gói), `enum Quality`; `Fighter` bỏ sentinel `Element = -1` và hai mảng song song `Skills`/`SkillLevels` (gộp thành mảng struct).
- Lỗi: `SmithBench.Put` và các hàm trả câu tiếng Việt → trả `enum <Tên>Error`; câu chữ sinh ở giai đoạn F bằng khoá `"<nghiệp vụ>.error.<tên>"`.
- `SmithBench`: mỗi chế độ (Upgrade, Fuse, Pair, Spirit) một strategy, thay `switch Mode` ở mọi property (`SmithBench.cs:78-134`).
- Mảng `public static readonly T[]` (131 chỗ) → `IReadOnlyList<T>`; Dictionary/HashSet public → `IReadOnlyDictionary`/`IReadOnlyCollection`.
- DTO đọc từ gói: `readonly struct` hay trường `readonly`.
- Bật nullable cho Core (đã xong D cả Core): cả assembly bằng `Core/csc.rsp` (Unity) và `dotnet/Core` (`<Nullable>enable</Nullable>`), không thêm `#nullable` từng file.

Chia hai bước: **E1** trạng thái, dữ liệu game, mảng `IReadOnlyList`, DTO `readonly`; **E2** enum lỗi, strategy của `SmithBench`, `#nullable enable`.

Xong khi: test xanh, ảnh khớp, byte gói không đổi (test vector).

### F. i18n: chữ ra JSON

**Quyết định (04/12):**

- Khoá **đặt theo tính năng**, chữ thường, phân cấp bằng dấu chấm: `<nghiệp vụ>.<chỗ>.<tên>`, ví dụ `smith.tab.upgrade`, `smith.error.grid_full`, `welfare.checkin.claim`, `common.button.ok`. Chữ dùng ở nhiều nơi để dưới `common.`.
- Tham số **có tên**: `"Tối đa {max} viên đá"`, gọi `L.F("smith.error.grid_full", ("max", 9))`. Không dùng `{0}`.
- `vi.json` là gốc, nằm trong `Resources` (luôn có trong bản build, làm bản dự phòng). Ngôn ngữ khác thêm sau, có thể tải qua Addressables.

**Bước:**

1. Hạ tầng
   - `Core/Text/L.cs`: `L.T(key)`, `L.F(key, params (string, object)[])`, `L.Use(TextTable)`. Thiếu khoá: lùi về `vi`, vẫn thiếu thì trả chính khoá (dễ thấy trên màn).
   - `Core/Text/TextTable.cs`: đọc JSON lồng nhau thành bảng phẳng `"smith.tab.upgrade" → "Nâng cấp"`. Core không dính Unity: nhận `string` JSON.
   - `Runtime/App`: nạp `Resources/i18n/vi.json` lúc khởi động, gọi `L.Use`.
   - Test: (a) mọi khoá gọi trong code có trong `vi.json`; (b) không có khoá thừa; (c) placeholder của mọi ngôn ngữ khớp `vi`; (d) JSON hợp lệ, không trùng khoá.
2. Chuyển `Specs` (khoảng 480 chuỗi): `public const string TabUpgrade = "Nâng cấp"` → `public static string TabUpgrade => L.T("smith.tab.upgrade")`. Nơi gọi giữ nguyên. 3 chỗ `case "…":` viết lại thành `if`/bảng.
3. Chuyển chữ viết thẳng trong `Runtime/UI/Screens` (khoảng 490), `MailMarketText`, `AccountRules`, `GameConnection`, `AutoActions`, `LuckyBoard`, `RemoteWorldSource`, `GameApp`, `ContentCache`. Câu `$"…{x}"` → `L.F`.
4. Chuỗi so khớp chữ server (`"Chủ soái"`, `"Được đi tiếp"`, `"Bậc "`…) → `Core/Text/ServerTextSpec.cs`, comment "chữ của server, không dịch". Về lâu dài server nên gửi mã số.
5. Test chặn: quét `Core/`, `Runtime/`; chuỗi có dấu tiếng Việt ngoài comment, `[Tooltip]`, log và `ServerTextSpec` là test đỏ.

Ngoài phạm vi: chữ server gửi (tên vật phẩm, lời NPC, nhiệm vụ, thông báo) vẫn tiếng Việt cho tới khi server có i18n; `Dev/`, `Editor/` không chuyển.

Khi thêm ngôn ngữ thật: `en.json`, chọn ngôn ngữ trong Cài đặt (lưu `HudPrefs`), font dự phòng cho bộ chữ khác (Thái, Trung…), chụp UiMock từng màn tìm chữ tràn khung (bố cục đang đo theo chữ tiếng Việt).

Xong khi: test chặn xanh, ảnh khớp mốc (chữ y hệt).

### G. Một bộ dựng UI

- Gộp `UiKit`, `HudUi` (trước là `Hu`), `BattleUi` (trước là `Bu`) thành một builder trong `Kit`; chữ nhận `TextStyle` (record: cỡ, màu, đậm, căn, viền…) thay 14 tham số vị trí.
- `Kit` không `using Games.UI.Screens` (`UiWait.cs:4`, `UiKit.Dialogs.cs:71-84`, `UiKit.cs:459` dùng `HudPrefs`): phần cần dùng chung dời xuống `Kit`.
- Component: `TabStrip` (thay vòng dựng tab ở Welfare, Self, Market, Clan, Titles, BachHo, Quests, BaoDien, WorldChat, Widgets), `ScrollList<T>`, `UiNode.ClearChildren()` (thay `Clear` ở `HudWindows.Widgets.cs:206`, vòng tay ở `WelfareWindow.cs:59-66`, `Destroy` chép ở 7 file).
- Bố cục dọc/ngang: mỗi cửa sổ một struct geometry chọn một lần theo `StageMode` (mẫu `SmithGeo` ở `SmithWindow.cs:92`), thay `portrait ? a : b` từng dòng.

Xong khi: chỉ còn một bộ hàm dựng; ảnh khớp mốc.

### H. Tách HudWindows

Chia ba bước:

- **H1: tách cơ học.** Mỗi cửa sổ thành một class `<Tên>Window : HudWindowBase` (cùng đường dẫn file, giữ `.meta`), state riêng dời vào class; `HudWindows` chỉ còn router (một đối tượng mỗi cửa sổ, hàm một dòng chuyển tới). Không đổi điểm ảnh, tên GameObject, cây node, số đo, khoá chữ. H1a: khung (`HudWindowBase`, `HudChrome`, router) + cửa sổ nhỏ; ba lượt song song làm phần còn lại.
- **H2:** `Bind`/cập nhật tại chỗ, bỏ `.Find("…")`, interface thay Online/Offline, `CheckinCalendar`, view-model (các mục dưới).
- **H3:** `WorldScreen`/`WorldHud`.

Quy tắc của H1 (cho mọi lượt tách):

- Hàm dựng và màu không trạng thái dùng chung nằm ở `Hud/HudChrome.cs` (`static class`, thành viên `internal`). File cửa sổ và file `partial class HudWindows` còn lại có `using static Games.UI.Screens.HudChrome;`, nên thân hàm giữ nguyên chữ. Hàm static chỉ một cửa sổ dùng thì nằm trong cửa sổ đó.
- `HudWindowBase` (`Hud/HudWindowBase.cs`): constructor nhận `HudWindows host`; `Host`, `Hud` (đọc state bằng `Hud.State` như thân hàm cũ); `Begin`, `Dialog(…)`, `Win(…)`, `Close()`, `Current`, `CurrentRoot`, `Press`, `HudToast` chuyển tới host. `Begin`/`Dialog`/`Win` của base ghi cửa sổ là chủ gốc đang mở; `HudWindows.Close` gọi `OnHide()` của chủ trước khi huỷ gốc (cả khi mở cửa sổ khác hay dựng lại chính nó).
- Gọi sang cửa sổ khác luôn qua host (`Host.ItemInfo(…)`, `Host.BaoDien()`), không giữ đối tượng cửa sổ khác: cửa sổ chưa tách vẫn là `partial`, và các lượt tách không phụ thuộc nhau.
- Hàm dùng chung cần state của host (`ClosePopup`, `ClosePopupNamed`, `KeepScroll`, `MailView`/`MarketView`, state Bản thân và `RetrySelf`): thành hàm `internal` của host, cửa sổ gọi qua `Host.X(…)`; không thêm thành viên vào `HudWindowBase`.
- `UiMock` gọi thành viên của `HudWindows` bằng reflection theo tên (`UiMock.Craft.cs` `CraftPut`, `UiMock.Smith.cs` `SmithPut`, `UiMock.Shop.cs` `ShopAsk`, `UiMock.Newbie.cs` `_repickSkill`, `AddPoint`): trình biên dịch không bắt, thiếu là lỗi lúc chụp. Dời thành viên nào thì sửa luôn chỗ reflection (gọi qua forwarder `internal` hoặc trỏ sang cửa sổ).
- `OnHide` chạy cả khi cửa sổ tự dựng lại (`Begin` → `Close`): đăng ký gì thì đăng ký sau khi dựng khung. HUD bị huỷ không qua `Close()` thì `OnHide` không chạy: H2 phải lo trước khi dùng `OnHide` để gỡ đăng ký dịch vụ sống lâu.
- `Close()` của base đóng gốc đang mở, kể cả khi cửa sổ không phải chủ (lớp phủ như `WhisperBox`): đóng riêng lớp phủ thì huỷ node của nó.
- Router (`HudWindows.cs`): trường `readonly <Tên>Window _x;`, tạo trong constructor, API cũ thành hàm một dòng (`public void Zone() => _zone.Open();`), cả ba khối xếp theo tên cửa sổ. Hàm static public mà test dùng (vd. `ChannelColor`) dời theo cửa sổ sở hữu, sửa lời gọi trong Runtime/Tests/Editor/Dev. Ba khối của router xếp theo tên nên ba lượt song song chắc chắn xung đột ở đó: chỉ là thêm dòng, gộp tay.

Mục tiêu sau H1:

- `HudWindowBase` (có từ H1a, đã có `OnHide`): vòng đời `Open`, `Close`, `Bind(viewModel)`, `OnShow`/`OnHide` gỡ đăng ký đối xứng.
- Mỗi cửa sổ một class giữ state riêng, làm lần lượt, mỗi cửa sổ một lần gộp: Smith, Craft, Welfare (+ PortraitTabs), Self, AddPoint, Market, Mail, MailSend, Shop, Settings, Clan, Titles, Ranking, Quests, BachHo, BaoDien, Friends, WorldChat, Whisper, Community, Events, Privilege, TopUp, FirstCharge, Zone, WorldMap, Guide, Menu, ItemInfo, Auto. `HudWindows` chỉ còn mở/đóng.
- Bỏ `.Find("…")` (27 chỗ): giữ tham chiếu view.
- Cập nhật tại chỗ bằng `Bind(state)` thay vì huỷ và dựng lại cả trang khi có gói mới (`WelfareWindow.cs:55-87`, `RetrySelf` ở `HudWindows.cs:70-87`). Bước này có thể đổi cảm giác (vị trí cuộn, focus): người dùng thử tay.
- Bỏ phân nhánh Online/Offline trong UI (`is RemoteSmith` `SmithWindow.cs:438`, `is RemoteCraft` `CraftWindow.cs:272`, `is RemoteWorldSource` `WorldScreen.cs:313,523`, `ItemInfoWindow.cs:104`): service khai báo hành vi qua interface. Ánh xạ `ItemRow → ItemStack` (`SmithWindow.cs:442-456`) chuyển về Core.
- Lịch điểm danh đang chép đôi (`WelfareWindow.cs:192-219` và `:525-531`) → `Core/Welfare/CheckinCalendar`.
- `HudState` (`HudState.cs:8-55`) → view-model theo nghiệp vụ.
- `WorldScreen.*` và `WorldHud.*` (cùng chia một state): tách theo cùng cách sau khi HudWindows xong.

Xong khi: `grep -l "partial class HudWindows"` chỉ còn file router; ảnh khớp; người dùng đã thử tay các cửa sổ có `Bind`.

### I. Tách logic trận

- `BattleFlow` (701 dòng) chỉ điều phối; tách `TurnClock` (đồng hồ, thanh thời gian), `HintTimer`, `AutoDriver`, `ResultQueue`, phần nhịp hoạt cảnh. Ba hàm `Change`, `RunIdle`, `Run` (77–82 dòng) chia nhỏ. ~13 cờ `bool` gom vào state rõ.
- `RemoteBattle` (574 dòng) → `RemoteBattleSession` (máy trạng thái, dòng 23-410) và `BattleWireMapper` (`ToStart`, `Result`, `Reward`, dòng 415-574).
- Kiểm tra: test trận hiện có + đánh thật một trận thường, một trận tính giờ (Luyện Ngục hay Bạch Hổ), một trận Auto.
- Ba trận thật cần xem (chưa đánh):
  - Trận thường: lượt quái đầu chờ khoảng 1 s rồi mới đi, các lượt sau đi ngay; gợi ý nước hiện sau 10 s đứng yên, mỗi lượt một lần;
    nước sai đổi lại; bình tốn một lượt (còn lượt thêm thì vẫn lượt mình); hết giờ lượt (30 s) thì mất lượt; đồng hồ số dừng lúc diễn
    nước và chạy lại khi về chờ nước; hết trận hiện hộp kết quả đúng EXP/Xu, HP sau trận.
  - Trận tính giờ (Luyện Ngục/Bạch Hổ): thanh thời gian chạy liền từ lúc vào trận (không chờ màn rải viên), đòn quái 25–31 s trừ máu
    ngay kể cả lúc nước mình đang diễn (đòn tới giữa lúc chờ kết quả thì áp sau nước đó), đồng hồ đếm lại sau mỗi đòn, nước của mình
    không đặt lại đồng hồ; đòn hết trận đặt lại thanh thời gian, đồng hồ số giữ; không có biển lượt.
  - Trận Auto: bật Tự động thì chờ khoảng 0,7–1,4 s (và tới 2,65 s sau kết quả nước trước) rồi tự đi; uống bình máu một lần mỗi trận;
    server từ chối (Notice) thì lượt đó không thử lại kỹ năng/bình; bấm tắt cho trận này thì dừng ngay; Auto map đánh liền trận kế.

Xong khi: test xanh, ba trận thật chạy đúng.

## Nhật ký

| Ngày | Giai đoạn | Commit | Ghi chú |
|---|---|---|---|
| 04/12 | — | — | Viết kế hoạch |
| 04/12 | A | (commit này) | `dotnet/Tests` xanh (310 test; 81 file dùng Unity liệt kê trong csproj, `Net*` để cho `NetTests`), CI job `net` chạy nó. `NetTests` trước đây bỏ sót `NetVectorTests.Smith/Craft.cs` (partial): đã thêm, 116 test xanh với server thật. Fake `IBattleStage` chép ở 9 file → `Tests/EditMode/Support/FakeStage.cs` (`FakeStage`, `RemoteFakeStage`). Unity EditMode 1.276 test, 0 lỗi. Ảnh mốc UiMock: `captures/refactor-baseline/{ngang,doc}` (135 kịch bản + `all`) |
| 04/12 | B | (commit này) | Tên dịch ngược → tên theo nghĩa (`ResultDialogModel`, `PieceMotion`, `SkillStage`, `MobWalker`, `GroundDrop`, `MapAutoFarm.Q/I` → `StatusText/StoppedAtMs`…, tên gốc trong `///`); bỏ khoảng 99 alias một chữ; `Hu` → `HudUi`, `Bu` → `BattleUi`; 21 file test theo đợt sửa (`Fix789*`, `VerifyFix*`, `*Fix0x*`…) chia vào 62 file `<Class>Tests` (251 test dời, thân không đổi); UiMock `Fix07/Fix08b/Board03/Hud02/Map01` → `MapSpawn/ResultBox/BattleBoard/HudStates/MapPlaces` (tên kịch bản giữ); 7 link `docs/rules` chết sửa. Kiểm: `ilcmp.sh` 0 khác biệt (công cụ mới); dotnet/Tests 415 (thêm 105 test cũ tách khỏi file dùng Unity), NetTests 116 với server thật (`A_potion_in_a_server_battle…` hỏng 1/3 lần, chập chờn, Core không đổi); Unity 1.276/0 lỗi; UiMock 0 màn khác ngoài vùng nhiễu. Còn: khoảng 170 link `#mục` trỏ tới tiêu đề không còn (cần viết lại docs) |
| 04/12 | C | (commit này) | `MapAutoFarm` → `AutoFarmController` (GameApp giữ cả phiên, `IAutoTransport` nối qua màn bản đồ; `EndSession` vẫn đặt lại); `AutoPlay.Settings` → `AutoFarmController.Play`; `AutoAi.Memory` → `AiMemory` (BattleScreen giữ), `AutoAi.Tree` thành thuộc tính; `MapSpawn.*` → `ReturnPose` (WorldScreen giữ); `MapAttack.Frame` → `MapTicks` trên `GameTicker.Main`; `PathPlanner.LastFailure` → tham số `out`; `WorldData/BattleData.Source`, `ShopData.Offline`, nguồn Smith/Craft/MapEvents/Auto/Elder/Lucky giả → `OfflineMocks.Registered` (chỗ Games.Dev đăng ký) chép vào `Services.Offline/WorldData/BattleSource`; trường bố cục Phúc lợi/Cài đặt, `SelfWindow.OpenedTab`, `SplashScreen._loaded`, `BattleStage.Vibrate` thành trường của đối tượng. Giữ: bộ nhớ tạm ảnh đã nạp, `StageSize.ScreenOverride` (mock), giá trị của cả tiến trình (`GameTicker.Main`, `GameClock`, `GameInput`, `GameContent`, `CrashReports`, lớp phủ chờ). Thời gian sống không đổi. Kiểm: dotnet/Tests 415, NetTests 116 với server thật, Unity 1.279/0 lỗi (thêm 3 test của Cổng xoáy trên `main`), UiMock 135 màn × 2 chiều so với `main` trước C: 0 màn khác ngoài vùng nhiễu (mốc mới = `main` 009ba754; 9ce06a53 sau đó chỉ đổi mock M15) |
| 04/12 | D1 | (commit này) | Dời 166 file của Core (`World/` 48, `Specs/` 54, `Battle/` 30, `Net/` 34) theo nghiệp vụ, bảng ở [unity-refactor-d-map.md](unity-refactor-d-map.md); `Core/World/`, `Core/Specs/` bỏ; `Net/` còn 12 file mạng chung; `Battle/` chia `Rules` (6), `Presentation` (28), `Net` (3); thư mục mới `Common`, `Map`, `AutoFarm`, `Character`, `Chat`, `Craft`, `Daily`, `Friends`, `GiftCode`, `Lucky`, `Mail`, `Market`, `Open`, `Pet`, `Players`, `Privilege`, `Quest`, `Shop`, `Smith`, `Welfare`. Namespace theo thư mục; chỉ sửa `using` (thêm theo kiểu thật sự dùng, bỏ `using` mới mà IDE0005 báo thừa), tên đầy đủ `Games.Core.<cũ>.X` trong code và alias. Hai chỗ tên trùng namespace, viết tên có tiền tố (alias trong namespace trái `.editorconfig` `outside_namespace`): `BattleFlow.cs` 7 lời gọi `Rules.X` → `Match3.Rules.X` (`Rules` giờ là namespace `Battle.Rules`), `BattlePet.cs` kiểu `Pet` → `Pet.Pet` (2 chỗ). `.editorconfig` (đường dẫn `MapData.cs`) và đường dẫn trong docs sửa theo. Kiểm: `ilcmp.sh --ignore-namespace 3495a9e5` 0 khác biệt (1.521 kiểu; chế độ mới, thử đổi một hằng số thì báo 2 chỗ); dotnet/Tests 415, NetTests biên dịch được; Unity 1.279/0 lỗi (25 bỏ qua). Còn cho D2: vòng `Battle.Rules` ↔ `Ai`, `AutoFarm` (`AutoPlayConfig`), `Battle.Net` (`RemoteBattleSpec.TimedKind`), `Battle.Presentation`; `BattleResult` dùng `Net`; `Craft` ↔ `Smith`, `Map` ↔ `Quest` (`PathPlanner` dùng `QuestPathSpec`), `Map` ↔ `Players` (`MapAttack` dùng `MapPlayer`), `Art` ↔ `Map` (`CharacterMotion` dùng `PhysicsSpec`) |
| 04/12 | D2 | (commit này) | Cắt vòng phụ thuộc của Core, chi tiết ở [unity-refactor-d-map.md](unity-refactor-d-map.md#giai-đoạn-d2-cắt-vòng-phụ-thuộc). `Battle/Rules` giờ chỉ dùng `Common`, `Match3`, `Skills` (và `Items` qua `Common`): `IBattleAdvisor` + `AutoChoice` ở `Rules`, `AutoAi` cài đặt, `BattleFlow` nhận advisor qua constructor (bỏ thuộc tính `Ai`; `BattleController` và test tạo `new AutoAi()`, vòng đời và `AutoPlayConfig`/`AiMemory` như cũ); `AutoPlay.cs` (`AutoPlayConfig`) dời `AutoFarm` → `Battle/Rules`, `AutoAiSpec.Levels` và `DefaultPieceOrder` sang `AutoPlaySpec`; `StepPacer`, `BattleBoardSpec` dời `Presentation` → `Rules`; `TimedKind`, `SecondMs`, hằng đếm lượt và hằng chờ phép (`CastWait`, `DropTicks`) sang `BattleFlowSpec`/`BattleFlow`; `BattleReward.Read` → `BattleMessages.Reward`; luật chọn ô kỹ năng → `Battle/Rules/SkillTargets` (+3 test); `BattlePet` dời sang `Pet`; `CharacterRecord`, `Appearance`, `ClanTag` → `Common/CharacterRecord.cs`; `CharacterInfo` và các dòng model tách sang `Character/CharacterModels.cs` (giữ tên), `ItemStatLines` sang `Items`; `SmithBench.IsStone` → `Items/ItemKinds.IsStone`; `PathPlannerSpec` (từ `QuestPathSpec`) cắt `Map` ↔ `Quest`; `PlayerLabel` sang `MapPlayer` cắt `Map` ↔ `Players`; `CharacterMotion` dời `Art` → `Map`. Còn lại: `Craft` ↔ `Smith` (chung menu NPC và chữ, cần thiết kế lại), `Map` → `Daily` (`RemoteWorld` giữ nhiệm vụ ngày, cần `RemoteDaily` riêng), `Character` → `Quest` chỉ là cref. Kiểm: `ilcmp.sh --ignore-namespace bab0371e` 110 khác biệt, đều giải thích được (thân hàm dời giống hệt; lời gọi trỏ chỗ mới; hằng số dời; cctor dời theo mảng; `callvirt IBattleAdvisor`; đánh số lambda `SmithBench`); dotnet/Tests 418 (415 + 3), NetTests biên dịch được; Unity 1.282/0 lỗi (25 bỏ qua) |
| 04/12 | E1 | (commit này) | Enum mới (số giữ đúng số của binary/gói): `BattleState` (`Battle/Rules`, thay 15 hằng `BattleFlow.Fill…NoMove`, `Gone = -1`), `AutoFarmPhase` (`AutoFarm`, thay `AutoFarmSpec.Phase`; gộp `BattleFlowSpec.AutoStop.Idle = 0`, vì nó chỉ dùng làm pha tắt của `AutoFarmController.Phase`), `Element` (`Common`: None 0, Fire 1, Thunder 2, Water 4), `Quality` (`Common`: None −1, Common 0, Rare 1, Precious 2, Epic 3; `ItemSpec.Quality.None` bỏ, mặc định vẫn −1), `MobState` (`Map`, Ready/Fighting/Dead), `DropPhase` (`Map`, Rest/Up/Down), `AutoChoiceKind` (`Battle/Rules`, None/Skill/Item/Swap). `Fighter.Element` kiểu `Element` (sentinel −1 → `Element.None`; mọi phép thử cũ là `> 0` hay `IndexOf(Elements) < 0` nên -1 và 0 cùng nghĩa); `Skills`/`SkillLevels` → `FighterSkill[]` (`readonly struct { Id, Level }`), thứ tự đọc không đổi; `OfflineBattle` dùng `Array.FindIndex` thay `Array.IndexOf` (với mảng struct, `IndexOf` không báo lỗi biên dịch mà luôn trả −1). Ép kiểu ở chỗ đọc/ghi gói. 127 dòng `public static readonly T[]` (138 khai báo) của Core → `IReadOnlyList<T>` (mảng lồng → `IReadOnlyList<IReadOnlyList<T>>`), còn 0; 6 Dictionary/HashSet public → `IReadOnlyDictionary`/`IReadOnlyCollection`; `Common/ReadOnlyLists` (`IndexOf`, `Copy`, `CopyTo`) thay `Array.IndexOf`/`Clone`/`Array.Copy`. DTO `readonly struct`: `ZoneRow`, `WorldMapRow`, `OpenFeeRow`, `OpenResultRow` (thêm constructor, thứ tự đọc giữ), `LuckyCard`, `WelfareGiftItem`, `CraftInput`; class DTO (Battle*Info, MobInfo…) giữ vì reader gán từng trường có điều kiện, mock và test dựng bằng object initializer. Chưa đổi (ghi lại cho sau): `BattleTarget.Element`/`BattleStartInfo.Element` và hệ của item/người/quái (int, −1 = không biểu tượng, item trộn với bit `elementBits`), `FighterMotion.State`, `PlayerInfo/PlayerTrack.State`, `PetAnimator` Mode/State, `State` mốc Phúc lợi, `QuestPath.Kind`, `BattleStart.Kind` (gói), `LuckyResult.Mode`, `MailHeader/WelfareRow.Status`, `DailyNews.Kind`, `AutoStatus.Kind/Code`, pha của `GemFlight`. Kiểm: dotnet/Tests 418, NetTests biên dịch được, Unity 1.285/0 lỗi (25 bỏ qua), không trùng GUID |
| 04/12 | E2 | (commit này) | Enum lỗi thay câu tiếng Việt trả về từ Core, chữ hiển thị giữ nguyên qua một hàm mỗi nghiệp vụ (tên thành viên khớp khoá `<nghiệp vụ>.error.<tên>` sau này): `SmithError` + `SmithErrorText.Of(e, gridSize)` (None, NothingPlaced, ItemChanged, AlreadyPicked, NotSuitable, TransmuteNeed, GridFull, FuseGridFull, NotUpgraded, Enough, NotEnough), `CraftError` + `CraftRefusal` (thiếu Băng Tâm mang số) + `CraftErrorText`, `AccountError` (15 lỗi đăng ký/tạo nhân vật) + `AccountErrorText`, `AttributeError`, `MailError`, `AutoFarmError` (`Of(e, level)`), `QuestPathError` (`QuestPath.Tick` trả `out QuestPathError`). Chưa đổi: `WelfareBox`/`LuckyBoard` (chuyển tiếp chữ server), `CharacterOptions.Check`, chữ trong `AuthService` (tên trùng, chưa chọn hệ, hết phiên), `ServerUri`, `PathPlanner` (chỉ debug), `SkillRules.Message`. `SmithBench` tách strategy trong `SmithBench.Modes.cs`: `WindowRules` (Job/Title/Prompt/GridSize, cờ, `Put`, `TakeResult`) với `UpgradeRules` (Upgrade/Careful/Transmute/Split), `FuseRules`, `PairRules` (Đổi hệ, Ghép nhẫn), `SpiritRules : PairRules` (Khai/Tẩy/Phóng sinh); `switch` mode còn một chỗ ở `WindowRules.For`, mode lạ về Nâng cấp như cũ; `SmithBenchTests` (+27) giữ từng giá trị cũ. Nullable cả assembly Core: `Core/csc.rsp` `-nullable:enable` (Unity) + `dotnet/Core` `<Nullable>enable</Nullable>`; khoảng 60 file chỉ thêm `?`; `= null!` cho DTO luôn gán khi tạo (`Session`, `SmithPlaced.Item`, `MobOption.Outcome`, `PathSearch.Node`); 28 chỗ `!` đều là bất biến đã kiểm ngay trước; `CharacterRecord.appearance` thành `Appearance?`. Còn 2 cảnh báo cố ý: `AutoSeek.cs:71`, `QuestPath.cs:118` truyền `feed` có thể null vào `PathSearch` (Tick kiểm `feed != null` nhưng `PathSearch` sẽ NRE; mọi chỗ gọi đều truyền khác null). Runtime/Dev/Tests chưa bật nullable. Kiểm: `ilcmp.sh` 125 khác biệt, đều là chữ ký enum lỗi, kiểu strategy, lời gọi Runtime, hai vòng `if (x != null)` bọc ngoài (`MailSend`, `ItemStatLines.Write`), lưu null trong constructor do `= null!`, thuộc tính Nullable; không có `?` kiểu giá trị lỡ thêm. dotnet/Tests 445, NetTests biên dịch được; Unity 1.312/0 lỗi (25 bỏ qua), cảnh báo CS86xx 724 → 2, không trùng GUID |
| 04/12 | I | 354d7dab | `BattleFlow` 719 → 656 dòng, chỉ còn máy trạng thái; tách (`Battle/Rules`): `TurnClock` (mốc lượt, độ dài lượt, thanh thời gian trận tính giờ, cờ giữ đồng hồ một lần, luật dừng đồng hồ khi đổi trạng thái), `HintTimer` (giữ RNG có seed, chỉ gợi ý rút số), `AutoDriver` (bật/tắt, tắt cho trận này, đếm ngược, RNG tự chơi, `NextWait` = `AutoWait` cũ, mốc kết quả, `RejectedThisTurn`, `Decide` ghi `PotionTaken` trước khi gửi bình, `Observe`), `ResultQueue` (hàng đợi kết quả, `Abort`, `HeldBlow`), `BattlePacing` (`DropTicks`, `DropRows`, `SpawnStarts`, `CastWait`, `TurnWait`, `TurnBanner`, `TurnSound` dời từ `BattleFlow`, thêm `DropWait`, `Follows` = bảng 7 trạng thái chỉ đi tiếp, `ClockRuns`), `IBattleStage` ra file riêng. `Change` → `Change` + `Enter`/`EnterClear`/`EnterTurn`; `Run` → `RunFill`/`RunSwap`/`RunInput` + `Follows`; `RunIdle` → `StartCast`/`ApplyActive`/`NextAfterResult`. 12 cờ `bool` riêng → `TurnClock` (`_clockSet`, `_keepTimer`), `HintTimer` (`_hinted`), `AutoDriver` (`_rejectedThisTurn`, `Auto`, `AutoStopped`), enum riêng `TurnNotice` None/Waiting/First/Seen (`_turnKnown`, `_firstTurn`, `_waiting`), `MoveRequest` None/Awaiting/Rejected (`_awaiting`, `_rejected`; hai cờ không bao giờ cùng bật); còn 3 cờ có tên rõ (`_turnOpen`, `_turnLost`, `_casting`). API public của `BattleFlow` giữ nguyên trừ các hàm tĩnh dời sang `BattlePacing`. `RemoteBattle` → `RemoteBattleSession` (`git mv`, GUID giữ; pha `Phase` enum thay 4 hằng `int`) + `BattleWireMapper` (`PlayerId`, `MobId`, `ToStart`, `MobSkills`, `Fill`, `Result`, `ItemResult` mới (từ `OnItem`), `BlowResult`, `Reward`, `Stats`). Thứ tự lời gọi `IBattleStage`, rút RNG, gói gửi không đổi (35 lời gọi stage như cũ; chuyển trạng thái chỉ dời 7 nhánh đi tiếp vào `Follows`). Test mới `Tests/EditMode/Battle/` (+27): `TurnClockTests`, `HintTimerTests`, `ResultQueueTests`, `AutoDriverTests`, `BattlePacingTests`, `BattleWireMapperTests`; test cũ chỉ đổi tên gọi (`BattleFlow.X` tĩnh → `BattlePacing.X`, `RemoteBattle` → `RemoteBattleSession`/`BattleWireMapper`), không đổi giá trị. Kiểm: dotnet/Tests 472 (445 + 27), NetTests biên dịch được (chưa chạy với server thật); Unity 1.339 test, 1.314 qua, 0 lỗi, 25 bỏ qua (`BattleReplayTests`, `BattleFlowTests` xanh không đổi giá trị); không trùng GUID. Chờ: ba trận thật (thường, tính giờ, Auto). Ba trận thật 04/12 bằng `.claude/skills/mock-ui/scripts/battle-probe.sh` (server cục bộ trong bộ nhớ, nick thử mới; `games/Assets/Games/Editor/BattleProbe*.cs`, REA.md mục 9), bằng chứng `captures/battle-probe/run7` + `run9-timed`: trận thường (gợi ý 10 s một lần, đổi sai đổi lại, bình mất lượt/giữ lượt thêm, hết giờ mất lượt, đồng hồ chỉ chạy ở Input, hộp kết quả khớp server), trận tính giờ Luyện Ngục (thanh chạy từ đầu trận, đòn 25–31 s, trừ HP ngay, đòn giữa nước đi áp sau nước, thanh về 0 sau mỗi đòn, đòn kết thúc) và Tự chơi 3 trận liền đều PASS; chưa tạo được ở server cục bộ: lượt quái đầu chờ 1 s, biển "Đang đợi đối thủ", đòn đến trước kết quả nước, không thử lại sau Notice (đã so code với trước I: như nhau) |
| 04/12 | F1 | 4de3a54f | Hạ tầng: `Core/Text/L` (`L.T`, `L.F` tham số tên `{max}`/`{n:N0}`, `L.Use(bảng, vi)`; thiếu khoá lùi về `vi` rồi trả chính khoá; chưa ai gọi `Use` thì tự đọc `Assets/Games/Resources/i18n/vi.json` trên đĩa, nên Editor ngoài Play Mode, UiMock, test EditMode và `dotnet test` thấy đúng chữ), `TextTable` (JSON lồng → khoá phẳng, tự viết, báo lỗi khoá trùng/lá không phải chuỗi), `TextList`/`TextMap` (bảng hằng theo khoá, đọc chữ mỗi lần lấy, thay `string[]`/`Dictionary<int,string>`), `Runtime/App/TextLoader` (`RuntimeInitializeOnLoadMethod` BeforeSceneLoad, `Resources/i18n/vi`). `vi.json` 472 khoá. Specs: khoảng 320 `const string` của 35 file `*Spec` (Core + `Runtime/UI/Specs`) → `static string X => L.T(…)`, 20 bảng chữ → `TextList`, `ItemSpec.TypeNames` → `TextMap`, hàm có số (`GridFull`, `IceLack`, `Level`, `Optional`, `PotentialPlus`…) và `AutoFarmSpec.Status.FreeFormat` (`string.Format {0}`) → `L.F`; `HudWorldMapSpec.Region` giữ khoá (`NameKey`, `Name` đọc bảng). Lỗi E2: `Smith/Craft/Account/Attribute/Mail/AutoFarm/QuestPathErrorText.Of` → `L.T("<nghiệp vụ>.error.<tên>")`/`L.F` (thêm khoá riêng cho lỗi dùng chung chữ với lời nhắc). `ServerTextSpec`: nút menu Pháp sư/Chế tạo, loại trang bị (`GearTypes`), "Bậc " (`CraftMenu`), "Được đi tiếp" (`AutoActions`), "Chủ soái"/"Tinh binh" (`ClanWindow`), "Bạch Hổ" (gầm vào trận); `SmithSpec`/`CraftSpec` giữ tên cũ trỏ về đó. Tham số mặc định từng là chữ `const` (`UiKit.Notice/Confirm/Ask/Loading`, `UiScreen.Loading`, `UiWait.Show`, `ChatDialog.Open`, `ItemInfoWindow.Ask`) → `null` + `??=`; `SmithBenchTests` `[TestCase]` truyền khoá. Test mới `Tests/EditMode/Text/TextTableTests.cs` (15): đọc JSON, khoá trùng, `L.Format`, khoá thiếu, (a) khoá trong code có trong `vi.json`, (b) không khoá thừa, (c) placeholder mọi ngôn ngữ khớp `vi`, (d) JSON hợp lệ, khoá đúng dạng. Mọi chữ trong `vi.json` đã so với chuỗi gốc ở HEAD (không khác byte). Chưa chuyển (F2): chữ viết thẳng ở `Screens/`, `MailMarketText` (trừ 4 lỗi), `ShopRules`, `AccountRules`, `GameConnection`, `AutoActions` (cả regex mô tả kỹ năng: chữ server), `LuckyBoard`, `SmithMenu` (gốc Offline), `CharacterOptions.Check`, `ClanTag.RoleNames`… Kiểm: dotnet/Tests 460 (445 + 15), Core 0 cảnh báo mới, NetTests biên dịch được; Unity 1.327/0 lỗi (25 bỏ qua); UiMock chưa chụp |
| 04/12 | F2 | (commit F2) | Chuyển chữ viết thẳng còn lại của `Core/` + `Runtime/` (khoảng 620 chuỗi ở 70 file): `Runtime/UI/Screens` (47 file), `MailMarketText` (giờ trước, câu hỏi Chợ/Thư, tìm/xếp), `GameConnection`/`NetClient`/`NetRequests`/`ServerUri`/`Frame.ToString` (lý do đóng kết nối hiện ở "Mất kết nối máy chủ: …"; tham số mặc định `Close`/`Disconnect` → `null` + `??=`), `AuthService`, `RemoteAuthService` (`UnreachableText` thành thuộc tính, `SplashSpec.ConnectFailed` theo), `CharacterOptions.Check`, `ClanTag.RoleNames` (`TextList`), `RemoteWorld` (Hoàn thành …), `LuckyBoard`, `CraftBench` ("% thành công" thành một câu `L.F`), `ItemCatalog` (tên/chỉ số dự phòng), `WelfareBox.NothingReady`, `AutoPieces`, `RemoteMarket.BoughtText`, `RemoteWorldSource` (dùng lại `self.stat.*`), `GameApp`, `WelfareView`. `vi.json` 473 → 908 khoá (+435); khoá trùng nghĩa dùng lại (`item.type.*` cho tên ô đồ, `battle.settings.*` cho Cài đặt, `item.info.*` cho dòng giới tính/cấp, `common.button.*`, `common.error.not_connected/bag_full/not_enough_xu/lost_connection`). Câu ghép bằng `+` chuyển thành một mẫu `L.F` khi cả câu nằm trong một biểu thức (giữ đúng dấu cách, ví dụ `"{merit}  (góp {donated} / {max})"`, `"Người gửi: {sender}    {time}"`), phần rời nhau (thoả thuận đăng ký, chữ màu) giữ từng khúc. `ServerTextSpec` thêm: `Shop.MenuShops` (tên dòng menu → mã cửa hàng, từ `ShopRules.Known`), `Skill` 14 mẫu regex mô tả kỹ năng của `AutoActions`, `Smith.Greeting`/`MenuUpgradeRoot`/`MenuFuseRoot` (menu Offline của `SmithMenu` chép cây nút của server, các nút con đã ở đây). Test chặn mới `Tests/EditMode/Text/HardcodedTextTests.cs` (4 test): tự tách chuỗi C# 9 (thường, `@`, `$`, `$@`, chuỗi trong lỗ `{…}`, bỏ comment, ký tự đơn, dòng `#…`, giải `\uXXXX`), xét ngữ cảnh qua các ngoặc bao quanh; không tính đối số log (`Debug.Log*`, `CrashReports.Log`, `Crashlytics.Log*`), `[Tooltip]`/`[Header]`, `ServerTextSpec.cs`; lời ngoại lệ (`throw`, `new …Exception(…)`) chỉ được tiếng Việt ở 16 file (đọc bảng chữ, file dữ liệu đi kèm, giải mã gói, bất biến bàn cờ), thêm 6 chuỗi lẻ (`PathPlanner` lý do tìm đường, `ContentCache.Error` 3 câu, `BattleViewSpec.DesyncLog`, tên GameObject `NpcDialog (cũ)`), mỗi mục một lý do; mục không còn dùng là đỏ. Mọi chữ mới của `vi.json` so với chuỗi gốc ở HEAD: 395 khớp nguyên văn, 40 câu ghép đọc lại từng chỗ. Kiểm: dotnet/Tests 491 (487 + 4), NetTests biên dịch được; Unity 1.359 test, 1.334 qua, 0 lỗi, 25 bỏ qua, không trùng GUID; UiMock 2 hướng 135/135, chỉ nhiễu đã biết (battle-fall, smith-spirit-done) |
| 04/12 | G | (commit G) | Một bộ dựng trong `Kit` (`partial class UiKit`): `Screens/World/Hud/HudUi.cs` → `Kit/UiKit.Stage.cs` (`git mv`, GUID giữ; đặt vị trí `Put`/`PutPortrait`/`At`/`Box`/`CenterAt`/`Node`/`Fill`, `Img`/`SpriteImg`/`Nine`/`Sliced`/`SetSprite`, `Click`/`Down`/`Hit`/`FlipX`, `Txt`, `Edge`, `HudDown` → `UiDown`); `Screens/Battle/BattleUi.cs` → `BattleSound.cs` (chỉ còn `Play`/`Voice`; `Img`/`Nine`/`Txt`/`Center`/`Sprite` của trận gộp vào `UiKit` qua `IUiArt`); `Screens/World/FxView.cs` → `Kit/FxView.cs`; `HudPress`/`HudSlide`/`HudFitWidth` → `Hud/HudBehaviours.cs`. Chữ: `TextStyle` (`Kit/TextStyle.cs`, `readonly struct`: cỡ, màu, đậm, căn, ngắt dòng, viền, màu viền, phông; `Heading`/`Body` + `Outlined`/`Wrapped`/`WithFont`/`WithSize`/`WithColor`/`WithAlign`) thay tham số vị trí ở `UiKit.Txt` (khoảng 340 lời gọi: `HudUi.Txt`/`Para`, `BattleUi.Txt`, helper `HudWindows.Label` đã bỏ) và `UiKit.Label` (25 lời gọi; `Label` = chữ cho LayoutGroup, cỡ pixel, luôn ngắt dòng; lõi chung `NewText`). Khoảng 1.600 lời gọi `UiKit.*` sau khi đổi tên (`HudUi.X` → `UiKit.X`, `BattleUi.Img/Nine(…)` → `UiKit.Img/Nine(…, UiArt.Battle, …)`). `Kit` không còn `Games.UI.Screens` (0 chỗ): `Kit/UiArt.cs` (`IUiArt`, `IUiFonts`, `IFxArt`; `UiArt.Hud`/`Battle`/`Fonts` nạp theo địa chỉ qua `GameContent.Load<ScriptableObject>`, cùng bộ nhớ tạm với `HudArt.Load`; `HudArt`/`BattleArt` cài interface, giữ tên và namespace vì nằm trong gói Addressables), `UiPrefs` (`HudPrefs` gọi qua), `StageSize.SafeInset`. Component: `UiNode.ClearChildren(detach, immediateOutsidePlay)` (26 chỗ: thay `Clear`/`DestroyChildren` của `HudWindows.Widgets.cs`, vòng tay của Welfare, `HudEffects.Rebuild`, vòng `Destroy` ở BachHo, BattleSettingsPanel, BattleScreen, WorldScreen ×2; `NpcDialog.Clear` giữ vì lọc theo tên); `TabStrip` (Welfare, Self, Market, Clan, Titles, BachHo, Quests, BaoDien, WorldChat, `Widgets.TabRow`); `ScrollList<T>` (danh sách thành viên và nhật ký Bang, Thư, Thư đã gửi; trang khác dựng khác nhau nên giữ). Geometry theo `StageMode` (mẫu `SmithGeo`): `SelfGeo`, `ChatGeo`, `ShopGeo`, `FriendsGeo`, `TitlesGeo`; `portrait ?` ở 5 file này 51 → 4 (chỉ còn trong hàm chọn bố cục); HudCluster đã gom vào thuộc tính, Settings/Privilege/TopUp/Guide/Craft/HudControls chỉ dùng một lần, chưa đổi. Hành vi: Welfare xoá con theo thứ tự ngược (trước xuôi; đều tách khỏi cha trước khi huỷ); `Nine` của trận khi thiếu ảnh giờ vẫn đặt kiểu Sliced. Kiểm: dotnet/Tests 491, NetTests biên dịch được; Unity 1.359 test, 1.334 qua, 0 lỗi, 25 bỏ qua, không trùng GUID; UiMock 2 hướng 136 màn: ngang 5 khác (battle-fall, smith-spirit-done, con trỏ nhấp nháy ở create-colors 84 px: nhiễu đã biết; login, wait), dọc 3 khác (battle-fall; login, wait). login/wait khác ở ô tên tài khoản và ô Ghi nhớ của khung đăng nhập (ngang (802,372)–(1021,583), dọc (188,985)–(407,1196)): mốc chụp khi PlayerPrefs dùng chung của Editor còn nhớ tài khoản, giờ `remember=0`, `lastUser` rỗng; không do code (vòng đầu, khi mới gộp bộ dựng, đã khác y hệt). Gộp với main mới (nhánh tự động + âm thanh): `AutoWindow`, `SettingsWindow` và `SoundSettingsTests` chuyển sang `UiKit.Txt`/`TextStyle`, chỉnh âm lượng trận sang `BattleSound`. Chụp lại mốc từ main 7fafd692 (login/wait khác y hệt mốc cũ: đúng là PlayerPrefs), G so mốc mới: ngang 2 khác, dọc 3 khác, đều nhiễu đã biết; Unity 1.370 test, 0 lỗi. Phát hiện `screens.txt` thiếu 235 kịch bản UiMock (mọi `hud-*`, Shop, tab Kỹ năng, Tự động, NPC, Attack/Move, phần lớn Battle/BattleBoard): chụp thêm ở main và G cả 2 hướng; mọi màn HUD/Shop/NPC khớp từng điểm, chỉ khung trận khác (dáng nhân vật, hạt sáng; chụp main lần hai khác cùng mức); `hud-worldmap-select` dọc FAIL ở cả main (có sẵn) |
| 04/12 | A–F2 (kiểm lại) | (commit này) | `screens.txt` của mốc chỉ có 135 màn; 235 kịch bản UiMock còn lại (mọi `hud-*`, Shop, SkillTab, Auto, Npc, Attack/Move, phần lớn Battle/BattleBoard) chưa từng được so ở A–F2. Chụp 235 màn ở bản trước A (98adaf42) và ở main 7fafd692, so từng điểm ảnh: khác ở Bản thân (nút + ẩn Nạp Lượng, 48d98909), Tự động/Cài đặt (`hud-auto-*`, `hud-settings`, các màn trận có cửa sổ Tự động mang từ màn trước; 4f43687a), dáng nhân vật/hạt trong trận (nhiễu). Một lỗi do refactor: giai đoạn C bỏ `WorldData.Source?.Seed(this)` trong hàm dựng `HudState`, nên `UiMock` (`hud-titles`, `hud-quests`, `hud-quests-side`) dựng `new HudState()` để lấy mẫu thì nhận danh sách rỗng (game thật không đổi: nguồn dữ liệu tự `Seed`). Sửa: mock gọi `OfflineMocks.Registered.World?.Seed(a)`; 6 ảnh (dọc + ngang) trùng bản trước A từng điểm ảnh. Từ H dùng danh sách đủ 370 màn. |
| 04/12 | H1a | (commit H1a) | Khung tách cửa sổ + 12 cửa sổ nhỏ. `Hud/HudWindows.Widgets.cs` → `Hud/HudChrome.cs` (`git mv`, GUID giữ): `static class HudChrome`, mọi thành viên `internal`, gồm hàm dựng/màu không trạng thái của `HudWindows.cs` (`Ink`, `GroupInk`, `Muted`, `FromStage`, `Corners` (trước là hàm instance), `Panel`, `Card`, `Btn`, `Tab`, `SetTab`, `Scroll`, `ContentHeight`), của `Widgets` (`Offline`, `Items`, màu `Sqb*`/`Gdx*`/`*Ink`, `QualityOf`, `ColorBtn`, `CheckBox`, `TextField`, `Field`, `TextWidth`, `TabRow`, `VBar`, `Azuki`, `NoTags`, `ItemCell`, `IconTab`, `ItemSlot`, `ItemIcon`, `Dots`), ô quà dùng chung Phúc lợi/Nạp đầu/Nạp Lượng (`GiftInk`, `GiftAccent`, `GiftDark`, `GiftCardInk`, `GiftBtn`, `ShortQty`, `GiftCell` từ `WelfareWindow.cs`) và `Tint` (từ `MailWindow.cs`, Thư + Đặc quyền + test dùng). Hàm chỉ một cửa sổ dùng dời về cửa sổ đó: `NameRedInk` → `QuestsWindow`, `BoundCheck`/`BoundCheckBox` → `AutoWindow.cs`, `HScroll` → `TitlesWindow.cs` (bỏ `HudWindows.PortraitMisc.cs`). Mọi file `partial class HudWindows` còn lại và mọi cửa sổ mới có `using static Games.UI.Screens.HudChrome;`, thân hàm không đổi chữ; `HudWindows.Dots/ItemSlot/Tint` ở `ShopWindow`, `BagDialog`, `HudWindowsTests`, `GearUiTests` → `HudChrome.*`. `Hud/HudWindowBase.cs` (cạnh `HudWindows`, không ở `UI/Framework` vì cần `WorldHud`/`HudState` của Screens): constructor nhận host; `Host`, `Hud`, `State`, `Current`, `CurrentRoot`; `Begin`, `Dialog(…)` ×2, `Win(…)` ×2 chuyển tới host rồi ghi cửa sổ là chủ gốc (`HudWindows.Own`); `Close`, `Press`, `HudToast`; `protected internal virtual OnHide()`, `HudWindows.Close` gọi trên chủ trước khi huỷ gốc (chưa cửa sổ nào dùng). `HudWindows.cs` thành router: `Begin`/`Dialog`/`Win`/`Press`/`HudToast` thành `internal`, thuộc tính `Hud`, mỗi cửa sổ đã tách một trường `readonly` tạo trong constructor và hàm một dòng giữ API cũ (`Zone()`, `ZonesChanged()`, `Friends()`, `FriendsChanged()`, `WhisperBox(…)`, `Todo(…)`…); WorldHud, Editor, test không đổi. Cửa sổ thành class (cùng file, GUID giữ; entry `Open(…)`): `ZoneWindow` (`Changed`), `BaoDienWindow`, `CommunityWindow`, `FirstChargeWindow` (trang dọc `FirstChargePortrait` dời từ `WelfarePortraitTabs.cs` vào, thành `OpenPortrait`), `QuestsWindow`, `BachHoWindow`, `RankingWindow`, `MenuWindow` + `TodoWindow` (cùng file `MenuWindow.cs`), `FriendsWindow` (`_friendsRefill` → `_refill`, `Changed`), `WhisperBox`, `TopUpWindow`, `PrivilegeWindow`. Gọi sang cửa sổ khác qua host: Menu → `Host.Titles/Quests/BaoDien/Friends/Clan/World/Community/Market/TopUp/Ranking/Guide/Settings`, Đặc quyền → `Host.BaoDien`, Bạn bè → `Host.WhisperBox`. Không cửa sổ nào phải để lại `partial`. Quy tắc cho các lượt sau: xem [H](#h-tách-hudwindows); thêm cửa sổ vào router đúng chỗ theo tên (trường, constructor, hàm chuyển). `grep -l "partial class HudWindows"`: 37 → 23 file (còn `HudWindows.cs`, `.MailMarket`, `.Open`, `.Pickup` và 19 cửa sổ: AddPoint, Auto, Clan, Craft, Events, Guide, ItemInfo, MailSend, Mail, Market, Self, Settings, Shop, Smith, Titles, Welfare + PortraitTabs, WorldChat, WorldMap). Kiểm: dotnet/Tests 497 (tạm bỏ `PetSleepTests.cs` của nhánh khác, dùng UnityEngine); Unity 1.380 test, 0 lỗi, 25 bỏ qua; UiMock 370 màn × 2 hướng so mốc `captures/refactor-baseline-h` (main chụp hai lần, gộp mặt nạ): mọi màn HUD/Shop/NPC/Smith khớp từng điểm; ngang 36 khác, dọc 33 khác, đều là khung trận (khung dáng nhân vật đứng khoảng 148×186 px, hạt sáng của đòn/phép, `battle-fall`, `hud-auto-battle` chỉ khác ở khung dáng nhân vật) và `smith-spirit-info`/`smith-spirit-done` (77/279 px): nhiễu đã biết; `hud-worldmap-select` dọc FAIL như main. |
