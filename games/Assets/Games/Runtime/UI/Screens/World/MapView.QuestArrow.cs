using Games.Core.Map;
using Games.Core.Quest;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    // docs/app/quest-pathfind.md#mũi-tên-nhiệm-vụ
    sealed partial class MapView
    {
        readonly QuestArrow _questArrow = new QuestArrow();
        RawImage _questArrowImage;
        double _questArrowClock = -1;

        /// <summary>HUD chơi (<c>sqlf.p</c>) đang hiện: WorldScreen đặt theo <c>WorldHud.PlayVisible</c>.</summary>
        public bool QuestArrowHud = true;

        /// <summary>Tư thế lần vẽ gần nhất (toạ độ màn hình, đơn vị client), cho test và mock.</summary>
        public QuestArrow.Pose QuestArrowPose { get; private set; }

        void PlaceQuestArrow(Vector2 view)
        {
            Texture2D tex = Entities?.Art != null ? Entities.Art.questArrow : null;
            int frames = tex != null ? QuestArrow.Frames(tex.width, tex.height) : 0;
            double now = GameClock.UnscaledTimeAsDouble;
            float dt = _questArrowClock < 0 ? 0 : (float)(now - _questArrowClock);
            _questArrowClock = now;
            _questArrow.Advance(dt, frames);

            QuestArrow.Npc? npc = null;
            bool selected = false;
            long target = Entities?.QuestTarget ?? -1;
            if (target >= 0 && Entities != null)
                foreach (MapEntityLayer.NpcView v in Entities.Npcs)
                {
                    if (v.Place.id != target) continue;
                    npc = new QuestArrow.Npc
                    {
                        Id = v.Place.id, X = v.Left - Camera.x, Y = v.Top - Camera.y, Width = v.Width, Height = v.Height,
                        MarkHeight = MapEntitySpec.Npc.QuestHeight,
                    };
                    selected = v.Selected || v == TargetNpc;
                    break;
                }
            Vector2 feet = DrawnFeet;
            float heroLeft = feet.x - PhysicsSpec.Width / 2 - Camera.x, heroTop = feet.y - PhysicsSpec.Height - Camera.y;
            QuestArrow.Pose pose = _questArrow.Place(npc, selected, _hero != null, QuestArrowHud, heroLeft, heroTop, view.x, view.y);
            QuestArrowPose = pose;
            if (tex == null || frames < 1) pose.Visible = false;

            if (_questArrowImage == null)
            {
                if (!pose.Visible) return;
                _questArrowImage = new GameObject("QuestArrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                RectTransform rt = _questArrowImage.rectTransform;
                rt.SetParent(_world, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(QuestArrowSpec.Size, QuestArrowSpec.Size) * HudStageSpec.Scale;
                _questArrowImage.raycastTarget = false;
            }
            _questArrowImage.enabled = pose.Visible;
            if (!pose.Visible) return;
            _questArrowImage.rectTransform.SetAsLastSibling();
            _questArrowImage.texture = tex;
            int frame = _questArrow.Frame(frames);
            float h = 1f / frames;
            _questArrowImage.uvRect = new Rect(0, 1 - (frame + 1) * h, 1, h);
            _questArrowImage.rectTransform.anchoredPosition = new Vector2(pose.X + Camera.x, -(pose.Y + Camera.y)) * HudStageSpec.Scale;
            _questArrowImage.rectTransform.localEulerAngles = new Vector3(0, 0, pose.Angle);
        }
    }
}
