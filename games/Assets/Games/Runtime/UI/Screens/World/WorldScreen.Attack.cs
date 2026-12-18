using Games.Core.Arena;
using Games.Core.Common;
using Games.Core.AutoFarm;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Map;
using Games.Core.Players;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>Chém quái trên bản đồ: ô mục tiêu của HUD, hộp VS (<see cref="BattleTransition"/>), vào và rời màn trận.</summary>
    sealed class WorldAttack
    {
        string _shownTarget;
        BattleTransition _transition;

        MapPlayer _shownPlayer;
        int _shownPlayerHp = -1, _shownPlayerMax = -1;
        MapEntityLayer _questLayer;
        long _questTarget = -1;
        /// <summary>Chỗ rơi đồ của trận đang đánh (chân quái, hay chân nhân vật khi server tự mở trận).</summary>
        (int x, int y) _fightAt;
        /// <summary>Trận đang mở hay đang diễn là xem trận người khác: không tính vào tự đánh, không đồ rơi.</summary>
        bool _watching;
        /// <summary>Trận xếp hạng tới lúc chưa có nguồn trận: mở ở <see cref="RetryHeldDuel"/> [Suy luận].</summary>
        DuelStartInfo _heldDuel;
        /// <summary>Trận khiêu chiến của hộp VS đang mở (null với trận quái, xem trận).</summary>
        DuelStartInfo _transitionDuel;

        public WorldAttack(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        GameApp App => Host.Game;

        AutoFarmController AutoFarm => Host.AutoFarm;

        internal BattleTransition Transition => _transition;

        internal DuelStartInfo HeldDuel => _heldDuel;

        internal void SyncTarget()
        {
            SyncSelected();
            SyncQuestTarget();
            string text = Host._view?.TargetLabel ?? "";
            if (text == _shownTarget) return;
            _shownTarget = text;
            Host._hud.ShowTarget(text);
        }

        void SyncSelected()
        {
            MapView view = Host._view;
            MapPlayer p = view != null && view.TargetPlayer >= 0 ? view.Roster?.Find(view.TargetPlayer) : null;
            if (p == _shownPlayer && (p == null || (p.Hp == _shownPlayerHp && p.HpMax == _shownPlayerMax))) return;
            _shownPlayer = p;
            _shownPlayerHp = p?.Hp ?? -1;
            _shownPlayerMax = p?.HpMax ?? -1;
            Host._hud.ShowSelected(p?.Look, p?.Hp ?? 0, p?.HpMax ?? 0);
        }

        void SyncQuestTarget()
        {
            MapEntityLayer layer = Host._view?.Entities;
            long target = Host._hud.State.Quest.Target;
            if (layer == null || (layer == _questLayer && target == _questTarget)) return;
            bool fresh = layer != _questLayer;
            _questLayer = layer;
            _questTarget = target;
            if (!fresh || target >= 0) layer.QuestTarget = target;
        }

        internal void OnFight(int mob)
        {
            MapView view = Host._view;
            if (_transition != null || view?.Entities == null || mob < 0 || mob >= view.Entities.Mobs.Count) return;
            MapEntityArt.Mob kind = view.Entities.Mobs[mob].Kind;
            if (view.Body != null) Host.Pose.BeforeBattle(view.Body.State, view.Body.FacingRight);
            MobWalker walker = view.Entities.Mobs[mob].Walker;
            _fightAt = (walker.X + walker.Width / 2 - DropSpec.Width / 2, walker.Y + walker.Height);
            var target = new BattleTarget
            {
                MobId = "mob" + mob, Name = kind.name, Level = kind.level, Sprite = kind.sprite, Element = kind.element, Iq = kind.iq, Button = true,
                Spawn = view.Entities.Mobs[mob].Spawn,
            };
            // Online: server so chỗ đứng (vị trí Move gần nhất) với đường đi của quái; gửi ngay chỗ đứng hiện tại.
            if (Host._remote != null && view.Body != null)
                Host._remote.FlushMove(view.Feet.x, view.Feet.y, (int)view.Body.State, view.Body.FacingRight, (long)(GameClock.UnscaledTimeAsDouble * 1000));
            StartTransition(target, kind.mapSprite > 0 ? kind.mapSprite : kind.sprite);
        }

        /// <param name="immediate">trận xếp hạng: hộp VS dựng ngay, không tiếng chém (<see cref="BattleTransition"/>), tên đủ; HUD (bảng nhiệm
        /// vụ, cụm nút, cần điều khiển) và hộp thoại NPC đang mở vẫn hiện như ảnh DT5 <c>p45</c>.</param>
        void StartTransition(BattleTarget target, int mobSheet, CharacterRecord player = null, bool immediate = false)
        {
            _transitionDuel = null;
            if (!immediate) Host._hud.SetPlayVisible(false);
            (int w, int h) = StageSize.Current();
            _transition = new BattleTransition(Host.Root, w, h, player ?? (App != null ? App.Character : null),
                App != null ? App.CharacterOptions : null, target, Host.BattleSource, mobSheet, immediate);
            _transition.Entered += EnterBattle;
            // Lời server khi không mở trận (Notice) đã hiện qua RemoteWorld.Noticed.
            _transition.Cancelled += CancelFight;
        }

        /// <summary>
        /// Online: server tự mở trận (tỷ thí với NPC sau TalkNpc, spawn 0). Mở hộp VS như thách đấu thường; <see cref="RemoteBattleSession.Challenge"/>
        /// nhận trận đã mở thay vì gửi gói.
        /// </summary>
        internal void OnBattleOffered(BattleStartInfo s)
        {
            MapView view = Host._view;
            if (_transition != null || view?.Entities == null || Host.BattleSource == null)
            {
                App?.Services.Battle?.Surrender();
                return;
            }
            MapEntityArt.Mob kind = view.Entities.KindOf(new MobInfo { Spawn = s.Spawn, MobId = s.MobId, Name = s.Name, Level = s.Level, Element = s.Element, Sprite = s.Sprite });
            if (view.Body != null) Host.Pose.BeforeBattle(view.Body.State, view.Body.FacingRight);
            _fightAt = (Mathf.RoundToInt(view.Feet.x), Mathf.RoundToInt(view.Feet.y));
            var target = new BattleTarget
            {
                MobId = "spawn" + s.Spawn, Name = kind.name, Level = kind.level, Sprite = kind.sprite, Element = kind.element, Iq = kind.iq, Button = true,
                Spawn = s.Spawn,
            };
            StartTransition(target, kind.mapSprite > 0 ? kind.mapSprite : kind.sprite);
        }

        /// <summary>
        /// Online: trận khiêu chiến với người chơi khác vừa mở (game-server/docs/rules/arena.md). Hộp VS vẽ đối thủ bằng đồ đang mặc;
        /// <see cref="RemoteBattleSession.Challenge"/> với spawn 0 nhận trận đã mở.
        /// </summary>
        internal void OnDuelOffered(DuelStartInfo d)
        {
            // Trận xếp hạng: hộp VS dựng ngay lúc vào trận như sqlh.a(sqcd, sqcd, Z) của game gốc (docs/app/hud-windows.md#tab-đấu),
            // đối thủ ở tấm trên như ảnh DT5 p45. Xếp hạng hay không lấy từ phiên trận (xét một lần lúc DuelStart tới, lúc đó phiên
            // trận đã lấy ArenaMatchFound: RemoteBattleSession.UseArena), nên màn hiện lại mời lại trận đang giữ vẫn đúng [Suy luận].
            OfferDuel(d, App?.Services.Battle?.IsRankedDuel(d) == true);
        }

        /// <summary>
        /// Trận xếp hạng mở ngay, không chờ màn rảnh: đồng hồ lượt của server chạy từ lúc mở trận, chờ là lỡ lượt rồi thua [project
        /// đặt]. Cửa sổ HUD, khung chat, menu người chơi, hộp kết quả đang mở thì đóng; hộp VS khác còn trên màn (phiên trận đã ở
        /// Idle nên trận của hộp đó không còn: bị từ chối, hết giờ, hay trận server mở thay bằng trận này) thì bỏ, không Flee. Hộp
        /// thoại NPC vẫn hiện như ảnh DT5 <c>p45</c>. Chỉ giữ khi chưa có nguồn trận; màn thế giới ẩn (màn trận đang diễn hết trận, vài
        /// giây) thì phiên trận giữ <see cref="RemoteBattleSession.PendingDuel"/>, màn hiện lại là mời. Khiêu chiến tự do lúc màn bận
        /// bỏ như cũ.
        /// </summary>
        internal void OfferDuel(DuelStartInfo d, bool ranked)
        {
            if (ranked)
            {
                if (_transition != null && ReferenceEquals(_transitionDuel, d)) return;
                Host._hud.CloseAll();
                ResultDialogView.CloseShown();
                if (_transition != null)
                {
                    if (!_watching && _transitionDuel == null) Host.AutoChallengeFailed();
                    DisposeTransition();
                }
            }
            if (_transition != null || Host.BattleSource == null)
            {
                // Trận xếp hạng không bao giờ tự bỏ (server tính thua): giữ, mở khi có nguồn trận. Khiêu chiến tự do bỏ như cũ.
                if (ranked) _heldDuel = d;
                else App?.Services.Battle?.Surrender();
                return;
            }
            OpenDuel(d, ranked);
        }

        /// <summary>Màn bản đồ vừa hiện mà không có hộp VS: không còn xem trận nào. Đứt mạng hay đăng xuất giữa lúc xem thì không qua
        /// <see cref="LeaveBattle"/>; cờ sót lại làm trận sau của mình bị coi là xem, tự động không đánh.</summary>
        internal void Shown()
        {
            if (_transition == null) _watching = false;
        }

        /// <summary>Màn thế giới ẩn: bỏ trận đang giữ (phiên trận vẫn giữ <see cref="RemoteBattleSession.PendingDuel"/>, màn hiện lại thì
        /// mời lại).</summary>
        internal void DropHeldDuel() => _heldDuel = null;

        /// <summary>Mỗi khung: trận xếp hạng đang giữ mở ngay khi màn rảnh, nếu server vẫn còn giữ trận đó cho mình.</summary>
        internal void RetryHeldDuel()
        {
            DuelStartInfo d = _heldDuel;
            if (d == null || _transition != null || Host.BattleSource == null) return;
            _heldDuel = null;
            if (App?.Services.Battle?.PendingDuel != d) return;
            OfferDuel(d, true);
        }

        void OpenDuel(DuelStartInfo d, bool ranked)
        {
            MapView view = Host._view;
            Host._hud.CloseDuelDialogs();
            if (view?.Body != null) Host.Pose.BeforeBattle(view.Body.State, view.Body.FacingRight);
            if (view != null) _fightAt = (Mathf.RoundToInt(view.Feet.x), Mathf.RoundToInt(view.Feet.y));
            var target = new BattleTarget
            {
                MobId = "duel" + d.Id, Name = d.Foe.Name, Level = d.Foe.Level, Element = d.Foe.Element, Button = !ranked, Spawn = d.Battle.Spawn,
                Rival = RemotePlayerFeed.Look(d.Foe),
            };
            StartTransition(target, -1, null, ranked);
            _transitionDuel = d;
        }

        /// <summary>
        /// Online: server cho xem một trận khiêu chiến (WatchStart, game-server/docs/rules/arena.md#xem-trận). Đóng cửa sổ "Trận đang diễn
        /// ra", hộp VS vẽ người mời bên mình và người được mời bên kia [Chưa đo: game gốc có hộp VS khi xem hay không];
        /// <see cref="RemoteBattleSession.Challenge"/> với spawn 0 nhận trận đã mở.
        /// </summary>
        internal void OnWatchOffered(WatchStartInfo w)
        {
            if (_transition != null || Host.BattleSource == null)
            {
                App?.Services.Battle?.Surrender();
                return;
            }
            Host._hud.CloseDuelDialogs();
            Host._hud.CloseArenaMatches();
            MapView view = Host._view;
            if (view?.Body != null) Host.Pose.BeforeBattle(view.Body.State, view.Body.FacingRight);
            if (view != null) _fightAt = (Mathf.RoundToInt(view.Feet.x), Mathf.RoundToInt(view.Feet.y));
            _watching = true;
            var target = new BattleTarget
            {
                MobId = "watch" + w.Id, Name = w.B.Name, Level = w.B.Level, Element = w.B.Element, Button = true, Spawn = w.Battle.Spawn,
                Rival = RemotePlayerFeed.Look(w.B),
            };
            StartTransition(target, -1, RemotePlayerFeed.Look(w.A));
        }

        void CancelFight()
        {
            if (_watching) _watching = false;
            else Host.AutoChallengeFailed();
            // Hộp VS hết giờ khi server chưa trả lời: bỏ lời thách đấu, trận mở muộn thì RemoteBattleSession tự Flee. Bị từ chối thì đã Idle.
            App?.Services.Battle?.Surrender();
            _transition = null;
            _transitionDuel = null;
            Host._hud.SetPlayVisible(true);
            Host._view?.EndFight();
        }

        void EnterBattle(BattleStart start)
        {
            _transition = null;
            _transitionDuel = null;
            // docs/app/quest-pathfind.md#vào-trận-và-đổi-bản-đồ: vào trận thì bỏ đường, không nhắn, không đi tiếp sau trận.
            Host.PathDriver.BattleStarted();
            if (!_watching && AutoFarm.EnteredBattle()) start.AutoFight = true;
            start.Map = Host._view?.Map?.id ?? 0; // docs/app/battle-screen.md#nền-theo-bản-đồ-remake
            BattleScreen battle = App.Get<BattleScreen>();
            battle.Finished -= LeaveBattle;
            battle.Finished += LeaveBattle;
            battle.AutoAssist = _watching ? null : Host.AutoAssistBattle;
            battle.AutoJoin = _watching ? null : Host.AutoJoinBattle;
            battle.Begin(start, Host.BattleSource);
            App.Show<BattleScreen>();
        }

        void LeaveBattle()
        {
            BattleScreen battle = App.Get<BattleScreen>();
            battle.Finished -= LeaveBattle;
            bool watched = _watching;
            _watching = false;
            if (!watched)
            {
                AutoFarm.LeftBattle(battle.Lost, Host.AutoNow);
                Host.OwnBattleLeft();
            }
            Host._hud.SetPlayVisible(true);
            if (Host._view != null)
            {
                MapData map = Host._view.Map;
                (map.x, map.y) = MapSpawn.Packet(Host._view.Feet.x, Host._view.Feet.y);
                Host._view = null;
                // Online: đồ rơi là của server (GroundAdd); đồ rơi giả chỉ ở Offline.
                if (!watched && App?.Services.Network == null) Host.MapEventSource?.AfterFight(map, _fightAt.x, _fightAt.y, Host.PendingDrops);
                Host.Enter(MapPacket.Write(map));
            }
            App.Show<WorldScreen>();
        }

        internal void DropTransition()
        {
            if (_transition == null) return;
            App?.Services.Battle?.Surrender();
            DisposeTransition();
        }

        /// <summary>Bỏ hộp VS đang mở mà không báo server.</summary>
        void DisposeTransition()
        {
            _watching = false;
            _transitionDuel = null;
            _transition.Dispose();
            _transition = null;
            Host._hud.SetPlayVisible(true);
        }
    }
}
