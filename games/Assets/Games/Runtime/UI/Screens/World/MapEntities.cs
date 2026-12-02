using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class MapEntityLayer
    {
        readonly RectTransform _root, _overlayParent;
        readonly MapData _map;
        readonly MapEntityArt _art;
        readonly float _unit;
        readonly List<NpcView> _npcs = new List<NpcView>();
        readonly List<GateView> _gates = new List<GateView>();
        readonly List<MobView> _mobs = new List<MobView>();
        readonly MobLanes _lanes;
        long _tick = -1;
        int _playerLevel = 1;
        NpcView _selected;
        NpcDialog _dialog;
        RectTransform _mobRoot;

        /// <summary>
        /// Chế độ Online: bấm NPC thì gọi hàm này (gửi TalkNpc) thay cho mở lời có sẵn; trả true khi đã gửi. Lời của server
        /// về qua <see cref="ShowSay"/>.
        /// </summary>
        public Func<NpcView, bool> TalkOverride;

        /// <param name="serverMobs">quái server gửi (gói Mobs, chế độ Online); null thì đặt quái theo dữ liệu có sẵn.</param>
        public MapEntityLayer(RectTransform world, RectTransform overlayParent, MapData map, float unit, IReadOnlyList<MobInfo> serverMobs = null)
        {
            _map = map;
            _unit = unit;
            _overlayParent = overlayParent;
            NpcDialog.Clear(overlayParent);
            _art = MapEntityArt.Load();
            var drop = new Vector2(0, -MapEntitySpec.Drop * unit);
            _root = UiKit.Node("Places", world);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
            _root.anchoredPosition = drop;
            _root.sizeDelta = Vector2.zero;
            if (map.layout != null) _lanes = new MobLanes(map.layout);

            RectTransform mobRoot = UiKit.Node("Mobs", world);
            mobRoot.anchorMin = mobRoot.anchorMax = mobRoot.pivot = new Vector2(0, 1);
            mobRoot.anchoredPosition = drop;
            mobRoot.sizeDelta = Vector2.zero;
            foreach (MapPlace p in map.places)
            {
                if (p.type == MapPlace.Npc) _npcs.Add(new NpcView(this, p));
                else _gates.Add(new GateView(this, p));
            }
            _mobRoot = mobRoot;
            if (serverMobs != null) SetServerMobs(serverMobs);
            else SpawnMobs(mobRoot);
            Update(0);
        }

        public static RectTransform OverlayRoot(Transform from)
        {
            for (Transform t = from; t != null; t = t.parent)
                if (t.name == "Viewport" && t.parent is RectTransform screen) return screen;
            Canvas c = from != null ? from.GetComponentInParent<Canvas>() : null;
            return c != null ? c.rootCanvas.transform as RectTransform : from as RectTransform;
        }

        public RectTransform Root => _root;
        public IReadOnlyList<NpcView> Npcs => _npcs;
        public IReadOnlyList<MobView> Mobs => _mobs;
        public int MobCount => _mobs.Count;
        public NpcDialog Dialog => _dialog;

        public int PlayerLevel
        {
            get => _playerLevel;
            set
            {
                _playerLevel = Mathf.Max(1, value);
                foreach (MobView m in _mobs) m.Recolor();
            }
        }

        public void Update(long t)
        {
            if (t == _tick) return;
            long steps = _tick < 0 ? 0 : System.Math.Min(t - _tick, MapEntityViewSpec.Ticks.MaxPerUpdate);
            _tick = t;
            for (long i = 0; i < steps; i++)
                foreach (MobView m in _mobs) m.Step();
            foreach (NpcView n in _npcs) n.Animate(t);
            foreach (GateView g in _gates) g.Animate(t);
            foreach (MobView m in _mobs) m.Animate(t);
        }

        public void Talk(NpcView npc)
        {
            if (_selected != null && _selected != npc) _selected.Selected = false;
            _selected = npc;
            npc.Selected = true;
            if (TalkOverride != null && TalkOverride(npc)) return;
            if (_overlayParent == null || npc.Look == null) return;
            _dialog ??= new NpcDialog(_overlayParent, _art, _unit);
            _dialog.Show(npc.Look);
        }

        /// <summary>Lời NPC từ server (gói NpcSay): mở hộp thoại với ảnh của NPC đó (nếu có) và chữ của server.</summary>
        public void ShowSay(uint npcId, string name, string text)
        {
            if (_overlayParent == null) return;
            NpcView view = _npcs.Find(n => n.Place.id == npcId);
            MapEntityArt.Npc look = view?.Look;
            var said = new MapEntityArt.Npc
            {
                id = (int)npcId,
                name = string.IsNullOrEmpty(name) ? look?.name ?? "" : name,
                sheet = look?.sheet ?? 0,
                portrait = look?.portrait ?? 0,
                text = text ?? "",
                options = look?.options ?? new string[0],
            };
            _dialog ??= new NpcDialog(_overlayParent, _art, _unit);
            _dialog.Show(said);
        }

        /// <summary>
        /// Quái theo gói Mobs của server: giữ con đã có (theo mã spawn), thêm con mới, bỏ con không còn; con chưa hồi sinh
        /// thì ẩn, con đang bị đánh thì hiện tư thế đánh. Hình lấy theo tên trong dữ liệu của bản đồ; không có thì hình
        /// tròn theo hệ. Quái vẫn tự đi qua lại quanh chỗ server đặt như ở chế độ Offline.
        /// </summary>
        /// <param name="localFight">mã spawn của con đang đánh trên máy (trận giả): giữ tư thế đánh, không theo server.</param>
        public void SetServerMobs(IReadOnlyList<MobInfo> mobs, uint localFight = 0)
        {
            if (_mobRoot == null) return;
            var keep = new HashSet<uint>();
            foreach (MobInfo m in mobs)
            {
                keep.Add(m.Spawn);
                MobView view = _mobs.Find(v => v.Spawn == m.Spawn);
                if (view == null && _lanes != null)
                {
                    var rng = new System.Random((int)m.Spawn);
                    int col = Mathf.FloorToInt(m.X * MapSpec.ClientPerServer / MapSpec.ClientTile);
                    int row = Mathf.FloorToInt(m.Y * MapSpec.ClientPerServer / MapSpec.ClientTile) - 1;
                    view = new MobView(this, _mobRoot, ServerKind(m), col, row, MobWalker.RollSpeed(rng), MobWalker.RollDir(rng), _mobs.Count) { Spawn = m.Spawn };
                    _mobs.Add(view);
                }
                if (view == null) continue;
                view.Node.gameObject.SetActive(m.State != MobInfo.Dead);
                bool fighting = m.State == MobInfo.Fighting;
                if (m.Spawn != localFight && view.Fighting != fighting) view.Fighting = fighting;
            }
            for (int i = _mobs.Count - 1; i >= 0; i--)
            {
                if (_mobs[i].Spawn == 0 || keep.Contains(_mobs[i].Spawn)) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(_mobs[i].Node.gameObject);
                else UnityEngine.Object.DestroyImmediate(_mobs[i].Node.gameObject);
                _mobs.RemoveAt(i);
            }
        }

        MapEntityArt.Mob ServerKind(MobInfo m)
        {
            MapEntityArt.MapMobs list = _art != null ? _art.FindMap(_map.id) : null;
            MapEntityArt.Mob art = null;
            if (list != null)
                foreach (MapEntityArt.Mob[] group in new[] { list.mobs, list.bosses, list.spawns })
                    art ??= Array.Find(group, k => k.name == m.Name);
            return new MapEntityArt.Mob
            {
                name = m.Name,
                level = m.Level,
                element = art?.element ?? m.Element,
                sprite = art?.sprite ?? 0,
                mapSprite = art?.mapSprite ?? -1,
                kind = art?.kind ?? 0,
                iq = art?.iq ?? 0,
            };
        }

        void SpawnMobs(RectTransform parent)
        {
            MapEntityArt.MapMobs list = _art != null ? _art.FindMap(_map.id) : null;
            if (list == null || _lanes == null) return;
            var rng = new System.Random(_map.id);
            var placed = new List<(MapEntityArt.Mob kind, int col, int row)>();
            foreach (MapEntityArt.Mob s in list.spawns)
                if (s.col >= 0 && s.row >= 0) placed.Add((s, s.col, s.row));
            if (placed.Count == 0)
            {
                var kinds = new List<MapEntityArt.Mob>();
                foreach (MapEntityArt.Mob m in list.mobs)
                    for (int i = 0; i < m.count; i++) kinds.Add(m);
                List<(int row, int col)> cells = MobWalker.ShuffledSpawnCells(_lanes, kinds.Count, _map.id);
                for (int i = 0; i < cells.Count; i++) placed.Add((kinds[i], cells[i].col, cells[i].row));
            }
            for (int i = 0; i < placed.Count; i++)
                _mobs.Add(new MobView(this, parent, placed[i].kind, placed[i].col, placed[i].row,
                    MobWalker.RollSpeed(rng), MobWalker.RollDir(rng), i));
            foreach (MapEntityArt.Mob b in list.bosses)
                _mobs.Add(new MobView(this, parent, b, b.col, b.row, 0, MobSpec.Walker.DirLeft, _mobs.Count));
        }

        Text Label(string name, Transform parent, string text, int size, Color color)
        {
            Text t = UiKit.Label(name, parent, text, Mathf.RoundToInt(size * _unit), color, TextAnchor.UpperCenter);
            if (_art != null && _art.nameFont != null) t.font = _art.nameFont;
            else t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(0, MapEntityViewSpec.NameLine * _unit);
            Shadow shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UiKit.FromArgb(LabelSpec.ShadowColor);
            shadow.effectDistance = new Vector2(CharacterLabelSpec.ShadowOffset, -CharacterLabelSpec.ShadowOffset) * _unit;
            return t;
        }

        void PutText(Text t, float x, float top) =>
            t.rectTransform.anchoredPosition = new Vector2(x, -(top - CharacterLabelSpec.TextRaise)) * _unit;

        RawImage Icon(string name, Texture2D texture)
        {
            RawImage img = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            img.rectTransform.SetParent(_root, false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0, 1);
            img.rectTransform.pivot = new Vector2(0.5f, 0);
            img.texture = texture;
            img.raycastTarget = false;
            if (texture != null) img.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * (FxViewSpec.PixelScale * _unit);
            return img;
        }

        public sealed class NpcView
        {
            readonly MapEntityLayer _layer;
            readonly FxView _sprite;
            readonly FxAction _idle;
            readonly Text _name;
            readonly RawImage _bubble;
            public readonly MapPlace Place;
            public readonly MapEntityArt.Npc Look;
            public readonly int Left, Top, CenterX;
            public readonly Button Button;

            public NpcView(MapEntityLayer layer, MapPlace p)
            {
                _layer = layer;
                Place = p;
                Look = layer._art != null ? layer._art.FindNpc(p.id) : null;
                FxSheet fx = Look != null ? layer._art.Fx(Look.sheet) : null;
                _idle = fx?.Action(0);
                int boxW = _idle?.Width ?? MapEntityViewSpec.Npc.BoxWidth, boxH = _idle?.Height ?? MapEntityViewSpec.Npc.BoxHeight;
                (Left, Top) = NpcPlacement.Sprite(p.x, p.y, boxW, boxH);
                CenterX = NpcPlacement.CenterX(Left, boxW);

                RectTransform node = UiKit.Node("Npc " + p.id, layer._root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                if (fx != null)
                {
                    _sprite = new FxView("Sprite", node, fx, layer._art.Picture(Look.sheet), layer._unit);
                    _sprite.Place(Left, Top);
                }
                Image hit = UiKit.Image("Hit", node, new Color(0, 0, 0, 0));
                hit.rectTransform.anchorMin = hit.rectTransform.anchorMax = hit.rectTransform.pivot = new Vector2(0, 1);
                hit.rectTransform.anchoredPosition = new Vector2(Left, -Top) * layer._unit;
                hit.rectTransform.sizeDelta = new Vector2(boxW, boxH) * (FxViewSpec.PixelScale * layer._unit);
                Button = hit.gameObject.AddComponent<Button>();
                Button.transition = Selectable.Transition.None;
                Button.onClick.AddListener(() => layer.Talk(this));

                _name = layer.Label("Name", node, p.name, MapEntityViewSpec.NpcFontSize, UiColor.Of(Palette.Name.Gold));
                layer.PutText(_name, CenterX, NpcPlacement.NameTop(Top));
                _bubble = layer.Icon("Select " + p.id, layer._art != null ? layer._art.bubble : null);
                _bubble.rectTransform.SetParent(node, false);
                _bubble.rectTransform.anchoredPosition = new Vector2(CenterX, -NpcPlacement.BubbleBottom(Top, false, 0)) * layer._unit;
                _bubble.enabled = false;
            }

            public bool Selected
            {
                get => _bubble.enabled;
                set => _bubble.enabled = value && _bubble.texture != null;
            }

            public void Animate(long tick)
            {
                if (_sprite != null) _sprite.Show(_idle, _idle.StepAt(tick), false);
            }
        }

        public sealed class GateView
        {
            public GateView(MapEntityLayer layer, MapPlace p)
            {
                RectTransform node = UiKit.Node("Portal " + p.id, layer._root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                Texture2D tex = layer._art != null ? layer._art.signpost : null;
                int w = tex != null ? tex.width / 2 : MapEntityViewSpec.Gate.SignWidth, h = tex != null ? tex.height / 2 : MapEntityViewSpec.Gate.SignHeight;
                (int left, int top, bool pointsLeft) = PortalPlacement.Sign(p.x, p.y, w, h, layer._map.layout?.cols ?? 0);
                if (tex != null)
                {
                    RawImage img = new GameObject("Sign", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                    img.rectTransform.SetParent(node, false);
                    img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0, 1);
                    img.texture = tex;
                    img.raycastTarget = false;
                    img.uvRect = pointsLeft ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1);
                    img.rectTransform.sizeDelta = new Vector2(w, h) * layer._unit;
                    img.rectTransform.anchoredPosition = new Vector2(left, -top) * layer._unit;
                }
                Text name = layer.Label("Name", node, p.name, MapEntityViewSpec.NpcFontSize, UiColor.Of(Palette.White));
                layer.PutText(name, left + w / 2, top + PortalPlacement.SignTextTop(h));
            }

            public void Animate(long tick) { }
        }

        public sealed class MobView
        {
            readonly MapEntityLayer _layer;
            readonly MapEntityArt.Mob _kind;
            readonly MobWalker _walker;
            readonly FxView _sprite;
            readonly FxAction _walk, _hit;
            bool _fighting;
            long _fightFrom = long.MinValue;
            readonly RectTransform _label;
            readonly Image _box;
            readonly RawImage _icon;
            readonly Text _name;
            readonly int _iconIndex;

            public MobView(MapEntityLayer layer, RectTransform parent, MapEntityArt.Mob kind, int col, int row, int speed, int dir, int index)
            {
                _layer = layer;
                _kind = kind;
                RectTransform node = UiKit.Node("Mob " + index + " " + kind.name, parent);
                Node = node;
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                int baseSheet = kind.mapSprite > 0 ? kind.mapSprite : kind.sprite;
                int sheet = baseSheet + MapEntityViewSpec.Mob.WalkSheetOffset;
                FxSheet fx = layer._art != null ? layer._art.Fx(sheet) : null;
                if (fx == null && layer._art != null) fx = layer._art.Fx(sheet = MobLabel.BlobSheet(kind.element));
                _walk = fx?.Action(0);
                _hit = fx?.Action(MobSpec.Fight.Action) ?? _walk;
                int w = (_walk?.Width ?? MapEntityViewSpec.Mob.BoxDefault) / 2, h = (_walk?.Height ?? MapEntityViewSpec.Mob.BoxDefault) / 2;
                _walker = MobWalker.AtTile(col, row, w, h, speed, dir, index);
                _walker.SpeedScale = MapEntityViewSpec.Ticks.MobSpeedScale;
                if (fx != null) _sprite = new FxView("Sprite", node, fx, layer._art.Picture(sheet), layer._unit);

                _label = UiKit.Node("Label", node);
                _label.anchorMin = _label.anchorMax = _label.pivot = new Vector2(0, 1);
                Sprite plate = layer._art != null ? layer._art.NinePatch(layer._art.labelPlate, MobSpec.Label.BoxInset) : null;
                _box = plate != null ? UiKit.Image("Box", _label, Color.white) : UiKit.Image("Box", _label, new Color(0, 0, 0, MobSpec.Label.BoxAlpha), UiKit.Rounded);
                if (plate != null)
                {
                    _box.sprite = plate;
                    _box.type = Image.Type.Sliced;
                    _box.pixelsPerUnitMultiplier = 1f / layer._unit;
                }
                _box.raycastTarget = false;
                _box.rectTransform.anchorMin = _box.rectTransform.anchorMax = _box.rectTransform.pivot = new Vector2(0, 1);
                _iconIndex = MobLabel.ElementIcon(kind.element);
                Texture2D icons = layer._art != null ? layer._art.elements : null;
                _icon = new GameObject("Element", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                _icon.rectTransform.SetParent(_label, false);
                _icon.rectTransform.anchorMin = _icon.rectTransform.anchorMax = _icon.rectTransform.pivot = new Vector2(0, 1);
                _icon.raycastTarget = false;
                _icon.texture = icons;
                _icon.enabled = icons != null && _iconIndex >= 0;
                if (_icon.enabled) _icon.uvRect = new Rect(_iconIndex / MapEntityViewSpec.Mob.ElementColumns, 0, MapEntityViewSpec.Mob.ElementWidth, 1);
                _icon.rectTransform.sizeDelta = Vector2.one * (MobSpec.Label.IconSize * layer._unit);
                _name = layer.Label("Name", _label, kind.name, MapEntityViewSpec.MobFontSize, UiColor.Of(Palette.White));
                _name.alignment = TextAnchor.UpperLeft;
                _name.rectTransform.pivot = new Vector2(0, 1);
                Recolor();
            }

            public MobWalker Walker => _walker;
            public MapEntityArt.Mob Kind => _kind;
            public RectTransform Node { get; }

            /// <summary>Mã spawn của server (gói Mobs) để thách đấu ở bước 4; 0 ở chế độ Offline.</summary>
            public uint Spawn { get; set; }

            public bool Fighting
            {
                get => _fighting;
                set
                {
                    _fighting = value;
                    _fightFrom = long.MinValue;
                }
            }

            public void Recolor() => _name.color = UiKit.FromArgb(MobNameColor.Of(_kind.kind, _kind.level, _layer._playerLevel));

            public void Step()
            {
                if (_walker.Speed > 0) _walker.Step(_layer._lanes);
            }

            public void Animate(long tick)
            {
                if (_sprite != null)
                {
                    _sprite.Place(_walker.A, _walker.B + MobSpec.Label.SpriteDrop);
                    if (_fighting && _fightFrom == long.MinValue) _fightFrom = tick;
                    if (_fighting) _sprite.Show(_hit, _hit.StepAt(tick - _fightFrom), _walker.FacingRight);
                    else _sprite.Show(_walk, _walk.StepAt(tick + _walker.Index * MapEntityViewSpec.Ticks.MobPhase), _walker.FacingRight);
                }
                float nameWidth = _name.preferredWidth / _layer._unit;
                (float left, float top, float width) = MobLabel.Box(_walker, nameWidth, _kind.element);
                _label.anchoredPosition = new Vector2(left, -top) * _layer._unit;
                _box.rectTransform.anchoredPosition = Vector2.zero;
                _box.rectTransform.sizeDelta = new Vector2(width, MobSpec.Label.Height) * _layer._unit;
                float textLeft = 0;
                if (_icon.enabled)
                {
                    _icon.rectTransform.anchoredPosition = new Vector2(0, -(MobSpec.Label.Height - MobSpec.Label.IconSize) / 2f) * _layer._unit;
                    textLeft = MobSpec.Label.IconSize + MobSpec.Label.IconGap;
                }
                _name.rectTransform.anchoredPosition = new Vector2(textLeft, CharacterLabelSpec.TextRaise) * _layer._unit;
            }
        }
    }
}
