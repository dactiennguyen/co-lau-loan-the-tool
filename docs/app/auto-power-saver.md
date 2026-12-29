# Treo máy: giữ màn hình sáng và màn tiết kiệm pin khi tự động

Phần này do bản làm lại tự thiết kế (04/12/2026), game gốc không có. Mục đích: người chơi để máy treo tự động mà máy không tự tắt màn
(tắt màn thì Android/iOS dừng game, server ngắt kết nối sau 120 s không có gói, tự động dừng tới khi game tự nối lại).

Code: luật `Core/AutoFarm/PowerSaver.cs` + `PowerSaverSpec.cs`; màn `Runtime/App/PowerSaverOverlay.cs` (gọi cuối `GameApp.Update`);
bố cục `Runtime/UI/Specs/PowerSaverViewSpec.cs`; Cài đặt `SettingsWindow` mục TREO MÁY; tùy chọn `HudPrefs.KeepScreenOnInAuto`,
`HudPrefs.PowerSaverDelay`. Test: `Tests/EditMode/AutoFarm/PowerSaverTests.cs` (luật, chạy được bằng dotnet),
`PowerSaverOverlayTests.cs` (Unity), `SoundSettingsTests.Settings_window_switches_write_prefs`. Mock: `hud-auto-saver`, `hud-settings-idle` (Cài đặt cuộn tới
TREO MÁY); ảnh mock vẽ cả các canvas gốc khác đang bật (`UiMock.Capture`).

## Luật

- **"Đang chạy"** = tự động bật và không tạm dừng (`AutoFarmController.Active && !Paused`, kể cả trong trận tự chơi).
- **Giữ màn hình sáng**: đang chạy và ô "Giữ màn hình sáng khi tự động" bật (mặc định bật) thì `Screen.sleepTimeout = NeverSleep`;
  ngược lại trả về `SystemSetting` (máy tự tắt màn như thường).
- **Đang nối lại** sau khi đứt mạng lúc tự động chạy (`GameApp.AutoReturning`): tính như đang chạy (giữ màn hình sáng, thu nhỏ trên Android,
  chặn ngủ trên máy tính), dòng giờ của màn treo máy là "Mất kết nối, đang kết nối lại...".
- **Đánh hộ** ([auto-fight-original](auto-fight-original.md#đánh-hộ)): máy đang đánh hộ trận này (`BattleScreen.MachineFights`) thì cũng giữ
  màn hình sáng theo cùng ô Cài đặt, và trên Android ra ngoài thì thu nhỏ như tự động; không có màn treo máy.
- **Màn treo máy** hiện khi đang chạy và đã quá "Màn treo máy" (Tắt / 1 / 3 / 5 phút, mặc định 1 phút) không chạm, không bấm
  phím. Thời gian chờ tính từ lần chạm cuối, hay từ lúc tự động bắt đầu chạy nếu muộn hơn.
- Đang hiện thì:
  - canvas đen thứ tự 1000 phủ mọi màn (bản đồ, trận, hộp, thông báo); canvas chính thôi vẽ (`Canvas.enabled = false`), khung
    hình 15 / s (thường 60). Logic vẫn chạy: vòng tự động, trận tự chơi, nhặt đồ, đồng hồ (logic tính theo thời gian thật, không
    theo số khung).
  - nuốt mọi lần chạm: chạm không mở khoá và không làm tự động tạm dừng (`WorldScreen.AutoFrame` bỏ qua chạm khi màn đang hiện;
    màn bản đồ đọc trạng thái trước `PowerSaverOverlay.Tick` trong cùng khung).
  - chữ giữa màn: giờ Việt Nam cỡ lớn "21:35" (`DayNight.HourMinute`, đồng hồ máy), "Đang treo máy", dòng giờ như thanh tự
    động ("Đang tự động - còn H:MM:SS" / "Đang tự động" khi không giới hạn), "Đã đánh N trận, thua M"
    (`AutoFarmController.Fights` / `Losses` của lần chạy này), "Vuốt ngang để mở khoá". Con số có màu riêng
    (`PowerSaverViewSpec`): giờ còn lại xanh lam, số trận xanh lá, số trận thua đỏ (0 thì để xám); dòng trạng thái vàng khi
    đang nối lại, cam khi đã dừng. Khối chữ dời chỗ mỗi 30 s (5 chỗ) để màn OLED không lưu ảnh.
- **Mở khoá**: vuốt ngang ít nhất 1/4 bề ngang màn hình, hay bấm một phím (máy tính). Mở khoá thì đếm lại thời gian chờ từ lúc đó.
  Mở khoá bằng phím thì màn bản đồ vẫn bỏ qua phím, chạm cho tới khi nhả hết phím (`PowerSaver.SwallowsInput`): giữ phím mũi
  tên để mở khoá không làm tự động tạm dừng ở khung sau.
- **Tự động dừng khi màn đang hiện** (thua đủ số trận, hết giờ, rời bản đồ, mất kết nối): màn ở lại, dòng giờ đổi thành "Đã dừng
  tự động: <lời>" (`AutoFarmController.StopReason`: lời của `StopWith` hay chữ server gửi khi dừng), và thôi giữ màn hình sáng để
  máy tự tắt màn.

## Cài đặt

Mục **TREO MÁY** chèn giữa THÔNG BÁO và TÀI KHOẢN (y 915 của nội dung cuộn; các dòng TÀI KHOẢN dời xuống 102,
`HudSettingsSpec.IdleBlock`):

| Dòng | Kiểu | Mặc định | Tệp prefs |
|---|---|---|---|
| Giữ màn hình sáng khi tự động | ô tích (12, 935) | bật | `auto_keep_awake` |
| Màn treo máy | 4 nút Tắt / 1 phút / 3 phút / 5 phút (128, 971, 300 × 34) | 1 phút | `power_saver_delay` (chỉ số 0…3) |

Mọi nền tảng đều có (máy tính cũng đỡ tốn GPU khi treo); đổi có hiệu lực sau tối đa 0,5 s.

## Máy tính: bấm X khi đang tự động

Bản Windows và macOS (không phải điện thoại, không phải Editor). Code: luật `Core/AutoFarm/QuitGuard.cs`; hộp hỏi
`Runtime/App/QuitPrompt.cs` (gắn `Application.wantsToQuit` trong `GameApp.Awake`); lệnh hệ thống `Runtime/App/DesktopWindow.cs`.
Test: `Tests/EditMode/AutoFarm/QuitGuardTests.cs` (dotnet), `QuitPromptTests.cs` (Unity). Mock: `hud-auto-quit`.

- Game chạy tiếp khi cửa sổ ẩn hay mất tiêu điểm vì project bật `runInBackground` và `visibleInBackground`; macOS còn phải thôi vẽ lúc cửa sổ không thấy
  được ([mục dưới](#macos-cửa-sổ-bị-che)).
- **Bấm X** (cũng như Alt+F4, Cmd+Q, nút đỏ của macOS) khi tự động đang bật (kể cả đang tạm dừng): không thoát mà hiện hộp hỏi
  (`UiKit.Ask`, kiểu hộp Thoát | Hủy của game) "Tự động đang chạy. Ẩn game để tự động đánh tiếp, hay tắt hẳn game?":
  - **Ẩn** (nút xanh, Enter): Windows thu nhỏ cửa sổ xuống thanh tác vụ (`user32.ShowWindow` SW_MINIMIZE); macOS ẩn app như
    Cmd+H (`[NSApp hide:]`, mở lại bằng biểu tượng ở Dock). Tự động đánh tiếp. Bấm X lần sau lại hỏi.
  - **Tắt hẳn**: thoát game.
  - Màn treo máy đang hiện thì tắt đi để thấy hộp hỏi. Bấm X thêm khi hộp đang hiện: không mở hộp thứ hai.
  - Game đang ẩn mà người chơi bấm Close ở thanh tác vụ (Windows) hay Quit ở Dock (macOS): game hiện lại rồi mới hỏi
    (`DesktopWindow.Show`: Windows `ShowWindow` SW_RESTORE + `SetForegroundWindow`, macOS `[NSApp unhide:]` +
    `activateIgnoringOtherApps:`). Windows nhớ cửa sổ của game từ khung đầu tiên game ở trước.
- Tự động tắt: bấm X thoát ngay như cũ.
- Game tự thoát thì không hỏi: đổi màn dọc/ngang trong Cài đặt gọi `GameApp.Quit` (qua `WorldHud.QuitGame`).
- **Không cho máy ngủ khi treo** (`DesktopWindow.SetBusy`, gọi từ `PowerSaverOverlay.Tick`):
  - Windows: tự động đang chạy và ô "Giữ màn hình sáng khi tự động" bật thì `SetThreadExecutionState(ES_CONTINUOUS |
    ES_SYSTEM_REQUIRED)` (máy không tự ngủ, màn hình vẫn được tắt); thôi thì trả lại `ES_CONTINUOUS`.
  - macOS: tự động đang chạy thì `NSProcessInfo beginActivityWithOptions:` để App Nap không làm chậm game khi ẩn:
    `NSActivityUserInitiated` (không cho máy tự ngủ) khi ô trên bật, `NSActivityUserInitiatedAllowingIdleSystemSleep` khi tắt.
- Không chặn được: tắt bằng Task Manager / Force Quit; máy ngủ vì gập máy hay người chơi chọn Sleep thì game dừng.
- Tắt máy / đăng xuất khi tự động đang bật: macOS hỏi app thoát, game chặn và hiện hộp hỏi nên macOS báo app không cho tắt máy
  (người chơi chọn Tắt hẳn rồi tắt máy lại). Windows khi tắt máy: chưa thử.

<a id="macos-cửa-sổ-bị-che"></a>

## macOS: cửa sổ bị che

Sửa 14/12. Người chơi báo: đang đánh thì mở cửa sổ khác, quay lại thấy quái đi liền cả chục lượt.

- **Vì sao**: cửa sổ game bị che kín thì macOS không trả khung hình nữa; mỗi `-[CAMetalLayer nextDrawable]` của Unity chờ tới 1 giây rồi bỏ,
  vòng chính chỉ còn vài khung một giây (đo bản 0.1.138: ~99 % thời gian nằm trong `nextDrawable`). Trận chạy tối đa 2 tick mỗi khung nên chậm đi nhiều
  lần, tự động cũng vậy, còn server vẫn bỏ lượt mỗi `turn_secs`. `runInBackground`, `NSProcessInfo beginActivity` và tắt vSync không chữa được.
- **Sửa**: `DesktopWindow.DrawWhenVisible` (đầu `GameApp.Update`) hỏi `NSApplication.occlusionState` mỗi khung; không thấy được thì thôi vẽ
  (`OnDemandRendering.renderFrameInterval` thật lớn) và tắt vSync để `Application.targetFrameRate` giữ nhịp. Vòng chính, trận, mạng chạy đủ tốc độ.
  Thấy lại dù chỉ một phần thì vẽ ngay.
- Luật ở `Core/Common/DrawGate.cs`: chưa từng thấy cửa sổ (lúc mở game) thì cứ vẽ; bấm chuột hay phím lúc hệ thống báo không thấy được thì vẽ thêm
  3 giây, phòng khi hệ thống báo sai. Không hỏi được `occlusionState` thì luôn vẽ như trước. Test: `DrawGateTests`.
- Windows, điện thoại: không đổi. Lượt đã lỡ dồn lại thì tua nhanh trên mọi máy ([battle-screen](battle-screen.md#tua-các-lượt-dồn)).
- Không bật tự động mà để game bị che thì vẫn mất lượt mỗi `turn_secs`, như khi ngồi nhìn mà không đánh.

<a id="android-thu-nhỏ-pip"></a>

## Android: thu nhỏ (PiP)

Tự động đang chạy (không tạm dừng) mà người chơi bấm Home hay chuyển app thì game thu nhỏ vào cửa sổ nổi ở góc màn
(Picture-in-Picture) và vẫn chạy: đi tìm quái, đánh trận tự chơi, nhặt đồ. Game gốc không có (manifest không có
`supportsPictureInPicture`); đây là phần thêm của remake (07/12).

- Vì sao Unity chạy tiếp: đọc `com.unity3d.player.UnityPlayer` trong APK v0.1.110 (jadx): `onPause` bỏ qua khi
  `MultiWindowSupport.isInMultiWindowMode(activity)`, chỉ `onStop` mới dừng lúc đang nhiều cửa sổ. Cửa sổ nổi là một dạng nhiều cửa sổ và
  Activity trong đó chỉ ở trạng thái `onPause`, nên vòng chính của Unity (tự động, trận, mạng) được phép chạy. Nhưng lúc vào cửa sổ
  nổi `onPause` thường tới trước khi máy tính là nhiều cửa sổ, Unity đã dừng: `PipActivity` phải gọi chạy lại (dưới đây).
- Java: `games/Assets/Plugins/Android/PipActivity.java` (`com.tnsq.game.PipActivity`, kế thừa `UnityPlayerActivity`):
  - `setWanted(bool)` (C# gọi khi tự động bật/tắt), `inPip()` (C# hỏi mỗi 0,25 s).
  - Android 8–11: vào cửa sổ nổi ở `onUserLeaveHint`; Android 12+: `setAutoEnterEnabled(wanted)`.
  - Tỉ lệ cửa sổ = tỉ lệ màn game lúc đó (ngang hay dọc), kẹp trong [1 : 2,39, 2,39 : 1] của Android; Android 12+ tính lại mỗi khi
    màn đổi cỡ (xoay, chế độ dọc).
  - Vào cửa sổ nổi: `onPause` thường tới trước khi Activity được tính là nhiều cửa sổ, nên Unity đã dừng và phải được gọi chạy lại.
    Android 8–10: `UnityPlayer.onResume()` trong `onPictureInPictureModeChanged` là đủ. Android 11+ báo cửa sổ nổi **trước** nhiều cửa
    sổ (`ActivityThread.handleWindowingModeChangeIfNeeded`), lúc đó `isInMultiWindowMode()` còn false và focus đã mất nên Unity không
    chịu chạy; phải gọi `UnityPlayer.resume()` trong `onMultiWindowModeChanged(true)`. Thiếu bước này (tới bản 1.0.9) cửa sổ nổi đứng
    hình, tự động và mạng dừng theo.
  - Đóng cửa sổ nổi (vuốt đi, bấm X) mà Activity đã về toàn màn trước `onStop` thì tự `UnityPlayer.pause()` (cờ `mLiveWhilePaused`:
    bật khi `onPause` lúc nhiều cửa sổ, khi vào cửa sổ nổi, hay khi `onStart` lúc nhiều cửa sổ: Android 8 bật màn lại chỉ gọi
    `onStart`), để Unity không chạy ngầm không có màn. Đã `onStop` (`mStarted` tắt) thì các hàm báo cửa sổ nổi không gọi chạy lại.
- Manifest: `Games.EditorTools.AndroidPipManifest` (sau khi Unity sinh project Gradle) đổi Activity chính thành `PipActivity`, bật
  `supportsPictureInPicture` và `resizeableActivity` (Player Settings giữ Resizable Window tắt). Hệ quả phụ: máy cho chia đôi màn
  thì game cũng chạy được ở nửa màn.
- C#: `AndroidPip` (`GameApp.Pip`), chỉ chạy trên bản Android; lỗi gọi Java thì ghi cảnh báo và thôi.
- Màn treo máy: đang ở cửa sổ nổi thì không hiện (đang hiện thì tắt) và đếm lại thời gian không chạm như vừa chạm
  (`PowerSaver.Tick(..., pinned)`), để cửa sổ nổi thấy game chứ không phải màn đen.
- Trong cửa sổ nổi (`PowerSaverOverlay`): tắt tiếng (`AudioListener.volume = 0`) và không rung để không chồng lên app đang mở, vẽ 30
  khung / s (`PowerSaverSpec.PinnedFrameRate`). Tự động dừng trong lúc đó thì phóng to lại hiện lại "Đã dừng tự động: <lời>".
- Cửa sổ nổi không nhận chạm (Android dùng chạm để hiện nút phóng to / đóng); phóng to thì chơi tiếp như thường.
- Giới hạn: chỉ Android 8 trở lên và máy có tính năng PiP (người chơi có thể tắt PiP của app trong Cài đặt máy); tắt màn bằng nút
  nguồn thì Activity `onStop`, game dừng như trước; iOS không có cho game.
- Đã thử trên emulator Android 8.1, 14 và 16 (APK 1.0.9 thay `PipActivity`, luôn bật PiP, không mạng): trong cửa sổ nổi Unity chạy, tắt
  màn (cả đúng lúc đang thu nhỏ, Android 14 và 16) thì dừng, bật lại chạy tiếp, đóng cửa sổ thì dừng, mở lại chạy như thường. Chưa thử
  tự động, trận và mạng trong cửa sổ nổi, chưa thử trên máy thật.
- <a id="vuốt-home-không-tạm-dừng"></a>**Vuốt Home không tạm dừng tự động** (`AutoTouch`, `WorldScreen.Auto.cs`): Android đưa cử chỉ hệ
  thống vào game như một lần chạm: `ACTION_DOWN` ở mép màn, `ACTION_CANCEL` (về Home) hay `ACTION_UP` (lần vuốt làm hiện thanh điều hướng),
  rồi mới `onPause` (đo trên emulator Android 14, 16). Tính nó là chạm thì tự động tạm dừng, `setWanted(false)`, game không thu nhỏ. Nên
  chạm trong 9 % cạnh ngắn ở mép dưới, trái, phải phải chờ: bị huỷ hay vuốt đi trong 0,5 s thì bỏ qua (kể cả cần ảo nó kéo theo), nhả
  tại chỗ hay giữ quá 0,5 s mới tạm dừng. Mép trên và giữa màn tạm dừng ngay như cũ; nút Đánh, Nhảy, bảng nhiệm vụ (tìm đường) cũng vậy.
  Mất focus thì cần ảo tự nhả (`VirtualJoystick`), vì EventSystem lúc đó không báo nhả ngón. Chưa thử trên máy có bản này.

## Giới hạn

- Ẩn app hay tắt màn bằng nút nguồn thì game vẫn dừng như trước (Android: trừ khi thu nhỏ vào cửa sổ nổi, [PiP](#android-thu-nhỏ-pip)): phần này chỉ giúp người chơi để màn mở mà ít tốn pin. Treo cả
  khi tắt app cần server đánh hộ (chưa làm).
  - Vì sao rớt (05/12, đọc code, chưa đo trên máy): tắt màn thì Android gọi `onPause`, Unity dừng vòng chính (tự động, trận tự chơi,
    `NetSession.Pump` đều chạy ở đó); luồng Ping (`GameConnection.PingLoop`, 30 s trên bản đồ) còn chạy tới khi máy ngủ, rồi Doze chặn mạng.
    Server đóng kết nối sau `IDLE` không nhận gói (`game-server/crates/server/src/session.rs`, `router.rs` `SessionError::Idle`):
    60 s trước 05/12, nay 120 s; bật màn lại thì luồng đọc thấy socket đã đóng → `GameApp.OnNetworkClosed`. Trước 05/12 là về màn
    Đăng nhập; nay tự nối lại (mục dưới).
  - Game gốc cũng không chạy khi tắt màn: manifest 1.2.0 không có `WAKE_LOCK`, `FOREGROUND_SERVICE` hay service riêng (đo bằng
    `aapt2 dump permissions`); `MyGame2D.pause` (0x25a48fc, 1.1.2) chỉ gọi `sqm.pause()` (lớp nhạc, field `Music`: xếp `new sqr(sqm)` vào luồng vẽ) và `Game.pause` → `sqla.pause` → `sqla.j()`
    → `sqaf.n_()`, không đụng tới mạng. Server gốc ngắt sau khoảng 90 s ẩn app (đo một lần, docs/app/events/08-server-map-zone.md).
  - Sau khi đăng nhập lại mất cần điều khiển: đã sửa (05/12, [battle-transition](battle-transition.md#hết-trận-và-về-bản-đồ)).
- Tắt màn quá `IDLE` = 120 s thì server đóng phiên (trận đang đánh mất). Mở lại màn, game tự nối lại: hộp chờ "Mất kết nối, đang
  kết nối lại...", đăng nhập lại bằng tài khoản của phiên, vào lại bản đồ, tự động đang chạy thì chạy lại nếu vẫn ở bản đồ đó;
  không được sau 5 phút (chỉ tính lúc app chạy) thì về màn Đăng nhập như trước ([games/README.md#kết-nối-lại](../../games/README.md#kết-nối-lại)). Dưới
  120 s thì kết nối cũ còn, game chạy tiếp; gói thử lúc quay lại phát hiện socket chết im. Chưa thử trên máy thật.
- Chưa thử trên máy thật (Android/iOS): độ sáng màn không đổi (chỉ màn đen), mức tiết kiệm pin chưa đo.
- Phần máy tính (hộp hỏi khi bấm X, ẩn cửa sổ, chặn ngủ / App Nap) chưa chạy trên bản build Windows hay macOS thật: Editor không
  gọi các lệnh hệ thống này, test chỉ kiểm luật và hộp hỏi.
