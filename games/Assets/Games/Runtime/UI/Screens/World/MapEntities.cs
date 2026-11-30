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
        /// <summary>Tối đa 2 tick mỗi khung hình như vòng tick của game (<c>com.mh.sqes</c>, docs/app/events/06-map-mobs.md#đi-lại). [Đo code]</summary>
        const int MaxTicksPerUpdate = 2;
        /// <summary>
        /// Quái đi chậm hơn game một chút theo yêu cầu người dùng (30/11): 0,75 lần tốc độ d(2…4) của sqkg.a. Không phải số của
        /// game; đặt 1 để về đúng game.
        /// </summary>
        public const float MobSpeedScale = 0.75f;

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
            // Lớp vật vẽ thấp hơn lớp ô MapEntityDraw.Drop (7) đơn vị (Frida: sqkf.a_ nhận y = −camera + 7); toạ độ con giữ đúng
            // A, B của game. [Đo Frida]
            Vector2 drop = new Vector2(0, -MapEntityDraw.Drop * unit);
            root = UiKit.Node("Places", world);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
            root.anchoredPosition = drop;
            root.sizeDelta = Vector2.zero;
            if (map.layout != null) lanes = new MobLanes(map.layout);

            RectTransform mobRoot = UiKit.Node("Mobs", world);
            mobRoot.anchorMin = mobRoot.anchorMax = mobRoot.pivot = new Vector2(0, 1);
            mobRoot.anchoredPosition = drop;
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

        /// <summary>
        /// Chạm NPC: chọn nó (ảnh chọn trên đầu) và mở hộp thoại lời chào — lối tắt của bản offline. Game chọn đích bằng
        /// <c>sqlp.o()</c> (0x127dea0) theo khoảng cách giữa nhân vật và NPC/quái/người chơi, ghi <c>sqlp.H</c> (0x1284b48); ngưỡng
        /// chưa đọc (docs/app/map-entities.md, Còn mở).
        /// </summary>
        public void Talk(NpcView npc)
        {
            if (selected != null && selected != npc) selected.Selected = false;
            selected = npc;
            npc.Selected = true;
            if (overlayParent == null || npc.Look == null) return;
            dialog ??= new NpcDialog(overlayParent, art, unit);
            dialog.Show(npc.Look);
        }

        /// <summary>
        /// Quái của bản đồ: đúng ô và thứ tự server gửi trong s2c/43 0.0.7 (<c>spawns</c>); bản đồ chưa bắt gói đó thì xáo các ô 2.
        /// Boss của atlas đứng yên ở ô của nó.
        /// </summary>
        void SpawnMobs(RectTransform parent)
        {
            MapEntityArt.MapMobs list = art != null ? art.FindMap(map.id) : null;
            if (list == null || lanes == null) return;
            var rng = new System.Random(map.id);
            var placed = new List<(MapEntityArt.Mob kind, int col, int row)>();
            foreach (MapEntityArt.Mob s in list.spawns)
                if (s.col >= 0 && s.row >= 0) placed.Add((s, s.col, s.row));
            if (placed.Count == 0)
            {
                var kinds = new List<MapEntityArt.Mob>();
                foreach (MapEntityArt.Mob m in list.mobs)
                    for (int i = 0; i < m.count; i++) kinds.Add(m);
                List<(int row, int col)> cells = MobWalker.ShuffledSpawnCells(lanes, kinds.Count, map.id);
                for (int i = 0; i < cells.Count; i++) placed.Add((kinds[i], cells[i].col, cells[i].row));
            }
            for (int i = 0; i < placed.Count; i++)
                mobs.Add(new MobView(this, parent, placed[i].kind, placed[i].col, placed[i].row,
                    MobWalker.RollSpeed(rng), MobWalker.RollDir(rng), i));
            foreach (MapEntityArt.Mob b in list.bosses)
                mobs.Add(new MobView(this, parent, b, b.col, b.row, 0, MobWalker.DirLeft, mobs.Count));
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

        /// <summary>
        /// Một cổng loại 0: biển gỗ <c>com.mh.sqfu</c> (ảnh <c>gate.png</c> 192 × 96, vẽ nửa cỡ) sát mép bản đồ, tên trắng trên tấm
        /// biển (<see cref="PortalPlacement"/>). Ảnh điện thoại 30/11 (captures/mob1-2026-11-30/m1-signpost-cam0-230.png): biển
        /// "Cổ Phong" ở M1 có A = 0, mũi tên chỉ trái; Frida: A = 0, B = 480, C × D = 96 × 48 (đỉnh vẽ 487 sau MapEntityDraw.Drop, ảnh đo 488). Vòng xoáy 9206 (<c>sqij</c>) là của loại 1 (gói Map không gửi).
        /// </summary>
        public sealed class GateView
        {
            public GateView(MapEntityLayer layer, MapPlace p)
            {
                RectTransform node = UiKit.Node("Portal " + p.id, layer.root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                Texture2D tex = layer.art != null ? layer.art.signpost : null;
                int w = tex != null ? tex.width / 2 : 96, h = tex != null ? tex.height / 2 : 48;
                (int left, int top, bool pointsLeft) = PortalPlacement.Sign(p.x, p.y, w, h, layer.map.layout?.cols ?? 0);
                if (tex != null)
                {
                    var img = new GameObject("Sign", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                    img.rectTransform.SetParent(node, false);
                    img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0, 1);
                    img.texture = tex;
                    img.raycastTarget = false;
                    img.uvRect = pointsLeft ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1);
                    img.rectTransform.sizeDelta = new Vector2(w, h) * layer.unit;
                    img.rectTransform.anchoredPosition = new Vector2(left, -top) * layer.unit;
                }
                Text name = layer.Label("Name", node, p.name, NpcFontSize, Color.white);
                layer.PutText(name, left + w / 2, top + PortalPlacement.SignTextTop(h));
            }

            public void Animate(long tick) { }
        }

        /// <summary>
        /// Một quái (hay boss đứng yên). Hình: tấm đi bộ <c>mapSprite + 8</c> (<c>sqdw.a(kh.i + 8)</c>, 0xf10ea4; 2 động tác như nhau,
        /// neo trên-trái), thiếu thì quả cầu theo hệ <c>9000 + hệ</c> (0xf10cec; như game 1.0.3 trên ảnh g1/c2), vẽ ở (A, B + 3) và lật
        /// khi đi sang phải (tấm vẽ quay trái; video mob1). Nhãn: hộp tối, ô hệ, tên (<see cref="MobLabel"/>).
        /// </summary>
        public sealed class MobView
        {
            readonly MapEntityLayer layer;
            readonly MapEntityArt.Mob kind;
            readonly MobWalker walker;
            readonly FxView sprite;
            readonly FxAction walk;
            readonly RectTransform label;
            readonly Image box;
            readonly RawImage icon;
            readonly Text name;
            readonly int iconIndex;

            public MobView(MapEntityLayer layer, RectTransform parent, MapEntityArt.Mob kind, int col, int row, int speed, int dir, int index)
            {
                this.layer = layer;
                this.kind = kind;
                RectTransform node = UiKit.Node("Mob " + index + " " + kind.name, parent);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                int baseSheet = kind.mapSprite > 0 ? kind.mapSprite : kind.sprite;
                int sheet = baseSheet + 8;
                FxSheet fx = layer.art != null ? layer.art.Fx(sheet) : null;
                if (fx == null && layer.art != null) fx = layer.art.Fx(sheet = MobLabel.BlobSheet(kind.element));
                walk = fx?.Action(0);
                int w = (walk?.width ?? 100) / 2, h = (walk?.height ?? 100) / 2;
                walker = MobWalker.AtTile(col, row, w, h, speed, dir, index);
                walker.SpeedScale = MobSpeedScale;
                if (fx != null) sprite = new FxView("Sprite", node, fx, layer.art.Picture(sheet), layer.unit);

                label = UiKit.Node("Label", node);
                label.anchorMin = label.anchorMax = label.pivot = new Vector2(0, 1);
                // NinePatch com.d.sqk.az = ui/dim_plate.png, lề 4 (MobLabel.BoxImage). [Đo code + Frida]
                Sprite plate = layer.art != null ? layer.art.NinePatch(layer.art.labelPlate, MobLabel.BoxInset) : null;
                box = plate != null ? UiKit.Image("Box", label, Color.white) : UiKit.Image("Box", label, new Color(0, 0, 0, MobLabel.BoxAlpha), UiKit.Rounded);
                if (plate != null)
                {
                    box.sprite = plate;
                    box.type = Image.Type.Sliced;
                    box.pixelsPerUnitMultiplier = 1f / layer.unit;
                }
                box.raycastTarget = false;
                box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = new Vector2(0, 1);
                iconIndex = MobLabel.ElementIcon(kind.element);
                Texture2D icons = layer.art != null ? layer.art.elements : null;
                icon = new GameObject("Element", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                icon.rectTransform.SetParent(label, false);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(0, 1);
                icon.raycastTarget = false;
                icon.texture = icons;
                icon.enabled = icons != null && iconIndex >= 0;
                if (icon.enabled) icon.uvRect = new Rect(iconIndex / 4f, 0, 0.25f, 1);
                icon.rectTransform.sizeDelta = Vector2.one * (MobLabel.IconSize * layer.unit);
                name = layer.Label("Name", label, kind.name, MobFontSize, Color.white);
                name.alignment = TextAnchor.UpperLeft;
                name.rectTransform.pivot = new Vector2(0, 1);
                Recolor();
            }

            public MobWalker Walker => walker;
            /// <summary>Loại quái (tên, cấp: thẻ mục tiêu "tên lv cấp", MapView.Attack.cs).</summary>
            public MapEntityArt.Mob Kind => kind;

            public void Recolor() => name.color = UiKit.FromArgb(MobNameColor.Of(kind.kind, kind.level, layer.playerLevel));

            public void Step()
            {
                if (walker.Speed > 0) walker.Step(layer.lanes);
            }

            public void Animate(long tick)
            {
                if (sprite != null)
                {
                    sprite.Place(walker.A, walker.B + MobLabel.SpriteDrop);
                    sprite.Show(walk, walk.StepAt(tick + walker.Index * 7), walker.FacingRight);
                }
                float nameWidth = name.preferredWidth / layer.unit;
                (float left, float top, float width) = MobLabel.Box(walker, nameWidth, kind.element);
                label.anchoredPosition = new Vector2(left, -top) * layer.unit;
                box.rectTransform.anchoredPosition = Vector2.zero;
                box.rectTransform.sizeDelta = new Vector2(width, MobLabel.Height) * layer.unit;
                float textLeft = 0;
                if (icon.enabled)
                {
                    icon.rectTransform.anchoredPosition = new Vector2(0, -(MobLabel.Height - MobLabel.IconSize) / 2f) * layer.unit;
                    textLeft = MobLabel.IconSize + MobLabel.IconGap;
                }
                // font.a(g, tên, trái + ô hệ, đỉnh hộp, 8): đỉnh dòng ở đỉnh hộp, căn trái (0x1052628). [Đo code]
                name.rectTransform.anchoredPosition = new Vector2(textLeft, CharacterLabel.TextRaise) * layer.unit;
            }
        }
    }
}
