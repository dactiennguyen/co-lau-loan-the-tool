using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Pet;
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
        readonly List<VortexView> _vortices = new List<VortexView>();
        readonly List<GateSpot> _spots = new List<GateSpot>();
        readonly List<MobView> _mobs = new List<MobView>();
        readonly MobLanes _lanes;
        long _tick = -1;
        long _ticks;
        bool _driven;
        int _playerLevel = 1;
        NpcDialog _dialog;
        RectTransform _mobRoot;

        /// <summary>
        /// Chế độ Online: bấm NPC thì gọi hàm này (gửi TalkNpc) thay cho mở lời có sẵn; trả true khi đã gửi. Lời của server
        /// về qua <see cref="ShowSay"/>.
        /// </summary>
        public Func<NpcView, bool> TalkOverride;

        /// <summary>
        /// Chế độ Online: bấm nút của hộp thoại server gửi thì gọi hàm này (mã NPC, mã dòng: gửi NpcChoose); trả true khi
        /// đã gửi, hộp thoại hiện "Vui lòng chờ..." tới khi server trả lời.
        /// </summary>
        public Func<uint, byte, bool> ChooseOverride;

        /// <summary>
        /// Bấm một nút hộp thoại NPC (cả Offline), trước <see cref="ChooseOverride"/>: (mã NPC, chữ của nút) → null thì xử lý như
        /// cũ; có giá trị là đã xử lý (true: hộp thoại hiện hộp chờ). Cửa hàng NPC dùng để gửi OpenShop thay cho NpcChoose.
        /// </summary>
        public Func<uint, string, bool?> PickOverride;

        /// <summary>
        /// Chế độ Online: mũi tên quay lại của menu server gửi (mã NPC: gửi NpcChoose với <see cref="WorldMessages.NpcBack"/>); trả true khi đã
        /// gửi. null (Offline): hộp thoại tự hiện lại menu cha.
        /// </summary>
        public Func<uint, bool> BackOverride;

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

            DropRoot = UiKit.Node("Drops", world);
            DropRoot.anchorMin = DropRoot.anchorMax = DropRoot.pivot = new Vector2(0, 1);
            DropRoot.anchoredPosition = drop;
            DropRoot.sizeDelta = Vector2.zero;

            RectTransform mobRoot = UiKit.Node("Mobs", world);
            mobRoot.anchorMin = mobRoot.anchorMax = mobRoot.pivot = new Vector2(0, 1);
            mobRoot.anchoredPosition = drop;
            mobRoot.sizeDelta = Vector2.zero;
            MapEntityArt.MapMobs listed = _art != null ? _art.FindMap(map.id) : null;
            foreach (MapPlace p in map.places)
            {
                if (p.type == MapPlace.Npc) _npcs.Add(new NpcView(this, p));
                else if (p.type == MapPlace.Vortex || listed != null && System.Array.IndexOf(listed.vortices, (int)p.id) >= 0)
                {
                    var v = new VortexView(this, p);
                    _vortices.Add(v);
                    _spots.Add(v);
                }
                else
                {
                    var g = new GateView(this, p);
                    _gates.Add(g);
                    _spots.Add(g);
                }
            }
            _mobRoot = mobRoot;
            if (serverMobs != null) SetServerMobs(serverMobs);
            else SpawnMobs(mobRoot);
            Animate(0, 0);
        }

        /// <summary>
        /// Cảnh hiện lại sau trận (<see cref="MapView.Resume"/>), về như lớp vừa dựng mà giữ hình: hộp thoại NPC đang mở thì bỏ, không NPC
        /// nào được chọn, các hàm bắt nút của màn (<see cref="TalkOverride"/>, <see cref="ChooseOverride"/>, <see cref="PickOverride"/>)
        /// gỡ hết để màn gắn lại từ đầu, không chồng thêm một lớp mỗi trận.
        /// </summary>
        public void Resume()
        {
            NpcDialog.Clear(_overlayParent);
            _dialog = null;
            TalkOverride = null;
            ChooseOverride = null;
            PickOverride = null;
            BackOverride = null;
            foreach (NpcView n in _npcs) n.Selected = false;
        }

        public static RectTransform OverlayRoot(Transform from)
        {
            for (Transform t = from; t != null; t = t.parent)
                if (t.name == "Viewport" && t.parent is RectTransform screen) return screen;
            Canvas c = from != null ? from.GetComponentInParent<Canvas>() : null;
            return c != null ? c.rootCanvas.transform as RectTransform : from as RectTransform;
        }

        public RectTransform Root => _root;
        public MapEntityArt Art => _art;
        public readonly RectTransform DropRoot;
        public IReadOnlyList<NpcView> Npcs => _npcs;
        public IReadOnlyList<VortexView> Vortices => _vortices;
        public long Ticks => _ticks;
        public bool Driven => _driven;
        public long QuestTarget = -1;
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

        public void Tick()
        {
            _driven = true;
            Advance();
        }

        void Advance()
        {
            _ticks++;
            foreach (MobView m in _mobs) m.Tick();
            foreach (NpcView n in _npcs) n.Tick();
        }

        public void Update(long t, float alpha = 0)
        {
            if (t != _tick)
            {
                long steps = _tick < 0 || _driven ? 0 : System.Math.Min(t - _tick, MapEntityViewSpec.Ticks.MaxPerUpdate);
                _tick = t;
                for (long i = 0; i < steps; i++) Advance();
            }
            Animate(t, alpha);
        }

        void Animate(long t, float alpha)
        {
            foreach (NpcView n in _npcs) n.Animate(t);
            foreach (GateView g in _gates) g.Animate(t);
            foreach (VortexView v in _vortices) v.Animate(t);
            foreach (MobView m in _mobs) m.Animate(alpha);
        }

        // docs/app/checklist/08-end-drops-npc-pet.md#rea-tĩnh-0312
        public void TapBody(NpcView npc)
        {
            if (!npc.Selected) Select(npc);
            else if (ActSelected == null || !ActSelected(npc)) Talk(npc);
        }

        /// <summary>Chạm thân NPC đã chọn: đường hành động <c>sqir.G()</c> của bản đồ (xét tầm, ngoài tầm thì tự đi tới).</summary>
        public Func<NpcView, bool> ActSelected;

        public event Action<NpcView> NpcSelected;

        void Select(NpcView npc)
        {
            foreach (NpcView n in _npcs)
                if (n != npc) n.Selected = false;
            npc.Selected = true;
            NpcSelected?.Invoke(npc);
        }

        public void Talk(NpcView npc)
        {
            Select(npc);
            _dialog?.Fresh();
            if (TalkOverride != null && TalkOverride(npc)) return;
            if (_overlayParent == null || npc.Look == null) return;
            _dialog ??= new NpcDialog(_overlayParent, _art);
            if (PickOverride == null)
            {
                _dialog.Show(npc.Look);
                return;
            }
            string[] labels = npc.Look.options ?? new string[0];
            var rows = new NpcRow[labels.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = new NpcRow((byte)i, labels[i]);
            uint id = (uint)npc.Place.id;
            _dialog.Show(npc.Look, rows, row => row < labels.Length && (PickOverride?.Invoke(id, labels[row]) ?? false));
        }

        /// <summary>
        /// Lời NPC từ server (gói NpcSay): mở hộp thoại với ảnh của NPC đó (nếu có), chữ và các nút của server (menu con
        /// thì vẽ lại nút trong cùng hộp thoại). <paramref name="rows"/> null: các nút có sẵn của NPC. <paramref name="local"/>: menu
        /// do app dựng, server không biết nên quay lại cũng do app.
        /// </summary>
        public void ShowSay(uint npcId, string name, string text, IReadOnlyList<NpcRow> rows = null, bool local = false)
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
            _dialog ??= new NpcDialog(_overlayParent, _art);
            Func<uint, byte, bool> choose = ChooseOverride;
            if (rows == null) _dialog.Show(said);
            else
            {
                Func<uint, string, bool?> pick = PickOverride;
                Func<uint, bool> back = local ? null : BackOverride;
                _dialog.Show(said, rows, choose == null && pick == null ? null : row =>
                {
                    bool? handled = pick?.Invoke(npcId, LabelOf(rows, row));
                    return handled ?? (choose != null && choose(npcId, row));
                }, back == null ? (Func<bool>)null : () => back(npcId));
            }
        }

        static string LabelOf(IReadOnlyList<NpcRow> rows, byte id)
        {
            foreach (NpcRow r in rows)
                if (r.Id == id) return r.Label;
            return "";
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
                int col = Mathf.FloorToInt(m.X * MapSpec.ClientPerServer / MapSpec.ClientTile);
                int row = Mathf.FloorToInt(m.Y * MapSpec.ClientPerServer / MapSpec.ClientTile) - 1;
                // Boss ra lại ở ô khác: game gốc gỡ con cũ (s2c/1177 field 1) rồi dựng con mới ở ô mới, bốc lại tốc độ và
                // hướng (sqir.a(String) 0xfa1a10, sqir.a(sqkh, cột, hàng) 0xf9e388; docs/app/mob-paths.md#boss).
                if (view != null && m.State != MobState.Dead && m.Spawn != localFight && (view.Col != col || view.Row != row))
                {
                    DestroyNode(view.Node.gameObject);
                    _mobs.Remove(view);
                    view = null;
                }
                if (view == null && _lanes != null)
                {
                    var rng = new System.Random(unchecked((int)m.Spawn * 7919 + col * 131 + row));
                    view = new MobView(this, _mobRoot, ServerKind(m), col, row, MobWalker.RollSpeed(rng), MobWalker.RollDir(rng), _mobs.Count) { Spawn = m.Spawn };
                    _mobs.Add(view);
                }
                if (view == null) continue;
                view.Node.gameObject.SetActive(m.State != MobState.Dead);
                bool fighting = m.State == MobState.Fighting;
                if (m.Spawn != localFight && view.Fighting != fighting) view.Fighting = fighting;
            }
            for (int i = _mobs.Count - 1; i >= 0; i--)
            {
                if (_mobs[i].Spawn == 0 || keep.Contains(_mobs[i].Spawn)) continue;
                DestroyNode(_mobs[i].Node.gameObject);
                _mobs.RemoveAt(i);
            }
            StepAside();
            SplitFromBosses();
        }

        NpcView _eventNpc;

        /// <summary>NPC do sự kiện đặt ra trên bản đồ này (không nằm trong gói Map); <paramref name="place"/> null thì bỏ. Gọi lại với cùng
        /// chỗ thì không làm gì.</summary>
        /// <param name="mobGap">quái cùng nền đất không vào gần NPC hơn số ô này mỗi bên; 0 là quái đi như thường.</param>
        /// <returns>NPC vừa bỏ khỏi bản đồ, null khi không bỏ ai.</returns>
        public NpcView SetEventNpc(MapPlace place, int mobGap = 0)
        {
            KeepMobsAway(place, mobGap);
            MapPlace now = _eventNpc?.Place;
            if (now == null ? place == null : place != null && now.id == place.id && now.x == place.x && now.y == place.y && now.name == place.name) return null;
            NpcView gone = _eventNpc;
            if (gone != null)
            {
                _npcs.Remove(gone);
                DestroyNode(gone.Node.gameObject);
            }
            _eventNpc = place != null ? new NpcView(this, place) : null;
            if (_eventNpc != null) _npcs.Add(_eventNpc);
            return gone;
        }

        void KeepMobsAway(MapPlace place, int gap)
        {
            if (_lanes == null) return;
            if (place == null || gap <= 0) _lanes.Reopen();
            else
            {
                float x = place.x * MapSpec.ClientPerServer / MapSpec.ClientTile;
                int row = Mathf.FloorToInt(place.y * MapSpec.ClientPerServer / MapSpec.ClientTile) - 1;
                _lanes.Shut(row, Mathf.FloorToInt(x - gap), Mathf.CeilToInt(x + gap) - 1);
            }
            StepAside();
        }

        /// <summary>Quái đang đứng trong khoảng trống quanh NPC sự kiện thì dời ra mép gần nhất.</summary>
        void StepAside()
        {
            foreach (MobView m in _mobs) m.Walker.StepAside(_lanes);
        }

        static void DestroyNode(GameObject node)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(node);
            else UnityEngine.Object.DestroyImmediate(node);
        }

        /// <summary>Hình, IQ của quái server theo tên trên bản đồ này (trận server tự mở: tỷ thí với NPC).</summary>
        internal MapEntityArt.Mob KindOf(MobInfo m) => ServerKind(m);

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
                element = ElementOnline(m.Element, art?.element),
                // Tấm của server trước (quái tỷ thí, boss lang thang không có trong MapEntities.json); hình đi trên bản đồ
                // là tấm đó + 8 như mọi loại đã đo.
                sprite = m.Sprite > 0 ? m.Sprite : art?.sprite ?? 0,
                mapSprite = m.Sprite > 0 ? m.Sprite : art?.mapSprite ?? -1,
                kind = KindOnline(m.Boss, art?.kind ?? 0),
                iq = art?.iq ?? 0,
                id = (int)m.MobId,
                fromServer = true,
            };
        }

        /// <summary>Hệ khi Online theo server; server không cho biết (0) mới lấy <c>MapEntities.json</c>, ở đó boss không có hệ (−1).</summary>
        internal static int ElementOnline(int server, int? art) => server > 0 ? server : art ?? server;

        /// <summary>Màu tên khi Online: server nói là boss thì tên đỏ, nói không phải boss thì bỏ màu đỏ của dữ liệu sẵn có (giữ
        /// tên vàng); server cũ không gửi MobBosses (<paramref name="boss"/> null) thì theo <c>MapEntities.json</c> như trước.</summary>
        internal static int KindOnline(bool? boss, int artKind) =>
            boss == true ? MobSpec.NameColor.RedKind : boss == false && artKind == MobSpec.NameColor.RedKind ? 0 : artKind;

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
            // Boss đi qua lại trên làn như quái thường: cùng hàm dựng, cùng danh sách đi mỗi tick (sqir.a(sqkh, cột, hàng)
            // 0xf9e388 → 0xf0fbf4, sqjl.g; docs/app/mob-paths.md#boss).
            foreach (MapEntityArt.Mob b in list.bosses)
                _mobs.Add(new MobView(this, parent, b, b.col, b.row, MobWalker.RollSpeed(rng), MobWalker.RollDir(rng), _mobs.Count));
            SplitFromBosses();
        }

        /// <summary>Quái cùng đường với boss đang hiện không đi trùng tốc độ với nó (<see cref="MobWalker.SplitFromBosses"/>).</summary>
        internal void SplitFromBosses()
        {
            var bosses = new List<MobWalker>();
            var mobs = new List<MobWalker>();
            foreach (MobView m in _mobs)
                if (m.Kind.kind != MobSpec.NameColor.RedKind) mobs.Add(m.Walker);
                else if (m.Node.gameObject.activeSelf) bosses.Add(m.Walker);
            MobWalker.SplitFromBosses(_lanes, bosses, mobs);
        }

        Text Label(string name, Transform parent, string text, int size, Color color)
        {
            Text t = UiKit.Label(name, parent, text, TextStyle.Body(Mathf.RoundToInt(size * _unit), color, TextAnchor.UpperCenter));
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
            readonly RawImage _bubble, _quest;
            int _blinkCount;
            bool _blinkOn;
            public readonly MapPlace Place;
            public readonly MapEntityArt.Npc Look;
            public readonly int Left, Top, CenterX;
            /// <summary>C × D của <c>sqkv</c>: hộp khung ÷ 2 (mũi tên nhiệm vụ đọc <c>m()</c>, <c>n()</c>).</summary>
            public readonly int Width, Height;
            public readonly RectTransform Node;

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
                Width = boxW / MapEntitySpec.Npc.SheetDivisor;
                Height = boxH / MapEntitySpec.Npc.SheetDivisor;

                RectTransform node = Node = UiKit.Node("Npc " + p.id, layer._root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                if (fx != null)
                {
                    _sprite = new FxView("Sprite", node, fx, layer._art.Picture(Look.sheet), layer._unit);
                    _sprite.Place(Left, Top);
                }
                _name = layer.Label("Name", node, p.name, MapEntityViewSpec.NpcFontSize, UiColor.Of(Palette.Name.Gold));
                layer.PutText(_name, CenterX, NpcPlacement.NameTop(Top));
                _quest = layer.Icon("Quest " + p.id, layer._art != null ? layer._art.quest : null);
                _quest.rectTransform.SetParent(node, false);
                _quest.rectTransform.sizeDelta = new Vector2(MapEntitySpec.Npc.QuestWidth, MapEntitySpec.Npc.QuestHeight) * layer._unit;
                _quest.rectTransform.anchoredPosition = new Vector2(CenterX, -(Top - MapEntitySpec.Npc.QuestGap)) * layer._unit;
                _quest.enabled = false;
                _bubble = layer.Icon("Select " + p.id, layer._art != null ? layer._art.bubble : null);
                _bubble.rectTransform.SetParent(node, false);
                _bubble.enabled = false;
                PlaceBubble();
            }

            bool _selected;

            public bool Selected
            {
                get => _selected;
                set
                {
                    _selected = value;
                    _bubble.enabled = value && _bubble.texture != null;
                }
            }

            public bool QuestTarget => _layer.QuestTarget >= 0 && _layer.QuestTarget == Place.id;

            public bool QuestShown => _blinkOn && QuestTarget;

            public int BubbleBottom => NpcPlacement.BubbleBottom(Top, QuestShown, MapEntitySpec.Npc.QuestHeight);

            public void Tick()
            {
                if (++_blinkCount < MapEntitySpec.Npc.QuestBlinkTicks) return;
                _blinkCount = 0;
                _blinkOn = !_blinkOn;
            }

            void PlaceBubble()
            {
                _bubble.rectTransform.anchoredPosition = new Vector2(CenterX, -BubbleBottom) * _layer._unit;
            }

            public bool SelectHitAt(int x, int y) => Selected && NpcPlacement.SelectHits(CenterX, BubbleBottom, x, y);

            public void Animate(long tick)
            {
                if (_sprite != null) _sprite.Show(_idle, _idle.StepAt(tick), false);
                _quest.enabled = QuestShown && _quest.texture != null;
                PlaceBubble();
            }
        }

        public IReadOnlyList<GateView> Gates => _gates;

        /// <summary>Mọi chỗ qua cổng (biển và vòng xoáy) theo thứ tự trong gói, như danh sách bản ghi <c>sqir</c> duyệt mỗi tick.</summary>
        public IReadOnlyList<GateSpot> GateSpots => _spots;

        /// <summary>
        /// Một chỗ qua cổng (docs/app/events/06-map-mobs.md#qua-cổng): hộp bản ghi <c>(jn.d, jn.e, jn.f, jn.g)</c> cắt hitbox thì là
        /// <c>sqir.N</c>, kể cả biển <c>sqfu</c> lẫn vòng xoáy <c>sqii</c>. <see cref="Dir"/>, <see cref="Left"/>, <see cref="Width"/>
        /// là hướng và hộp hình mà phím hướng so (chỉ biển vào bằng phím).
        /// </summary>
        public abstract class GateSpot
        {
            public readonly MapPlace Place;
            public readonly (int left, int top, int width, int height) Record;

            protected GateSpot(MapPlace p)
            {
                Place = p;
                Record = PortalPlacement.Record(p);
            }

            // Loại cổng theo hình đang vẽ (sqii.a()): vòng xoáy dựng từ danh sách MapEntities.json vẫn là loại 1 dù gói ghi 0.
            public virtual int Type => MapPlace.Portal;
            public abstract int Dir { get; }
            public abstract int Left { get; }
            public abstract int Width { get; }
        }

        public sealed class GateView : GateSpot
        {
            public override int Left { get; }
            public override int Width { get; }
            public override int Dir { get; }
            public readonly int Top, Height;

            public GateView(MapEntityLayer layer, MapPlace p) : base(p)
            {
                Dir = PortalPlacement.Dir(p, layer._map.layout?.cols ?? 0);
                RectTransform node = UiKit.Node("Portal " + p.id, layer._root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                Texture2D tex = layer._art != null ? layer._art.signpost : null;
                int w = tex != null ? tex.width / 2 : MapEntityViewSpec.Gate.SignWidth, h = tex != null ? tex.height / 2 : MapEntityViewSpec.Gate.SignHeight;
                (int left, int top, bool pointsLeft) = PortalPlacement.Sign(p.x, p.y, w, h, layer._map.layout?.cols ?? 0);
                Left = left;
                Width = w;
                Top = top;
                Height = h;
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

        public sealed class VortexView : GateSpot
        {
            readonly FxView _sprite;
            readonly FxAction _spin;
            public override int Left { get; }
            public override int Width { get; }
            public readonly int Top;

            /// <summary><c>sqii.d</c> = 1 như mọi vòng xoáy; không dùng vì loại 1 không vào bằng phím.</summary>
            public override int Type => MapPlace.Vortex;
            public override int Dir => MapEntitySpec.Portal.FacesRight;

            public VortexView(MapEntityLayer layer, MapPlace p) : base(p)
            {
                FxSheet fx = layer._art != null ? layer._art.Fx(MapEntitySpec.Portal.Sheet) : null;
                _spin = fx?.Action(0);
                int boxW = _spin?.Width ?? MapEntityViewSpec.Vortex.BoxWidth, boxH = _spin?.Height ?? MapEntityViewSpec.Vortex.BoxHeight;
                (int left, int top) = PortalPlacement.Box(p.x, p.y, boxW, boxH);
                Left = left;
                Top = top;
                Width = boxW / MapEntitySpec.Npc.SheetDivisor;
                RectTransform node = UiKit.Node("Vortex " + p.id, layer._root);
                node.anchorMin = node.anchorMax = node.pivot = new Vector2(0, 1);
                node.sizeDelta = Vector2.zero;
                if (fx != null)
                {
                    _sprite = new FxView("Sprite", node, fx, layer._art.Picture(MapEntitySpec.Portal.Sheet), layer._unit);
                    _sprite.Place(Left, Top);
                }
                Text name = layer.Label("Name", node, p.name, MapEntityViewSpec.NpcFontSize, UiColor.Of(Palette.Name.Gold));
                layer.PutText(name, PortalPlacement.NameX(Left, boxW), Top - MapEntitySpec.Portal.NameGap);
            }

            public void Animate(long tick)
            {
                if (_sprite != null) _sprite.Show(_spin, _spin.StepAt(tick), false);
            }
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
            /// <summary>Ô sinh (cột, hàng) con này được dựng ở đó.</summary>
            public readonly int Col, Row;

            public MobView(MapEntityLayer layer, RectTransform parent, MapEntityArt.Mob kind, int col, int row, int speed, int dir, int index)
            {
                _layer = layer;
                Col = col;
                Row = row;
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

            // Đại Thú Vương của Tranh Bá: tên vàng như boss Hoàng Kim; vẫn là boss (không đi, không đổi luật), chỉ đổi màu chữ.
            public void Recolor() => _name.color = UiKit.FromArgb(_kind.fromServer && Games.Core.ClanWar.ClanWarRules.IsWarBoss(_kind.id)
                ? MobSpec.NameColor.Gold : MobNameColor.Of(_kind.kind, _kind.level, _layer._playerLevel));

            public int DrawnA { get; private set; }
            public int DrawnB { get; private set; }

            public void Tick()
            {
                _walker.Record();
                if (_fighting) return;
                _walker.Tick(_layer._lanes);
            }

            public void Animate(float alpha)
            {
                DrawnA = _walker.X + PetSmoothing.Offset(_walker.PrevX, _walker.X, alpha, PetSpec.Smooth.Limit);
                DrawnB = _walker.Y + PetSmoothing.Offset(_walker.PrevY, _walker.Y, alpha, PetSpec.Smooth.Limit);
                long tick = _layer._ticks;
                if (_sprite != null)
                {
                    _sprite.Place(DrawnA, DrawnB + MobSpec.Label.SpriteDrop);
                    if (_fighting && _fightFrom == long.MinValue) _fightFrom = tick;
                    if (_fighting) _sprite.Show(_hit, _hit.StepAt(tick - _fightFrom), _walker.FacingRight);
                    else _sprite.Show(_walk, _walk.StepAt(_walker.Frame), _walker.FacingRight);
                }
                float nameWidth = _name.preferredWidth / _layer._unit;
                (float left, float top, float width) = MobLabel.Box(_walker, nameWidth, _kind.element);
                left += DrawnA - _walker.X;
                top += DrawnB - _walker.Y;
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
