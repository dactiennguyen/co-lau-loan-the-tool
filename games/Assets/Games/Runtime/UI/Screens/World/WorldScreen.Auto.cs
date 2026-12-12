using System;
using System.Collections.Generic;
using Games.Controls;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Map;
using UnityEngine;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;

namespace Games.UI.Screens
{
    // docs/app/auto-fight-original.md#khi-đang-tự-động
    /// <summary>
    /// Tự động trên màn bản đồ: nối <see cref="AutoFarmController"/> với gói (Online: <see cref="RemoteAuto"/>; Offline:
    /// <see cref="OfflineMocks.Auto"/> của Games.Dev), với cửa sổ và thanh của HUD, tạm dừng khi người chơi chạm hay bấm phím, và vòng
    /// tìm quái → đi tới → chém → trận tự chơi → đóng hộp kết quả → nhặt, sửa → lặp lại.
    /// </summary>
    sealed class WorldAuto
    {
        readonly AutoTransport _autoTransport;
        RemoteAuto _auto;
        bool _autoHooked;
        readonly AutoSeek _seek = new AutoSeek();
        long _challengeKey = -1;
        long _afterAt = -1;
        // Lúc xong việc sau trận (chờ SeekDelayMs); −1: chưa chờ.
        long _doneAt = -1;
        // Lúc xin nhặt rương gần nhất sau trận (chờ server trả lời tới PickWaitMs); −1: chưa xin.
        long _lastPickAt = -1;
        // Đã xét xong mã người làm rơi của mình từ rương trận này (WorldGround.LearnSelf); chưa thì thử lại mỗi tick (rương về muộn).
        bool _learned;
        readonly HashSet<int> _repaired = new HashSet<int>();
        readonly HashSet<string> _picked = new HashSet<string>();
        // Trận đánh tay (không tự động) vừa xong: còn nhặt rương tới ManualPickMs sau lúc này (ra trận hay lần nhặt gần nhất); −1: không.
        long _manualSince = -1;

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
            if (_auto != null) return _auto.Send(payload);
            AutoStatus st = Host.Mocks?.Auto?.Invoke(payload, Level);
            if (st != null) OnAutoStatus(st);
            return st != null;
        }

        /// <summary>Thôi gửi gói Auto tới lần gắn sau (<see cref="Attach"/>): ảnh mock đặt trạng thái tự động mà không gửi gì.</summary>
        internal void UnlinkSend() => _autoTransport.Linked = false;

        /// <summary>Ra khỏi trận của mình (không phải xem): các mốc chờ sau trận (đóng hộp kết quả, chờ nhặt, tìm quái) đếm lại từ đầu;
        /// không tự động hay tự động đang tạm dừng (trận đó là trận đánh tay) thì nhặt rương sau trận (<see cref="PickAfterManualFight"/>).</summary>
        internal void BattleLeft()
        {
            ResetAfter();
            if (!AutoFarm.Active || AutoFarm.Paused) _manualSince = AutoNow;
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
            AutoSettings saved = AutoFarm.Active && AutoFarm.Map == MapId ? AutoFarm.Running : AutoSettings.Parse(HudPrefs.AutoSettings(MapId));
            saved?.Apply(AutoFarm.Play);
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
            AutoFarm.Play.MpPotion = HudPrefs.AutoMpPotion;
            AutoFarm.Play.MpPotionPct = HudPrefs.AutoMpPct;
            if (Host.PathDriver.Path.Active) Host.PathDriver.Stop(null);
            _seek.Reset();
            _challengeKey = -1;
            ResetAfter();
            // Tạm dừng rồi Tiếp tục: chạy với quái vừa chọn, quên con đang nhắm của lần trước.
            if (resume) AutoFarm.ResumeWith(s, MapId, ZoneNow, now);
            else AutoFarm.Begin(s, MapId, ZoneNow);
            return null;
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
            if (!AutoFarm.Active) return false;
            // Màn treo máy nuốt mọi lần chạm; vuốt hay phím mở khoá không tạm dừng tự động: docs/app/auto-power-saver.md.
            bool saver = App?.PowerSaver != null && App.PowerSaver.SwallowsInput;
            if (!saver && !AutoFarm.Paused && !AutoFarm.Busy && PlayerTouched() && AutoFarm.Pause()) ReleaseAutoKeys();
            return AutoFarm.Phase == AutoFarmPhase.Seeking || AutoFarm.Phase == AutoFarmPhase.Challenging;
        }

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
            if (GameInput.Move != Vector2.zero || GameInput.Pressed(GameAction.Jump) || GameInput.Pressed(GameAction.Attack) || GameInput.EnterPressed) return true;
            if (!Application.isPlaying) return false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && !OnBar(t.position)) return true;
            }
            bool mouse = false;
            for (int b = 0; b < 3; b++)
            {
                if (!Input.GetMouseButtonDown(b)) continue;
                mouse = true;
                if (!OnBar(Input.mousePosition)) return true;
            }
            return Input.anyKeyDown && !mouse && Input.touchCount == 0;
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
            if (Host._view != null && App != null && App.TakeAutoResume() is AutoResume resume) Restore(resume);
            if (Host._view == null || Host._free) return;
            // Tạm dừng (chạm màn hình) rồi đánh tay cũng nhặt như lúc không tự động; Tiếp tục thì ResetAfter bỏ phần nhặt này.
            if (!AutoFarm.Active || AutoFarm.Paused) PickAfterManualFight(AutoNow);
            if (!AutoFarm.Active) return;
            long now = AutoNow;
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
                    AfterBattle(now);
                    break;
            }
        }

        void Seek(long now)
        {
            if (Host.Transition != null || Host._view.Fighting >= 0 || Host._view.Body == null || Host._view.Entities == null) return;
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
                    // Chém không được thì tick này cũng tính vào giờ đi tới con này (AutoSeek.SwingFailed): hết giờ thì bỏ con này.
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
        /// <summary>Sau trận (C = 6): đóng hộp kết quả sau <see cref="AutoFarmSpec.Loop.ResultCloseMs"/>, nhặt rương trong tầm, sửa đồ
        /// hỏng theo các ô đã tích, rồi về tìm quái. Thứ tự và tầm là của bản làm lại.</summary>
        void AfterBattle(long now)
        {
            if (_afterAt < 0) _afterAt = now;
            if (Host.Result != null)
            {
                if (now - _afterAt < FarmLoop.ResultCloseMs) return;
                Host.CloseResult();
            }
            HudState s = Host._hud.State;
            if (!_learned) _learned = Host.LearnSelfFromDrops();
            // Mỗi tick một rương (PickNearby), kể cả trong lúc chờ đi tiếp (rương về muộn); xin nhặt xong thì chờ server trả lời (rương
            // mất khỏi đất) tối đa PickWaitMs rồi mới đi, như NetAutoMapTests.
            if (s.Auto.PickChest)
            {
                if (PickNearby(s.Auto.PickKinds))
                {
                    _lastPickAt = now;
                    _doneAt = -1;
                    return;
                }
                if (PickPending() && now - _lastPickAt < FarmLoop.PickWaitMs) return;
            }
            if (_doneAt < 0)
            {
                if (s.Auto.Repair) RepairBroken(s.Auto.RepairMask);
                _doneAt = now;
            }
            if (now - _doneAt < FarmLoop.SeekDelayMs) return;
            ResetAfter();
            _repaired.Clear();
            _seek.Reset();
            AutoFarm.AfterBattleDone(now);
        }

        /// <summary>Sau trận đánh tay: nhặt như sau trận tự động (Cài đặt › NHẶT ĐỒ, <see cref="PickNearby"/>), không đóng hộp kết quả,
        /// không sửa đồ, không đi đâu; thôi sau <see cref="FarmLoop.ManualPickMs"/> không có rương nào để nhặt. Phần thêm của bản làm lại.</summary>
        void PickAfterManualFight(long now)
        {
            if (_manualSince < 0) return;
            AutoState auto = Host._hud.State.Auto;
            if (!_learned) _learned = Host.LearnSelfFromDrops();
            if (auto.PickChest)
            {
                if (PickNearby(auto.PickKinds))
                {
                    _lastPickAt = _manualSince = now;
                    return;
                }
                if (PickPending() && now - _lastPickAt < FarmLoop.PickWaitMs) return;
            }
            if (now - _manualSince >= FarmLoop.ManualPickMs) ResetAfter();
        }

        /// <summary>Nhặt một rương mỗi tick (mỗi rương một lần): rương trong tầm quanh chân, hay đồ trận mình vừa đánh ở bất kỳ đâu
        /// (<see cref="WorldScreen.FromMyFight"/>: trận rơi nhiều món, đứng lơ lửng lúc thách đấu); chỉ các loại đang tích trong
        /// <paramref name="kinds"/> (<see cref="AutoState.PickKinds"/>). True khi vừa nhặt.</summary>
        bool PickNearby(int kinds)
        {
            if (Host._view == null) return false;
            foreach (GroundDrop d in Host._view.Drops)
            {
                if (d.Gone || _picked.Contains(d.Uid) || !AutoPickKinds.Allows(kinds, d.ItemId)) continue;
                if (!InPickRange(d) && !Host.FromMyFight(d)) continue;
                if (!Host.MayAutoPick(d)) continue;
                _picked.Add(d.Uid);
                Host.Pick(d);
                return true;
            }
            return false;
        }

        /// <summary>Rương trong tầm nhặt quanh chân (±<see cref="AutoFarmSpec.Loop.PickRangeX"/> × ±<see cref="AutoFarmSpec.Loop.PickRangeY"/>).</summary>
        bool InPickRange(GroundDrop d)
        {
            Vector2 feet = Host._view.Feet;
            return Mathf.Abs(d.X - feet.x) <= FarmLoop.PickRangeX && Mathf.Abs(d.Y - feet.y) <= FarmLoop.PickRangeY;
        }

        /// <summary>Còn rương đã xin nhặt mà server chưa trả lời (chưa mất khỏi đất).</summary>
        bool PickPending()
        {
            if (Host._view == null || _picked.Count == 0) return false;
            foreach (GroundDrop d in Host._view.Drops)
                if (!d.Gone && _picked.Contains(d.Uid)) return true;
            return false;
        }

        void ResetAfter()
        {
            _afterAt = _doneAt = _lastPickAt = _manualSince = -1;
            _learned = false;
            _picked.Clear();
        }

        void RepairBroken(int mask)
        {
            RemoteCharacter c = App?.Services.RemoteCharacter;
            if (c == null) return;
            for (int i = 0; i < AutoFarmSpec.RepairSlots.Count; i++)
            {
                int slot = AutoFarmSpec.RepairSlots[i];
                if ((mask & (1 << i)) == 0 || _repaired.Contains(slot)) continue;
                if (c.DurabilityOf(0, slot) is DurabilityRow d && d.Max > 0 && d.Current == 0)
                {
                    _repaired.Add(slot);
                    c.Repair(0, slot);
                }
            }
        }
    }
}
