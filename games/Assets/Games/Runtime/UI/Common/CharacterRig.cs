using Games.Core.Specs;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public sealed class CharacterRig
    {
        Vector2 footLeft = CharacterRigSpec.BodyFoot, footRight = CharacterRigSpec.BodyFoot;

        sealed class Part
        {
            public int id, kind;
            public Sprite[][] sprites;
            public Vector2[][] positions;
            public int[][] frames;
            public Texture2D mask;
        }

        static readonly Dictionary<int, Part> cache = new Dictionary<int, Part>();

        readonly CharacterSheets art;
        readonly float zoom;
        readonly RectTransform root, canvas, parent;
        readonly Image[] images = new Image[CharacterRigSpec.LayerCount];
        readonly Material[] materials = new Material[CharacterRigSpec.LayerCount];
        readonly Part[] parts = new Part[CharacterRigSpec.LayerCount];
        readonly Dictionary<long, Texture2D> ramps = new Dictionary<long, Texture2D>();
        CharacterChoice hairColor = new CharacterChoice(), skin = new CharacterChoice();
        int motion;
        int[] table = MotionSpec.Stand;
        bool loop = true;
        double startedAt;
        int step = -1;
        WeaponFxView fx;
        int fxCode, fxFrame = -1;
        CharacterLabel label;

        public CharacterRig(RectTransform parent, CharacterSheets art, float zoom)
        {
            this.art = art;
            this.zoom = zoom;
            this.parent = parent;
            root = UiKit.Node("Character", parent);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;
            canvas = UiKit.Node("Canvas", root);
            canvas.anchorMin = canvas.anchorMax = new Vector2(0.5f, 0.5f);
            canvas.pivot = new Vector2(0, 1);
            canvas.sizeDelta = new Vector2(SpriteSpec.CanvasWidth * zoom, SpriteSpec.CanvasHeight * zoom);
            PlaceCanvas();
            string[] names = CharacterRigSpec.LayerNames;
            for (int i = 0; i < images.Length; i++)
            {
                images[i] = UiKit.Image(names[i], canvas, Color.white);
                images[i].raycastTarget = false;
                images[i].enabled = false;
            }
            Ticker ticker = root.gameObject.AddComponent<Ticker>();
            ticker.tick = Animate;
            ticker.dispose = Release;
        }

        public RectTransform Root => root;

        public float StageUnit => zoom * CharacterRigSpec.SheetScale;

        public bool FacingRight
        {
            get => root.localScale.x < 0;
            set
            {
                root.localScale = new Vector3(value ? -1 : 1, 1, 1);
                PlaceCanvas();
            }
        }

        public void SetAnchor(Vector2 facingLeft, Vector2 facingRight)
        {
            footLeft = facingLeft;
            footRight = facingRight;
            PlaceCanvas();
        }

        void PlaceCanvas()
        {
            Vector2 foot = FacingRight ? footRight : footLeft;
            canvas.anchoredPosition = new Vector2(-foot.x * zoom, foot.y * zoom);
            PlaceLabel();
        }

        public float FrameCenterX => FacingRight
            ? (footRight.x - SpriteSpec.CanvasWidth / 2f) / 2f
            : (SpriteSpec.CanvasWidth / 2f - footLeft.x) / 2f;

        public float FrameTopAbove => (FacingRight ? footRight.y : footLeft.y) / 2f;

        public void Show(Appearance a, CharacterOptionSet options) => Show(new CharacterRecord { appearance = a }, options);

        public void Show(CharacterRecord c, CharacterOptionSet options) => Show(Look(c, options),
            options.Get(CharacterOptionSet.HairColor, c.appearance.hairTint), options.Get(CharacterOptionSet.Skin, c.appearance.skin));

        public static CharacterLook Look(CharacterRecord c, CharacterOptionSet options)
        {
            Appearance a = c.appearance;
            int gender = CharacterOptionSet.GenderOf(a);
            return new CharacterLook
            {
                gender = gender,
                hair = options.Get(CharacterOptionSet.Hair, a.hair, gender).sheet,
                face = options.Get(CharacterOptionSet.Face, a.face, gender).sheet,
                hat = c.hat,
                clothing = c.clothing,
                weapon = c.weapon,
                hideHat = c.hideHat,
                weaponLevel = c.weaponLevel,
                weaponElement = c.weaponElement,
            };
        }

        public void Show(CharacterLook look, CharacterChoice hairColor, CharacterChoice skin, bool fxEnabled = true)
        {
            this.hairColor = hairColor ?? new CharacterChoice();
            this.skin = skin ?? new CharacterChoice();
            int[] ids = look.Layers();
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = Get(ids[i]) ?? Get(look.DefaultFor(i));
                Paint(i);
            }
            SetWeaponFx(look.FxCode(fxEnabled));
            Place(Mathf.Max(step, 0));
        }

        public void SetWeaponFx(int code)
        {
            fxCode = code;
            Part weapon = parts[CharacterRigSpec.WeaponSlot];
            if (code != 0 && weapon != null && fx == null)
            {
                CharacterFxArt fxArt = CharacterFxArt.Load();
                if (fxArt != null) fx = new WeaponFxView(canvas, fxArt, images[CharacterRigSpec.WeaponSlot].transform.GetSiblingIndex());
            }
            fx?.Set(weapon != null ? weapon.id + CharacterRigSpec.WeaponMetaOffset : 0, code);
            fxFrame = -1;
        }

        public int WeaponFxCode => fxCode;

        public CharacterLabel ShowLabel(string name, bool self, ClanTag clan)
        {
            if (label == null) label = new CharacterLabel(parent, CharacterFxArt.Load(), StageUnit);
            label.Show(name, self, clan);
            PlaceLabel();
            return label;
        }

        void PlaceLabel() => label?.Place(FrameCenterX, FrameTopAbove);

        public void Play(int motion, int[] steps, bool loop = true)
        {
            if (motion == this.motion && steps == table) return;
            this.motion = motion;
            table = steps;
            this.loop = loop;
            startedAt = GameClock.UnscaledTimeAsDouble;
            step = -1;
            Animate();
        }

        void Animate()
        {
            int next = CharacterMotion.Step(table, GameClock.UnscaledTimeAsDouble - startedAt, loop);
            if (next != step)
            {
                step = next;
                Place(step);
            }
            else if (fx != null && fxCode != 0)
            {
                double t = GameClock.UnscaledTimeAsDouble;
                int frame = (int)(t * WeaponFxSpec.LoopFps) * CharacterRigSpec.FxFrameKey + (int)(t * WeaponFxSpec.PulseFps) % CharacterRigSpec.FxFrameKey;
                if (frame != fxFrame) PlaceFx(step);
            }
        }

        void Place(int s)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                Part p = parts[i];
                Sprite[] steps = p != null && motion < p.sprites.Length ? p.sprites[motion] : null;
                Sprite sprite = steps != null && steps.Length > 0 ? steps[Mathf.Min(s, steps.Length - 1)] : null;
                images[i].enabled = sprite != null;
                if (sprite == null) continue;
                Vector2 at = p.positions[motion][Mathf.Min(s, steps.Length - 1)];
                images[i].sprite = sprite;
                UiKit.Place(images[i].rectTransform, new Rect(at.x * zoom, at.y * zoom, sprite.rect.width * zoom, sprite.rect.height * zoom));
            }
            PlaceFx(s);
        }

        void PlaceFx(int s)
        {
            if (fx == null) return;
            double t = GameClock.UnscaledTimeAsDouble;
            fxFrame = (int)(t * WeaponFxSpec.LoopFps) * CharacterRigSpec.FxFrameKey + (int)(t * WeaponFxSpec.PulseFps) % CharacterRigSpec.FxFrameKey;
            Part p = parts[CharacterRigSpec.WeaponSlot];
            Sprite[] steps = p != null && motion < p.sprites.Length ? p.sprites[motion] : null;
            if (fxCode == 0 || steps == null || steps.Length == 0 || !images[CharacterRigSpec.WeaponSlot].enabled)
            {
                fx.Hide();
                return;
            }
            int k = Mathf.Min(s, steps.Length - 1);
            Sprite sprite = steps[k];
            Vector2 at = p.positions[motion][k];
            fx.Place(p.frames[motion][k], at.x, at.y, (int)sprite.rect.width, (int)sprite.rect.height, t);
        }

        Part Get(int id)
        {
            if (id <= 0 || art == null) return null;
            if (cache.TryGetValue(id, out Part cached)) return cached;
            CharacterSheets.Sheet sheet = art.Find(id);
            Part part = null;
            if (sheet != null && sheet.image != null && sheet.meta != null)
            {
                SpriteMeta meta = SpriteMeta.Parse(sheet.meta.bytes);
                if (meta.version == CharacterRigSpec.MetaVersion)
                {
                    Texture2D texture = sheet.image.texture;
                    part = new Part
                    {
                        id = id,
                        kind = meta.kind,
                        mask = sheet.mask,
                        sprites = new Sprite[meta.anims.Count][],
                        positions = new Vector2[meta.anims.Count][],
                        frames = new int[meta.anims.Count][],
                    };
                    for (int a = 0; a < meta.anims.Count; a++)
                    {
                        int n = meta.anims[a].steps.Count;
                        part.sprites[a] = new Sprite[n];
                        part.positions[a] = new Vector2[n];
                        part.frames[a] = new int[n];
                        for (int i = 0; i < n; i++)
                        {
                            SpriteStep st = meta.Step(a, i);
                            part.positions[a][i] = new Vector2(st.x, st.y);
                            part.frames[a][i] = -1;
                            if (st.frame < 0 || st.frame >= meta.frames.Count) continue;
                            SpriteFrame f = meta.frames[st.frame];
                            if (f.IsEmpty) continue;
                            part.frames[a][i] = st.frame;
                            var rect = new Rect(f.x, texture.height - f.y - f.height, f.width, f.height);
                            part.sprites[a][i] = Sprite.Create(texture, rect, new Vector2(.5f, .5f), CharacterRigSpec.SpritePixelsPerUnit);
                        }
                    }
                }
            }
            cache[id] = part;
            return part;
        }

        void Paint(int i)
        {
            Part p = parts[i];
            Image image = images[i];
            int channelId = CharacterLook.RecolorChannel(i);
            RecolorChannel channel = channelId == CharacterRigSpec.HairChannel ? RecolorChannel.Hair : RecolorChannel.Skin;
            CharacterChoice choice = channel == RecolorChannel.Hair ? hairColor : skin;
            if (p == null || channelId == 0 || art == null || art.recolor == null || p.mask == null
                || !choice.Recolors || !Recolor.Changes(channel, choice.palette[0]))
            {
                image.material = null;
                return;
            }
            if (materials[i] == null) materials[i] = new Material(art.recolor) { name = image.name + " Recolor" };
            materials[i].SetTexture(CharacterRigSpec.MaskProperty, p.mask);
            materials[i].SetTexture(CharacterRigSpec.RampProperty, Ramp(channel, choice.palette[0]));
            image.material = materials[i];
        }

        Texture2D Ramp(RecolorChannel channel, uint target)
        {
            long key = ((long)channel << 32) | (target & 0xFFFFFF);
            if (ramps.TryGetValue(key, out Texture2D ramp)) return ramp;
            uint[] colors = Recolor.Ramp(channel, target);
            var pixels = new Color32[colors.Length];
            for (int i = 0; i < colors.Length; i++)
                pixels[i] = new Color32((byte)(colors[i] >> 16), (byte)(colors[i] >> 8), (byte)colors[i], 255);
            ramp = new Texture2D(colors.Length, 1, TextureFormat.RGBA32, false)
            {
                name = $"Ramp {channel} {target & 0xFFFFFF:X6}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            ramp.SetPixels32(pixels);
            ramp.Apply(false, true);
            ramps[key] = ramp;
            return ramp;
        }

        void Release()
        {
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null) Free(materials[i]);
                materials[i] = null;
            }
            foreach (Texture2D t in ramps.Values)
                if (t != null) Free(t);
            ramps.Clear();
            fx?.Release(Free);
            fx = null;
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
