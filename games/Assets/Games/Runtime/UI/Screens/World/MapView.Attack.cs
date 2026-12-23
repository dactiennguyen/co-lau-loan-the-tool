using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using Games.Core.Players;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class MapView
    {
        public event Action<int> FightStarted;

        public int Target { get; private set; } = -1;
        public MapEntityLayer.NpcView TargetNpc { get; private set; }
        public int TargetPlayer { get; private set; } = -1;
        /// <summary>Dòng mục tiêu (đọc mỗi khung hình): chuỗi người chơi, quái chỉ dựng lại khi mục tiêu, tên, cấp hay máu đổi.</summary>
        public string TargetLabel
        {
            get
            {
                if (TargetPlayer >= 0)
                {
                    MapPlayer p = Roster?.Find(TargetPlayer);
                    if (p == null || p.Look == null) return "";
                    if (!LabelCached(p, p.Look.name, p.Look.level, p.Hp, p.HpMax)) _label = MapPlayer.PlayerLabel(p);
                    return _label;
                }
                if (TargetNpc != null) return TargetNpc.Place.name;
                if (!MobShown(Target)) return "";
                MapEntityArt.Mob k = Entities.Mobs[Target].Kind;
                if (k == null) return "";
                if (!LabelCached(k, k.name, k.level, 0, 0)) _label = k.name + " lv" + k.level;
                return _label;
            }
        }

        string _label = "";
        object _labelOf;
        string _labelName;
        int _labelLevel, _labelHp, _labelHpMax;

        /// <summary>Chuỗi <see cref="_label"/> đã dựng cho đúng mục tiêu, tên, cấp, máu này; chưa thì ghi lại khoá mới và trả false.</summary>
        bool LabelCached(object of, string name, int level, int hp, int hpMax)
        {
            if (ReferenceEquals(of, _labelOf) && ReferenceEquals(name, _labelName) && level == _labelLevel && hp == _labelHp && hpMax == _labelHpMax)
                return true;
            (_labelOf, _labelName, _labelLevel, _labelHp, _labelHpMax) = (of, name, level, hp, hpMax);
            return false;
        }
        public int Fighting { get; private set; } = -1;
        int _fightingSpeed;
        bool _manualTarget;
        (float left, float top, float width, float height) _attackBox;
        float _fightUntil = float.PositiveInfinity;
        Image _focus;

        static readonly MobWalker Offscreen = new MobWalker { X = -100000, Y = -100000, Width = 1, Height = 1 };

        List<MobWalker> Walkers()
        {
            var list = new List<MobWalker>();
            // Quái server báo chưa hồi sinh (ẩn): giữ chỗ trong danh sách để chỉ số khớp Entities.Mobs, nhưng ở ngoài bản đồ.
            if (Entities != null)
                foreach (MapEntityLayer.MobView m in Entities.Mobs)
                    list.Add(m.Node.gameObject.activeSelf ? m.Walker : Offscreen);
            return list;
        }

        /// <param name="prefer">Tự động: con đang nhắm, chạm hộp thì lấy trước (nút chém thì lấy <see cref="Target"/>).</param>
        /// <param name="accepts">Tự động: chỉ con được nhận mới tính trúng (null: mọi con).</param>
        public bool Attack(int prefer = -1, Func<int, bool> accepts = null)
        {
            // Tự động (accepts khác null) không bao giờ đi TargetAct, kể cả NPC chọn tay: chỉ chém quái. Trước 12/12 NPC chọn tay
            // (Selected) vẫn đi TargetAct: gần NPC gửi TalkNpc mỗi tick (~25 lần/s, dễ dính luật chống auto), xa thì kéo nhân vật
            // về phía NPC, còn AutoSeek báo InRange mãi nên không bao giờ hết giờ.
            bool act = accepts == null;
            if (Body == null || Fighting >= 0 || (act && TargetAct()) || !Body.StartAttack()) return false;
            _attackBox = MapAttack.Box(Body.X, Body.Y, Body.FacingRight);
            _boxSteps = Body.Steps;
            _swingHit = false;
            _swingPrefer = prefer;
            _swingAccepts = accepts;
            ShowAttackPose();
            PlaceFocus();
            PetJoinsSlash();
            return true;
        }

        long _boxSteps = -1;
        bool _swingHit;
        int _swingPrefer = -1;
        Func<int, bool> _swingAccepts;

        // docs/app/events/06-map-mobs.md#một-lần-thách-đấu-mỗi-nhát-chém
        internal void CheckAttackHit()
        {
            if (Body == null || Body.State != MoveState.Attack || Fighting >= 0) return;
            if (Body.AttackElapsed == 0 && _boxSteps != Body.Steps)
            {
                _attackBox = MapAttack.Box(Body.X, Body.Y, Body.FacingRight);
                _boxSteps = Body.Steps;
                _swingHit = false;
            }
            if (Entities == null || _swingHit) return;
            List<MobWalker> walkers = Walkers();
            // Nút chém (14/12): con đang chọn chạm hộp thì trúng nó, không thì con đầu mảng (docs/app/events/06-map-mobs.md, Chọn con nào).
            int hit = _swingAccepts != null ? MapAttack.Target(_attackBox, walkers, _swingPrefer, _swingAccepts)
                : MapAttack.Target(_attackBox, walkers, Target, _ => true);
            if (hit < 0) return;
            _swingHit = true;
            Target = hit;
            TargetDrop = null;
            StartFight(hit);
        }

        internal CharacterRig Hero => _hero;

        // docs/app/events/06-map-mobs.md#nút-chém-khi-chọn-npc
        public bool TargetAct()
        {
            if (Body == null || TargetNpc == null) return false;
            MapPlace p = TargetNpc.Place;
            int left = NpcPlacement.RecordLeft(p.x), top = NpcPlacement.RecordTop(p.y);
            int heroLeft = MapAttack.HeroLeft(Body.X);
            if (MapAttack.InActReach(heroLeft, MapAttack.HeroTop(Body.Y), left, top))
            {
                Body.DropKeys();
                Entities?.Talk(TargetNpc);
            }
            else
            {
                _walkDrop = null;
                Body.WalkToward(MapAttack.WalkKey(heroLeft, left));
            }
            return true;
        }

        bool WalkDone()
        {
            if (_walkDrop != null) return DropWalkDone();
            return TargetNpc == null || MapAttack.WalkArrived(MapAttack.HeroLeft(Body.X), NpcPlacement.RecordLeft(TargetNpc.Place.x));
        }

        internal void ShowAttackPose()
        {
            if (_hero == null || Body == null) return;
            _hero.FacingRight = Body.FacingRight;
            _hero.Hold(AttackSpec.Motion, Body.AttackStep);
        }

        public int SwitchTarget()
        {
            Vector2 view = _viewport.rect.size / HudStageSpec.Scale;
            var candidates = new List<(float x, float y)>();
            var players = new List<int>();
            if (Roster != null && Players != null)
                foreach (MapPlayer p in Roster.List)
                    if (Players.Players.TryGetValue(p.Id, out PlayerView v)) { players.Add(p.Id); candidates.Add(MapAttack.PlayerSwitchPoint(v.Feet.x, v.Feet.y)); }
            var npcs = new List<MapEntityLayer.NpcView>();
            if (Entities != null)
                foreach (MapEntityLayer.NpcView n in Entities.Npcs)
                    if (n.Place.type == MapPlace.Npc) { npcs.Add(n); candidates.Add(MapAttack.NpcSwitchPoint(n.Place)); }
            List<MobWalker> mobs = Walkers();
            foreach (MobWalker w in mobs) candidates.Add((w.X, w.Y));
            var drops = new List<GroundDrop>();
            foreach (DropView d in _drops)
                if (!d.Drop.Gone) { drops.Add(d.Drop); candidates.Add((d.Drop.X, d.Drop.Y)); }
            int pc = players.Count, nc = pc + npcs.Count, mc = nc + mobs.Count;
            int current = TargetPlayer >= 0 ? players.IndexOf(TargetPlayer) : TargetNpc != null ? pc + npcs.IndexOf(TargetNpc)
                : Target >= 0 ? nc + Target : TargetDrop != null ? mc + drops.IndexOf(TargetDrop) : -1;
            int next = MapAttack.NextTarget(candidates, current, Camera.x, Camera.y, view.x, view.y);
            if (TargetNpc != null) TargetNpc.Selected = false;
            TargetPlayer = next >= 0 && next < pc ? players[next] : -1;
            TargetNpc = next >= pc && next < nc ? npcs[next - pc] : null;
            Target = next >= nc && next < mc ? next - nc : -1;
            TargetDrop = next >= mc ? drops[next - mc] : null;
            if (TargetNpc != null) TargetNpc.Selected = true;
            _manualTarget = next >= 0;
            PlaceFocus();
            PlaceDropFocus();
            return next;
        }

        // docs/app/quest-pathfind.md#quái-và-boss
        /// <summary>
        /// Tìm đường tới quái xong (<c>sqa.a(sqir, sqlp, sqc)</c> 0x1a5a9a4): chọn quái như chạm vào nó (<c>sqlp.a(quái)</c>) và quay
        /// mặt về quái (<c>sqlp.g(4/8)</c> 0x125b0d0, chỉ gán hướng, không đánh). Chạm quái trên bản đồ (<paramref name="faceRight"/> null)
        /// chỉ chọn, không quay mặt.
        /// </summary>
        public void SelectMob(int index, bool? faceRight)
        {
            if (!MobShown(index)) return;
            if (TargetNpc != null) TargetNpc.Selected = false;
            TargetNpc = null;
            TargetPlayer = -1;
            TargetDrop = null;
            Target = index;
            _manualTarget = true;
            if (Body != null && faceRight.HasValue) Body.FacingRight = faceRight.Value;
            PlaceFocus();
            PlaceDropFocus();
        }

        internal void Fight(int index)
        {
            if (Entities == null || index < 0 || index >= Entities.Mobs.Count || Fighting >= 0) return;
            Target = index;
            StartFight(index);
        }

        void StartFight(int index)
        {
            MobWalker w = Entities.Mobs[index].Walker;
            Fighting = index;
            _fightingSpeed = w.Speed;
            w.Speed = 0;
            Entities.Mobs[index].Fighting = true;
            FightStarted?.Invoke(index);
        }

        public void EndFight()
        {
            _fightUntil = float.PositiveInfinity;
            if (Fighting < 0 || Entities == null || Fighting >= Entities.Mobs.Count) { Fighting = -1; return; }
            Entities.Mobs[Fighting].Walker.Speed = _fightingSpeed;
            Entities.Mobs[Fighting].Fighting = false;
            Fighting = -1;
            Entities.SplitFromBosses();
        }

        void UpdateTarget()
        {
            if (Fighting >= 0 && GameClock.UnscaledTime >= _fightUntil) EndFight();
            PlaceFocus();
        }

        bool MobShown(int index) =>
            Entities != null && index >= 0 && index < Entities.Mobs.Count && Entities.Mobs[index].Node.gameObject.activeSelf;

        /// <summary>
        /// Gói Mobs của server (chế độ Online): cập nhật quái rồi tìm lại con đang nhắm và con đang đánh theo mã spawn (danh
        /// sách có thể bớt con nên chỉ số đổi). Con đang nhắm bị ẩn (chưa hồi sinh) thì bỏ nhắm.
        /// </summary>
        public void SetServerMobs(IReadOnlyList<Games.Core.Map.MobInfo> mobs)
        {
            if (Entities == null) return;
            uint target = Target >= 0 && Target < Entities.Mobs.Count ? Entities.Mobs[Target].Spawn : 0;
            uint fighting = Fighting >= 0 && Fighting < Entities.Mobs.Count ? Entities.Mobs[Fighting].Spawn : 0;
            bool hadMob = Target >= 0;
            Entities.SetServerMobs(mobs, fighting);
            Target = IndexOfSpawn(target);
            Fighting = fighting != 0 ? IndexOfSpawn(fighting) : Fighting;
            if (!MobShown(Target))
            {
                Target = -1;
                // Chỉ bỏ chọn tay khi mục tiêu là quái: NPC, người chơi, đồ rơi chọn tay giữ nguyên qua gói Mobs.
                if (hadMob) _manualTarget = false;
            }
            PlaceFocus();
        }

        int IndexOfSpawn(uint spawn)
        {
            if (spawn == 0 || Entities == null) return -1;
            for (int i = 0; i < Entities.Mobs.Count; i++)
                if (Entities.Mobs[i].Spawn == spawn) return i;
            return -1;
        }

        void SelectTick()
        {
            if (Body == null || Entities == null || Fighting >= 0 || !MapAttack.SelectTick(GameTicker.Main.MapTicks.Frame)) return;
            if (_manualTarget && !ManualOnScreen()) DropManualTarget();
            if (!_manualTarget)
            {
                Target = MapAttack.AutoSelect(Body.X - PhysicsSpec.Width / 2, Body.Y - PhysicsSpec.Height, Walkers(), Target);
                MapEntityLayer.NpcView npc = Target < 0 ? NpcInReach() : null;
                if (npc != TargetNpc)
                {
                    if (TargetNpc != null) TargetNpc.Selected = false;
                    TargetNpc = npc;
                }
            }
        }

        /// <summary>
        /// NPC tự chọn (khác game gốc, chủ game chọn 08/12): không có quái trong khung tự chọn mà đứng trong tầm nói chuyện của một
        /// NPC (như nút chém, <see cref="MapAttack.InActReach"/>) thì NPC đó thành mục tiêu, hiện tam giác mục tiêu trên đầu, bấm chém
        /// là nói chuyện (<see cref="TargetAct"/>). Không bật ảnh chọn (<see cref="MapEntityLayer.NpcView.Selected"/>); đi ra khỏi tầm
        /// thì bỏ. Chọn tay (chạm, nút đổi mục tiêu) vẫn như cũ.
        /// </summary>
        public bool AutoNpc => TargetNpc != null && !TargetNpc.Selected;

        MapEntityLayer.NpcView NpcInReach()
        {
            if (Body == null || Entities == null) return null;
            int heroLeft = MapAttack.HeroLeft(Body.X), heroTop = MapAttack.HeroTop(Body.Y);
            MapEntityLayer.NpcView best = null;
            int bestDx = int.MaxValue;
            foreach (MapEntityLayer.NpcView n in Entities.Npcs)
            {
                if (n.Place.type != MapPlace.Npc) continue;
                int left = NpcPlacement.RecordLeft(n.Place.x), top = NpcPlacement.RecordTop(n.Place.y);
                if (!MapAttack.InActReach(heroLeft, heroTop, left, top)) continue;
                int dx = Math.Abs(heroLeft - left);
                if (dx < bestDx) { bestDx = dx; best = n; }
            }
            return best;
        }

        /// <summary>
        /// Người chơi khác dưới điểm chạm (toạ độ bản đồ), người đầu tiên theo thứ tự danh sách như <c>sqis.g(II)</c> 0x1021a58;
        /// −1 khi không trúng ai.
        /// </summary>
        int PlayerAt(int x, int y)
        {
            if (Roster == null || Players == null) return -1;
            foreach (MapPlayer p in Roster.List)
                if (Players.Players.TryGetValue(p.Id, out PlayerView v) && MapAttack.PlayerTapHits(x, y, v.Feet.x, v.Feet.y))
                    return p.Id;
            return -1;
        }

        /// <summary>Chọn người chơi <paramref name="id"/> làm mục tiêu (chạm nhân vật trên bản đồ); khung mục tiêu hiện theo.</summary>
        public void SelectPlayer(int id)
        {
            if (TargetNpc != null) TargetNpc.Selected = false;
            TargetNpc = null;
            Target = -1;
            TargetDrop = null;
            TargetPlayer = id;
            _manualTarget = true;
            PlaceFocus();
            PlaceDropFocus();
        }

        public bool WalkingTo => Body != null && Body.WalkingTo;

        public event Action<Vector2> Tapped;

        // docs/app/events/06-map-mobs.md#joystick
        public void Tap(Vector2 screen)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewport, screen, null, out Vector2 local)) return;
            Rect r = _viewport.rect;
            Tapped?.Invoke(new Vector2(local.x - r.xMin, r.yMax - local.y) / HudStageSpec.Scale);
        }

        public void KeyPressed(int key)
        {
            if (_manualTarget && MapAttack.DropsManual(key, WalkingTo)) DropManualTarget();
        }

        bool ManualOnScreen()
        {
            (float x, float y)? p = ManualPoint();
            if (!p.HasValue) return false;
            Vector2 view = _viewport.rect.size / HudStageSpec.Scale;
            return MapAttack.OnScreen(p.Value, Camera.x, Camera.y, view.x, view.y);
        }

        (float x, float y)? ManualPoint()
        {
            if (TargetPlayer >= 0)
                return Players != null && Players.Players.TryGetValue(TargetPlayer, out PlayerView v) ? MapAttack.PlayerSwitchPoint(v.Feet.x, v.Feet.y) : ((float, float)?)null;
            if (TargetNpc != null) return MapAttack.NpcSwitchPoint(TargetNpc.Place);
            if (TargetDrop != null) return TargetDrop.Gone ? ((float, float)?)null : (TargetDrop.X, TargetDrop.Y);
            if (Entities != null && Target >= 0 && Target < Entities.Mobs.Count) return (Entities.Mobs[Target].Walker.X, Entities.Mobs[Target].Walker.Y);
            return null;
        }

        void DropManualTarget()
        {
            _manualTarget = false;
            if (TargetNpc != null) TargetNpc.Selected = false;
            TargetNpc = null;
            TargetPlayer = -1;
            TargetDrop = null;
            PlaceDropFocus();
        }

        internal static (float x, float bottom) FocusBottom(int a, int b, int c) =>
            (a + c / 2, b + MobSpec.Label.LabelOffset - AttackViewSpec.FocusLift);

        void PlaceFocus()
        {
            bool show = MobShown(Target) || AutoNpc;
            if (!show)
            {
                if (_focus != null) _focus.enabled = false;
                return;
            }
            if (_focus == null)
            {
                var art = AttackArt.Load();
                if (art == null || art.focus == null) return;
                _focus = UiKit.Image("Focus", _world, Color.white);
                _focus.sprite = art.focus;
                _focus.raycastTarget = false;
                _focus.rectTransform.anchorMin = _focus.rectTransform.anchorMax = _focus.rectTransform.pivot = new Vector2(0, 1);
                _focus.rectTransform.sizeDelta = AttackViewSpec.FocusSize * HudStageSpec.Scale;
            }
            _focus.enabled = true;
            _focus.rectTransform.SetAsLastSibling();
            float x, bottom;
            if (MobShown(Target))
            {
                MapEntityLayer.MobView m = Entities.Mobs[Target];
                (x, bottom) = FocusBottom(m.DrawnA, m.DrawnB, m.Walker.Width);
            }
            else (x, bottom) = (TargetNpc.CenterX, TargetNpc.BubbleBottom);
            float left = x - AttackViewSpec.FocusSize.x / 2, top = bottom + MapEntitySpec.Drop - AttackViewSpec.FocusSize.y;
            _focus.rectTransform.anchoredPosition = new Vector2(left, -top) * HudStageSpec.Scale;
        }
    }
}
