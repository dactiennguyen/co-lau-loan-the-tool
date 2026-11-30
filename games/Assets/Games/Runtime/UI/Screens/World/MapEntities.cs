using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Lớp NPC, cổng và quái của bản đồ (docs/app/map-entities.md), vẽ trong nút "World" của <see cref="MapView"/> (đơn vị client
    /// × <see cref="MapView.Scale"/>, gốc trên-trái), trước nhân vật nên nhân vật đè lên.
    /// <list type="bullet">
    /// <item>NPC (<c>com.mh.sqkv</c>): tấm <c>p</c> của s2c/11 vẽ động tác 0 (thở) theo bảng nhịp của <c>.fx</c>, tên vàng
    /// chelthmsd14 trên đầu, ảnh chọn <c>i-npc-action-normal</c> trên NPC đang chọn; chạm vào thì mở <see cref="NpcDialog"/>.</item>
    /// <item>Cổng (<c>sqii</c> + <c>sqij</c>): vòng xoáy 9206, tên vàng.</item>
    /// <item>Quái (<c>com.mh.sqkf</c> + <c>sqkg</c>): client tự sinh trên lớp 3 của lưới và cho đi lại (<see cref="MobWalker"/>);
    /// boss đứng ở ô của atlas.</item>
    /// </list>
    /// Client không nối server: mọi dữ liệu là <c>Resources/MapEntities.json</c> (<see cref="MapEntityArt"/>).
    /// </summary>
    sealed class MapEntityLayer
    {
        /// <summary>Phông tên NPC <c>sqey.p</c> = chelthmsd14, tên quái <c>sqey.o</c> = chelthmsd12 (jadx <c>sqey</c>). [Đo code]</summary>
        public const int NpcFontSize = 14, MobFontSize = 12;
        /// <summary>Cao dòng tên (như tên nhân vật, docs/app/character-sprites.md#tên-và-thẻ). [Đo ảnh]</summary>
        public const int NameLine = 20;
        /// <summary>Color.GOLD của libGDX (1, 0,843, 0).</summary>
        public static readonly Color32 Gold = new Color32(255, 215, 0, 255);
        /// <summary>Tối đa số tick bù trong một khung hình (game: 2 tick mỗi khung, sqes). [Suy luận]</summary>
        const int MaxTicksPerUpdate = 10;

        readonly RectTransform root, overlayParent;
        readonly MapData map;
        readonly MapEntityArt art;
        readonly float unit;
        readonly List<NpcView> npcs = new List<NpcView>();
        readonly List<GateView> gates = new List<GateView>();
        readonly List<MobView> mobs = new List<MobView>();
        readonly MobLanes lanes;
        long tick = -1;
        int playerLevel = 1;
        NpcView selected;
        NpcDialog dialog;

        /// <param name="world">Nút "World" của MapView (gốc trên-trái bản đồ).</param>
        /// <param name="overlayParent">Nơi đặt hộp thoại NPC (trên HUD): gốc của màn.</param>
        public MapEntityLayer(RectTransform world, RectTransform overlayParent, MapData map, float unit)
        {
            this.map = map;
            this.unit = unit;
            this.overlayParent = overlayParent;
            NpcDialog.Clear(overlayParent);
            art = MapEntityArt.Load();
            // NPC, cổng và quái vẽ sau lớp ô: Hương Lão trên s0s đè lên cỏ và hoa của ô (hoa hồng sau tay), quái trên g1/c2 đè lên
            // mép cỏ. Nhân vật MapView tạo sau cùng nên đè lên hết. [Đo ảnh]
            root = UiKit.Node("Places", world);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = Vector2.zero;
            if (map.layout != null) lanes = new MobLanes(map.layout);

            RectTransform mobRoot = UiKit.Node("Mobs", world);
            mobRoot.anchorMin = mobRoot.anchorMax = mobRoot.pivot = new Vector2(0, 1);
            mobRoot.anchoredPosition = Vector2.zero;
            mobRoot.sizeDelta = Vector2.zero;
            foreach (MapPlace p in map.places)
            {
                if (p.type == MapPlace.Npc) npcs.Add(new NpcView(this, p));
                else gates.Add(new GateView(this, p));
            }
            SpawnMobs(mobRoot);
            Update(0);
        }

        /// <summary>
        /// Gốc để đặt hộp thoại trên HUD: cha của nút "Viewport" của <see cref="WorldScreen"/> (HUD là anh em đứng sau nó); không
        /// có thì canvas gốc.
        /// </summary>
        public static RectTransform OverlayRoot(Transform from)
        {
            for (Transform t = from; t != null; t = t.parent)
                if (t.name == "Viewport" && t.parent is RectTransform screen) return screen;
            Canvas c = from != null ? from.GetComponentInParent<Canvas>() : null;
            return c != null ? c.rootCanvas.transform as RectTransform : from as RectTransform;
        }

        public RectTransform Root => root;
        public IReadOnlyList<NpcView> Npcs => npcs;
        public IReadOnlyList<MobView> Mobs => mobs;
        public int MobCount => mobs.Count;
        public NpcDialog Dialog => dialog;

        /// <summary>Cấp nhân vật (<c>sqcc.M</c>) để tô tên quái (<see cref="MobNameColor"/>).</summary>
        public int PlayerLevel
        {
            get => playerLevel;
            set
            {
                playerLevel = Mathf.Max(1, value);
                foreach (MobView m in mobs) m.Recolor();
            }
        }

        /// <summary>Gọi mỗi khung với thời gian chạy (giây): đếm tick 40 ms, cho quái đi và chạy hoạt ảnh.</summary>
        public void Update(float now)
        {
            long t = (long)Mathf.Floor(now / FxSheet.TickSeconds);
            if (t == tick) return;
            long steps = tick < 0 ? 0 : System.Math.Min(t - tick, MaxTicksPerUpdate);
            tick = t;
            for (long i = 0; i < steps; i++)
                foreach (MobView m in mobs) m.Step();
            foreach (NpcView n in npcs) n.Animate(t);
            foreach (GateView g in gates) g.Animate(t);
            foreach (MobView m in mobs) m.Animate(t);
        }

        /// <summary>Chạm NPC: chọn nó (ảnh chọn trên đầu) và mở hộp thoại lời chào. [Suy luận: game chọn NPC gần nhân vật]</summary>
        public void Talk(NpcView npc)
        {
            if (selected != null && selected != npc) selected.Selected = false;
            selected = npc;
            npc.Selected = true;
            if (overlayParent == null || npc.Look == null) return;
            dialog ??= new NpcDialog(overlayParent, art, unit);
            dialog.Show(npc.Look);
        }

        void SpawnMobs(RectTransform parent)
        {
            MapEntityArt.MapMobs list = art != null ? art.FindMap(map.id) : null;
            if (list == null || lanes == null) return;
            var kinds = new List<MapEntityArt.Mob>();
            foreach (MapEntityArt.Mob m in list.mobs)
                for (int i = 0; i < m.count; i++) kinds.Add(m);
            List<MobWalker> walkers = MobWalker.Spawn(lanes, kinds.Count, map.id);
            for (int i = 0; i < walkers.Count; i++)
            {
                MobWalker w = walkers[i];
                w.Feet = Ground(w.X, w.Row);
                mobs.Add(new MobView(this, parent, kinds[i], w));
            }
            foreach (MapEntityArt.Mob b in list.bosses)
            {
                var w = new MobWalker
                {
                    Row = b.row, X = b.col * MapData.ClientTile + MapData.ClientTile / 2, Dir = MobWalker.DirLeft, Speed = 0,
                };
                w.Feet = Ground(w.X, b.row);
                mobs.Add(new MobView(this, parent, b, w));
            }
        }

        /// <summary>Đỉnh ô đứng được (bit 0x10 của lớp loại ô) đầu tiên từ hàng dưới <paramref name="row"/> trở xuống.</summary>
        float Ground(float x, int row)
        {
            MapLayout l = map.layout;
            int col = Mathf.FloorToInt(x / MapData.ClientTile);
            for (int r = Mathf.Max(0, row + 1); r < l.rows; r++)
                if ((l.Type(r, col) & 0x10) != 0) return r * MapData.ClientTile;
            return (row + 1) * MapData.ClientTile;
        }

        Text Label(string name, Transform parent, string text, int size, Color color)
        {
            Text t = UiKit.Label(name, parent, text, Mathf.RoundToInt(size * unit), color, TextAnchor.UpperCenter);
            if (art != null && art.nameFont != null) t.font = art.nameFont;
            else t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(0, NameLine * unit);
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UiKit.FromArgb(CharacterLabelLayout.ShadowColor);
            shadow.effectDistance = new Vector2(CharacterLabel.ShadowOffset, -CharacterLabel.ShadowOffset) * unit;
            return t;
        }

        /// <summary>Đặt chữ: giữa <paramref name="x"/>, đỉnh dòng ở <paramref name="top"/> (đơn vị client).</summary>
        void PutText(Text t, float x, float top) =>
            t.rectTransform.anchoredPosition = new Vector2(x, -(top - CharacterLabel.TextRaise)) * unit;

        RawImage Icon(string name, Texture2D texture)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            img.rectTransform.SetParent(root, false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0, 1);
            img.rectTransform.pivot = new Vector2(0.5f, 0);
            img.texture = texture;
            img.raycastTarget = false;
            // Ảnh sqh là bản ×2 của cỡ ghi trong bảng (36 × 36, 25 × 25): vẽ nửa cỡ.
            if (texture != null) img.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * (FxView.PixelScale * unit);
            return img;
        }

        /// <summary>Một NPC: hình thở, tên, ảnh chọn, vùng chạm.</summary>
        public sealed class NpcView
        {
            readonly MapEntityLayer layer;
            readonly FxView sprite;
            readonly FxAction idle;
            readonly Text name;
            readonly RawImage bubble;
            public readonly MapPlace Place;
            public readonly MapEntityArt.Npc Look;
            /// <summary>Góc trên-trái hộp và giữa, đơn vị client.</summary>
            public readonly int Left, Top, CenterX;
            public readonly Button Button;

            public NpcView(MapEntityLayer layer, MapPlace p)
            {
                this.layer = layer;
                Place = p;
                Look = layer.art != null ? layer.art.FindNpc(p.id) : null;
                FxSheet fx = Look != null ? layer.art.Fx(Look.sheet) : null;
                idle = fx?.Action(0);
                int boxW = idle?.width ?? 94, boxH = idle?.height ?? 138;
                (Left, Top) = NpcPlacement.Sprite(p.x, p.y, boxW, boxH);
                CenterX = NpcPlacement.CenterX(Left, boxW);

                RectTransform node = UiKit.Node("Npc " + p.id, layer.root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                if (fx != null)
                {
                    sprite = new FxView("Sprite", node, fx, layer.art.Picture(Look.sheet), layer.unit);
                    sprite.Place(Left, Top);
                }
                // Vùng chạm phủ hộp vẽ (nửa cỡ).
                Image hit = UiKit.Image("Hit", node, new Color(0, 0, 0, 0));
                hit.rectTransform.anchorMin = hit.rectTransform.anchorMax = hit.rectTransform.pivot = new Vector2(0, 1);
                hit.rectTransform.anchoredPosition = new Vector2(Left, -Top) * layer.unit;
                hit.rectTransform.sizeDelta = new Vector2(boxW, boxH) * (FxView.PixelScale * layer.unit);
                Button = hit.gameObject.AddComponent<Button>();
                Button.transition = Selectable.Transition.None;
                Button.onClick.AddListener(() => layer.Talk(this));

                name = layer.Label("Name", node, p.name, NpcFontSize, Gold);
                layer.PutText(name, CenterX, NpcPlacement.NameTop(Top));
                bubble = layer.Icon("Select " + p.id, layer.art != null ? layer.art.bubble : null);
                bubble.rectTransform.SetParent(node, false);
                bubble.rectTransform.anchoredPosition = new Vector2(CenterX, -NpcPlacement.BubbleBottom(Top, false, 0)) * layer.unit;
                bubble.enabled = false;
            }

            public bool Selected
            {
                get => bubble.enabled;
                set => bubble.enabled = value && bubble.texture != null;
            }

            public void Animate(long tick)
            {
                if (sprite != null) sprite.Show(idle, idle.StepAt(tick), false);
            }
        }

        /// <summary>Một cổng: vòng xoáy 9206 và tên.</summary>
        public sealed class GateView
        {
            readonly FxView swirl;
            readonly FxAction spin;

            public GateView(MapEntityLayer layer, MapPlace p)
            {
                RectTransform node = UiKit.Node("Portal " + p.id, layer.root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                FxSheet fx = layer.art != null ? layer.art.Fx(PortalPlacement.Sheet) : null;
                spin = fx?.Action(0);
                int boxW = spin?.width ?? 82, boxH = spin?.height ?? 82;
                (int left, int top) = PortalPlacement.Box(p.x, p.y, boxW, boxH);
                if (fx != null)
                {
                    swirl = new FxView("Swirl", node, fx, layer.art.Picture(PortalPlacement.Sheet), layer.unit);
                    swirl.Place(left, top);
                }
                Text name = layer.Label("Name", node, p.name, NpcFontSize, Gold);
                layer.PutText(name, PortalPlacement.NameX(left, boxW), top - PortalPlacement.NameGap);
            }

            public void Animate(long tick)
            {
                if (swirl != null) swirl.Show(spin, spin.StepAt(tick), false);
            }
        }

        /// <summary>
        /// Một quái (hay boss đứng yên): tấm đi bộ <c>sprite + 8</c> (<c>sqir.a(x, y, sqkh, Texture, bool)</c> gọi
        /// <c>sqdw.a(kh.i + 8)</c>; cả 86 loại đều có, 2 động tác giống nhau, ~2 nhịp mỗi khung), thiếu thì động tác 0 (thở) của
        /// tấm trận <c>sprite + 9</c>; tên màu theo cấp. Game 1.0.3 (ảnh g1/c2, 01/11) còn vẽ quái bằng quả cầu theo hệ
        /// (<c>monster</c>, <c>zap</c>, <c>ice</c> của <c>com.tlgdx.twelvelord.sqy</c>); bản 1.1.2 có tấm đi bộ. [Đo code + file]
        /// </summary>
        public sealed class MobView
        {
            readonly MapEntityLayer layer;
            readonly MapEntityArt.Mob kind;
            readonly MobWalker walker;
            readonly FxView sprite;
            readonly FxAction walk;
            readonly Text name;
            readonly int boxW, boxH;

            public MobView(MapEntityLayer layer, RectTransform parent, MapEntityArt.Mob kind, MobWalker walker)
            {
                this.layer = layer;
                this.kind = kind;
                this.walker = walker;
                RectTransform node = UiKit.Node("Mob " + walker.Index + " " + kind.name, parent);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                int sheet = kind.sprite + 8;
                FxSheet fx = layer.art != null ? layer.art.Fx(sheet) : null;
                if (fx == null && layer.art != null) fx = layer.art.Fx(sheet = kind.sprite);
                walk = fx?.Action(0);
                boxW = (walk?.width ?? 100) / 2;
                boxH = (walk?.height ?? 100) / 2;
                if (fx != null) sprite = new FxView("Sprite", node, fx, layer.art.Picture(sheet), layer.unit);
                name = layer.Label("Name", node, kind.name, MobFontSize, Color.white);
                Recolor();
            }

            public MobWalker Walker => walker;

            public void Recolor() => name.color = UiKit.FromArgb(MobNameColor.Of(kind.kind, kind.level, layer.playerLevel));

            public void Step()
            {
                if (walker.Speed > 0) walker.Step(layer.lanes);
            }

            /// <summary>
            /// Hộp đi bộ (neo trên-trái, ôm sát thân, có bóng dưới chân) giữa ngang ở giữa hitbox, đáy ở chân; quay phải thì lật
            /// (tấm vẽ quay trái). Tên căn giữa, đáy dòng cách đỉnh hộp 2. [Suy luận: hàm vẽ sqkf.a_ (0x104e4a0) chưa đọc]
            /// </summary>
            public void Animate(long tick)
            {
                float left = walker.X - boxW / 2f, top = walker.Feet - boxH;
                if (sprite != null)
                {
                    sprite.Place(left, top);
                    sprite.Show(walk, walk.StepAt(tick + walker.Index * 7), walker.FacingRight);
                }
                layer.PutText(name, walker.X, top - NameLine - 2);
            }
        }
    }
}
