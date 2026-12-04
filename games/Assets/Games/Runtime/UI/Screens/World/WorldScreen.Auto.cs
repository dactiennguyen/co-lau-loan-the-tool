using System;
using System.Collections.Generic;
using Games.Controls;
using Games.Core.Battle;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using UnityEngine;
using FarmPhase = Games.Core.Specs.AutoFarmSpec.Phase;
using FarmLoop = Games.Core.Specs.AutoFarmSpec.Loop;

namespace Games.UI.Screens
{
    // docs/app/auto-fight-original.md#khi-đang-tự-động
    /// <summary>
    /// Tự động trên màn bản đồ: nối <see cref="MapAutoFarm"/> với gói (Online: <see cref="RemoteAuto"/>; Offline:
    /// <see cref="OfflineAuto"/> của Games.Dev), với cửa sổ và thanh của HUD, tạm dừng khi người chơi chạm hay bấm phím, và vòng
    /// tìm quái → đi tới → chém → trận tự chơi → đóng hộp kết quả → nhặt, sửa → lặp lại.
    /// </summary>
    public sealed partial class WorldScreen
    {
        /// <summary>Chế độ Offline: trả lời gói Auto ngay trên máy (Games.Dev.MockAuto đăng ký); tham số hai là cấp nhân vật.</summary>
        public static Func<byte[], int, AutoStatus> OfflineAuto;

        RemoteAuto _auto;
        bool _autoHooked;
        readonly AutoSeek _seek = new AutoSeek();
        long _challengeKey = -1;
        long _afterAt = -1;
        readonly HashSet<int> _repaired = new HashSet<int>();
        readonly HashSet<string> _picked = new HashSet<string>();

        long AutoNow => AutoBar.Now();

        int MapId => _view?.Map != null ? _view.Map.id : -1;

        int ZoneNow => _hud != null ? _hud.State.Zone : 0;

        int Level => App != null && App.Character != null ? App.Character.level : 0;

        /// <summary>Gắn gói và các nút của HUD. Không gỡ khi màn ẩn: trong trận nút "Tự chơi" vẫn gửi qua <see cref="MapAutoFarm.Send"/>.</summary>
        void AttachAuto(RemoteAuto auto)
        {
            if (!_autoHooked)
            {
                _autoHooked = true;
                _hud.AutoOpened += OnAutoOpened;
                _hud.AutoStartHandler = OnAutoStart;
                _hud.AutoStopHandler = () => MapAutoFarm.UserStop(AutoNow);
                _hud.AutoBar.Place = () => (MapId, ZoneNow);
                _hud.State.LoadAutoPieces();
                MapAutoFarm.PathWalking = () => PathDriver.Path.Active;
                MapAutoFarm.StopPathWalk = () => PathDriver.Stop(null);
            }
            MapAutoFarm.Toast = ToastAnywhere;
            // docs/app/auto-fight-original.md#bản-120-icon-tự-động-trên-hud: máy chủ gốc gửi com.mh.a.sqh = 1 (s2c/1209) nên hàng sự
            // kiện có ô thứ năm "Tự động"; bản làm lại luôn có tự động (Online lẫn Offline) nên bật như máy chủ gốc.
            _hud.State.QuickRowFull = true;
            if (_auto != auto)
            {
                if (_auto != null) _auto.Status -= OnAutoStatus;
                _auto = auto;
                if (_auto != null) _auto.Status += OnAutoStatus;
            }
            if (_auto != null)
            {
                RemoteAuto a = _auto;
                MapAutoFarm.Send = a.Send;
                if (a.TakeStatus() is AutoStatus missed) OnAutoStatus(missed);
            }
            else
            {
                MapAutoFarm.Send = payload =>
                {
                    AutoStatus st = OfflineAuto?.Invoke(payload, Level);
                    if (st != null) OnAutoStatus(st);
                    return st != null;
                };
            }
        }

        void OnAutoStatus(AutoStatus st) => MapAutoFarm.OnStatus(st, AutoNow);

        void ToastAnywhere(string text)
        {
            UiScreen now = App != null && App.Screens != null ? App.Screens.Current : null;
            UiKit.Toast(now != null ? now.Root : Root, text);
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        /// <summary>Mở cửa sổ: gửi <c>[0]</c>; danh sách quái của bản đồ đang đứng; đang chạy thì cài đặt đang dùng (<c>sqb.e()</c>),
        /// không thì cài đặt đã lưu của bản đồ này (<c>sqlr.f(map)</c>); thứ tự quân và hai ô của nó thì chung mọi bản đồ
        /// (<c>auto_piece_priority</c>).</summary>
        void OnAutoOpened()
        {
            MapAutoFarm.Send?.Invoke(AutoMessages.OpenWindow());
            HudState s = _hud.State;
            AutoSettings saved = MapAutoFarm.Active ? MapAutoFarm.Running : AutoSettings.Parse(HudPrefs.AutoSettings(MapId));
            saved?.Apply(AutoPlay.Settings);
            s.LoadAutoPieces();
            s.AutoMobs = MobChoices(_view, saved);
        }

        /// <summary>Danh sách quái (<c>sqa.i()</c> 0x27a9fcc): mỗi loại một dòng, theo thứ tự gặp trên bản đồ, không sắp.</summary>
        internal static List<HudState.AutoMob> MobChoices(MapView view, AutoSettings saved)
        {
            var list = new List<HudState.AutoMob>();
            if (view?.Entities == null) return list;
            foreach (MapEntityLayer.MobView m in view.Entities.Mobs)
            {
                MapEntityArt.Mob k = m.Kind;
                if (k == null || k.kind != 0) continue;
                int id = MobId(k);
                if (list.Exists(a => a.Id == id)) continue;
                list.Add(new HudState.AutoMob
                {
                    Name = k.name, Level = k.level, Id = id, Selected = saved != null && saved.Mobs.Contains(id), Element = k.element,
                    Sprite = k.mapSprite > 0 ? k.mapSprite : k.sprite,
                });
            }
            return list;
        }

        /// <summary>Mã loại quái: của server (Online); Offline không có mã nên dùng tấm hình (mỗi loại một tấm).</summary>
        internal static int MobId(MapEntityArt.Mob k) => k.id != 0 ? k.id : k.sprite;

        string OnAutoStart(AutoSettings s)
        {
            long now = AutoNow;
            string r = MapAutoFarm.StartPressed(s, Level, MapId, ZoneNow, now);
            if (r != null) return r;
            HudPrefs.SaveAutoSettings(MapId, s.Write());
            s.Apply(AutoPlay.Settings);
            AutoPlay.Settings.MpPotion = HudPrefs.AutoMpPotion;
            AutoPlay.Settings.MpPotionPct = HudPrefs.AutoMpPct;
            if (PathDriver.Path.Active) PathDriver.Stop(null);
            _seek.Reset();
            _challengeKey = -1;
            MapAutoFarm.Begin(s, MapId, ZoneNow);
            return null;
        }

        // docs/app/auto-fight-original.md#tạm-dừng
        /// <summary>Đầu khung: <c>com.mh.b.sqd</c> (chạm không trúng thanh, phím bất kỳ, lúc không trong trận) thì tạm dừng. Trả
        /// true khi tự động đang điều khiển nhân vật (màn bỏ qua cần ảo của người chơi trong khung này).</summary>
        bool AutoFrame()
        {
            if (!MapAutoFarm.Active) return false;
            if (!MapAutoFarm.Paused && !MapAutoFarm.Busy && PlayerTouched() && MapAutoFarm.Pause()) ReleaseAutoKeys();
            return MapAutoFarm.Phase == FarmPhase.Seeking || MapAutoFarm.Phase == FarmPhase.Challenging;
        }

        static readonly List<UnityEngine.EventSystems.RaycastResult> AutoHits = new List<UnityEngine.EventSystems.RaycastResult>();

        bool OnBar(Vector2 screen)
        {
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            AutoHits.Clear();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, AutoHits);
            return AutoHits.Count > 0 && _hud.OnAutoBar(AutoHits[0].gameObject);
        }

        bool PlayerTouched()
        {
            if (GameInput.Move != Vector2.zero || GameInput.Pressed(GameAction.Jump) || GameInput.Pressed(GameAction.Attack)) return true;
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
            _keys.Stick(0);
            _view?.Body?.DropKeys();
            _seek.Reset();
        }

        /// <summary>Một tick logic, trước khi nhân vật bước (<c>sqb.a(sqir)</c>).</summary>
        void TickAuto()
        {
            if (!MapAutoFarm.Active || _view == null || _free) return;
            long now = AutoNow;
            MapAutoFarm.CheckPlace(MapId, ZoneNow, now);
            switch (MapAutoFarm.Phase)
            {
                case FarmPhase.Seeking:
                    Seek(now);
                    break;
                case FarmPhase.Challenging:
                    // Nhát chém hết mà không trúng: về tìm lại. Trúng thì OnFight mở hộp VS (_transition); hộp bị huỷ (server từ
                    // chối, hết giờ chờ) mới là thách đấu hỏng (CancelFight → ChallengeFailed).
                    if (_transition == null && _view.Fighting < 0 && _view.Body != null && _view.Body.State != MoveState.Attack)
                        MapAutoFarm.SwingMissed(_challengeKey, now);
                    break;
                case FarmPhase.AfterBattle:
                    AfterBattle(now);
                    break;
            }
        }

        void Seek(long now)
        {
            if (_transition != null || _view.Fighting >= 0 || _view.Body == null || _view.Entities == null) return;
            int index = PickTarget(now, out long key);
            MapAutoFarm.TargetMob = index;
            if (index < 0)
            {
                _keys.Stick(0);
                return;
            }
            MobWalker w = _view.Entities.Mobs[index].Walker;
            switch (_seek.Tick(_view.Body, _keys, w, key, out int mask))
            {
                case AutoSeek.Outcome.Walking:
                    _keys.Stick(mask);
                    break;
                case AutoSeek.Outcome.InRange:
                    _keys.Stick(0);
                    if (!_view.Attack()) break;
                    _challengeKey = key;
                    MapAutoFarm.Phase = FarmPhase.Challenging;
                    break;
                default:
                    _keys.Stick(0);
                    MapAutoFarm.Skip(key, now + FarmLoop.UnreachableMs);
                    MapAutoFarm.TargetMob = BattleFlowSpec.AutoStop.NoTarget;
                    break;
            }
        }

        static long KeyOf(MapEntityLayer.MobView m, int index) => m.Spawn != 0 ? m.Spawn : (1L << 32) + index;

        /// <summary>Con gần nhất trong các loại đã chọn, đang hiện, không ai đánh; giữ con đang nhắm khi nó còn hợp lệ.</summary>
        int PickTarget(long now, out long key)
        {
            key = -1;
            AutoSettings s = MapAutoFarm.Running;
            IReadOnlyList<MapEntityLayer.MobView> mobs = _view.Entities.Mobs;
            if (s == null) return -1;
            bool Ok(int i)
            {
                MapEntityLayer.MobView m = mobs[i];
                if (!m.Node.gameObject.activeSelf || m.Fighting || m.Kind == null || !s.Mobs.Contains(MobId(m.Kind))) return false;
                return !MapAutoFarm.Skipped(KeyOf(m, i), now);
            }
            int cur = MapAutoFarm.TargetMob;
            if (cur >= 0 && cur < mobs.Count && Ok(cur))
            {
                key = KeyOf(mobs[cur], cur);
                return cur;
            }
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < mobs.Count; i++)
            {
                if (!Ok(i)) continue;
                MobWalker w = mobs[i].Walker;
                float d = Mathf.Abs(w.CenterX - _view.Feet.x) + Mathf.Abs(w.Y + w.Height - _view.Feet.y);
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
            if (_result != null)
            {
                if (now - _afterAt < FarmLoop.ResultCloseMs) return;
                CloseResult();
            }
            HudState s = _hud.State;
            if (s.AutoPickChest && PickNearby()) return;
            if (s.AutoRepair) RepairBroken(s.AutoRepairMask);
            _afterAt = -1;
            _repaired.Clear();
            _picked.Clear();
            _seek.Reset();
            MapAutoFarm.Phase = FarmPhase.Seeking;
        }

        /// <summary>Nhặt một rương trong tầm mỗi tick (mỗi rương một lần); true khi vừa nhặt.</summary>
        bool PickNearby()
        {
            if (_view == null) return false;
            foreach (GroundDrop d in _view.Drops)
            {
                if (d.Gone || _picked.Contains(d.Uid) || Mathf.Abs(d.X - _view.Feet.x) > FarmLoop.PickRangeX || Mathf.Abs(d.Y - _view.Feet.y) > FarmLoop.PickRangeY)
                    continue;
                if (!MayAutoPick(d)) continue;
                _picked.Add(d.Uid);
                Pick(d);
                return true;
            }
            return false;
        }

        void RepairBroken(int mask)
        {
            RemoteCharacter c = App?.Services.RemoteCharacter;
            if (c == null) return;
            for (int i = 0; i < AutoFarmSpec.RepairSlots.Length; i++)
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
