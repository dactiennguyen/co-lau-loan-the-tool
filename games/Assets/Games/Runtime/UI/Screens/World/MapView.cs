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

        readonly RectTransform viewport, world, stage;
        readonly Backdrop far, near;
        readonly CharacterCreatePreview hero;

        public MapView(RectTransform viewport, MapData map, MapArt art, CharacterCreateArt characterArt)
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

            Feet = Drop(new Vector2(map.x, map.y) * MapData.ClientPerServer);
            stage = UiKit.Node("Hero", world);
            stage.anchorMin = stage.anchorMax = new Vector2(0, 1);
            stage.sizeDelta = Vector2.zero;
            if (characterArt != null)
            {
                stage.localScale = new Vector3(-1, 1, 1);   // quay sang phải như ở màn tạo nhân vật
                hero = new CharacterCreatePreview(stage, characterArt, PictureScale * Scale);
            }
        }

        public void ShowHero(Appearance appearance, CharacterOptionSet options) => hero?.Show(appearance, options);

        /// <summary>
        /// Cho chân rơi tới ô đầu tiên không phải không khí khi ô dưới chân là không khí (game gốc đặt nhân vật ở mép trên
        /// M7, M15, M24 rồi cho rơi). Rơi xuyên cây, nhà, đuốc vẽ ở lớp hình. Ước lượng: bảng loại ô chưa đọc trong code.
        /// </summary>
        public Vector2 Drop(Vector2 feet)
        {
            MapLayout l = map.layout;
            if (l == null) return feet;
            int col = Mathf.Clamp(Mathf.FloorToInt(feet.x / MapData.ClientTile), 0, l.cols - 1);
            int row = Mathf.Max(0, Mathf.FloorToInt(feet.y / MapData.ClientTile));
            int air = l.AirType();
            while (row < l.rows && l.Type(row, col) == air) row++;
            return new Vector2(feet.x, Mathf.Min(row, l.rows) * MapData.ClientTile);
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

        /// <summary>Đặt camera sao cho nhân vật ở giữa, rồi kẹp trong bản đồ như game.</summary>
        public void Follow() => Look(Feet - new Vector2(0, 60));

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
