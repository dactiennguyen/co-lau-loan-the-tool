using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Map;
using Games.Core.Players;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        internal MapView View => _view;

        internal void Unfollow() => _free = true;

        string _shownTarget;
        BattleTransition _transition;

        internal BattleTransition Transition => _transition;

        MapPlayer _shownPlayer;
        int _shownPlayerHp = -1, _shownPlayerMax = -1;
        MapEntityLayer _questLayer;
        long _questTarget = -1;

        void SyncTarget()
        {
            SyncSelected();
            SyncQuestTarget();
            string text = _view?.TargetLabel ?? "";
            if (text == _shownTarget) return;
            _shownTarget = text;
            _hud.ShowTarget(text);
        }

        void SyncSelected()
        {
            MapPlayer p = _view != null && _view.TargetPlayer >= 0 ? _view.Roster?.Find(_view.TargetPlayer) : null;
            if (p == _shownPlayer && (p == null || (p.Hp == _shownPlayerHp && p.HpMax == _shownPlayerMax))) return;
            _shownPlayer = p;
            _shownPlayerHp = p?.Hp ?? -1;
            _shownPlayerMax = p?.HpMax ?? -1;
            _hud.ShowSelected(p?.Look, p?.Hp ?? 0, p?.HpMax ?? 0);
        }

        void SyncQuestTarget()
        {
            MapEntityLayer layer = _view?.Entities;
            long target = _hud.State.QuestTarget;
            if (layer == null || (layer == _questLayer && target == _questTarget)) return;
            bool fresh = layer != _questLayer;
            _questLayer = layer;
            _questTarget = target;
            if (!fresh || target >= 0) layer.QuestTarget = target;
        }

        void OnFight(int mob)
        {
            if (_transition != null || _view?.Entities == null || mob < 0 || mob >= _view.Entities.Mobs.Count) return;
            MapEntityArt.Mob kind = _view.Entities.Mobs[mob].Kind;
            if (_view.Body != null) _pose.BeforeBattle(_view.Body.State, _view.Body.FacingRight);
            MobWalker walker = _view.Entities.Mobs[mob].Walker;
            _fightAt = (walker.X + walker.Width / 2 - DropSpec.Width / 2, walker.Y + walker.Height);
            var target = new BattleTarget
            {
                MobId = "mob" + mob, Name = kind.name, Level = kind.level, Sprite = kind.sprite, Element = kind.element, Iq = kind.iq, Button = true,
                Spawn = _view.Entities.Mobs[mob].Spawn,
            };
            // Online: server so chỗ đứng (vị trí Move gần nhất) với đường đi của quái; gửi ngay chỗ đứng hiện tại.
            if (_remote != null && _view.Body != null)
                _remote.FlushMove(_view.Feet.x, _view.Feet.y, (int)_view.Body.State, _view.Body.FacingRight, (long)(GameClock.UnscaledTimeAsDouble * 1000));
            StartTransition(target, kind.mapSprite > 0 ? kind.mapSprite : kind.sprite);
        }

        void StartTransition(BattleTarget target, int mobSheet)
        {
            RememberGroundBeforeFight();
            _hud.SetPlayVisible(false);
            (int w, int h) = BattleUi.StageSize();
            _transition = new BattleTransition(Root, w, h, App != null ? App.Character : null,
                App != null ? App.CharacterOptions : null, target, BattleSource, mobSheet);
            _transition.Entered += EnterBattle;
            // Lời server khi không mở trận (Notice) đã hiện qua RemoteWorld.Noticed.
            _transition.Cancelled += CancelFight;
        }

        /// <summary>
        /// Online: server tự mở trận (tỷ thí với NPC sau TalkNpc, spawn 0). Mở hộp VS như thách đấu thường; <see cref="RemoteBattleSession.Challenge"/>
        /// nhận trận đã mở thay vì gửi gói.
        /// </summary>
        void OnBattleOffered(BattleStartInfo s)
        {
            if (_transition != null || _view?.Entities == null || BattleSource == null)
            {
                App?.Services.Battle?.Surrender();
                return;
            }
            MapEntityArt.Mob kind = _view.Entities.KindOf(new MobInfo { Spawn = s.Spawn, MobId = s.MobId, Name = s.Name, Level = s.Level, Element = s.Element, Sprite = s.Sprite });
            if (_view.Body != null) _pose.BeforeBattle(_view.Body.State, _view.Body.FacingRight);
            _fightAt = (Mathf.RoundToInt(_view.Feet.x), Mathf.RoundToInt(_view.Feet.y));
            var target = new BattleTarget
            {
                MobId = "spawn" + s.Spawn, Name = kind.name, Level = kind.level, Sprite = kind.sprite, Element = kind.element, Iq = kind.iq, Button = true,
                Spawn = s.Spawn,
            };
            StartTransition(target, kind.mapSprite > 0 ? kind.mapSprite : kind.sprite);
        }

        void CancelFight()
        {
            AutoFarm.ChallengeFailed(_challengeKey, AutoNow);
            // Hộp VS hết giờ khi server chưa trả lời: bỏ lời thách đấu, trận mở muộn thì RemoteBattleSession tự Flee. Bị từ chối thì đã Idle.
            App?.Services.Battle?.Surrender();
            _transition = null;
            _hud.SetPlayVisible(true);
            _view?.EndFight();
        }

        void EnterBattle(BattleStart start)
        {
            _transition = null;
            if (AutoFarm.EnteredBattle()) start.AutoFight = true;
            BattleScreen battle = App.Get<BattleScreen>();
            battle.Finished -= LeaveBattle;
            battle.Finished += LeaveBattle;
            battle.Begin(start, BattleSource);
            App.Show<BattleScreen>();
        }

        void LeaveBattle()
        {
            BattleScreen battle = App.Get<BattleScreen>();
            battle.Finished -= LeaveBattle;
            AutoFarm.LeftBattle(battle.Lost, AutoNow);
            _afterAt = _doneAt = -1;
            _hud.SetPlayVisible(true);
            if (_view != null)
            {
                MapData map = _view.Map;
                (map.x, map.y) = MapSpawn.Packet(_view.Feet.x, _view.Feet.y);
                _view = null;
                // Online: đồ rơi là của server (GroundAdd); đồ rơi giả chỉ ở Offline.
                if (App?.Services.Network == null) MapEventSource?.AfterFight(map, _fightAt.x, _fightAt.y, _pendingDrops);
                Enter(MapPacket.Write(map));
            }
            App.Show<WorldScreen>();
        }

        void DropTransition()
        {
            if (_transition == null) return;
            App?.Services.Battle?.Surrender();
            _transition.Dispose();
            _transition = null;
            _hud.SetPlayVisible(true);
        }
    }
}
