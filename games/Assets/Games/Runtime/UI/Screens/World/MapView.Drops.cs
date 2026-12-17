using System;
using System.Collections.Generic;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    // docs/app/map-entities.md#đồ-rơi-trên-bản-đồ
    sealed partial class MapView
    {
        sealed class DropView
        {
            public readonly GroundDrop Drop;
            public readonly RectTransform Node;
            public readonly RawImage Chest;

            public DropView(GroundDrop drop, RectTransform node, RawImage chest)
            {
                Drop = drop;
                Node = node;
                Chest = chest;
            }
        }

        readonly List<DropView> _drops = new List<DropView>();
        RectTransform _dropRoot;
        Image _dropFocus;

        public event Action<GroundDrop> DropTapped;
        public GroundDrop TargetDrop { get; private set; }
        public IReadOnlyList<GroundDrop> Drops => _drops.ConvertAll(d => d.Drop);

        void BuildDrops(RectTransform world) => _dropRoot = Entities?.DropRoot ?? world;

        static long NowMs => (long)(GameClock.UnscaledTimeAsDouble * DropSpec.MillisPerSecond);

        public GroundDrop AddDrop(GroundDropRecord r, int dir, long ageMs = 0)
        {
            var drop = new GroundDrop(r, NowMs - ageMs, dir);
            RectTransform node = UiKit.Node("Drop " + r.Uid, _dropRoot);
            node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
            node.sizeDelta = new Vector2(drop.Width, drop.Height) * HudStageSpec.Scale;
            RawImage chest = node.gameObject.AddComponent<RawImage>();
            chest.texture = MapExtraArt.Load()?.chest;
            chest.color = chest.texture != null ? Color.white : new Color(0, 0, 0, 0);
            chest.raycastTarget = false; // chạm đi qua MapView.TapAt theo thứ tự của sqis.g
            _drops.Add(new DropView(drop, node, chest));
            PlaceDrops();
            return drop;
        }

        /// <summary>Chạm hòm: chưa chọn thì chỉ chọn; đang chọn thì <see cref="DropAct"/> (hỏi nhặt hoặc đi tới).</summary>
        public void TapDrop(GroundDrop drop)
        {
            if (drop == null || drop.Gone) return;
            if (TargetDrop != drop || !DropAct(drop)) SelectDrop(drop);
        }

        // docs/app/player-menu-ui.md#chạm-bản-đồ
        /// <summary>
        /// Chạm lại hòm đang chọn (<c>sqis.a(sqhk)</c> 0x10113f4): hộp nhân vật cắt hộp hòm thì dừng phím rồi hỏi nhặt; không cắt ngang
        /// thì đi tới hòm (phím phải/trái); cắt ngang mà không cắt dọc thì thôi. false khi chưa có nhân vật.
        /// </summary>
        bool DropAct(GroundDrop drop)
        {
            if (Body == null) return false;
            int heroLeft = MapAttack.HeroLeft(Body.X);
            switch (MapAttack.ReachDrop(heroLeft, MapAttack.HeroTop(Body.Y), drop.X, drop.Y, drop.Width, drop.Height))
            {
                case MapAttack.DropReach.Pick:
                    Body.DropKeys();
                    DropTapped?.Invoke(drop);
                    break;
                case MapAttack.DropReach.Walk:
                    _walkDrop = drop;
                    _walkStuckX = int.MinValue;
                    _walkStuck = 0;
                    Body.WalkToward(MapAttack.WalkKey(heroLeft, drop.X));
                    break;
            }
            return true;
        }

        GroundDrop _walkDrop;
        int _walkStuckX, _walkStuck;

        // docs/app/player-menu-ui.md#chạm-bản-đồ
        /// <summary>
        /// Tự đi tới hòm, mỗi tick chạy (<c>sqcg.a(sqfl, sqt)</c> 0x923f94, theo thứ tự): hòm thôi được chọn, hòm hết chạm được, hộp
        /// nhân vật cắt hộp hòm theo chiều ngang (tới nơi, không xét dọc), hay đứng một x quá 8 tick (kẹt) thì dừng. Tới nơi chỉ đứng
        /// lại, vẫn chọn hòm, không tự hỏi nhặt.
        /// </summary>
        bool DropWalkDone()
        {
            GroundDrop d = _walkDrop;
            int left = MapAttack.HeroLeft(Body.X);
            bool done = TargetDrop != d || !DropTappable(d) || MapAttack.WalkReachedDrop(left, d.X, d.Width) || WalkStuck(left);
            if (done) _walkDrop = null;
            return done;
        }

        bool WalkStuck(int left)
        {
            if (left != _walkStuckX)
            {
                _walkStuckX = left;
                _walkStuck = 0;
                return false;
            }
            return ++_walkStuck >= AttackSpec.Drop.WalkStuckTicks;
        }

        public void SelectDrop(GroundDrop drop)
        {
            if (TargetNpc != null) TargetNpc.Selected = false;
            TargetNpc = null;
            TargetPlayer = -1;
            Target = -1;
            TargetDrop = drop;
            _manualTarget = drop != null;
            PlaceFocus();
        }

        // docs/app/checklist/08-end-drops-npc-pet.md#rea-tĩnh-0312
        public void SelectNpc(MapEntityLayer.NpcView npc)
        {
            if (TargetNpc != null && TargetNpc != npc) TargetNpc.Selected = false;
            TargetNpc = npc;
            if (npc != null) npc.Selected = true;
            TargetPlayer = -1;
            Target = -1;
            TargetDrop = null;
            _manualTarget = npc != null;
            PlaceFocus();
            PlaceDropFocus();
        }

        /// <summary>NPC của sự kiện trên bản đồ này (<see cref="MapEntityLayer.SetEventNpc"/>); đang chọn NPC vừa biến mất thì bỏ chọn.</summary>
        public void SetEventNpc(MapPlace place, int mobGap = 0)
        {
            MapEntityLayer.NpcView gone = Entities?.SetEventNpc(place, mobGap);
            if (gone == null || gone != TargetNpc) return;
            TargetNpc = null;
            _manualTarget = false;
            PlaceFocus();
        }

        public bool RemoveDrop(string uid)
        {
            DropView v = _drops.Find(d => d.Drop.Uid == uid);
            if (v == null) return false;
            v.Drop.Remove();
            DropRemoved(v);
            return true;
        }

        public event Action<GroundDrop> DropGone;

        void DropRemoved(DropView v)
        {
            _drops.Remove(v);
            UnityEngine.Object.Destroy(v.Node.gameObject);
            if (TargetDrop == v.Drop)
            {
                TargetDrop = null;
                _manualTarget = false;
            }
            DropGone?.Invoke(v.Drop);
        }

        void TickDrops()
        {
            long now = NowMs;
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                DropView v = _drops[i];
                v.Drop.Tick(Map.layout, now);
                if (v.Drop.Gone) DropRemoved(v);
            }
        }

        void PlaceDrops()
        {
            foreach (DropView v in _drops)
            {
                v.Node.anchoredPosition = new Vector2(v.Drop.X, -v.Drop.Y) * HudStageSpec.Scale;
                v.Chest.enabled = v.Drop.Visible;
            }
            PlaceDropFocus();
        }

        void PlaceDropFocus()
        {
            bool show = TargetDrop != null && !TargetDrop.Gone;
            if (!show)
            {
                if (_dropFocus != null) _dropFocus.enabled = false;
                return;
            }
            if (_dropFocus == null)
            {
                var art = AttackArt.Load();
                if (art == null || art.focus == null) return;
                _dropFocus = UiKit.Image("DropFocus", _dropRoot, Color.white);
                _dropFocus.sprite = art.focus;
                _dropFocus.raycastTarget = false;
                _dropFocus.rectTransform.anchorMin = _dropFocus.rectTransform.anchorMax = new Vector2(0, 1);
                _dropFocus.rectTransform.pivot = new Vector2(0.5f, 0);
                _dropFocus.rectTransform.sizeDelta = AttackViewSpec.FocusSize * HudStageSpec.Scale;
            }
            _dropFocus.enabled = true;
            _dropFocus.rectTransform.SetAsLastSibling();
            (int x, int bottom) = TargetDrop.Focus;
            _dropFocus.rectTransform.anchoredPosition = new Vector2(x, -bottom) * HudStageSpec.Scale;
        }
    }
}
