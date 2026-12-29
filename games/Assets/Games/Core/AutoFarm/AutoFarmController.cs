using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;
using FarmText = Games.Core.AutoFarm.AutoFarmSpec.Text;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#bắt-đầu--dừng
    /// <summary>
    /// Bộ điều khiển tự động ngoài bản đồ (<c>com.mh.a.sqb</c>): trạng thái <see cref="Phase"/> (<c>C</c>), cài đặt đang chạy
    /// (<c>D</c>), bản đồ và khu lúc bắt đầu (<c>E</c>, <c>F</c>), quái mục tiêu (<c>G</c>), giờ (<see cref="Clock"/>,
    /// <c>com.mh.a.sqf</c>). Gói, lời báo, phím và đi đường qua <see cref="IAutoTransport"/> (Online: RemoteAuto; Offline: nguồn giả
    /// của Games.Dev). Một bộ cho cả phiên chạy game (màn bản đồ giữ); <see cref="Reset"/> khi hết phiên.
    /// </summary>
    public sealed class AutoFarmController
    {
        readonly IAutoTransport _transport;

        public AutoFarmController(IAutoTransport transport, AutoPlayConfig? play = null)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            Play = play ?? new AutoPlayConfig();
        }

        /// <summary>Cài đặt tự chơi trong trận (cửa sổ Tự động; <c>com.mh.a.sqa</c>), dùng chung cho mọi trận của phiên.</summary>
        public AutoPlayConfig Play { get; }

        public int TargetMob = BattleFlowSpec.AutoStop.NoTarget;
        /// <summary>Status text, e.g. the pause notice (<c>sqb.Q</c>; read only by the uncalled getter <c>sqb.f()</c>).</summary>
        public string? StatusText;
        public AutoFarmPhase Phase = AutoFarmPhase.Off;
        /// <summary>Time of the last stop, ms (<c>sqb.I</c>).</summary>
        public long StoppedAtMs;
        public bool HoldingKey;

        public readonly AutoClock Clock = new AutoClock();
        public AutoSettings? Running;
        public int Map = -1, Zone = -1;
        public int ChallengeFails;
        /// <summary>Số trận thua của lần chạy này (bấm Bắt đầu thì về 0; tạm dừng rồi chạy tiếp vẫn giữ).</summary>
        public int Losses { get; private set; }

        /// <summary>Số trận tự động đã xong của lần chạy này (thắng, thua, huỷ), đếm như <see cref="Losses"/>.</summary>
        public int Fights { get; private set; }

        /// <summary>Lời của lần dừng gần nhất có lời (<see cref="StopWith"/>: hết giờ, thua đủ số trận, rời bản đồ…); bấm Bắt đầu
        /// thì xoá. Màn treo máy hiện lời này khi tự động đã dừng.</summary>
        public string? StopReason { get; private set; }
        /// <summary>Người chơi bấm "Dừng sau trận" trên thanh lúc đang trong trận tự động: trận này đánh tiếp, nhặt rương và sửa
        /// đồ xong thì dừng (<see cref="AfterBattleDone"/>). Phần thêm của bản làm lại (chủ game), game gốc không có nút trong trận.</summary>
        public bool StopAfterBattle { get; private set; }
        /// <summary>Bật lại giữa trận (<see cref="JoinBattle"/>) mà server chưa chạy tự động: xong trận mới gửi gói bắt đầu.</summary>
        bool _startAfterBattle;
        readonly Dictionary<long, long> _skipUntil = new Dictionary<long, long>();
        long _missMob = -1;
        int _misses;

        /// <summary><c>sqb.a()</c>: đang tự động (cả lúc tạm dừng, trong trận).</summary>
        public bool Active => Phase != AutoFarmPhase.Off;

        /// <summary><c>sqb.b()</c>.</summary>
        public bool Paused => Phase == AutoFarmPhase.Paused;

        /// <summary><c>sqb.d()</c>: trong trận.</summary>
        public bool Busy => Phase == AutoFarmPhase.Battle || Phase == AutoFarmPhase.BattleAlt;

        void Post(byte[] payload) => _transport.Send(payload);

        /// <summary>
        /// Mất kết nối và sắp tự nối lại (games/README.md#kết-nối-lại): dừng như <see cref="Stop"/> mà không gửi gói (kết nối đã mất,
        /// server cũng đã dừng phần của nó), giữ cài đặt trong trận (<see cref="Play"/>), giờ và số trận. Trả cài đặt đang chạy (kể
        /// cả lúc tạm dừng) để <see cref="Restore"/> sau khi vào lại game; null khi không tự động, hay khi đã bấm "Dừng sau trận"
        /// (mất kết nối là trận đã hết: vào lại không đánh tiếp, đúng lệnh người chơi đã bấm).
        /// </summary>
        public AutoResume? Suspend(long nowMs)
        {
            AutoResume? resume = Active && Running != null && !StopAfterBattle ? new AutoResume(Running.Copy(), Map, Paused) : null;
            Stop(nowMs);
            return resume;
        }

        /// <summary>
        /// Đã vào lại game sau khi nối lại: còn ở bản đồ lúc mất kết nối thì gửi lại gói bắt đầu với cài đặt cũ (như
        /// <see cref="Resume"/>, không đếm lại thua). Khu có thể khác (server chọn khu lúc vào game) nên lấy khu đang đứng. Lúc mất
        /// kết nối đang tạm dừng (chạm màn hình, thường là cú chạm làm lộ ra kết nối đã chết) thì về lại tạm dừng, không gửi gì:
        /// thanh còn nút Tiếp tục. Trả true khi đã chạy lại hay về lại tạm dừng.
        /// </summary>
        public bool Restore(AutoResume resume, int map, int zone)
        {
            if (resume == null || Active) return false;
            if (map != resume.Map)
            {
                if (!resume.Paused) StopReason = FarmText.LeftMap;
                return false;
            }
            if (!resume.Paused)
            {
                Send(resume.Settings, map, zone);
                return true;
            }
            Running = resume.Settings.Copy();
            Map = map;
            Zone = zone;
            TargetMob = BattleFlowSpec.AutoStop.NoTarget;
            StatusText = FarmText.Paused;
            Phase = AutoFarmPhase.Paused;
            return true;
        }

        /// <summary><c>sqb.j()</c>: nhả phím, dừng đi đường, quên quái mục tiêu, C = 0.</summary>
        public void Stop(long nowMs)
        {
            ReleaseKey();
            if (_transport.PathWalking) _transport.StopPathWalk();
            TargetMob = BattleFlowSpec.AutoStop.NoTarget;
            StatusText = null;
            StopAfterBattle = false;
            _startAfterBattle = false;
            Phase = AutoFarmPhase.Off;
            StoppedAtMs = nowMs;
        }

        void ReleaseKey()
        {
            if (!HoldingKey) return;
            _transport.KeyUp(BattleFlowSpec.AutoStop.HeldKey);
            HoldingKey = false;
        }

        // docs/app/checklist/05-skill-select-logic.md#sửa-sau-xác-minh-lần-4
        public void Reset(long nowMs)
        {
            Stop(nowMs);
            Play.Clear();
            Clock.Clear();
            Running = null;
            _skipUntil.Clear();
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        /// <summary>
        /// Bấm "Bắt đầu" / "Tiếp tục" (<c>sqa.j()</c>): đang chạy thì thôi; chưa chọn quái, thiếu cấp, hết giờ thì trả lỗi (chữ ở
        /// <see cref="AutoFarmErrorText"/>). Trả <see cref="AutoFarmError.None"/> khi qua hết (người gọi lưu cài đặt, gọi
        /// <see cref="Begin"/> hay khi đang tạm dừng thì <see cref="ResumeWith"/>, đóng cửa sổ), <see cref="AutoFarmError.Handled"/> khi
        /// không cần làm gì. Tạm dừng thì chỉ kiểm đã chọn quái: game gốc chạy tiếp ngay với cài đặt cũ, bản làm lại lấy cài đặt mới
        /// của cửa sổ để đổi được quái (chủ game 09/12). Tạm dừng mà đã sang bản đồ khác thì kiểm đủ như lần chạy mới.
        /// </summary>
        public AutoFarmError StartPressed(AutoSettings s, int level, int map, int zone, long now)
        {
            if (s == null || s.Mobs.Count == 0) return Active && !Paused ? AutoFarmError.Handled : AutoFarmError.PickMob;
            if (Paused && map == Map) return AutoFarmError.None;
            if (Active && !Paused) return AutoFarmError.Handled;
            return Allowed(level, now);
        }

        /// <summary>Cấp và giờ tự động có đủ để chạy không (theo lần server báo gần nhất).</summary>
        public AutoFarmError Allowed(int level, long now)
        {
            if (level < Clock.Level) return AutoFarmError.LevelTooLow;
            if (Clock.Known && !Clock.Unlimited && Clock.Left(now) <= 0) return AutoFarmError.OutOfTime;
            return AutoFarmError.None;
        }

        /// <summary><c>sqb.a(sqc)</c> 0x19b58e4: giữ cài đặt, bản đồ, khu; C = 1; gửi gói bắt đầu. Lần chạy mới: đếm thua lại từ 0.</summary>
        public void Begin(AutoSettings s, int map, int zone)
        {
            Losses = 0;
            Fights = 0;
            StopReason = null;
            Send(s, map, zone);
        }

        void Send(AutoSettings s, int map, int zone)
        {
            Running = s.Copy();
            Map = map;
            Zone = zone;
            TargetMob = BattleFlowSpec.AutoStop.NoTarget;
            StatusText = null;
            StopAfterBattle = false;
            _startAfterBattle = false;
            ChallengeFails = 0;
            _skipUntil.Clear();
            _missMob = -1;
            _misses = 0;
            Phase = AutoFarmPhase.Waiting;
            Post(AutoMessages.Begin(Running.Mobs, Running.Flags));
        }

        // docs/app/auto-fight-original.md#server-trả-s2c1276
        /// <summary>
        /// <c>sqb.a(sqe)</c> 0x19bb104: luôn lưu giờ, có lời thì báo. Trả lời gói bắt đầu khi đang chờ: được và đang chạy thì C = 2,
        /// không thì tắt. Gói server tự gửi mà giờ không còn chạy thì dừng (trừ lúc đang tạm dừng: server đã dừng đếm từ lúc tạm
        /// dừng, bản làm lại giữ trạng thái tạm dừng).
        /// </summary>
        public void OnStatus(AutoStatus st, long now)
        {
            if (st == null) return;
            Clock.Set(st.Running, st.LeftMs, st.FreeUsedMs, st.FreeMaxMs, st.Level, now, st.Unlimited);
            if (!string.IsNullOrEmpty(st.Text)) _transport.Toast(st.Text);
            if (st.Kind == AutoMessages.Start && Phase == AutoFarmPhase.Waiting)
            {
                if (st.Code == AutoMessages.Ok && st.Running) Phase = AutoFarmPhase.Seeking;
                else
                {
                    Stop(now);
                    StopReason = string.IsNullOrEmpty(st.Text) ? null : st.Text;
                }
            }
            else if (st.Kind == AutoMessages.Push && Active && !Paused && !_startAfterBattle && !st.Running)
            {
                Stop(now);
                StopReason = string.IsNullOrEmpty(st.Text) ? null : st.Text;
            }
        }

        // docs/app/auto-fight-original.md#bấm-dừng
        /// <summary><c>sqb.g()</c> 0x19b7d9c: khi đang tự động thì <c>j()</c>; trước đó không tạm dừng thì gửi <c>[2][0]</c>.</summary>
        public void UserStop(long now)
        {
            if (!Active) return;
            bool was = Paused;
            Stop(now);
            if (!was) Post(AutoMessages.End(AutoMessages.StopPlain));
        }

        /// <summary><c>sqb.a(String)</c> 0x19b9a10: như <see cref="UserStop"/> nhưng gửi <c>[2][1]</c> và báo lời.</summary>
        public void StopWith(string message, long now)
        {
            if (!Active) return;
            bool was = Paused;
            Stop(now);
            if (!was) Post(AutoMessages.End(AutoMessages.StopNotice));
            StopReason = string.IsNullOrEmpty(message) ? null : message;
            if (!string.IsNullOrEmpty(message)) _transport.Toast(message);
        }

        // docs/app/auto-fight-original.md#tạm-dừng
        /// <summary><c>sqb.h()</c> 0x19b899c: chỉ khi C ∉ {0, 5, 8, 9}: nhả phím, dừng đi đường, Q = lời, C = 8, gửi <c>[2][0]</c>.
        /// Trả true khi đã tạm dừng.</summary>
        public bool Pause()
        {
            if (Phase == AutoFarmPhase.Off || Busy || Paused) return false;
            ReleaseKey();
            if (_transport.PathWalking) _transport.StopPathWalk();
            StatusText = FarmText.Paused;
            _startAfterBattle = false;
            Phase = AutoFarmPhase.Paused;
            Post(AutoMessages.End(AutoMessages.StopPlain));
            return true;
        }

        /// <summary><c>sqb.resume()</c> 0x19b7444: chỉ khi C = 8; bản đồ đã đổi thì dừng có lời, không thì gửi lại gói bắt đầu.</summary>
        public void Resume(int map, int zone, long now)
        {
            if (!Paused) return;
            if (map != Map || Running == null) StopWith(FarmText.LeftMap, now);
            else Send(Running, map, zone);
        }

        /// <summary>Tiếp tục từ cửa sổ Tự động khi đang tạm dừng: chạy tiếp với cài đặt <paramref name="s"/> (quái mới chọn), giữ số
        /// trận và số thua như <see cref="Resume"/>. Đã sang bản đồ khác thì là lần chạy mới (<see cref="Begin"/>); giới hạn thua mới
        /// đã chạm thì dừng có lời ngay.</summary>
        public void ResumeWith(AutoSettings s, int map, int zone, long now)
        {
            if (!Paused) return;
            if (s != null && s.Mobs.Count > 0)
            {
                if (map != Map)
                {
                    Begin(s, map, zone);
                    return;
                }
                Running = s.Copy();
                if (Running.LossLimit > 0 && Losses >= Running.LossLimit)
                {
                    StopWith(FarmText.Lost(Losses), now);
                    return;
                }
            }
            Resume(map, zone, now);
        }

        /// <summary>Nút "Tự chơi" trong trận (<c>sqa.h()</c> → <c>sqb.i()</c>): gửi <c>[2][2]</c>, rồi <c>j()</c>.</summary>
        public void BattleStop(long now)
        {
            Post(AutoMessages.End(AutoMessages.StopBattle));
            Stop(now);
        }

        /// <summary>Tick (<c>sqb.a(sqir)</c>): ở C = 2 hay 6 mà bản đồ hay khu khác lúc bắt đầu thì dừng có lời.</summary>
        public void CheckPlace(int map, int zone, long now)
        {
            if ((Phase == AutoFarmPhase.Seeking || Phase == AutoFarmPhase.AfterBattle) && (map != Map || zone != Zone)) StopWith(FarmText.LeftMap, now);
        }

        // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
        /// <summary>Chữ của thanh (<c>sqj.act</c> 0x27bf4f8): <c>m</c> bên trái, <c>n</c> bên phải (rỗng khi không có nút). <paramref name="battleAuto"/> mà
        /// không <see cref="Busy"/>: máy đánh hộ riêng trận này (docs/app/auto-fight-original.md#đánh-hộ).</summary>
        public (string left, string right) BarText(bool battleAuto, long now)
        {
            if (Busy && StopAfterBattle) return (AutoFarmSpec.Bar.StoppingAfterBattle, AutoFarmSpec.Bar.CancelStop);
            if (battleAuto && !Busy) return (AutoFarmSpec.Bar.Assist, "");
            if (battleAuto) return (AutoFarmSpec.Bar.InBattle, AutoFarmSpec.Bar.StopAfterBattle);
            string m = Clock.Unlimited ? Paused ? AutoFarmSpec.Bar.PausedOnly : AutoFarmSpec.Bar.Running
                : ClockText(Paused ? AutoFarmSpec.Bar.PausedPrefix : AutoFarmSpec.Bar.RunningPrefix, Clock.Left(now));
            return (m, Paused ? AutoFarmSpec.Bar.Resume : AutoFarmSpec.Bar.Stop);
        }

        string? _barClock, _barPrefix;
        long _barSecond = -1;

        /// <summary>
        /// <paramref name="prefix"/> + giờ còn lại <c>H:MM:SS</c>; thanh đọc mỗi khung hình nên chỉ dựng chuỗi mới khi giây hiện ra
        /// hay chữ đầu (đổi Tạm dừng, đổi ngôn ngữ) đổi.
        /// </summary>
        string ClockText(string prefix, long leftMs)
        {
            long second = Math.Max(0, leftMs) / 1000;
            if (_barClock == null || second != _barSecond || !ReferenceEquals(prefix, _barPrefix))
            {
                _barSecond = second;
                _barPrefix = prefix;
                _barClock = prefix + AutoClock.Format(second * 1000);
            }
            return _barClock;
        }

        public enum BarTap { Ignored, Window, Stopped, Resumed, StopAfterBattle }

        /// <summary>Chạm thanh (<c>sqj.a(x)</c> 0x27bdf84): không tự động thì bỏ qua; trong trận chỉ chữ phải có tác dụng (bật / huỷ
        /// "Dừng sau trận", phần thêm của bản làm lại); ngoài trận vùng chữ phải thì Tiếp tục / Dừng, còn lại mở cửa sổ.</summary>
        public BarTap TapBar(bool right, bool hasButton, int map, int zone, long now)
        {
            if (!Active) return BarTap.Ignored;
            if (Busy)
            {
                if (!right || !hasButton) return BarTap.Ignored;
                StopAfterBattle = !StopAfterBattle;
                return BarTap.StopAfterBattle;
            }
            if (right && hasButton)
            {
                if (Paused)
                {
                    Resume(map, zone, now);
                    return BarTap.Resumed;
                }
                UserStop(now);
                return BarTap.Stopped;
            }
            return BarTap.Window;
        }

        /// <summary>
        /// Vào trận khi đang tìm quái hay đã chém: C = 5, trả true (trận tự chơi). Tạm dừng, đang chờ server hay tắt thì trả false: người
        /// chơi tự đánh tay. Trận bị kéo vào (<paramref name="forced"/>: bị khiêu chiến ở Tàn Sát của Tranh Bá,
        /// docs/remake/clan-war-plan.md mục 9) tới lúc nào cũng phải có người đánh, không thì thua vì lỡ lượt: tự động đang chạy ở bước nào
        /// ngoài trận (cả lúc nhặt đồ, sửa đồ sau trận trước, lúc chờ server trả lời gói bắt đầu) cũng thành trận tự chơi; xong trận thì
        /// nhặt, sửa rồi chạy tiếp như mọi trận, "Dừng sau trận" đã bấm vẫn giữ. Đang chờ server thì chưa biết server đã chạy tự động
        /// chưa, nên xong trận gửi lại gói bắt đầu (như <see cref="JoinBattle"/>).
        /// </summary>
        public bool EnteredBattle(bool forced = false)
        {
            bool seeking = Phase == AutoFarmPhase.Seeking || Phase == AutoFarmPhase.Challenging;
            if (!seeking && !(forced && (Phase == AutoFarmPhase.AfterBattle || Phase == AutoFarmPhase.Waiting))) return false;
            if (Phase == AutoFarmPhase.Waiting) _startAfterBattle = true;
            Phase = AutoFarmPhase.Battle;
            ChallengeFails = 0;
            _missMob = -1;
            _misses = 0;
            return true;
        }

        // docs/app/auto-fight-original.md#tiếp-tục-giữa-trận
        /// <summary>
        /// Chạy tiếp tự động ngay giữa trận đang đánh tay ("Tiếp tục" trên thanh; chủ game 16/12, game gốc không có):
        /// trận này thành trận tự động (<see cref="Busy"/>). Server không nhận gói bắt đầu lúc đang đánh nên gói chờ tới khi xong trận và
        /// nhặt đồ (<see cref="AfterBattleDone"/>). Đang tạm dừng ở đúng bản đồ thì chạy tiếp cài đặt và số đếm cũ; không thì là lần chạy
        /// mới với <paramref name="s"/> (cài đặt đã lưu của bản đồ). Trả false khi chưa chọn quái nào để chạy tiếp ngoài bản đồ: không đổi
        /// gì, người gọi chỉ để máy đánh nốt trận này.
        /// </summary>
        public bool JoinBattle(AutoSettings? s, int map, int zone)
        {
            if (Busy) return true;
            bool running = Phase == AutoFarmPhase.Seeking || Phase == AutoFarmPhase.Challenging;
            if (!running && !(Paused && map == Map && Running != null))
            {
                if (s == null || s.Mobs.Count == 0) return false;
                Losses = 0;
                Fights = 0;
                StopReason = null;
                Running = s.Copy();
            }
            Map = map;
            Zone = zone;
            TargetMob = BattleFlowSpec.AutoStop.NoTarget;
            StatusText = null;
            StopAfterBattle = false;
            _startAfterBattle = !running;
            Phase = AutoFarmPhase.Battle;
            return true;
        }

        /// <summary>Trận tự động xong: C = 6 (nhặt, sửa rồi về 2). Thua thì đếm; đủ số trận thua đặt trong cửa sổ
        /// (<see cref="AutoSettings.LossLimit"/>, 0 là không dừng) thì dừng có lời. Phần đếm thua là của bản làm lại.</summary>
        /// <param name="lost">trận có kết quả và là thua; trận bị huỷ (không có gói kết quả) không tính là thua.</param>
        public void LeftBattle(bool lost, long now)
        {
            if (!Busy) return;
            Phase = AutoFarmPhase.AfterBattle;
            Fights++;
            if (!lost) return;
            Losses++;
            int limit = Running?.LossLimit ?? 0;
            if (limit > 0 && Losses >= limit) StopWith(FarmText.Lost(Losses), now);
        }

        /// <summary>Sau trận đã nhặt, sửa xong (C = 6): đã bấm "Dừng sau trận" thì dừng có lời; bật lại giữa trận
        /// (<see cref="JoinBattle"/>) thì giờ mới gửi gói bắt đầu; không thì về tìm quái (C = 2).</summary>
        public void AfterBattleDone(long now)
        {
            if (Phase != AutoFarmPhase.AfterBattle) return;
            if (StopAfterBattle) StopWith(FarmText.StoppedAfterBattle, now);
            else if (_startAfterBattle && Running != null) Send(Running, Map, Zone);
            else Phase = AutoFarmPhase.Seeking;
        }

        /// <summary>Lời thách đấu không thành trận (hộp VS huỷ, hay đã chém mà không mở trận: server từ chối, chém trượt): bỏ con
        /// <paramref name="mob"/> (mã của con, −1 không rõ) <see cref="AutoFarmSpec.Loop.UnreachableMs"/> ms, về tìm quái; quá
        /// <see cref="AutoFarmSpec.Loop.ChallengeTries"/> lần liền thì dừng. Số lần và thời gian bỏ là của bản làm lại.</summary>
        public void ChallengeFailed(long mob, long now)
        {
            if (Phase != AutoFarmPhase.Challenging && Phase != AutoFarmPhase.Seeking) return;
            if (mob >= 0) _skipUntil[mob] = now + AutoFarmSpec.Loop.UnreachableMs;
            TargetMob = BattleFlowSpec.AutoStop.NoTarget;
            Phase = AutoFarmPhase.Seeking;
            if (++ChallengeFails >= AutoFarmSpec.Loop.ChallengeTries) StopWith(FarmText.CantEnter, now);
        }

        /// <summary>
        /// Hộp VS của con đang chém bị một trận bị kéo vào thay (Tàn Sát của Tranh Bá): không phải thách đấu hỏng, không đếm vào
        /// <see cref="ChallengeFails"/> (đủ <see cref="AutoFarmSpec.Loop.ChallengeTries"/> lần là dừng tự động) và không bỏ con đó; về tìm
        /// quái, trận bị kéo vào mở ngay sau đó (<see cref="EnteredBattle"/>).
        /// </summary>
        public void ChallengeReplaced()
        {
            if (Phase == AutoFarmPhase.Challenging) Phase = AutoFarmPhase.Seeking;
        }

        /// <summary>
        /// Nhát chém hết mà không trúng con nào (quái vừa đi khỏi tầm): về tìm quái, không tính là thách đấu hỏng (Online quái tự đi
        /// nên trượt thường gặp; trước đây ba lần trượt liền là dừng hẳn tự động). Trượt <see cref="AutoFarmSpec.Loop.ChallengeTries"/>
        /// lần liền cùng một con thì bỏ con đó <see cref="AutoFarmSpec.Loop.UnreachableMs"/> ms (hộp chém không bao giờ trúng nó).
        /// </summary>
        public void SwingMissed(long mob, long now)
        {
            if (Phase != AutoFarmPhase.Challenging) return;
            Phase = AutoFarmPhase.Seeking;
            if (mob != _missMob)
            {
                _missMob = mob;
                _misses = 0;
            }
            if (++_misses < AutoFarmSpec.Loop.ChallengeTries) return;
            if (mob >= 0) _skipUntil[mob] = now + AutoFarmSpec.Loop.UnreachableMs;
            TargetMob = BattleFlowSpec.AutoStop.NoTarget;
            _missMob = -1;
            _misses = 0;
        }

        /// <summary>Bỏ con <paramref name="mob"/> tới <paramref name="until"/> (không tới được).</summary>
        public void Skip(long mob, long until) => _skipUntil[mob] = until;

        /// <summary>Con <paramref name="mob"/> đang bị bỏ qua lúc <paramref name="now"/>.</summary>
        public bool Skipped(long mob, long now) => _skipUntil.TryGetValue(mob, out long until) && until > now;
    }

    /// <summary>Tự động đang bật lúc mất kết nối (<see cref="AutoFarmController.Suspend"/>): cài đặt, bản đồ lúc đó và có đang tạm
    /// dừng không.</summary>
    public sealed class AutoResume
    {
        public AutoResume(AutoSettings settings, int map, bool paused = false)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Map = map;
            Paused = paused;
        }

        public AutoSettings Settings { get; }
        public int Map { get; }
        /// <summary>Đang tạm dừng lúc mất kết nối: vào lại thì tạm dừng, chờ người chơi bấm Tiếp tục.</summary>
        public bool Paused { get; }
    }
}
