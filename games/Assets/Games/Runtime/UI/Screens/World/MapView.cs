using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Vẽ bản đồ server gửi trong gói Map (<see cref="MapData"/>): màu xoá màn đen, nền xa, nền gần, lớp hình ô, tên NPC và cổng,
    /// nhân vật. Toạ độ ở đây là đơn vị client của game gốc (ô 48, stage cao 500), nhân <see cref="Scale"/> ra đơn vị giao diện.
    /// <para>
    /// Đo trên ảnh chụp M1 (s0s, o1/q2, ct1/c8; camera tìm bằng so ảnh với lớp ô): ô ảnh 96 px vẽ thành 48 đơn vị (như
    /// nhân vật vẽ ×0,5), camera dừng ở mép bản đồ, nền gần vẽ ×0,5, bám đáy màn và trôi ~0,29 quãng camera đi ngang.
    /// Nền xa đọc trong code (<see cref="FarTop"/>): đứng yên trên màn, không trôi. Lớp loại ô và lớp 3 không vẽ.
    /// </para>
    /// </summary>
    sealed partial class MapView
    {
        public const float Scale = 600f / 500f;
        /// <summary>Ảnh nền là bản ×2 như tileset: vẽ ở nửa cỡ.</summary>
        const float PictureScale = 0.5f;
        /// <summary>Nền gần trôi 0,29 quãng camera đi ngang (đo: camera 524 → lệch 146, 776 → 230).</summary>
        const float NearDrift = 0.29f;
        /// <summary>
        /// Màu xoá màn của game: sqla.k() (0x10d9bb0) và sqla.show() (0x10d51f8) gọi glClearColor(0, 0, 0, 1). Bộ vẽ bản đồ
        /// com.mh.sqt.b(sql, int, int) (0x726218) không tô gì ngoài vùng bản đồ: chỗ nào nền xa, nền gần và lớp ô không phủ thì
        /// thấy màu đen này (kể cả dưới đáy bản đồ). [Đo code]
        /// </summary>
        static readonly Color Clear = Color.black;
        /// <summary>
        /// Dải trời trên cùng: sqt.b tô fillRect(0, 0, rộng stage, sqt.l) bằng sqks.a(sqt.m, sqt.s), sqt.l = cao stage − 590 khi
        /// stage cao hơn 600 (không thì 0), sqt.m = điểm ảnh trên-trái của nền xa (sqt.a() 0x722558…0x723364). Stage của bản này
        /// cao 500 nên dải này không hiện. Màu dự phòng khi ảnh không đọc được điểm ảnh: hàng trên của nền xa 10019. [Đo code]
        /// </summary>
        static readonly Color Sky = new Color32(109, 190, 212, 255);
        const float SkyBandFrom = 600, SkyBandTrim = 590;

        public readonly MapData map;
        public Vector2 Camera;          // góc trên-trái khung nhìn, đơn vị client
        public Vector2 Feet;            // chân nhân vật, đơn vị client
        /// <summary>Thân vật lý của nhân vật (null khi bản đồ không có lưới ô).</summary>
        public readonly PlatformBody Body;

        readonly RectTransform viewport, world, stage;
        readonly Backdrop far, near;
        readonly Image sky;
        readonly CharacterRig hero;
        /// <summary>NPC, cổng và quái của bản đồ (MapEntities.cs).</summary>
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
            // Giờ UTC+7 cố định (sqtp.c), cài đặt "Thời gian" (time_of_day), cờ bậc tài nguyên bật (ảnh 1.1.2 lúc 22:58 có nhuộm đêm).
            SetBackdropTint(DayNight.BackdropTint(System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), HudPrefs.TimeOfDay, true));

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

            // NPC, cổng (hình + tên) và quái: MapEntities.cs (docs/app/map-entities.md).
            Entities = new MapEntityLayer(world, MapEntityLayer.OverlayRoot(viewport), map, Scale);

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

        /// <summary>Nhân vật của mình: năm lớp, hiệu ứng vũ khí, tên CYAN và thẻ sứ quân (sqlp.b, docs/app/character-sprites.md#tên-và-thẻ).</summary>
        public void ShowHero(CharacterRecord character, CharacterOptionSet options)
        {
            hero?.Show(character, options);
            hero?.ShowLabel(character.name, true, character.clan);
            if (Entities != null) Entities.PlayerLevel = character.level;
        }

        /// <summary>
        /// Cho nhân vật đi <paramref name="seconds"/> giây theo phím (<paramref name="dir"/> −1, 0, 1; <paramref name="jump"/> vừa bấm
        /// nhảy; <paramref name="vertical"/> −1 giữ lên, 1 giữ xuống để leo thang hoặc bay), rồi chọn tư thế như game: đứng động
        /// tác 0, chạy động tác 1, nhảy động tác 3, rơi và chạm đất động tác 4, thang động tác 5 (bám thang bước 1-2-3-1-2-3, leo
        /// bước 1-2-3 mỗi tick khi đang bấm, đứng yên trên thang thì giữ bước, rời thang bước 0).
        /// </summary>
        public void Move(float seconds, int dir, int vertical, bool jump) => Move(seconds, dir, vertical, jump, jump || vertical < 0);

        /// <summary>Như trên; <paramref name="upHeld"/>: phím lên hoặc nút nhảy còn giữ (cờ sqcf.e[0], xem PlatformBody.Update).</summary>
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
                    // Bước = sqcq.g[l][o] theo hoạt ảnh thang của thân: bám và leo hàng g[1] (1, 2, 3, …), rời thang g[0] (0).
                    hero.Play(CharacterMotion.LadderMotion, CharacterMotion.Single(Body.LadderStep), false);
                    break;
                case MoveState.Run: hero.Play(CharacterRig.Run, CharacterMotion.TableC); break;
                case MoveState.Jump: hero.Play(CharacterMotion.JumpMotion, CharacterMotion.JumpUp, false); break;
                case MoveState.Fall: hero.Play(CharacterMotion.FallMotion, CharacterMotion.FallDown, false); break;
                case MoveState.Land: hero.Play(CharacterMotion.FallMotion, CharacterMotion.Landing, false); break;
                case MoveState.Attack: ShowAttackPose(); break; // chém: động tác 2, bước theo tick của thân (MapView.Attack.cs)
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
            public Color tint = Color.white;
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
                    copies[i].rectTransform.sizeDelta = size * Scale;
                    copies[i].rectTransform.anchoredPosition = new Vector2(start + i * size.x, -top) * Scale;
                }
            }
        }

        /// <summary>
        /// Cao khung camera = sqfr.f (cao stage), trừ sqfh.a (21, thanh đáy) chỉ khi sqag.g (sqt.a() 0x71f1d8). sqag.g chỉ được gán
        /// false trong clinit của com.mh.sqag (0x7951fc), không hàm nào khác gán (quét mọi SetStaticBooleanField của 8 lớp có
        /// nhắc tên com.mh.sqag), nên khung camera cao đúng bằng stage. [Đo code]
        /// </summary>
        const float ViewBottomBar = 0;
        /// <summary>
        /// B của sqjf.a(y, D, h, B, h/2) (0xfdb470: y &gt; D − h + B thì y = D − h + B, không thì y &lt; −h/2 thì y = −h/2): B =
        /// sqjf.a(sqo.g, …) = 110 khi com.tlgdx.twelvelord.sqo.g false (0xfdaee0). sqo.g = OrientationPolicy.b() (sqo.e5 0x25b5af4
        /// truyền thẳng vào sqo.a(Z, II)) = cờ tĩnh OrientationPolicy.e (0x25df3c4), cũng là đối số của
        /// OrientationControl.allowPortrait(e) (0x25e025c), mà AndroidLauncher dịch thành setRequestedOrientation(e ? 7 : 6): e true
        /// là chơi dọc. Chơi ngang thì e = false, B = 110 (chơi dọc B = max(0, sqag.a(h)) + 140). [Đo code]
        /// </summary>
        const float BelowMap = 110;
        /// <summary>
        /// D = sqfk.D của sqt = cao bản đồ: lúc vào bản đồ sqir.J (0xee3c40) dựng com.mh.sqss(ảnh, lưới, 48, 48) (0xee9eec, hàm
        /// dựng Java: D = số hàng × 48, C = số cột × 48) rồi gọi sqt.j(sqss.m()) (0xeebe70) và sqt.k(sqss.n()) (0xeec454); sqfk.k
        /// gán D, sqfk.n() trả D. Vậy camera xuống quá đáy bản đồ tối đa 110. Ảnh M1 s0s (31/10, bản game cũ) dừng ở đáy map, khác
        /// bản 1.1.2. [Đo code]
        /// </summary>
        const float MapHeightTrim = 0;

        /// <summary>
        /// Camera như com.mh.sqt.a(sqno) mỗi tick (0x72e6bc, kẹp dọc ở 0x733810): mép trái khung = m.a − (rộng &gt;&gt; 1), mép trên
        /// = m.b − (cao &gt;&gt; 1) (sqt.n = sqmh(c &gt;&gt; 1, d &gt;&gt; 1), 0x720d20); không trễ, không vùng chết. Ngang: quá phải thì
        /// kẹp C − rộng, rồi âm thì 0. Dọc: sqjf.a như trên, xét cận dưới trước. [Đo code]
        /// </summary>
        public void Follow()
        {
            Vector2 view = viewport.rect.size / Scale;
            float viewW = Mathf.Floor(view.x), viewH = Mathf.Floor(view.y - ViewBottomBar);
            float left = Feet.x - PlatformBody.Width / 2, top = Feet.y - PlatformBody.Height;
            float x = left - Mathf.Floor(viewW / 2);
            if (x + viewW > map.Width) x = map.Width - viewW;
            if (x < 0) x = 0;
            float y = top - Mathf.Floor(viewH / 2);
            float low = (map.Height - MapHeightTrim) - viewH + BelowMap;
            if (y > low) y = low;
            else if (y < -Mathf.Floor(viewH / 2)) y = -Mathf.Floor(viewH / 2);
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

        /// <summary>
        /// Nhuộm ảnh nền như sql.b(sqt.s) trước khi vẽ nền trong sqt.b (0x726218): <paramref name="rgb"/> là 0xRRGGBB của
        /// <see cref="DayNight"/>, −1 là không nhuộm. Mặc định theo giờ máy lúc mở bản đồ.
        /// </summary>
        public void SetBackdropTint(int rgb)
        {
            Color c = rgb < 0 ? Color.white : new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            far.tint = c;
            near.tint = c;
            if (world != null) Layout();
        }

        /// <summary>Điểm ảnh trên-trái của ảnh (sqx.a đọc điểm ảnh đầu tiên); null khi ảnh không đọc được.</summary>
        static Color? TopLeftPixel(Texture2D t)
        {
            if (t == null || !t.isReadable) return null;
            return t.GetPixel(0, t.height - 1);
        }

        /// <summary>
        /// Nền xa là com.mh.sqt.e, ảnh nền thứ nhất của gói Map (sqir.J 0xee42f4 dựng sqt từ sqjh.f; ảnh thứ hai sqjh.g thành
        /// đối tượng squ, nền gần). sqt.a() (0x71db58) tính một lần: hệ số s = sqos.a(cao stage) (0x172797c: cao ≥ 601 thì
        /// cao/600, không thì 1), rộng f = round(rộng ảnh·s), cao g = round(cao ảnh·s), y đáy j = sqos.a(sqt.a(600, cao ảnh),
        /// cao stage, s) = cao stage − round((634 − cao ảnh)·s) (sqt.a(int, int) 0x72457c = a + b − 634; sqos.a(int, int, float)
        /// 0x1727d28 = b − round((600 − a)·s)), số bản k phủ đủ rộng stage. sqt.b(sql, 0, 1) (0x726218) vẽ k bản ở (i·f, j) neo
        /// trái-dưới (0x24), không cộng camera: nền xa đứng yên trên màn, mép trên ở cao stage − round(634·s) (stage 500: −134).
        /// [Đo code]
        /// </summary>
        static float FarScale(float stageHeight) => stageHeight >= 601 ? stageHeight / 600f : 1;

        /// <summary>Mép trên nền xa (đơn vị client từ mép trên màn), xem <see cref="FarScale"/>.</summary>
        static float FarTop(float stageHeight, float pictureHeight, float scale) =>
            stageHeight - Mathf.Round((634 - pictureHeight) * scale) - Mathf.Round(pictureHeight * scale);

        public void Layout()
        {
            Vector2 view = viewport.rect.size / Scale;
            world.anchoredPosition = new Vector2(-Camera.x, Camera.y) * Scale;
            stage.anchoredPosition = new Vector2(Feet.x, -Feet.y) * Scale;
            Entities?.Update(Time.time);
            UpdateTarget(); // chọn quái khi chạm, dấu iconfocus (MapView.Attack.cs)
            float band = view.y > SkyBandFrom ? view.y - SkyBandTrim : 0;
            sky.enabled = band > 0;
            sky.rectTransform.sizeDelta = new Vector2(0, band * Scale);
            float farScale = FarScale(view.y);
            far.Place(view.x, FarTop(view.y, far.Size.y, farScale), 0, farScale);
            // Nền gần bám đáy màn, không trôi dọc: ở ba ảnh M1 với camera y 520, 568, 604, mép trên đều ở 500 − 528 = −28.
            near.Place(view.x, view.y - near.Size.y, Camera.x * NearDrift);
        }
    }
}
