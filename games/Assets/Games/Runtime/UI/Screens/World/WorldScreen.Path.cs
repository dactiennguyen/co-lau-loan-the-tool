using System;
using System.Collections.Generic;
using Games.Core.Map;
using Games.Core.Quest;

namespace Games.UI.Screens
{
    // docs/app/quest-pathfind.md
    public sealed partial class WorldScreen
    {
        QuestPathDriver _pathDriver;

        // Số lần mở bản đồ (cảnh, sqa.v): tìm đường qua cổng so cảnh cũ với cảnh hiện tại.
        int _mapOpens;

        internal QuestPathDriver PathDriver => _pathDriver ??= NewPathDriver();

        QuestPathDriver NewPathDriver() => new QuestPathDriver
        {
            Keys = _keys,
            Body = () => _view?.Body,
            Snapshot = PathInput,
            OnQuestPanel = p => _hud != null && _hud.PointerOnQuestPanel(p),
            Toast = text => Toast(text),
            Talk = TalkTo,
            SelectMob = (mob, right) => _view?.SelectMob(mob.Index, right),
            PressGate = () => _gate.PressGate(),
            Label = on =>
            {
                if (_hud != null && _hud.State.Quest.PathFinding != on) _hud.SetPathFinding(on);
            },
        };

        /// <summary>
        /// Những gì <see cref="QuestPath"/> đọc ở mỗi tick: cảnh sẵn sàng (<c>sqir.d()</c>) = có bản đồ và không có hộp VS; hộp chờ cổng
        /// (<c>sqir.e()</c>); modal (<c>sqex.a</c>) = cửa sổ HUD hay hộp thoại NPC; quái đang hiện (quái server báo ẩn thì bỏ); cổng
        /// đang vẽ; cấp nhân vật; đồ thị cổng của server.
        /// </summary>
        QuestPathInput PathInput()
        {
            HudState s = _hud?.State;
            QuestState.QuestStep st = s?.Quest.CurrentStep;
            var input = new QuestPathInput
            {
                Body = _view?.Body,
                Feed = _keys,
                Places = (IReadOnlyList<MapPlace>)_view?.Map?.places ?? Array.Empty<MapPlace>(),
                NearGate = _view?.GateNear?.Place.id,
                MapId = _view?.Map?.id ?? -1,
                Level = App != null && App.Character != null ? App.Character.level : 0,
                Graph = _remote?.Graph ?? MapGraph.None,
                QuestId = s?.Quest.Id ?? -1,
                StepIndex = s?.Quest.StepIndex ?? -1,
                Kind = st?.Kind ?? 0,
                Target = st?.Target ?? -1,
                Maps = st?.Maps ?? Array.Empty<int>(),
                Scene = _mapOpens,
                SceneReady = _view != null && Transition == null,
                GateWaiting = _gate.Waiting,
                Modal = _hud != null && (_hud.WindowOpen || (_view?.Entities?.Dialog?.Open ?? false)),
            };
            if (_view?.Entities != null)
            {
                var mobs = new List<PathMob>();
                IReadOnlyList<MapEntityLayer.MobView> views = _view.Entities.Mobs;
                for (int i = 0; i < views.Count; i++)
                {
                    MapEntityLayer.MobView m = views[i];
                    if (!m.Node.gameObject.activeSelf) continue;
                    MobWalker w = m.Walker;
                    mobs.Add(new PathMob(i, m.Spawn, m.Kind.id, w.X, w.Y, w.Width, w.Height));
                }
                input.Mobs = mobs;
                var gates = new List<PathGate>();
                foreach (MapEntityLayer.GateSpot g in _view.Entities.GateSpots) gates.Add(new PathGate(g.Place.id, g.Type, g.Dir, g.Record));
                input.Gates = gates;
            }
            return input;
        }

        internal void OnQuestPathFind()
        {
            // Bảng nhiệm vụ nằm ở mép trái, cú chạm ở đó tới lúc nhả mới tính (AutoTouch): tạm dừng trước, không thì tạm dừng sau sẽ
            // dừng luôn đường vừa tìm.
            _auto.PlayerPause();
            PathDriver.Toggle();
        }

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

        // sqa.f() 0x251ea2c: server kéo về thì chỉ tìm lại, không tính lần hỏng.
        void OnPathMoved(int x, int y) => PathDriver.Path.Corrected();
    }
}
