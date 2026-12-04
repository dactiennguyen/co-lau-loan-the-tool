using Games.Core.Map;

namespace Games.UI.Screens
{
    // docs/app/quest-pathfind.md
    public sealed partial class WorldScreen
    {
        QuestPathDriver _pathDriver;

        internal QuestPathDriver PathDriver => _pathDriver ??= NewPathDriver();

        QuestPathDriver NewPathDriver() => new QuestPathDriver
        {
            Keys = _keys,
            Body = () => _view?.Body,
            Places = () => _view?.Map?.places,
            State = () => _hud?.State,
            Modal = () => _hud != null && (_hud.WindowOpen || (_view?.Entities?.Dialog?.Open ?? false)),
            Paused = () => Transition != null,
            OnQuestPanel = p => _hud != null && _hud.PointerOnQuestPanel(p),
            Toast = text => Toast(text),
            Talk = TalkTo,
            Label = on =>
            {
                if (_hud != null && _hud.State.Quest.PathFinding != on) _hud.SetPathFinding(on);
            },
        };

        void OnQuestPathFind() => PathDriver.Toggle();

        void TalkTo(MapPlace npc)
        {
            if (npc == null || _view?.Entities == null) return;
            foreach (MapEntityLayer.NpcView v in _view.Entities.Npcs)
                if (v.Place.id == npc.id)
                {
                    _view.Entities.Talk(v);
                    return;
                }
        }

        void OnPathMoved(int x, int y) => PathDriver.Path.Corrected();
    }
}
