using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.World;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class MapView
    {
        static readonly Color Clear = UiColor.Of(Palette.Black);
        static readonly Color Sky = UiColor.Of(MapViewSpec.SkyFallback);

        public readonly MapData map;
        public Vector2 Camera;
        public Vector2 Feet;
        public readonly PlatformBody Body;

        readonly RectTransform viewport, world, stage;
        readonly Backdrop far, near;
        readonly Image sky;
        readonly CharacterRig hero;
        public readonly MapEntityLayer Entities;

        public MapView(RectTransform viewport, MapData map, MapArt art, CharacterSheets characterArt)
        {
            this.viewport = viewport;
            this.map = map;
            MapLayout layout = map.layout;
            viewport.gameObject.AddComponent<RectMask2D>();
            Image clear = UiKit.Image("Clear", viewport, Clear);
            UiKit.Stretch(clear.rectTransform);
            clear.raycastTarget = false;
            Texture2D farTexture = layout != null && art != null ? art.Texture(layout.far) : null;
            sky = UiKit.Image("Sky", viewport, TopLeftPixel(farTexture) ?? Sky);
            sky.rectTransform.anchorMin = new Vector2(0, 1);
            sky.rectTransform.anchorMax = sky.rectTransform.pivot = new Vector2(1, 1);
            sky.rectTransform.anchoredPosition = Vector2.zero;
            sky.raycastTarget = false;

            far = new Backdrop("Far", viewport, layout != null && art != null ? art.Texture(layout.far) : null);
            near = new Backdrop("Near", viewport, layout != null && art != null ? art.Texture(layout.near) : null);
            SetBackdropTint(DayNight.BackdropTint(System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), HudPrefs.TimeOfDay, true));

            world = UiKit.Node("World", viewport);
            world.anchorMin = world.anchorMax = world.pivot = new Vector2(0, 1);
            world.sizeDelta = new Vector2(map.Width, map.Height) * MapViewSpec.Scale;

            if (layout != null)
            {
                Texture2D tileset = art != null ? art.Texture(layout.tileset) : null;
                if (tileset == null) Debug.LogWarning($"Bản đồ {map.id}: thiếu tileset {layout.tileset}.png trong MapArt");
                var tiles = new GameObject("Tiles", typeof(RectTransform), typeof(CanvasRenderer), typeof(TileLayer)).GetComponent<TileLayer>();
                tiles.rectTransform.SetParent(world, false);
                tiles.rectTransform.anchorMin = tiles.rectTransform.anchorMax = new Vector2(0, 1);
                tiles.rectTransform.anchoredPosition = Vector2.zero;
                tiles.Show(layout.tiles, layout.rows, layout.cols, tileset, MapData.ClientTile * MapViewSpec.Scale);
            }

            Entities = new MapEntityLayer(world, MapEntityLayer.OverlayRoot(viewport), map, MapViewSpec.Scale);

            Feet = new Vector2(map.x, map.y) * MapData.ClientPerServer;
            if (layout != null)
            {
                Body = new PlatformBody(layout, Feet.x, Feet.y);
                for (int i = 0; i < MapViewSpec.SettleSteps && !Body.Grounded; i++) Body.Step(0, false);
                Feet = new Vector2(Body.X, Body.Y);
            }
            stage = UiKit.Node("Hero", world);
            stage.anchorMin = stage.anchorMax = new Vector2(0, 1);
            stage.sizeDelta = Vector2.zero;
            if (characterArt != null)
            {
                hero = new CharacterRig(stage, characterArt, MapViewSpec.PictureScale * MapViewSpec.Scale) { FacingRight = true };
                hero.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
            }
        }

        public void ShowHero(CharacterRecord character, CharacterOptionSet options)
        {
            hero?.Show(character, options);
            hero?.ShowLabel(character.name, true, character.clan);
            if (Entities != null) Entities.PlayerLevel = character.level;
        }

        public void Move(float seconds, int dir, int vertical, bool jump) => Move(seconds, dir, vertical, jump, jump || vertical < 0);

        public void Move(float seconds, int dir, int vertical, bool jump, bool upHeld)
        {
            if (Body == null) return;
            Body.Update(seconds, dir, vertical, jump, upHeld);
            Feet = new Vector2(Body.X, Body.Y);
            if (hero == null) return;
            hero.FacingRight = Body.FacingRight;
            switch (Body.State)
            {
                case MoveState.GrabLadder:
                case MoveState.LeaveLadder:
                case MoveState.Ladder:
                    hero.Play(CharacterMotion.LadderMotion, CharacterMotion.Single(Body.LadderStep), false);
                    break;
                case MoveState.Run: hero.Play(CharacterRigSpec.Run, CharacterMotion.TableC); break;
                case MoveState.Jump: hero.Play(CharacterMotion.JumpMotion, CharacterMotion.JumpUp, false); break;
                case MoveState.Fall: hero.Play(CharacterMotion.FallMotion, CharacterMotion.FallDown, false); break;
                case MoveState.Land: hero.Play(CharacterMotion.FallMotion, CharacterMotion.Landing, false); break;
                case MoveState.Attack: ShowAttackPose(); break;
                default: hero.Play(CharacterRigSpec.Stand, CharacterMotion.Stand); break;
            }
        }

        sealed class Backdrop
        {
            readonly RectTransform root;
            readonly Texture2D texture;
            public Color tint = Color.white;
            readonly System.Collections.Generic.List<RawImage> copies = new System.Collections.Generic.List<RawImage>();

            public Backdrop(string name, RectTransform parent, Texture2D texture)
            {
                this.texture = texture;
                root = UiKit.Node(name, parent);
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
                root.sizeDelta = Vector2.zero;
            }

            public Vector2 Size => texture == null ? Vector2.zero : new Vector2(texture.width, texture.height) * MapViewSpec.PictureScale;

            public void Place(float viewWidth, float top, float drift, float scale = 1)
            {
                if (texture == null) return;
                Vector2 size = scale == 1 ? Size : new Vector2(Mathf.Max(1, Mathf.Round(Size.x * scale)), Mathf.Round(Size.y * scale));
                int need = Mathf.CeilToInt(viewWidth / size.x) + 1;
                while (copies.Count < need)
                {
                    var image = new GameObject("Copy", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                    image.rectTransform.SetParent(root, false);
                    image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(0, 1);
                    image.texture = texture;
                    image.raycastTarget = false;
                    copies.Add(image);
                }
                foreach (RawImage copy in copies) copy.color = tint;
                float start = -Mathf.Repeat(drift, size.x);
                for (int i = 0; i < copies.Count; i++)
                {
                    copies[i].enabled = i < need;
                    copies[i].rectTransform.sizeDelta = size * MapViewSpec.Scale;
                    copies[i].rectTransform.anchoredPosition = new Vector2(start + i * size.x, -top) * MapViewSpec.Scale;
                }
            }
        }

        public void Follow()
        {
            Vector2 view = viewport.rect.size / MapViewSpec.Scale;
            float viewW = Mathf.Floor(view.x), viewH = Mathf.Floor(view.y - MapViewSpec.ViewBottomBar);
            float left = Feet.x - PlatformBody.Width / 2, top = Feet.y - PlatformBody.Height;
            float x = left - Mathf.Floor(viewW / 2);
            if (x + viewW > map.Width) x = map.Width - viewW;
            if (x < 0) x = 0;
            float y = top - Mathf.Floor(viewH / 2);
            float low = (map.Height - MapViewSpec.MapHeightTrim) - viewH + MapViewSpec.BelowMap;
            if (y > low) y = low;
            else if (y < -Mathf.Floor(viewH / 2)) y = -Mathf.Floor(viewH / 2);
            Camera = new Vector2(x, y);
            Layout();
        }

        public void Look(Vector2 center)
        {
            Vector2 view = viewport.rect.size / MapViewSpec.Scale;
            Camera = new Vector2(Mathf.Clamp(center.x - view.x / 2, 0, Mathf.Max(0, map.Width - view.x)),
                Mathf.Clamp(center.y - view.y / 2, 0, Mathf.Max(0, map.Height - view.y)));
            Layout();
        }

        public void SetBackdropTint(int rgb)
        {
            Color c = rgb < 0 ? Color.white : new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            far.tint = c;
            near.tint = c;
            if (world != null) Layout();
        }

        static Color? TopLeftPixel(Texture2D t)
        {
            if (t == null || !t.isReadable) return null;
            return t.GetPixel(0, t.height - 1);
        }

        static float FarScale(float stageHeight) => stageHeight >= MapViewSpec.FarScaleFrom ? stageHeight / MapViewSpec.FarScaleBase : 1;

        static float FarTop(float stageHeight, float pictureHeight, float scale) =>
            stageHeight - Mathf.Round((MapViewSpec.FarBase - pictureHeight) * scale) - Mathf.Round(pictureHeight * scale);

        public void Layout()
        {
            Vector2 view = viewport.rect.size / MapViewSpec.Scale;
            world.anchoredPosition = new Vector2(-Camera.x, Camera.y) * MapViewSpec.Scale;
            stage.anchoredPosition = new Vector2(Feet.x, -Feet.y) * MapViewSpec.Scale;
            Entities?.Update(Time.time);
            UpdateTarget();
            float band = view.y > MapViewSpec.SkyBandFrom ? view.y - MapViewSpec.SkyBandTrim : 0;
            sky.enabled = band > 0;
            sky.rectTransform.sizeDelta = new Vector2(0, band * MapViewSpec.Scale);
            float farScale = FarScale(view.y);
            far.Place(view.x, FarTop(view.y, far.Size.y, farScale), 0, farScale);
            near.Place(view.x, view.y - near.Size.y, Camera.x * MapViewSpec.NearDrift);
        }
    }
}
