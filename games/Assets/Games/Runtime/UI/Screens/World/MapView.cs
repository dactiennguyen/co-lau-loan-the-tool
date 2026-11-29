using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Vẽ bản đồ server gửi trong gói Map (<see cref="MapData"/>): màu trời, nền xa, nền gần, lớp hình ô, tên NPC và cổng,
    /// nhân vật. Toạ độ ở đây là đơn vị client của game gốc (ô 48, stage cao 500), nhân <see cref="Scale"/> ra đơn vị giao diện.
    /// <para>
    /// Đo trên ảnh chụp M1 (s0s, o1/q2, ct1/c8; camera tìm bằng so ảnh với lớp ô): ô ảnh 96 px vẽ thành 48 đơn vị (như
    /// nhân vật vẽ ×0,5), camera dừng ở mép bản đồ, nền gần vẽ ×0,5, bám đáy màn và trôi ~0,29 quãng camera đi ngang.
    /// Ước lượng: nền xa (bám mép trên, trôi 0,1); nhân vật rơi xuống ô không phải không khí. Lớp loại ô và lớp 3 không vẽ.
    /// </para>
    /// </summary>
    sealed class MapView
    {
        public const float Scale = 600f / 500f;
        /// <summary>Ảnh nền là bản ×2 như tileset: vẽ ở nửa cỡ.</summary>
        const float PictureScale = 0.5f;
        /// <summary>Nền gần trôi 0,29 quãng camera đi ngang (đo: camera 524 → lệch 146, 776 → 230). Nền xa: ước lượng 0,1.</summary>
        const float FarDrift = 0.1f, NearDrift = 0.29f;
        /// <summary>Màu trời: hàng dưới cùng của nền xa 10019.</summary>
        static readonly Color Sky = new Color32(113, 189, 210, 255);

        public readonly MapData map;
        public Vector2 Camera;          // góc trên-trái khung nhìn, đơn vị client
        public Vector2 Feet;            // chân nhân vật, đơn vị client
        /// <summary>Thân vật lý của nhân vật (null khi bản đồ không có lưới ô).</summary>
        public readonly PlatformBody Body;

        readonly RectTransform viewport, world, stage;
        readonly Backdrop far, near;
        readonly CharacterRig hero;

        public MapView(RectTransform viewport, MapData map, MapArt art, CharacterSheets characterArt)
        {
            this.viewport = viewport;
            this.map = map;
            MapLayout layout = map.layout;
            viewport.gameObject.AddComponent<RectMask2D>();
            Image sky = UiKit.Image("Sky", viewport, Sky);
            UiKit.Stretch(sky.rectTransform);
            sky.raycastTarget = false;

            far = new Backdrop("Far", viewport, layout != null && art != null ? art.Texture(layout.far) : null);
            near = new Backdrop("Near", viewport, layout != null && art != null ? art.Texture(layout.near) : null);

            world = UiKit.Node("World", viewport);
            world.anchorMin = world.anchorMax = world.pivot = new Vector2(0, 1);
            world.sizeDelta = new Vector2(map.Width, map.Height) * Scale;

            if (layout != null)
            {
                Texture2D tileset = art != null ? art.Texture(layout.tileset) : null;
                if (tileset == null) Debug.LogWarning($"Bản đồ {map.id}: thiếu tileset {layout.tileset}.png trong MapArt");
                var tiles = new GameObject("Tiles", typeof(RectTransform), typeof(CanvasRenderer), typeof(TileLayer)).GetComponent<TileLayer>();
                tiles.rectTransform.SetParent(world, false);
                tiles.rectTransform.anchorMin = tiles.rectTransform.anchorMax = new Vector2(0, 1);
                tiles.rectTransform.anchoredPosition = Vector2.zero;
                tiles.Show(layout.tiles, layout.rows, layout.cols, tileset, MapData.ClientTile * Scale);
            }

            foreach (MapPlace p in map.places) PlaceLabel(p);

            Feet = new Vector2(map.x, map.y) * MapData.ClientPerServer;
            if (layout != null)
            {
                // Game đặt nhân vật ở chỗ gói Map nói rồi cho rơi (M7, M24: y = 5; M15: y = 32).
                Body = new PlatformBody(layout, Feet.x, Feet.y);
                // Vào bản đồ thì đứng xuống đất ngay (không cho xem cảnh rơi lúc mở màn).
                for (int i = 0; i < 500 && !Body.Grounded; i++) Body.Step(0, false);
                Feet = new Vector2(Body.X, Body.Y);
            }
            stage = UiKit.Node("Hero", world);
            stage.anchorMin = stage.anchorMax = new Vector2(0, 1);
            stage.sizeDelta = Vector2.zero;
            if (characterArt != null)
            {
                hero = new CharacterRig(stage, characterArt, PictureScale * Scale) { FacingRight = true };
                hero.SetAnchor(MapAnchorLeft, MapAnchorRight);
            }
        }

        /// <summary>
        /// Neo khung nhân vật trên bản đồ, đọc trong code (sqjl.a → sqlp.a_ → sqci.a; docs/app/character-sprites.md#neo-trên-bản-đồ):
        /// góc trên-trái khung ở (m.a + d(−17 + am), m.b + 10 + ai) với hitbox 25 × 48 có góc trên-trái (m.a, m.b) = (X − 12,5,
        /// mặt đất − 48), ai = −33, am = −4 khi quay trái, +2 khi quay phải. Vậy khung ở mặt đất − 71, và cách giữa hitbox −44,5
        /// (quay trái) hoặc −35,5 (quay phải, khung lật). Tính ra điểm ảnh của khung (×2): (89, 142) và (168 − 71, 142) = (97, 142).
        /// Đáy thân (điểm ảnh 164) vì thế nằm dưới mặt đất 11 đơn vị: chân lún vào nền như trong game.
        /// </summary>
        public static readonly Vector2 MapAnchorLeft = new Vector2(89, 142), MapAnchorRight = new Vector2(97, 142);

        public void ShowHero(CharacterRecord character, CharacterOptionSet options) => hero?.Show(character, options);

        /// <summary>
        /// Cho nhân vật đi <paramref name="seconds"/> giây theo phím (<paramref name="dir"/> −1, 0, 1; <paramref name="jump"/> vừa bấm
        /// nhảy), rồi chọn tư thế như game: đứng động tác 0, chạy động tác 1, nhảy động tác 3, rơi và chạm đất động tác 4.
        /// </summary>
        public void Move(float seconds, int dir, bool jump)
        {
            if (Body == null) return;
            Body.Update(seconds, dir, jump);
            Feet = new Vector2(Body.X, Body.Y);
            if (hero == null) return;
            hero.FacingRight = Body.FacingRight;
            switch (Body.State)
            {
                case MoveState.Run: hero.Play(CharacterRig.Run, CharacterMotion.TableC); break;
                case MoveState.Jump: hero.Play(CharacterMotion.JumpMotion, CharacterMotion.JumpUp, false); break;
                case MoveState.Fall: hero.Play(CharacterMotion.FallMotion, CharacterMotion.FallDown, false); break;
                case MoveState.Land: hero.Play(CharacterMotion.FallMotion, CharacterMotion.Landing, false); break;
                default: hero.Play(CharacterRig.Stand, CharacterMotion.Stand); break;
            }
        }

        /// <summary>
        /// Một ảnh nền lặp ngang: vài bản ảnh đặt cạnh nhau rồi dời theo camera, nên không cần ảnh đặt Wrap Mode = Repeat
        /// (ảnh import dạng Sprite, kẹp mép) và không sửa texture dùng chung lúc chạy.
        /// </summary>
        sealed class Backdrop
        {
            readonly RectTransform root;
            readonly Texture2D texture;
            readonly System.Collections.Generic.List<RawImage> copies = new System.Collections.Generic.List<RawImage>();

            public Backdrop(string name, RectTransform parent, Texture2D texture)
            {
                this.texture = texture;
                root = UiKit.Node(name, parent);
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
                root.sizeDelta = Vector2.zero;
            }

            /// <summary>Cỡ vẽ (đơn vị client) của một bản ảnh.</summary>
            public Vector2 Size => texture == null ? Vector2.zero : new Vector2(texture.width, texture.height) * PictureScale;

            /// <summary>Vẽ phủ bề ngang <paramref name="viewWidth"/>, mép trên ở <paramref name="top"/>, đã trôi <paramref name="drift"/> (đơn vị client).</summary>
            public void Place(float viewWidth, float top, float drift)
            {
                if (texture == null) return;
                Vector2 size = Size;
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
                float start = -Mathf.Repeat(drift, size.x);
                for (int i = 0; i < copies.Count; i++)
                {
                    copies[i].enabled = i < need;
                    copies[i].rectTransform.sizeDelta = size * Scale;
                    copies[i].rectTransform.anchoredPosition = new Vector2(start + i * size.x, -top) * Scale;
                }
            }
        }

        void PlaceLabel(MapPlace p)
        {
            Color c = p.type == MapPlace.Npc ? new Color32(255, 222, 89, 255) : Color.white;
            Text t = UiKit.Label("Place " + p.id, world, p.name, 15, c, TextAnchor.LowerCenter, FontStyle.Bold);
            t.raycastTarget = false;
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(240, 24);
            // x, y của gói là chỗ chân; tên đặt cao hơn ~ một thân người (ước lượng 90 đơn vị client).
            Vector2 feet = new Vector2(p.x, p.y) * MapData.ClientPerServer;
            rt.anchoredPosition = new Vector2(feet.x, -(feet.y - 90)) * Scale;
        }

        /// <summary>Phần đáy khung nhìn không tính khi đặt camera (sqfh.a khi sqag.g); 16 cho chân ở y ≈ 301 như video. [Suy luận]</summary>
        const float ViewBottomBar = 16;
        /// <summary>Camera được xuống quá đáy bản đồ bao nhiêu (sqjf.a, màn ngang: 110). [Đo]</summary>
        const float BelowMap = 110;

        /// <summary>
        /// Camera như com.mh.sqt.a(sqlp.m) mỗi tick (0x72f7b8): khung nhìn có mép trái = mép trái hitbox − nửa bề ngang, mép trên =
        /// đỉnh hitbox − nửa bề cao; không trễ, không vùng chết. Kẹp ngang trong bản đồ; dọc theo sqjf.a: được lên quá đỉnh nửa
        /// khung nhìn, xuống quá đáy <see cref="BelowMap"/>. [Đo; cách kẹp dọc là Suy luận từ tham số]
        /// </summary>
        public void Follow()
        {
            Vector2 view = viewport.rect.size / Scale;
            float viewH = view.y - ViewBottomBar;
            float left = Feet.x - 12.5f, top = Feet.y - 48;
            float x = Mathf.Clamp(left - view.x / 2, 0, Mathf.Max(0, map.Width - view.x));
            float y = Mathf.Clamp(top - viewH / 2, -viewH / 2, Mathf.Max(-viewH / 2, map.Height - view.y + BelowMap));
            Camera = new Vector2(x, y);
            Layout();
        }

        /// <summary>Đặt tâm khung nhìn vào <paramref name="center"/> (đơn vị client), kẹp trong bản đồ.</summary>
        public void Look(Vector2 center)
        {
            Vector2 view = viewport.rect.size / Scale;
            Camera = new Vector2(Mathf.Clamp(center.x - view.x / 2, 0, Mathf.Max(0, map.Width - view.x)),
                Mathf.Clamp(center.y - view.y / 2, 0, Mathf.Max(0, map.Height - view.y)));
            Layout();
        }

        public void Layout()
        {
            Vector2 view = viewport.rect.size / Scale;
            world.anchoredPosition = new Vector2(-Camera.x, Camera.y) * Scale;
            stage.anchoredPosition = new Vector2(Feet.x, -Feet.y) * Scale;
            far.Place(view.x, 0, Camera.x * FarDrift);
            // Nền gần bám đáy màn, không trôi dọc: ở ba ảnh M1 với camera y 520, 568, 604, mép trên đều ở 500 − 528 = −28.
            near.Place(view.x, view.y - near.Size.y, Camera.x * NearDrift);
        }
    }
}
