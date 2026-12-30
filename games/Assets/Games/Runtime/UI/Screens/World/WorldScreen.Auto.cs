using System;
using System.Collections.Generic;
using Games.Controls;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;

namespace Games.UI.Screens
{
    // docs/app/auto-power-saver.md#vuốt-home-không-tạm-dừng
    /// <summary>
    /// Lần chạm nào tính là của người chơi (tạm dừng tự động). Android, iOS đưa cả cử chỉ hệ thống (vuốt về Home, vuốt hiện thanh điều
    /// hướng) vào game như một lần chạm ở mép màn, rồi mới huỷ nó. Chạm giữa màn thì tính ngay; chạm ở mép dưới, trái, phải thì chờ:
    /// vuốt đi nhanh hay bị hệ thống huỷ là không tính, chạm rồi nhả tại chỗ hay giữ quá <see cref="HoldSeconds"/> là tính.
    /// </summary>
    sealed class AutoTouch
    {
        /// <summary>Bề dày mép và độ dời tối đa của một cú chạm tại chỗ, theo cạnh ngắn của màn (vùng cử chỉ của Android là 32 dp ≈ 8–9 %).</summary>
        internal const float EdgeShare = 0.09f, TapShare = 0.03f;
        internal const double HoldSeconds = 0.5;

        readonly Dictionary<int, (Vector2 at, double since)> _edge = new Dictionary<int, (Vector2, double)>();

        /// <summary>Ngón này đặt xuống ở mép màn, chưa biết là cử chỉ hệ thống hay của người chơi.</summary>
        public bool Waiting(int finger) => _edge.ContainsKey(finger);

        public void Clear() => _edge.Clear();

        /// <summary>Gọi mỗi khung cho từng ngón đang chạm; true khi lần chạm này là của người chơi.</summary>
        /// <param name="at">điểm ảnh, gốc dưới-trái như <c>Touch.position</c>.</param>
        /// <param name="onBar">ngón vừa đặt xuống trúng thanh tự động: nút của thanh tự lo.</param>
        public bool Counts(int finger, TouchPhase phase, Vector2 at, Vector2 screen, double now, bool onBar = false)
        {
            float side = Mathf.Min(screen.x, screen.y);
            if (phase == TouchPhase.Began)
            {
                _edge.Remove(finger);
                if (onBar) return false;
                float edge = side * EdgeShare;
                if (at.y >= edge && at.x >= edge && at.x <= screen.x - edge) return true;
                _edge[finger] = (at, now);
                return false;
            }
            if (!_edge.TryGetValue(finger, out (Vector2 at, double since) down)) return false;
            if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled) _edge.Remove(finger);
            if (phase == TouchPhase.Canceled) return false;
            return now - down.since >= HoldSeconds || phase == TouchPhase.Ended && (at - down.at).magnitude < side * TapShare;
        }
    }

    // docs/app/auto-fight-original.md#khi-đang-tự-động
    /// <summary>
    /// Tự động trên màn bản đồ: nối <see cref="AutoFarmController"/> với gói (Online: <see cref="RemoteAuto"/>; Offline:
    /// <see cref="OfflineMocks.Auto"/> của Games.Dev), với cửa sổ và thanh của HUD, tạm dừng khi người chơi chạm hay bấm phím, và vòng
    /// tìm quái → đi tới → chém → trận tự chơi → đóng hộp kết quả → nhặt → sửa đồ hỏng → lặp lại.
    /// </summary>
    sealed class WorldAuto
    {
        readonly AutoTransport _autoTransport;
        RemoteAuto _auto;
        bool _autoHooked;
        readonly AutoSeek _seek = new AutoSeek();
        readonly AutoTouch _touch = new AutoTouch();
        bool _swiping;
        long _challengeKey = -1;
        long _afterAt = -1;
        // Lúc xong việc sau trận (chờ SeekDelayMs); −1: chưa chờ.
        long _doneAt = -1;
        // Ô đang mặc đã xin sửa trước trận sắp tới (mỗi ô một lần); true: túi đủ búa nên chờ sửa xong.
        readonly Dictionary<int, bool> _repairs = new Dictionary<int, bool>();
        long _repairAt = -1;

        public WorldAuto(WorldScreen host)
        {
            Host = host;
            _autoTransport = new AutoTransport(this);
        }

        WorldScreen Host { get; }

        GameApp App => Host.Game;

        AutoFarmController AutoFarm => Host.AutoFarm;

        /// <summary>Phía ngoài của <see cref="AutoFarmController"/> trên màn này (GameApp giữ cả phiên, hay bộ riêng của màn khi không có app).</summary>
        internal IAutoTransport Transport => _autoTransport;

        long AutoNow => Host.AutoNow;

        int MapId => Host._view?.Map != null ? Host._view.Map.id : -1;

        int ZoneNow => Host._hud != null ? Host._hud.State.Zone.Current : 0;

        int Level => App != null && App.Character != null ? App.Character.level : 0;

        /// <summary>Gắn gói và các nút của HUD. Không gỡ khi màn ẩn: trong trận nút "Tự chơi" vẫn gửi qua <see cref="AutoTransport"/>.</summary>
        internal void Attach(RemoteAuto auto)
        {
            if (!_autoHooked)
            {
                _autoHooked = true;
                Host._hud.AutoOpened += OnAutoOpened;
                Host._hud.AutoStartHandler = OnAutoStart;
                Host._hud.AutoStopHandler = () => AutoFarm.UserStop(AutoNow);
                Host._hud.AutoBar.Place = () => (MapId, ZoneNow);
                Host._hud.State.Auto.LoadPieces();
                HudPrefs.RaiseOldManaCount();
                Host._hud.State.Auto.SkillsPicked = SaveSkills;
            }
            // docs/app/auto-fight-original.md#bản-120-icon-tự-động-trên-hud: máy chủ gốc gửi com.mh.a.sqh = 1 (s2c/1209) nên hàng sự
            // kiện có ô thứ năm "Tự động"; bản làm lại luôn có tự động (Online lẫn Offline) nên bật như máy chủ gốc.
            Host._hud.State.Frame.QuickRowFull = true;
            if (_auto != auto)
            {
                if (_auto != null) _auto.Status -= OnAutoStatus;
                _auto = auto;
                if (_auto != null) _auto.Status += OnAutoStatus;
            }
            _autoTransport.Linked = true;
            if (_auto != null && _auto.TakeStatus() is AutoStatus missed) OnAutoStatus(missed);
        }

        /// <summary>Gửi gói Auto: Online qua <see cref="RemoteAuto"/>; Offline nguồn giả trả lời ngay trên máy.</summary>
        bool SendAuto(byte[] payload)
        {
            // Mọi lối chạy (Bắt đầu, Tiếp tục, nối lại) đều qua gói này; server từ chối khi nhẫn hỏng nên xin đổi nhẫn trước nó.
            if (AutoMessages.IsBegin(payload))
            {
                Host.SwapRingBeforeAuto(AutoNow);
                _repairs.Clear();
            }
            if (_auto != null) return _auto.Send(payload);
            AutoStatus st = Host.Mocks?.Auto?.Invoke(payload, Level);
            if (st != null) OnAutoStatus(st);
            return st != null;
        }

        /// <summary>Thôi gửi gói Auto tới lần gắn sau (<see cref="Attach"/>): ảnh mock đặt trạng thái tự động mà không gửi gì.</summary>
        internal void UnlinkSend() => _autoTransport.Linked = false;

        /// <summary>Ra khỏi trận của mình (không phải xem): các mốc chờ sau trận (đóng hộp kết quả, tìm quái) đếm lại từ đầu, đồ hỏng được xin
        /// sửa lại trước trận sau.</summary>
        internal void BattleLeft()
        {
            ResetAfter();
            _repairs.Clear();
        }

        /// <summary>Hộp VS bị huỷ (server từ chối, hết giờ chờ): thách đấu con đang nhắm hỏng.</summary>
        internal void ChallengeFailed() => AutoFarm.ChallengeFailed(_challengeKey, AutoNow);

        /// <summary>Phía ngoài của <see cref="AutoFarmController"/> trên màn này. Trước lần gắn đầu (<see cref="Attach"/>) không gửi,
        /// không báo, không đụng đường đi; tự động của bản làm lại không giữ phím nên <see cref="KeyUp"/> không làm gì.</summary>
        sealed class AutoTransport : IAutoTransport
        {
            readonly WorldAuto _owner;

            /// <summary>Đã gắn gói (<see cref="Attach"/>), chưa bị tháo (<see cref="UnlinkSend"/>).</summary>
            internal bool Linked;

            public AutoTransport(WorldAuto owner) => _owner = owner;

            public bool Send(byte[] payload) => Linked && _owner.SendAuto(payload);

            public void Toast(string text)
            {
                if (_owner._autoHooked) _owner.ToastAnywhere(text);
            }

            public void KeyUp(int key) { }

            public bool PathWalking => _owner._autoHooked && _owner.Host.PathDriver.Path.Active;

            public void StopPathWalk()
            {
                if (_owner._autoHooked) _owner.Host.PathDriver.Stop(null);
            }
        }

        void OnAutoStatus(AutoStatus st) => AutoFarm.OnStatus(st, AutoNow);

        void ToastAnywhere(string text)
        {
            UiScreen now = App != null && App.Screens != null ? App.Screens.Current : null;
            UiKit.Toast(now != null ? now.Root : Host.Root, text);
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        /// <summary>Mở cửa sổ: gửi <c>[0]</c>; danh sách quái của bản đồ đang đứng; đang chạy thì cài đặt đang dùng (<c>sqb.e()</c>),
        /// không thì cài đặt đã lưu của bản đồ này (<c>sqlr.f(map)</c>); thứ tự quân và hai ô của nó thì chung mọi bản đồ
        /// (<c>auto_piece_priority</c>).</summary>
        void OnAutoOpened()
        {
            _autoTransport.Send(AutoMessages.OpenWindow());
            HudState s = Host._hud.State;
            // Tạm dừng rồi sang bản đồ khác: cài đặt đang chạy là của bản đồ cũ, lấy cài đặt đã lưu của bản đồ này.
            AutoSettings saved = ApplySaved();
            s.Auto.LossLimit = saved?.LossLimit ?? FarmLoop.LossLimitDefault;
            s.Auto.LoadPieces();
            s.Auto.Mobs = MobChoices(Host._view, saved);
        }

        /// <summary>Danh sách quái (<c>sqa.i()</c> 0x27a9fcc): mỗi loại một dòng, theo thứ tự gặp trên bản đồ, không sắp. Bỏ boss tên đỏ
        /// (<see cref="MobSpec.NameColor.RedKind"/>, bản làm lại); quái tên vàng như Chỉ Huy Sơn Tặc M1 vẫn là quái thường, có trong danh sách.</summary>
        internal static List<AutoState.AutoMob> MobChoices(MapView view, AutoSettings saved)
        {
            var list = new List<AutoState.AutoMob>();
            if (view?.Entities == null) return list;
            foreach (MapEntityLayer.MobView m in view.Entities.Mobs)
            {
                MapEntityArt.Mob k = m.Kind;
                if (k == null || k.kind == MobSpec.NameColor.RedKind) continue;
                int id = MobId(k);
                if (list.Exists(a => a.Id == id)) continue;
                list.Add(new AutoState.AutoMob
                {
                    Name = k.name, Level = k.level, Id = id, Element = k.element, Sprite = k.mapSprite > 0 ? k.mapSprite : k.sprite,
                });
            }
            // Chỉ đánh một loại (chủ game 09/12): cài đặt cũ lưu nhiều loại thì giữ loại đầu tiên còn trên bản đồ.
            if (saved != null)
                foreach (int id in saved.Mobs)
                    if (list.Find(a => a.Id == id) is AutoState.AutoMob first)
                    {
                        first.Selected = true;
                        break;
                    }
            return list;
        }

        /// <summary>Mã loại quái: của server (Online, kể cả mã 0 như Gà Điên M1); Offline không có mã nên dùng tấm hình (mỗi loại
        /// một tấm).</summary>
        internal static int MobId(MapEntityArt.Mob k) => k.fromServer ? k.id : k.sprite;

        string OnAutoStart(AutoSettings s)
        {
            long now = AutoNow;
            bool resume = AutoFarm.Paused;
            AutoFarmError error = AutoFarm.StartPressed(s, Level, MapId, ZoneNow, now);
            if (error != AutoFarmError.None) return AutoFarmErrorText.Of(error, AutoFarm.Clock.Level);
            HudPrefs.SaveAutoSettings(MapId, s.Write());
            s.Apply(AutoFarm.Play);
            SaveSkills();
            HudPrefs.ApplyPotions(AutoFarm.Play);
            if (Host.PathDriver.Path.Active) Host.PathDriver.Stop(null);
            _seek.Reset();
            _challengeKey = -1;
            ResetAfter();
            // Tạm dừng rồi Tiếp tục: chạy với quái vừa chọn, quên con đang nhắm của lần trước.
            if (resume) AutoFarm.ResumeWith(s, MapId, ZoneNow, now);
            else AutoFarm.Begin(s, MapId, ZoneNow);
            return null;
        }

        // docs/app/auto-fight-original.md#đánh-hộ
        /// <summary>Nút "Đánh hộ" trong trận (<see cref="BattleScreen.AutoAssist"/>): máy đánh nốt trận này với cài đặt đánh (bình, chưởng, Farm nhanh)
        /// đã lưu của bản đồ; tự động ngoài bản đồ không đổi. Thiếu cấp, hết giờ thì không bật, trả câu báo.</summary>
        internal (bool on, string text) AssistBattle()
        {
            AutoFarmError error = AutoFarm.Allowed(Level, AutoNow);
            if (error != AutoFarmError.None) return (false, AutoFarmErrorText.Of(error, AutoFarm.Clock.Level));
            ApplyBattleSettings();
            return (true, null);
        }

        /// <summary>"Tiếp tục" trên thanh lúc đang trong trận (<see cref="BattleScreen.AutoJoin"/>): trận này thành trận tự động, xong thì tự động
        /// chạy tiếp ngoài bản đồ. Đã sang bản đồ khác mà ở đó chưa chọn quái thì máy chỉ đánh nốt trận này.</summary>
        internal (bool on, string text) JoinBattle()
        {
            (bool on, string text) = AssistBattle();
            if (!on) return (false, text);
            _seek.Reset();
            _challengeKey = -1;
            return (true, AutoFarm.JoinBattle(ApplyBattleSettings(), MapId, ZoneNow) ? null : BattleViewSpec.Buttons.AutoThisBattle);
        }

        /// <summary>Đưa cài đặt của bản đồ đang đứng vào cài đặt đánh trong trận (<see cref="ApplySaved"/>), cùng số bình và Farm nhanh.</summary>
        internal AutoSettings ApplyBattleSettings()
        {
            AutoSettings s = ApplySaved();
            HudPrefs.ApplyPotions(AutoFarm.Play);
            return s;
        }

        /// <summary>Cài đặt của bản đồ đang đứng: của lần chạy đang tạm dừng ở đúng bản đồ này, không thì cài đặt đã lưu (null: chưa lưu, giữ cài đặt
        /// đang có). Các chưởng tích là của riêng nhân vật này khi đã tích lần nào ở bản đồ này.</summary>
        AutoSettings ApplySaved()
        {
            AutoSettings s = RunningHere ?? AutoSettings.Parse(HudPrefs.AutoSettings(MapId));
            s?.Apply(AutoFarm.Play);
            if (SelfId != 0 && HudPrefs.AutoSkills(SelfId, MapId) is List<int> own)
            {
                AutoFarm.Play.Skills = own;
                if (s != null) s.Skills = new List<int>(own);
            }
            return s;
        }

        AutoSettings RunningHere => AutoFarm.Active && AutoFarm.Map == MapId ? AutoFarm.Running : null;

        /// <summary>ID nhân vật của mình (gói SelfId); 0 khi chưa nhận: các chưởng tích chỉ lưu theo bản đồ khi Bắt đầu.</summary>
        ulong SelfId => Host._character?.SelfId ?? 0;

        /// <summary>Lưu các chưởng đang tích cho nhân vật này ở bản đồ này; đang chạy ở đây thì lần chạy dùng theo luôn.</summary>
        void SaveSkills()
        {
            if (SelfId != 0) HudPrefs.SaveAutoSkills(SelfId, MapId, AutoFarm.Play.Skills);
            if (RunningHere is AutoSettings run) run.Skills = new List<int>(AutoFarm.Play.Skills);
        }

        /// <summary>Vừa tự nối lại và vào lại bản đồ (games/README.md#kết-nối-lại): tự động đang chạy lúc mất kết nối thì chạy lại
        /// nếu vẫn ở bản đồ đó (<see cref="AutoFarmController.Restore"/>), vòng tìm quái bắt đầu lại.</summary>
        void Restore(AutoResume resume)
        {
            _seek.Reset();
            _challengeKey = -1;
            ResetAfter();
            AutoFarm.Restore(resume, MapId, ZoneNow);
        }

        // docs/app/auto-fight-original.md#tạm-dừng
        /// <summary>Đầu khung: <c>com.mh.b.sqd</c> (chạm không trúng thanh, phím bất kỳ, lúc không trong trận) thì tạm dừng. Trả
        /// true khi tự động đang điều khiển nhân vật (màn bỏ qua cần ảo của người chơi trong khung này).</summary>
        internal bool Frame()
        {
            _swiping = false;
            if (!AutoFarm.Active)
            {
                _touch.Clear();
                return false;
            }
            // Màn treo máy nuốt mọi lần chạm; vuốt hay phím mở khoá không tạm dừng tự động: docs/app/auto-power-saver.md.
            bool saver = App?.PowerSaver != null && App.PowerSaver.SwallowsInput;
            // Mất focus (vuốt Home, cửa sổ nổi): ngón đang chờ ở mép là cử chỉ hệ thống. Có máy không gửi Canceled, ngón kẹt lại sẽ bị coi là
            // giữ 0,5 s của người chơi và tạm dừng tự động trong cửa sổ nổi.
            bool unfocused = Application.isPlaying && !Application.isFocused;
            if (saver || unfocused || AutoFarm.Paused || AutoFarm.Busy) _touch.Clear();
            else if (PlayerTouched()) PlayerPause();
            // Đang vuốt Home qua vùng cần ảo lúc tự động chờ hay nhặt đồ: cần không được kéo nhân vật đi.
            return _swiping || AutoFarm.Phase == AutoFarmPhase.Seeking || AutoFarm.Phase == AutoFarmPhase.Challenging;
        }

        /// <summary>Người chơi giành quyền điều khiển: tạm dừng tự động (trong trận thì không).</summary>
        internal void PlayerPause()
        {
            if (AutoFarm.Pause()) ReleaseAutoKeys();
        }

        /// <summary>Màn bản đồ vừa mở lại: các ngón đang chờ là của lần trước.</summary>
        internal void ForgetTouches() => _touch.Clear();

        static readonly List<UnityEngine.EventSystems.RaycastResult> AutoHits = new List<UnityEngine.EventSystems.RaycastResult>();

        bool OnBar(Vector2 screen)
        {
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            AutoHits.Clear();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, AutoHits);
            return AutoHits.Count > 0 && Host._hud.OnAutoBar(AutoHits[0].gameObject);
        }

        bool PlayerTouched()
        {
            // Vuốt Home bắt đầu trên vùng cần ảo cũng kéo cần: mọi ngón đang chờ ở mép màn thì chưa tính cần ảo.
            bool touched = false, swiping = Application.isPlaying && Input.touchCount > 0;
            for (int i = 0; Application.isPlaying && i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                bool waited = _touch.Waiting(t.fingerId);
                touched |= _touch.Counts(t.fingerId, t.phase, t.position, new Vector2(Screen.width, Screen.height), Time.unscaledTimeAsDouble,
                    t.phase == TouchPhase.Began && OnBar(t.position));
                swiping &= waited || _touch.Waiting(t.fingerId);
            }
            if (touched || !swiping && GameInput.Move != Vector2.zero || GameInput.Pressed(GameAction.Jump) || GameInput.Pressed(GameAction.Attack) || GameInput.EnterPressed) return true;
            _swiping = swiping;
            // Unity giả chuột từ ngón chạm: đang chạm thì đã xét ở trên.
            if (!Application.isPlaying || Input.touchCount > 0) return false;
            bool mouse = false;
            for (int b = 0; b < 3; b++)
            {
                if (!Input.GetMouseButtonDown(b)) continue;
                mouse = true;
                if (!OnBar(Input.mousePosition)) return true;
            }
            return Input.anyKeyDown && !mouse;
        }

        void ReleaseAutoKeys()
        {
            Host._keys.Stick(0);
            Host._view?.Body?.DropKeys();
            _seek.Reset();
        }

        /// <summary>Một tick logic, trước khi nhân vật bước (<c>sqb.a(sqir)</c>).</summary>
        internal void Tick()
        {
            long now = AutoNow;
            if (App != null && Host.EntryArrived && App.TakeRejoined())
            {
                Host.PickupRejoined(now);
                Host.RingRejoined();
                if (App.TakeAutoResume() is AutoResume resume) Restore(resume);
            }
            if (Host._view == null || Host._free) return;
            bool picking = Host.TickPickup(now);
            if (!AutoFarm.Active) return;
            AutoFarm.CheckPlace(MapId, ZoneNow, now);
            switch (AutoFarm.Phase)
            {
                case AutoFarmPhase.Seeking:
                    Seek(now);
                    break;
                case AutoFarmPhase.Challenging:
                    // Nhát chém hết mà không trúng: về tìm lại. Trúng thì OnFight mở hộp VS (Host.Transition); hộp bị huỷ (server từ
                    // chối, hết giờ chờ) mới là thách đấu hỏng (CancelFight → ChallengeFailed).
                    if (Host.Transition == null && Host._view.Fighting < 0 && Host._view.Body != null && Host._view.Body.State != MoveState.Attack)
                        AutoFarm.SwingMissed(_challengeKey, now);
                    break;
                case AutoFarmPhase.AfterBattle:
                    AfterBattle(now, picking);
                    break;
            }
        }

        void Seek(long now)
        {
            if (Host.Transition != null || Host._view.Fighting >= 0 || Host._view.Body == null || Host._view.Entities == null) return;
            if (Host.TickRing(now) || TickRepair(now))
            {
                Host._keys.Stick(0);
                return;
            }
            int index = PickTarget(now, out long key);
            AutoFarm.TargetMob = index;
            if (index < 0)
            {
                Host._keys.Stick(0);
                return;
            }
            MobWalker w = Host._view.Entities.Mobs[index].Walker;
            AutoSeek.Outcome outcome = _seek.Tick(Host._view.Body, Host._keys, w, key, out int mask);
            switch (outcome)
            {
                case AutoSeek.Outcome.Walking:
                    Host._keys.Stick(mask);
                    break;
                case AutoSeek.Outcome.InRange:
                    // Tới tầm là chém ngay (người dùng 05/12: không đứng chờ); chém chưa được thì thử lại tick sau.
                    Host._keys.Stick(0);
                    // Chỉ con đang nhắm (hay con khác cùng loại đã chọn) mới tính trúng: quái khác đi sát cũng chạm hộp chém thì không
                    // chém nhầm (người dùng 07/12: chọn Độc Hoa mà chém vào Dê), #nhát-chém-tự-động.
                    // Chém không được thì đếm tick chém hỏng (AutoSeek.SwingFailed, riêng với giờ đi tới): hết giờ thì bỏ con này.
                    if (!Host._view.Attack(index, i => Eligible(i, now)))
                    {
                        if (_seek.SwingFailed()) GiveUp(key, now);
                        break;
                    }
                    _challengeKey = key;
                    AutoFarm.Phase = AutoFarmPhase.Challenging;
                    break;
                default:
                    GiveUp(key, now);
                    break;
            }
        }

        /// <summary>Không tới được con <paramref name="key"/> (hay đứng trước nó quá lâu mà chém không được): bỏ qua nó một lúc.</summary>
        void GiveUp(long key, long now)
        {
            Host._keys.Stick(0);
            AutoFarm.Skip(key, now + FarmLoop.UnreachableMs);
            AutoFarm.TargetMob = BattleFlowSpec.AutoStop.NoTarget;
        }

        static long KeyOf(MapEntityLayer.MobView m, int index) => m.Spawn != 0 ? m.Spawn : (1L << 32) + index;

        /// <summary>Quái thứ <paramref name="i"/> thuộc loại đã chọn, đang hiện, không ai đánh, không bị bỏ qua lúc này.</summary>
        bool Eligible(int i, long now)
        {
            AutoSettings s = AutoFarm.Running;
            IReadOnlyList<MapEntityLayer.MobView> mobs = Host._view?.Entities?.Mobs;
            if (s == null || mobs == null || i < 0 || i >= mobs.Count) return false;
            MapEntityLayer.MobView m = mobs[i];
            if (!m.Node.gameObject.activeSelf || m.Fighting || m.Kind == null || !s.Mobs.Contains(MobId(m.Kind))) return false;
            return !AutoFarm.Skipped(KeyOf(m, i), now);
        }

        /// <summary>Con gần nhất trong các loại đã chọn, đang hiện, không ai đánh; giữ con đang nhắm khi nó còn hợp lệ.</summary>
        int PickTarget(long now, out long key)
        {
            key = -1;
            IReadOnlyList<MapEntityLayer.MobView> mobs = Host._view.Entities.Mobs;
            if (AutoFarm.Running == null) return -1;
            int cur = AutoFarm.TargetMob;
            if (cur >= 0 && cur < mobs.Count && Eligible(cur, now))
            {
                key = KeyOf(mobs[cur], cur);
                return cur;
            }
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < mobs.Count; i++)
            {
                if (!Eligible(i, now)) continue;
                MobWalker w = mobs[i].Walker;
                float d = Mathf.Abs(w.CenterX - Host._view.Feet.x) + Mathf.Abs(w.Y + w.Height - Host._view.Feet.y);
                if (d < bestD) (best, bestD) = (i, d);
            }
            if (best >= 0) key = KeyOf(mobs[best], best);
            return best;
        }

        // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
        /// <summary>Sau trận (C = 6): đóng hộp kết quả sau <see cref="AutoFarmSpec.Loop.ResultCloseMs"/>, chờ nhặt rương xong
        /// (<paramref name="picking"/>, <see cref="WorldPickup"/>), rồi về tìm quái; đồ hỏng sửa ở đó (<see cref="TickRepair"/>). Thứ tự là
        /// của bản làm lại.</summary>
        void AfterBattle(long now, bool picking)
        {
            if (_afterAt < 0) _afterAt = now;
            if (Host.Result != null)
            {
                if (now - _afterAt < FarmLoop.ResultCloseMs) return;
                Host.CloseResult();
            }
            if (picking)
            {
                _doneAt = -1;
                return;
            }
            if (_doneAt < 0) _doneAt = now;
            // Sắp dừng thì không còn lượt tìm quái nào để sửa.
            if (AutoFarm.StopAfterBattle) TickRepair(now);
            if (now - _doneAt < FarmLoop.SeekDelayMs) return;
            ResetAfter();
            _seek.Reset();
            AutoFarm.AfterBattleDone(now);
        }

        void ResetAfter() => _afterAt = _doneAt = -1;

        /// <summary>"Tự sửa đồ hỏng trước khi đánh": xin sửa các món đang mặc đã hết độ bền ở những ô đã tích. True khi chưa được đi tìm quái: đang
        /// chờ sửa xong (<see cref="FarmLoop.RepairWaitMs"/>), hay vừa mất kết nối. Thiếu búa thì vẫn xin để server báo, nhưng không chờ.</summary>
        bool TickRepair(long now)
        {
            AutoState auto = Host._hud.State.Auto;
            RemoteCharacter c = Host._character;
            if (c == null || !auto.Repair) return false;
            int hammers = -1, mask = auto.RepairMask;
            bool waiting = false;
            for (int i = 0; i < AutoFarmSpec.RepairSlots.Count; i++)
            {
                int slot = AutoFarmSpec.RepairSlots[i];
                if ((mask & (1 << i)) == 0 || !(c.DurabilityOf(DurabilityRow.Worn, slot) is DurabilityRow d) || d.Max == 0 || d.Current > 0) continue;
                // Server không cho sửa nhẫn Luyện Ngục.
                if (slot == AutoRing.EquipSlot && AutoRing.WornTier(c) > 0) continue;
                if (!_repairs.TryGetValue(slot, out bool enough))
                {
                    if (hammers < 0) hammers = Hammers(c);
                    int need = HammersFor(c, slot);
                    if (!c.Repair(DurabilityRow.Worn, slot)) return true;
                    enough = need <= hammers;
                    if (enough) hammers -= need;
                    _repairs[slot] = enough;
                    _repairAt = now;
                }
                waiting |= enough;
            }
            return waiting && now - _repairAt < FarmLoop.RepairWaitMs;
        }

        static int Hammers(RemoteCharacter c)
        {
            int count = 0;
            foreach (ItemRow it in c.Bag)
                if (ItemArt.Catalog.Get(ServerItemIds.ClientItemId(it.ItemId))?.type == ItemActionSpec.HammerType) count += it.Quantity;
            return count;
        }

        /// <summary>Số búa để sửa món đang mặc ở ô <paramref name="slot"/> (bảng vật phẩm, như dòng "Cần N búa" của cửa sổ món).</summary>
        static int HammersFor(RemoteCharacter c, int slot)
        {
            foreach (ItemRow it in c.Equipment)
                if (it.Slot == slot) return Math.Max(1, ItemArt.Catalog.Get(ServerItemIds.ClientItemId(it.ItemId))?.hammers ?? 1);
            return 1;
        }
    }
}
