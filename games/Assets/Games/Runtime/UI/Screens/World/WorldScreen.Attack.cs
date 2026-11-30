using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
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

        void SyncTarget()
        {
            string text = _view?.TargetLabel ?? "";
            if (text == _shownTarget) return;
            _shownTarget = text;
            _hud.ShowTarget(text);
        }

        RectTransform HudRoot => (RectTransform)Root.Find("Hud");

        void OnFight(int mob)
        {
            if (_transition != null || _view?.Entities == null || mob < 0 || mob >= _view.Entities.Mobs.Count) return;
            MapEntityArt.Mob kind = _view.Entities.Mobs[mob].Kind;
            var target = new BattleTarget
            {
                MobId = "mob" + mob, Name = kind.name, Level = kind.level, Sprite = kind.sprite, Element = kind.element, Iq = kind.iq, Button = true,
            };
            HudRoot.gameObject.SetActive(false);
            (int w, int h) = Bu.StageSize();
            _transition = new BattleTransition(Root, w, h, App != null ? App.Character : null,
                App != null ? App.CharacterOptions : null, target, BattleData.Source, kind.mapSprite > 0 ? kind.mapSprite : kind.sprite);
            _transition.Entered += EnterBattle;
            _transition.Cancelled += CancelFight;
        }

        void CancelFight()
        {
            _transition = null;
            HudRoot.gameObject.SetActive(true);
            _view?.EndFight();
        }

        void EnterBattle(BattleStart start)
        {
            _transition = null;
            BattleScreen battle = App.Get<BattleScreen>();
            battle.Finished -= LeaveBattle;
            battle.Finished += LeaveBattle;
            battle.Begin(start, BattleData.Source);
            App.Show<BattleScreen>();
        }

        void LeaveBattle()
        {
            App.Get<BattleScreen>().Finished -= LeaveBattle;
            HudRoot.gameObject.SetActive(true);
            if (_view != null)
            {
                MapData map = _view.Map;
                map.x = Mathf.RoundToInt(_view.Feet.x / MapSpec.ClientPerServer);
                map.y = Mathf.RoundToInt(_view.Feet.y / MapSpec.ClientPerServer);
                _view = null;
                Enter(MapPacket.Write(map));
            }
            App.Show<WorldScreen>();
        }

        void DropTransition()
        {
            _transition?.Dispose();
            _transition = null;
        }
    }
}
