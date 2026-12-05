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

        public WorldAttack(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        GameApp App => Host.Game;

        AutoFarmController AutoFarm => Host.AutoFarm;

        internal BattleTransition Transition => _transition;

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

        void StartTransition(BattleTarget target, int mobSheet, CharacterRecord player = null)
        {
            Host.RememberGroundBeforeFight();
            Host._hud.SetPlayVisible(false);
            (int w, int h) = StageSize.Current();
            _transition = new BattleTransition(Host.Root, w, h, player ?? (App != null ? App.Character : null),
                App != null ? App.CharacterOptions : null, target, Host.BattleSource, mobSheet);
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
            MapView view = Host._view;
            if (_transition != null || Host.BattleSource == null)
            {
                App?.Services.Battle?.Surrender();
                return;
            }
            Host._hud.CloseDuelDialogs();
            if (view?.Body != null) Host.Pose.BeforeBattle(view.Body.State, view.Body.FacingRight);
            if (view != null) _fightAt = (Mathf.RoundToInt(view.Feet.x), Mathf.RoundToInt(view.Feet.y));
            var target = new BattleTarget
            {
                MobId = "duel" + d.Id, Name = d.Foe.Name, Level = d.Foe.Level, Element = d.Foe.Element, Button = true, Spawn = d.Battle.Spawn,
                Rival = RemotePlayerFeed.Look(d.Foe),
            };
            StartTransition(target, -1);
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
            Host._hud.SetPlayVisible(true);
            Host._view?.EndFight();
        }

        void EnterBattle(BattleStart start)
        {
            _transition = null;
            // docs/app/quest-pathfind.md#vào-trận-và-đổi-bản-đồ: vào trận thì bỏ đường, không nhắn, không đi tiếp sau trận.
            Host.PathDriver.BattleStarted();
            if (!_watching && AutoFarm.EnteredBattle()) start.AutoFight = true;
            // docs/app/battle-screen.md#nền: trận ở M29 dùng nền khán đài (client gốc tự đặt khi byte s = 0).
            start.Arena = Host._view?.Map != null && Host._view.Map.id == ArenaSpec.Map;
            BattleScreen battle = App.Get<BattleScreen>();
            battle.Finished -= LeaveBattle;
            battle.Finished += LeaveBattle;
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
                Host.AutoBattleLeft();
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
            _watching = false;
            App?.Services.Battle?.Surrender();
            _transition.Dispose();
            _transition = null;
            Host._hud.SetPlayVisible(true);
        }
    }
}
