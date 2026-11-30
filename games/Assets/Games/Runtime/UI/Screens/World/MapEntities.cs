using Games.Core.Specs;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class MapEntityLayer
    {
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

        public MapEntityLayer(RectTransform world, RectTransform overlayParent, MapData map, float unit)
        {
            this.map = map;
            this.unit = unit;
            this.overlayParent = overlayParent;
            NpcDialog.Clear(overlayParent);
            art = MapEntityArt.Load();
            Vector2 drop = new Vector2(0, -MapEntitySpec.Drop * unit);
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

        public int PlayerLevel
        {
            get => playerLevel;
            set
            {
                playerLevel = Mathf.Max(1, value);
                foreach (MobView m in mobs) m.Recolor();
            }
        }

        public void Update(float now)
        {
            long t = (long)Mathf.Floor(now / PhysicsSpec.Tick);
            if (t == tick) return;
            long steps = tick < 0 ? 0 : System.Math.Min(t - tick, MapEntityViewSpec.Ticks.MaxPerUpdate);
            tick = t;
            for (long i = 0; i < steps; i++)
                foreach (MobView m in mobs) m.Step();
            foreach (NpcView n in npcs) n.Animate(t);
            foreach (GateView g in gates) g.Animate(t);
            foreach (MobView m in mobs) m.Animate(t);
        }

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
                mobs.Add(new MobView(this, parent, b, b.col, b.row, 0, MobSpec.Walker.DirLeft, mobs.Count));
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
            rt.sizeDelta = new Vector2(0, MapEntityViewSpec.NameLine * unit);
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UiKit.FromArgb(LabelSpec.ShadowColor);
            shadow.effectDistance = new Vector2(CharacterLabelSpec.ShadowOffset, -CharacterLabelSpec.ShadowOffset) * unit;
            return t;
        }

        void PutText(Text t, float x, float top) =>
            t.rectTransform.anchoredPosition = new Vector2(x, -(top - CharacterLabelSpec.TextRaise)) * unit;

        RawImage Icon(string name, Texture2D texture)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            img.rectTransform.SetParent(root, false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0, 1);
            img.rectTransform.pivot = new Vector2(0.5f, 0);
            img.texture = texture;
            img.raycastTarget = false;
            if (texture != null) img.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * (FxViewSpec.PixelScale * unit);
            return img;
        }

        public sealed class NpcView
        {
            readonly MapEntityLayer layer;
            readonly FxView sprite;
            readonly FxAction idle;
            readonly Text name;
            readonly RawImage bubble;
            public readonly MapPlace Place;
            public readonly MapEntityArt.Npc Look;
            public readonly int Left, Top, CenterX;
            public readonly Button Button;

            public NpcView(MapEntityLayer layer, MapPlace p)
            {
                this.layer = layer;
                Place = p;
                Look = layer.art != null ? layer.art.FindNpc(p.id) : null;
                FxSheet fx = Look != null ? layer.art.Fx(Look.sheet) : null;
                idle = fx?.Action(0);
                int boxW = idle?.width ?? MapEntityViewSpec.Npc.BoxWidth, boxH = idle?.height ?? MapEntityViewSpec.Npc.BoxHeight;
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
                Image hit = UiKit.Image("Hit", node, new Color(0, 0, 0, 0));
                hit.rectTransform.anchorMin = hit.rectTransform.anchorMax = hit.rectTransform.pivot = new Vector2(0, 1);
                hit.rectTransform.anchoredPosition = new Vector2(Left, -Top) * layer.unit;
                hit.rectTransform.sizeDelta = new Vector2(boxW, boxH) * (FxViewSpec.PixelScale * layer.unit);
                Button = hit.gameObject.AddComponent<Button>();
                Button.transition = Selectable.Transition.None;
                Button.onClick.AddListener(() => layer.Talk(this));

                name = layer.Label("Name", node, p.name, MapEntityViewSpec.NpcFontSize, UiColor.Of(Palette.Name.Gold));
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

        public sealed class GateView
        {
            public GateView(MapEntityLayer layer, MapPlace p)
            {
                RectTransform node = UiKit.Node("Portal " + p.id, layer.root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                Texture2D tex = layer.art != null ? layer.art.signpost : null;
                int w = tex != null ? tex.width / 2 : MapEntityViewSpec.Gate.SignWidth, h = tex != null ? tex.height / 2 : MapEntityViewSpec.Gate.SignHeight;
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
                Text name = layer.Label("Name", node, p.name, MapEntityViewSpec.NpcFontSize, UiColor.Of(Palette.White));
                layer.PutText(name, left + w / 2, top + PortalPlacement.SignTextTop(h));
            }

            public void Animate(long tick) { }
        }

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
                int sheet = baseSheet + MapEntityViewSpec.Mob.WalkSheetOffset;
                FxSheet fx = layer.art != null ? layer.art.Fx(sheet) : null;
                if (fx == null && layer.art != null) fx = layer.art.Fx(sheet = MobLabel.BlobSheet(kind.element));
                walk = fx?.Action(0);
                int w = (walk?.width ?? MapEntityViewSpec.Mob.BoxDefault) / 2, h = (walk?.height ?? MapEntityViewSpec.Mob.BoxDefault) / 2;
                walker = MobWalker.AtTile(col, row, w, h, speed, dir, index);
                walker.SpeedScale = MapEntityViewSpec.Ticks.MobSpeedScale;
                if (fx != null) sprite = new FxView("Sprite", node, fx, layer.art.Picture(sheet), layer.unit);

                label = UiKit.Node("Label", node);
                label.anchorMin = label.anchorMax = label.pivot = new Vector2(0, 1);
                Sprite plate = layer.art != null ? layer.art.NinePatch(layer.art.labelPlate, MobSpec.Label.BoxInset) : null;
                box = plate != null ? UiKit.Image("Box", label, Color.white) : UiKit.Image("Box", label, new Color(0, 0, 0, MobSpec.Label.BoxAlpha), UiKit.Rounded);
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
                if (icon.enabled) icon.uvRect = new Rect(iconIndex / MapEntityViewSpec.Mob.ElementColumns, 0, MapEntityViewSpec.Mob.ElementWidth, 1);
                icon.rectTransform.sizeDelta = Vector2.one * (MobSpec.Label.IconSize * layer.unit);
                name = layer.Label("Name", label, kind.name, MapEntityViewSpec.MobFontSize, UiColor.Of(Palette.White));
                name.alignment = TextAnchor.UpperLeft;
                name.rectTransform.pivot = new Vector2(0, 1);
                Recolor();
            }

            public MobWalker Walker => walker;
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
                    sprite.Place(walker.A, walker.B + MobSpec.Label.SpriteDrop);
                    sprite.Show(walk, walk.StepAt(tick + walker.Index * MapEntityViewSpec.Ticks.MobPhase), walker.FacingRight);
                }
                float nameWidth = name.preferredWidth / layer.unit;
                (float left, float top, float width) = MobLabel.Box(walker, nameWidth, kind.element);
                label.anchoredPosition = new Vector2(left, -top) * layer.unit;
                box.rectTransform.anchoredPosition = Vector2.zero;
                box.rectTransform.sizeDelta = new Vector2(width, MobSpec.Label.Height) * layer.unit;
                float textLeft = 0;
                if (icon.enabled)
                {
                    icon.rectTransform.anchoredPosition = new Vector2(0, -(MobSpec.Label.Height - MobSpec.Label.IconSize) / 2f) * layer.unit;
                    textLeft = MobSpec.Label.IconSize + MobSpec.Label.IconGap;
                }
                name.rectTransform.anchoredPosition = new Vector2(textLeft, CharacterLabelSpec.TextRaise) * layer.unit;
            }
        }
    }
}
