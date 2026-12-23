using Games.Core.Art;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class MapView
    {
        static readonly Color Clear = UiColor.Of(Palette.Black);
        static readonly Color Sky = UiColor.Of(MapViewSpec.SkyFallback);

        public readonly MapData Map;
        public Vector2 Camera;
        public Vector2 Feet;
        /// <summary>Thân nhân vật trên lưới bản đồ; null khi bản đồ không có lưới. Về từ trận thì là thân mới (<see cref="Resume"/>),
        /// nên đọc qua đây mỗi lần dùng, không giữ lại.</summary>
        public PlatformBody Body { get; private set; }

        readonly RectTransform _viewport, _world, _stage;
        readonly Backdrop _far, _near;
        readonly AmbientLayer _ambient;
        readonly Image _sky;
        readonly CharacterRig _hero;
        public readonly MapEntityLayer Entities;
        public readonly MapPlayerLayer Players;

        /// <param name="serverMobs">quái của server (chế độ Online); null thì quái theo dữ liệu có sẵn.</param>
        /// <param name="world">nguồn dữ liệu HUD của phiên (người chơi khác trên bản đồ); null: không có ai.</param>
        /// <param name="pose">dáng, hướng lúc vào trận trước (về bản đồ thì dựng lại); null: dáng đầu game.</param>
        public MapView(RectTransform viewport, MapData map, MapArt art, CharacterSheets characterArt, IReadOnlyList<MobInfo> serverMobs = null,
            IWorldDataSource world = null, ReturnPose pose = null)
        {
            pose ??= new ReturnPose();
            _viewport = viewport;
            Map = map;
            MapLayout layout = map.layout;
            viewport.gameObject.AddComponent<RectMask2D>();
            Image clear = UiKit.Image("Clear", viewport, Clear);
            UiKit.Stretch(clear.rectTransform);
            // docs/app/player-menu-ui.md#chạm-bản-đồ: nền dưới cùng nhận mọi chạm/click trên bản đồ (NPC, hòm không nhận raycast), MapView.TapAt xét theo thứ tự sqis.g
            clear.raycastTarget = true;
            clear.gameObject.AddComponent<TapCatcher>().Tapped = Tap;
            Texture2D farTexture = layout != null && art != null ? art.Texture(layout.far) : null;
            _sky = UiKit.Image("Sky", viewport, TopLeftPixel(farTexture) ?? Sky);
            _sky.rectTransform.anchorMin = new Vector2(0, 1);
            _sky.rectTransform.anchorMax = _sky.rectTransform.pivot = new Vector2(1, 1);
            _sky.rectTransform.anchoredPosition = Vector2.zero;
            _sky.raycastTarget = false;

            _far = new Backdrop("Far", viewport, layout != null && art != null ? art.Texture(layout.far) : null);
            _near = new Backdrop("Near", viewport, layout != null && art != null ? art.Texture(layout.near) : null);
            var ambient = AmbientSpec.For(map.id);
            if (ambient != null) _ambient = AmbientLayer.Create(viewport, ambient);
            SetBackdropTint(DayNight.BackdropTint(GameClock.UtcNowMs, HudPrefs.TimeOfDay, true));

            _world = UiKit.Node("World", viewport);
            _world.anchorMin = _world.anchorMax = _world.pivot = new Vector2(0, 1);
            _world.sizeDelta = new Vector2(map.Width, map.Height) * HudStageSpec.Scale;

            if (layout != null)
            {
                Texture2D tileset = art != null ? art.Texture(layout.tileset) : null;
                if (tileset == null) Debug.LogWarning($"Bản đồ {map.id}: thiếu tileset {layout.tileset}.png trong MapArt");
                TileLayer tiles = new GameObject("Tiles", typeof(RectTransform), typeof(CanvasRenderer), typeof(TileLayer)).GetComponent<TileLayer>();
                tiles.rectTransform.SetParent(_world, false);
                tiles.rectTransform.anchorMin = tiles.rectTransform.anchorMax = new Vector2(0, 1);
                tiles.rectTransform.anchoredPosition = Vector2.zero;
                tiles.Show(layout.tiles, layout.rows, layout.cols, layout.tileset, tileset, MapSpec.ClientTile * HudStageSpec.Scale);
            }

            Entities = new MapEntityLayer(_world, MapEntityLayer.OverlayRoot(viewport), map, HudStageSpec.Scale, serverMobs);
            Entities.NpcSelected += SelectNpc;
            Entities.ActSelected = _ => TargetAct();
            IPlayerFeed feed = world?.Players(map);
            RosterFeed roster = feed != null ? new RosterFeed(feed) : null;
            Roster = roster?.Roster;
            Players = new MapPlayerLayer(_world, map, roster, HudStageSpec.Scale);
            Players.Hid = Hush; // người vào trận: bóng chat đang hiện trên đầu họ mất theo, như khi hình bị huỷ
            // Chiến trường Tranh Bá: tên người khác sứ quân đỏ, cùng sứ quân xanh (docs/remake/clan-war-plan.md mục 9).
            Players.NameColor = clan => Games.Core.ClanWar.ClanWarRules.NameColor(Games.Core.ClanWar.ClanWarRules.Tint(map.id, _heroClan, clan?.id ?? 0));

            _source = world;
            _serverMobs = serverMobs != null;
            SpawnHero(pose);
            BuildDrops(world: _world);
            _stage = UiKit.Node("Hero", _world);
            _stage.anchorMin = _stage.anchorMax = new Vector2(0, 1);
            _stage.sizeDelta = Vector2.zero;
            RectTransform petsFront = UiKit.Node("PetsFront", _world);
            petsFront.anchorMin = petsFront.anchorMax = petsFront.pivot = new Vector2(0, 1);
            petsFront.anchoredPosition = Vector2.zero;
            petsFront.sizeDelta = Vector2.zero;
            Players.PetsInFront(petsFront);
            if (characterArt != null)
            {
                _hero = new CharacterRig(_stage, characterArt, MapViewSpec.PictureScale * HudStageSpec.Scale) { FacingRight = Body?.FacingRight ?? pose.FacingRight };
                if (Body != null) _hero.TickSource = HeroSteps;
                _hero.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
            }
        }

        /// <summary>Nền bản đồ nhận chạm hay click chuột (nhả tại chỗ, không kéo) rồi báo điểm màn.</summary>
        internal sealed class TapCatcher : MonoBehaviour, IPointerClickHandler
        {
            public System.Action<Vector2> Tapped;

            public void OnPointerClick(PointerEventData e)
            {
                if (e.button != PointerEventData.InputButton.Left) return;
                EventSystem es = EventSystem.current;
                float slop = es != null ? es.pixelDragThreshold : 0;
                if ((e.position - e.pressPosition).sqrMagnitude > slop * slop) return;
                Tapped?.Invoke(e.position);
            }
        }

        public void ShowHero(CharacterRecord character, CharacterOptionSet options)
        {
            _hero?.Show(character, options);
            _hero?.ShowLabel(character.name, true, character.clan, character.title);
            Body?.Apply(character);
            Players.Options = options;
            Players.ShowHeroPet(character.pet, Feet, _hero == null || _hero.FacingRight, Body != null ? HeroFlies : PlatformBody.Flies(character));
            if (Entities != null) Entities.PlayerLevel = character.level;
            _heroClan = character.clan?.id ?? 0;
            Players.Retint();
            PoseHero();
        }

        /// <summary>Thẻ sứ quân của chính mình vừa đổi (gói Clan Mine): vẽ lại tên + thẻ trên đầu và màu bóng chat cùng sứ quân, không dựng lại hình.</summary>
        public void ShowHeroClan(CharacterRecord character)
        {
            _hero?.ShowLabel(character.name, true, character.clan, character.title);
            _heroClan = character.clan?.id ?? 0;
            Players?.Retint();
        }

        /// <summary>Đưa nhân vật về chỗ chân <paramref name="feet"/> (đơn vị client): server từ chối Move (gói Position).</summary>
        public void Teleport(Vector2 feet)
        {
            if (Body == null)
            {
                Feet = feet;
                return;
            }
            Body.Place(feet.x, feet.y);
            Feet = new Vector2(Body.X, Body.Y);
        }

        public void Move(float seconds, int dir, int vertical, bool jump) => Move(seconds, dir, vertical, jump, jump || vertical < 0);

        public void Move(float seconds, int dir, int vertical, bool jump, bool upHeld)
        {
            if (Body == null) return;
            Body.Hold(dir, vertical, jump, upHeld);
            for (int n = _moveTicks.Advance(seconds); n > 0; n--)
            {
                GameTicker.Main.MapTicks.Advance();
                StepHero();
            }
            Feet = new Vector2(Body.X, Body.Y);
            PoseHero();
        }

        readonly FrameTicks _moveTicks = new FrameTicks();

        // docs/app/events/06-map-mobs.md#cờ-phím
        public void KeyDown(int code) => Body?.KeyDown(code);

        public void KeyUp(int code) => Body?.KeyUp(code);

        public void StepHero()
        {
            if (Body == null) return;
            Body.AlphaSource ??= () => GameTicker.LogicAlpha;
            Body.Step();
            Feet = new Vector2(Body.X, Body.Y);
            PoseHero();
        }

        internal static void AnchorRig(CharacterRig rig, int state)
        {
            bool ladder = state == (int)MoveState.Ladder || state == (int)MoveState.LeaveLadder || state == (int)MoveState.GrabLadder;
            if (ladder) rig.SetAnchor(MapViewSpec.Anchor.LadderLeft, MapViewSpec.Anchor.LadderRight);
            else rig.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
            if (!ladder) rig.SetDrawShift(0, 0);
            else if (state == (int)MoveState.LeaveLadder) rig.SetDrawShift(MapViewSpec.Anchor.LeaveShiftLeft, MapViewSpec.Anchor.LeaveShiftRight);
            else rig.SetDrawShift(MapViewSpec.Anchor.ClimbShiftLeft, MapViewSpec.Anchor.ClimbShiftRight);
        }

        void PoseHero()
        {
            if (_hero == null || Body == null) return;
            _hero.FacingRight = Body.FacingRight;
            AnchorRig(_hero, (int)Body.State);
            switch (Body.State)
            {
                case MoveState.GrabLadder:
                case MoveState.LeaveLadder:
                case MoveState.Ladder:
                    _hero.Play(MotionSpec.LadderMotion, CharacterMotion.Single(Body.LadderStep), false);
                    break;
                case MoveState.Run: _hero.Play(CharacterRigSpec.Run, MotionSpec.RunSteps); break;
                case MoveState.Jump: _hero.Play(MotionSpec.JumpMotion, MotionSpec.JumpUp, false); break;
                case MoveState.Fall: _hero.Play(MotionSpec.FallMotion, MotionSpec.FallDown, false); break;
                case MoveState.Land: _hero.Play(MotionSpec.FallMotion, MotionSpec.Landing, false); break;
                case MoveState.Attack: ShowAttackPose(); break;
                default: _hero.Play(CharacterRigSpec.Stand, MotionSpec.Stand); break;
            }
        }

        sealed class Backdrop
        {
            readonly RectTransform _root;
            readonly Texture2D _texture;
            public Color Tint = Color.white;
            readonly System.Collections.Generic.List<RawImage> _copies = new System.Collections.Generic.List<RawImage>();

            public Backdrop(string name, RectTransform parent, Texture2D texture)
            {
                _texture = texture;
                _root = UiKit.Node(name, parent);
                _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
                _root.sizeDelta = Vector2.zero;
            }

            public Vector2 Size => _texture == null ? Vector2.zero : new Vector2(_texture.width, _texture.height) * MapViewSpec.PictureScale;

            public void Place(float viewWidth, float top, float drift, float scale)
            {
                if (_texture == null) return;
                Vector2 size = new Vector2(Mathf.Max(1, Scaled(Size.x, scale)), Scaled(Size.y, scale));
                int need = Mathf.CeilToInt(viewWidth / size.x) + 1;
                while (_copies.Count < need)
                {
                    RawImage image = new GameObject("Copy", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                    image.rectTransform.SetParent(_root, false);
                    image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(0, 1);
                    image.texture = _texture;
                    image.raycastTarget = false;
                    _copies.Add(image);
                }
                foreach (RawImage copy in _copies) copy.color = Tint;
                float start = -Mathf.Repeat(drift, size.x);
                for (int i = 0; i < _copies.Count; i++)
                {
                    _copies[i].enabled = i < need;
                    _copies[i].rectTransform.sizeDelta = size * HudStageSpec.Scale;
                    _copies[i].rectTransform.anchoredPosition = new Vector2(start + i * size.x, -top) * HudStageSpec.Scale;
                }
            }
        }

        public void Follow()
        {
            Camera = SmoothCamera(CameraFor(Feet));
            Layout();
        }

        Vector2 CameraFor(Vector2 feet)
        {
            Vector2 view = _viewport.rect.size / HudStageSpec.Scale;
            float viewW = Mathf.Floor(view.x), viewH = Mathf.Floor(view.y - MapViewSpec.ViewBottomBar);
            float left = feet.x - PhysicsSpec.Width / 2, top = feet.y - PhysicsSpec.Height;
            float x = left - Mathf.Floor(viewW / 2);
            if (x + viewW > Map.Width) x = Map.Width - viewW;
            if (x < 0) x = 0;
            float y = top - Mathf.Floor(viewH / 2);
            float low = (Map.Height - MapViewSpec.MapHeightTrim) - viewH + MapCamera.BelowMap(StageMode.Portrait, viewH);
            if (y > low) y = low;
            else if (y < -Mathf.Floor(viewH / 2)) y = -Mathf.Floor(viewH / 2);
            return new Vector2(x, y);
        }

        public void Look(Vector2 center)
        {
            Vector2 view = _viewport.rect.size / HudStageSpec.Scale;
            Camera = new Vector2(Mathf.Clamp(center.x - view.x / 2, 0, Mathf.Max(0, Map.Width - view.x)),
                Mathf.Clamp(center.y - view.y / 2, 0, Mathf.Max(0, Map.Height - view.y)));
            Layout();
        }

        public void SetBackdropTint(int rgb)
        {
            TintBackdrop(rgb);
            if (_world != null) Layout();
        }

        /// <summary>Màu hai ảnh nền theo giờ trong ngày (−1: không nhuộm); lần <see cref="Layout"/> kế tiếp vẽ theo.</summary>
        void TintBackdrop(int rgb)
        {
            Color c = rgb < 0 ? Color.white : new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            _far.Tint = c;
            _near.Tint = c;
        }

        static Color? TopLeftPixel(Texture2D t)
        {
            if (t == null || !t.isReadable) return null;
            return t.GetPixel(0, t.height - 1);
        }

        /// <summary>Hệ số phóng của cả hai ảnh nền theo cao stage (<c>sqos.a(I)F</c> 0x172797c), docs/app/events/06-map-mobs.md#nền-xa.</summary>
        internal static float FarScale(float stageHeight) => stageHeight >= MapViewSpec.FarScaleFrom ? stageHeight / MapViewSpec.FarScaleBase : 1;

        /// <summary>Cỡ ảnh nền đã phóng: Java <c>Math.round(cỡ·s)</c> (<c>sqos.a(IF)I</c> 0x1727ae8), làm tròn nửa lên.</summary>
        internal static float Scaled(float size, float scale) => scale == 1 ? size : Mathf.Floor(size * scale + 0.5f);

        internal static float FarTop(float stageHeight, float pictureHeight, float scale) =>
            stageHeight - Scaled(MapViewSpec.FarBase - pictureHeight, scale) - Scaled(pictureHeight, scale);

        /// <summary>
        /// Mép trên nền gần: <c>squ.b()</c> (0x73d8ec) phóng ảnh cùng hệ số với nền xa và <c>squ.a(sql, …)</c> (0x73fd68) vẽ neo trái-dưới ở
        /// đáy stage (docs/app/events/06-map-mobs.md#nền-gần). Màn dọc mà không phóng thì giữa nền xa và nền gần hở một dải đen.
        /// </summary>
        internal static float NearTop(float stageHeight, float pictureHeight, float scale) => stageHeight - Scaled(pictureHeight, scale);

        public void Layout()
        {
            Vector2 view = _viewport.rect.size / HudStageSpec.Scale;
            _world.anchoredPosition = new Vector2(-Camera.x, Camera.y) * HudStageSpec.Scale;
            Vector2 drawn = DrawnBody;
            _stage.anchoredPosition = new Vector2(drawn.x, -drawn.y) * HudStageSpec.Scale;
            Entities?.Update(GameTicker.LogicTick, Entities.Driven && Body != null ? Body.Alpha : GameTicker.LogicAlpha);
            Players?.SetHero(Feet, Body != null ? (int)Body.State : 0, _hero == null || _hero.FacingRight, Body?.Alpha ?? 1);
            Players?.Update((long)(GameClock.UnscaledTimeAsDouble * 1000));
            UpdateTarget();
            PlaceDrops();
            PlaceBubbles();
            PlaceQuestArrow(view);
            float band = view.y > MapViewSpec.SkyBandFrom ? view.y - MapViewSpec.SkyBandTrim : 0;
            _sky.enabled = band > 0;
            _sky.rectTransform.sizeDelta = new Vector2(0, band * HudStageSpec.Scale);
            float scale = FarScale(view.y);
            _far.Place(view.x, FarTop(view.y, _far.Size.y, scale), 0, scale);
            _near.Place(view.x, NearTop(view.y, _near.Size.y, scale), Camera.x * MapViewSpec.NearDrift, scale);
            _ambient?.Place(view, Camera, _far.Tint, GameClock.UnscaledTimeAsDouble);
        }
    }
}
