using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Common;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public sealed class CharacterRig
    {
        Vector2 _footLeft = CharacterRigSpec.BodyFoot, _footRight = CharacterRigSpec.BodyFoot;
        float _shiftLeft, _shiftRight;

        sealed class Part
        {
            public int Id, Kind;
            public Sprite[][] Sprites;
            public Vector2[][] Positions;
            public int[][] Frames;
            public Texture2D Mask;
        }

        static readonly Dictionary<int, Part> Cache = new Dictionary<int, Part>();

        readonly CharacterSheets _art;
        readonly float _zoom;
        readonly RectTransform _root, _canvas, _parent;
        readonly Image[] _images = new Image[CharacterRigSpec.LayerCount];
        readonly Material[] _materials = new Material[CharacterRigSpec.LayerCount];
        readonly Part[] _parts = new Part[CharacterRigSpec.LayerCount];
        readonly Vector2[] _layerAt = new Vector2[CharacterRigSpec.LayerCount];
        BoltContour _outline;
        bool _outlineWinged;
        readonly Dictionary<long, Texture2D> _ramps = new Dictionary<long, Texture2D>();
        CharacterChoice _hairColor = new CharacterChoice(), _skin = new CharacterChoice();
        int _motion;
        IReadOnlyList<int> _table = MotionSpec.Stand;
        bool _loop = true;
        // Động tác người gọi xin; _motion/_table là hình thân thật vẽ (đổi theo cánh, docs/app/character-sprites.md#hình-khi-có-cánh).
        int _asked = MotionSpec.StandMotion;
        IReadOnlyList<int> _askedSteps = MotionSpec.Stand;
        bool _askedLoop = true, _winged;
        double _startedAt;
        long _startTick;
        int _step = -1;
        int _drawn = CharacterRigSpec.LayerCount;
        WeaponFxView _fx;
        WeaponBlazeView _blaze;
        int _fxCode, _fxFrame = -1;
        CharacterLabel _label;
        readonly RigDecor _decor;

        public CharacterRig(RectTransform parent, CharacterSheets art, float zoom)
        {
            _art = art;
            _zoom = zoom;
            _parent = parent;
            _root = UiKit.Node("Character", parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = Vector2.zero;
            _canvas = UiKit.Node("Canvas", _root);
            _canvas.anchorMin = _canvas.anchorMax = new Vector2(0.5f, 0.5f);
            _canvas.pivot = new Vector2(0, 1);
            _canvas.sizeDelta = new Vector2(SpriteSpec.CanvasWidth * zoom, SpriteSpec.CanvasHeight * zoom);
            PlaceCanvas();
            string[] names = CharacterRigSpec.LayerNames;
            for (int i = 0; i < _images.Length; i++)
            {
                _images[i] = UiKit.Image(names[i], _canvas, Color.white);
                _images[i].raycastTarget = false;
                _images[i].enabled = false;
            }
            _decor = new RigDecor(_canvas, zoom);
            Ticker ticker = _root.gameObject.AddComponent<Ticker>();
            ticker.tick = Animate;
            ticker.dispose = Release;
        }

        public RectTransform Root => _root;

        /// <summary>
        /// Có cánh thì đứng bằng khung nhảy (<see cref="WingPose"/>, như game gốc). Tắt ở hồ sơ (Bản thân, Xem thông tin): chủ game
        /// chọn đứng thường cầm vũ khí ngang tay dù có cánh, vì vũ khí dài thòng dọc xuống dưới chân. Khác game gốc.
        /// </summary>
        public bool WingPoseEnabled { get; set; } = true;

        public System.Func<long> TickSource;

        public int DrawnLayers
        {
            get => _drawn;
            set
            {
                _drawn = value;
                Place(Mathf.Max(_step, 0));
            }
        }

        public float StageUnit => _zoom * CharacterRigSpec.SheetScale;

        public bool FacingRight
        {
            get => _root.localScale.x < 0;
            set
            {
                _root.localScale = new Vector3(value ? -1 : 1, 1, 1);
                _decor?.Facing(value);
                PlaceCanvas();
            }
        }

        public void SetAnchor(Vector2 facingLeft, Vector2 facingRight)
        {
            if (facingLeft == _footLeft && facingRight == _footRight) return;
            _footLeft = facingLeft;
            _footRight = facingRight;
            PlaceCanvas();
        }

        /// <summary>Dời hình (điểm ảnh của tấm, trên màn hình, dương là sang phải) khi quay trái và quay phải. Tên, bóng chat không dời theo.</summary>
        public void SetDrawShift(float facingLeft, float facingRight)
        {
            if (facingLeft == _shiftLeft && facingRight == _shiftRight) return;
            _shiftLeft = facingLeft;
            _shiftRight = facingRight;
            PlaceCanvas();
        }

        void PlaceCanvas()
        {
            Vector2 foot = FacingRight ? _footRight : _footLeft;
            float shift = FacingRight ? -_shiftRight : _shiftLeft;
            _canvas.anchoredPosition = new Vector2((shift - foot.x) * _zoom, foot.y * _zoom);
            PlaceLabel();
        }

        public float FrameCenterX => FacingRight
            ? (_footRight.x - SpriteSpec.CanvasWidth / 2f) / 2f
            : (SpriteSpec.CanvasWidth / 2f - _footLeft.x) / 2f;

        public float FrameTopAbove => (FacingRight ? _footRight.y : _footLeft.y) / 2f;

        /// <summary>Góc trên-trái khung 168 × 162 (đã lật theo hướng quay) so với gốc rig, đơn vị stage, y xuống.</summary>
        public Vector2 FrameTopLeft
        {
            get
            {
                Vector2 foot = FacingRight ? _footRight : _footLeft;
                float left = FacingRight ? foot.x - SpriteSpec.CanvasWidth : -foot.x;
                return new Vector2(left, -foot.y) / CharacterRigSpec.SheetScale;
            }
        }

        /// <summary>
        /// Bóng dưới chân (ảnh 99099) nằm sau nhân vật, như cửa sổ Bản thân và Xem thông tin của game gốc: com.g.e.sqci.run (0x29dc514)
        /// và sqfe.run (0x2b358bc) vẽ sqcg trước sqci.a_. Gọi sau khi đặt FacingRight.
        /// </summary>
        public void AddFootShadow()
        {
            IUiArt art = UiArt.Battle;
            string key = BattleFighterSpec.Shadow.Key;
            if (art == null || art.Get(key) == null) return;
            Vector2 file = art.Size(key), frame = FrameTopLeft;
            int divisor = (int)CharacterRigSpec.SheetScale;
            (int x, int y, int w, int h) = BattleGeometry.FrameShadow((int)file.x, (int)file.y, SpriteSpec.CanvasWidth / divisor,
                SpriteSpec.CanvasHeight / divisor, FacingRight);
            Image shadow = UiKit.Img(_parent, "Shadow", art, key, frame.x + x, frame.y + y, w, h);
            shadow.transform.SetSiblingIndex(_root.GetSiblingIndex());
        }

        public void Show(Appearance a, CharacterOptionSet options) => Show(new CharacterRecord { appearance = a }, options);

        public void Show(CharacterRecord c, CharacterOptionSet options) => Show(Look(c, options),
            options.Get(CharacterOptionSet.HairColor, c.appearance.hairTint), options.Get(CharacterOptionSet.Skin, c.appearance.skin));

        public static CharacterLook Look(CharacterRecord c, CharacterOptionSet options)
        {
            Appearance a = c.appearance;
            int gender = CharacterOptionSet.GenderOf(a);
            return new CharacterLook
            {
                Gender = gender,
                Hair = options.Get(CharacterOptionSet.Hair, a.hair, gender).sheet,
                Face = options.Get(CharacterOptionSet.Face, a.face, gender).sheet,
                Hat = c.hat,
                Clothing = c.clothing,
                Weapon = c.weapon,
                HideHat = c.hideHat,
                WeaponLevel = c.weaponLevel,
                WeaponElement = c.weaponElement,
                Wing = c.wing,
                Winged = c.wing != WingSpec.None,
                Aura = c.aura,
                Costume = c.costume,
            };
        }

        public void Show(CharacterLook look, CharacterChoice hairColor, CharacterChoice skin, bool fxEnabled = true)
        {
            _hairColor = hairColor ?? new CharacterChoice();
            _skin = skin ?? new CharacterChoice();
            // Tấm cải trang chưa có trong bản này (máy chưa tải hình mới): vẽ người như không mặc, không để trơ vũ khí.
            if (look.Costumed && Get(look.Costume) == null) look.Costume = CostumeSpec.None;
            int[] ids = look.Layers();
            for (int i = 0; i < _parts.Length; i++)
            {
                _parts[i] = Get(ids[i]) ?? Get(look.DefaultFor(i));
                Paint(i);
            }
            SetWeaponFx(look.FxCode(fxEnabled));
            _decor.Set(look);
            bool winged = look.Winged && WingPoseEnabled;
            if (winged != _winged)
            {
                _winged = winged;
                Start(WingPose.Motion(_asked, _winged), WingPose.Steps(_asked, _askedSteps, _winged), _askedLoop, _asked);
            }
            Place(Mathf.Max(_step, 0));
        }

        /// <summary>Động tác thân đang vẽ (khác động tác đã xin khi có cánh).</summary>
        public int DrawnMotion => _motion;

        public int DrawnStep => Mathf.Max(_step, 0);

        public void SetWeaponFx(int code)
        {
            _fxCode = code;
            Part weapon = _parts[CharacterRigSpec.WeaponSlot];
            if (code != 0 && weapon != null && _fx == null)
            {
                var fxArt = CharacterFxArt.Load();
                if (fxArt != null) _fx = new WeaponFxView(_canvas, fxArt, _images[CharacterRigSpec.WeaponSlot].transform.GetSiblingIndex());
            }
            int meta = weapon != null ? weapon.Id + CharacterRigSpec.WeaponMetaOffset : 0;
            _fx?.Set(meta, code);
            if (_fx != null && _blaze == null && WeaponFx.Blaze(code) != BlazeStage.None)
            {
                WeaponBlazeArt art = WeaponBlazeArt.Load();
                if (art != null && art.Find(meta) != null)
                {
                    _blaze = new WeaponBlazeView(_canvas, art, CharacterFxArt.Load(), _zoom, _images[0].transform.GetSiblingIndex());
                    _blaze.PlaceFront(_fx.TopSibling + 1);
                }
            }
            _blaze?.Set(meta, code);
            _fxFrame = -1;
        }

        public int WeaponFxCode => _fxCode;

        /// <param name="title">mã món danh hiệu đang đeo (0 = không có), vẽ trên tên/thẻ; <paramref name="seed"/> là mã nhân vật.</param>
        public CharacterLabel ShowLabel(string name, bool self, ClanTag clan, int title = 0, long seed = 0)
        {
            if (_label == null) _label = new CharacterLabel(_parent, CharacterFxArt.Load(), StageUnit);
            _label.Show(name, self, clan);
            _label.ShowTitle(title, seed);
            PlaceLabel();
            return _label;
        }

        void PlaceLabel() => _label?.Place(FrameCenterX, FrameTopAbove);

        static readonly System.Collections.Generic.Dictionary<int, int[]> Held = new System.Collections.Generic.Dictionary<int, int[]>();

        public void Pose(int motion, int step)
        {
            if (!Held.TryGetValue(step, out int[] table)) Held[step] = table = new[] { step };
            Play(motion, table, false);
        }

        public void Play(int motion, IReadOnlyList<int> steps, bool loop = true)
        {
            (_asked, _askedSteps, _askedLoop) = (motion, steps, loop);
            int body = WingPose.Motion(motion, _winged);
            IReadOnlyList<int> table = WingPose.Steps(motion, steps, _winged);
            if (body == _motion && table == _table) return;
            Start(body, table, loop, motion);
        }

        void Start(int body, IReadOnlyList<int> table, bool loop, int asked)
        {
            _motion = body;
            _table = table;
            _loop = loop;
            _startedAt = GameClock.UnscaledTimeAsDouble;
            _startTick = TickSource?.Invoke() ?? 0;
            _step = -1;
            _decor?.Motion(asked);
            Animate();
        }

        public void Hold(int motion, int step)
        {
            IReadOnlyList<int> single = CharacterMotion.Single(step);
            if (WingPose.Motion(motion, _winged) != _motion)
            {
                Play(motion, single, false);
                return;
            }
            (_asked, _askedSteps, _askedLoop) = (motion, single, false);
            _decor?.Motion(motion);
            IReadOnlyList<int> table = WingPose.Steps(motion, single, _winged);
            if (table == _table) return;
            _table = table;
            _loop = false;
            _step = -1;
            Animate();
        }

        internal RigDecor Decor => _decor;

        public void BattleState(int state) => _decor?.Battle(state);

        public void DecorStep() => _decor?.Step();

        public int WingAction => _decor != null ? _decor.WingAction : WingSpec.Hidden;

        public int WingStep => _decor != null ? _decor.WingStep : -1;

        public int WingEntry => _decor != null ? _decor.WingEntry : -1;

        void Animate()
        {
            _decor?.Tick(GameClock.UnscaledTimeAsDouble);
            _label?.Tick();
            int next = TickSource != null ? StepAtTick(_table, TickSource() - _startTick, _loop) : CharacterMotion.Step(_table, GameClock.UnscaledTimeAsDouble - _startedAt, _loop);
            if (next != _step)
            {
                _step = next;
                Place(_step);
            }
            else if (_fx != null && _fxCode != 0)
            {
                long t = GameTicker.LogicTick;
                int frame = WeaponFx.LoopFrame(t) * CharacterRigSpec.FxFrameKey + (int)(t % CharacterRigSpec.FxFrameKey);
                if (frame != _fxFrame) PlaceFx(_step);
            }
        }

        public static int StepAtTick(IReadOnlyList<int> table, long ticks, bool loop)
        {
            if (table == null || table.Count == 0) return 0;
            if (ticks < 0) ticks = 0;
            return table[loop ? (int)(ticks % table.Count) : (int)System.Math.Min(ticks, table.Count - 1)];
        }

        void Place(int s)
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                Part p = _parts[i];
                Sprite[] steps = p != null && _motion < p.Sprites.Length ? p.Sprites[_motion] : null;
                Sprite sprite = steps != null && steps.Length > 0 ? steps[Mathf.Min(s, steps.Length - 1)] : null;
                _images[i].enabled = sprite != null && i < _drawn;
                if (sprite == null) continue;
                Vector2 at = p.Positions[_motion][Mathf.Min(s, steps.Length - 1)];
                _layerAt[i] = at;
                _images[i].sprite = sprite;
                UiKit.Place(_images[i].rectTransform, new Rect(at.x * _zoom, at.y * _zoom, sprite.rect.width * _zoom, sprite.rect.height * _zoom));
            }
            PlaceFx(s);
        }

        void PlaceFx(int s)
        {
            if (_fx == null) return;
            long t = GameTicker.LogicTick;
            _fxFrame = WeaponFx.LoopFrame(t) * CharacterRigSpec.FxFrameKey + (int)(t % CharacterRigSpec.FxFrameKey);
            Part p = _parts[CharacterRigSpec.WeaponSlot];
            Sprite[] steps = p != null && _motion < p.Sprites.Length ? p.Sprites[_motion] : null;
            if (_fxCode == 0 || steps == null || steps.Length == 0 || !_images[CharacterRigSpec.WeaponSlot].enabled)
            {
                _fx.Hide();
                _blaze?.Hide();
                return;
            }
            int k = Mathf.Min(s, steps.Length - 1);
            Sprite sprite = steps[k];
            Vector2 at = p.Positions[_motion][k];
            _fx.Place(p.Frames[_motion][k], at.x, at.y, (int)sprite.rect.width, (int)sprite.rect.height, t, FacingRight);
            if (_blaze == null) return;
            BoltContour outline = _blaze.WantsOutline ? Outline() : null;
            _blaze.Place(_motion, k, p.Frames[_motion][k], at.x, at.y, t, _outlineWinged && outline != null, outline);
        }

        /// <summary>
        /// Viền ngoài của người đang vẽ (không tính vũ khí), có cánh thì gồm cả cánh, cho sét +19/+20 bám theo. Tính một lần cho
        /// mỗi tổ hợp khung (dáng người × khung cánh) rồi giữ chung (<see cref="BodyOutlines"/>); khung hình này đã có người
        /// tính viền mới thì dùng tạm viền trước của nhân vật.
        /// </summary>
        BoltContour Outline()
        {
            WeaponBlazeArt art = WeaponBlazeArt.Load();
            if (art == null) return null;
            BodyOutlines outlines = art.Outlines;
            ulong key = 14695981039346656037UL;
            for (int i = 0; i < CharacterRigSpec.WeaponSlot; i++)
            {
                Image image = _images[i];
                if (!image.enabled || image.sprite == null) continue;
                key = Mix(Mix(Mix(key, image.sprite.GetInstanceID()), (int)_layerAt[i].x), (int)_layerAt[i].y);
            }
            FxSheet wing = null;
            Texture2D wingImage = null;
            FxPiece[] pieces = null;
            long wingKey = 0;
            _outlineWinged = _decor != null && _decor.WingFrame(out wing, out wingImage, out pieces, out wingKey);
            if (_outlineWinged) key = Mix(Mix(key, (int)wingKey), (int)(wingKey >> 32));
            if (outlines.TryGet((long)key, out BoltContour cached)) return _outline = cached;
            Silhouette silhouette = outlines.Begin();
            if (silhouette == null) return _outline;
            for (int i = 0; i < CharacterRigSpec.WeaponSlot; i++)
            {
                Image image = _images[i];
                if (!image.enabled || image.sprite == null) continue;
                Rect r = image.sprite.rect;
                silhouette.Add(outlines.Alpha(image.sprite.texture), (int)r.x, (int)r.y, (int)r.width, (int)r.height,
                    Mathf.RoundToInt(_layerAt[i].x), Mathf.RoundToInt(_layerAt[i].y));
            }
            if (_outlineWinged)
            {
                AlphaMap map = outlines.Alpha(wingImage);
                foreach (FxPiece piece in pieces)
                {
                    FxFrame f = wing.Frames[piece.Frame];
                    silhouette.Add(map, f.X, wingImage.height - f.Y - f.Height, f.Width, f.Height, piece.Dx, piece.Dy);
                }
            }
            return _outline = outlines.Finish((long)key);
        }

        static ulong Mix(ulong key, int value) => (key ^ (uint)value) * 1099511628211UL;

        Part Get(int id)
        {
            if (id <= 0 || _art == null) return null;
            if (Cache.TryGetValue(id, out Part cached)) return cached;
            CharacterSheets.Sheet sheet = _art.Find(id);
            Part part = null;
            if (sheet != null && sheet.image != null && sheet.meta != null)
            {
                var meta = SpriteMeta.Parse(sheet.meta.bytes);
                if (meta.Version == CharacterRigSpec.MetaVersion)
                {
                    Texture2D texture = sheet.image.texture;
                    part = new Part
                    {
                        Id = id,
                        Kind = meta.Kind,
                        Mask = sheet.mask,
                        Sprites = new Sprite[meta.Anims.Count][],
                        Positions = new Vector2[meta.Anims.Count][],
                        Frames = new int[meta.Anims.Count][],
                    };
                    for (int a = 0; a < meta.Anims.Count; a++)
                    {
                        int n = meta.Anims[a].Steps.Count;
                        part.Sprites[a] = new Sprite[n];
                        part.Positions[a] = new Vector2[n];
                        part.Frames[a] = new int[n];
                        for (int i = 0; i < n; i++)
                        {
                            SpriteStep st = meta.Step(a, i);
                            part.Positions[a][i] = new Vector2(st.X, st.Y);
                            part.Frames[a][i] = -1;
                            if (st.Frame < 0 || st.Frame >= meta.Frames.Count) continue;
                            SpriteFrame f = meta.Frames[st.Frame];
                            if (f.IsEmpty) continue;
                            part.Frames[a][i] = st.Frame;
                            var rect = new Rect(f.X, texture.height - f.Y - f.Height, f.Width, f.Height);
                            part.Sprites[a][i] = Sprite.Create(texture, rect, new Vector2(.5f, .5f), CharacterRigSpec.SpritePixelsPerUnit);
                        }
                    }
                }
            }
            Cache[id] = part;
            return part;
        }

        void Paint(int i)
        {
            Part p = _parts[i];
            Image image = _images[i];
            int channelId = CharacterLook.RecolorChannel(i);
            RecolorChannel channel = channelId == CharacterRigSpec.HairChannel ? RecolorChannel.Hair : RecolorChannel.Skin;
            CharacterChoice choice = channel == RecolorChannel.Hair ? _hairColor : _skin;
            if (p == null || channelId == 0 || _art == null || _art.recolor == null || p.Mask == null
                || !choice.Recolors || !Recolor.Changes(channel, choice.palette[0]))
            {
                image.material = null;
                return;
            }
            if (_materials[i] == null) _materials[i] = new Material(_art.recolor) { name = image.name + " Recolor" };
            _materials[i].SetTexture(CharacterRigSpec.MaskProperty, p.Mask);
            _materials[i].SetTexture(CharacterRigSpec.RampProperty, Ramp(channel, choice.palette[0]));
            image.material = _materials[i];
        }

        Texture2D Ramp(RecolorChannel channel, uint target)
        {
            long key = ((long)channel << 32) | (target & 0xFFFFFF);
            if (_ramps.TryGetValue(key, out Texture2D ramp)) return ramp;
            uint[] colors = Recolor.Ramp(channel, target);
            var pixels = new Color32[colors.Length];
            for (int i = 0; i < colors.Length; i++)
                pixels[i] = new Color32((byte)(colors[i] >> 16), (byte)(colors[i] >> 8), (byte)colors[i], 255);
            ramp = new Texture2D(colors.Length, 1, TextureFormat.RGBA32, false)
            {
                name = $"Ramp {channel} {target & 0xFFFFFF:X6}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = CharacterRigSpec.RampFilter,
            };
            ramp.SetPixels32(pixels);
            ramp.Apply(false, true);
            _ramps[key] = ramp;
            return ramp;
        }

        void Release()
        {
            for (int i = 0; i < _materials.Length; i++)
            {
                if (_materials[i] != null) Free(_materials[i]);
                _materials[i] = null;
            }
            foreach (Texture2D t in _ramps.Values)
                if (t != null) Free(t);
            _ramps.Clear();
            _fx?.Release(Free);
            _fx = null;
            _blaze?.Release(Free);
            _blaze = null;
            _decor?.Release();
        }

        static void Free(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        sealed class Ticker : MonoBehaviour
        {
            public System.Action tick, dispose;
            void OnEnable() => GameTicker.Main.Add(TickPhase.Fx, Tick);
            void OnDisable() => GameTicker.Main.Remove(TickPhase.Fx, Tick);
            void Tick() => tick?.Invoke();
            void OnDestroy() => dispose?.Invoke();
        }
    }
}
