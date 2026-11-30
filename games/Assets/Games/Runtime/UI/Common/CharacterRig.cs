using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>
    /// Một nhân vật ghép như com.mh.sqci của game (docs/app/character-sprites.md#công-thức-dựng-khung): năm lớp
    /// <see cref="CharacterLook.Layers"/> vẽ theo thứ tự thân, mặt, mũ hoặc tóc, áo, vũ khí. Mỗi lớp là một tấm có <c>.meta</c>:
    /// động tác đang chạy chọn bước theo bảng tick (<see cref="CharacterMotion"/>), bước cho khung và toạ độ (dx, dy) trên khung
    /// chung 168 × 162, phóng ×zoom. Tấm không có thì vẽ đồ mặc định của ô đó, như game.
    /// <para>
    /// Đổi màu theo <b>ô</b> như <c>com.mh.ac.sqa.a(ô)</c>: ô 0, 1 (thân, mặt) màu da, ô 2 (tóc hoặc mũ) màu tóc, ô 3, 4 không đổi
    /// (<see cref="CharacterLook.RecolorChannel"/>), bằng mặt nạ <c>mN.png</c> và dải màu của game. Bảng màu là của chính nhân vật
    /// (<c>sqci.f(kênh)</c> trả <c>sqcc.Z</c> tóc, <c>sqcc.ab</c> da): truyền vào <see cref="Show(CharacterLook, CharacterChoice, CharacterChoice, bool)"/>.
    /// </para>
    /// <para>
    /// Gốc của <c>parent</c> là điểm chân: giữa đáy khung thân ở bước đứng đầu (x 101, y 164 trên khung chung), hoặc điểm đặt
    /// riêng (<see cref="SetAnchor"/>). Hình gốc quay mặt sang trái; <see cref="FacingRight"/> lật ngang cả khung như game.
    /// Quanh lớp vũ khí có hiệu ứng sáng (<see cref="WeaponFxView"/>); trên đầu có tên và thẻ sứ quân (<see cref="ShowLabel"/>).
    /// </para>
    /// </summary>
    public sealed class CharacterRig
    {
        /// <summary>Điểm chân mặc định trên khung chung (điểm ảnh): giữa đáy khung thân ở bước đứng đầu (màn tạo nhân vật).</summary>
        public static readonly Vector2 BodyFoot = new Vector2(101, 164);
        Vector2 footLeft = BodyFoot, footRight = BodyFoot;
        public const int Stand = 0, Run = 1;
        /// <summary>Ô vũ khí trong năm lớp.</summary>
        const int WeaponSlot = 4;

        sealed class Part
        {
            public int id, kind;
            public Sprite[][] sprites;      // [động tác][bước], null với khung rỗng
            public Vector2[][] positions;
            public int[][] frames;          // [động tác][bước] số khung trong .meta (−1 khi rỗng)
            public Texture2D mask;
        }

        static readonly Dictionary<int, Part> cache = new Dictionary<int, Part>();

        readonly CharacterSheets art;
        readonly float zoom;
        readonly RectTransform root, canvas, parent;
        readonly Image[] images = new Image[5];
        readonly Material[] materials = new Material[5];
        readonly Part[] parts = new Part[5];
        readonly Dictionary<long, Texture2D> ramps = new Dictionary<long, Texture2D>();
        CharacterChoice hairColor = new CharacterChoice(), skin = new CharacterChoice();
        int motion;
        int[] table = CharacterMotion.Stand;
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
            canvas.sizeDelta = new Vector2(SpriteMeta.CanvasWidth * zoom, SpriteMeta.CanvasHeight * zoom);
            PlaceCanvas();
            string[] names = { "Body", "Face", "Hair", "Clothing", "Weapon" };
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

        /// <summary>Đơn vị stage của game trên giao diện: tấm nhân vật là bản ×2, nên một đơn vị stage là 2 điểm ảnh × zoom.</summary>
        public float StageUnit => zoom * 2;

        /// <summary>Quay mặt sang phải: lật ngang cả khung (hình gốc quay trái).</summary>
        public bool FacingRight
        {
            get => root.localScale.x < 0;
            set
            {
                root.localScale = new Vector3(value ? -1 : 1, 1, 1);
                PlaceCanvas();
            }
        }

        /// <summary>
        /// Điểm trên khung chung (điểm ảnh, y xuống, khung chưa lật) đặt trùng gốc của <c>parent</c>, riêng cho từng hướng. Khung
        /// quay phải được lật quanh gốc, nên điểm (fx, fy) của khung lật nằm ở x = fx − 168 tính từ mép phải.
        /// </summary>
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

        /// <summary>
        /// Giữa khung trên màn so với gốc (đơn vị stage, sang phải dương). Quay trái: (84 − fx)/2; quay phải khung lật nên
        /// (fx − 84)/2. Với neo bản đồ (89, 142) / (97, 142) ra −2,5 / +6,5: tên lệch khỏi giữa hitbox như game.
        /// </summary>
        public float FrameCenterX => FacingRight
            ? (footRight.x - SpriteMeta.CanvasWidth / 2f) / 2f
            : (SpriteMeta.CanvasWidth / 2f - footLeft.x) / 2f;

        /// <summary>Đỉnh khung cao hơn gốc bao nhiêu đơn vị stage (neo bản đồ: 142/2 = 71).</summary>
        public float FrameTopAbove => (FacingRight ? footRight.y : footLeft.y) / 2f;

        /// <summary>Nhân vật mới ở màn tạo nhân vật: chưa mặc gì, tóc và mặt theo lựa chọn.</summary>
        public void Show(Appearance a, CharacterOptionSet options) => Show(new CharacterRecord { appearance = a }, options);

        /// <summary>
        /// Nhân vật với ngoại hình, đồ đang mặc và vũ khí của bản ghi. Bản ghi giữ chỉ số màu trên bộ lựa chọn, nên bảng màu tóc,
        /// da lấy từ <paramref name="options"/> (s2c/8): cùng bảng mà khối ngoại hình của server gửi cho nhân vật này.
        /// </summary>
        public void Show(CharacterRecord c, CharacterOptionSet options) => Show(Look(c, options),
            options.Get(CharacterOptionSet.HairColor, c.appearance.hairTint), options.Get(CharacterOptionSet.Skin, c.appearance.skin));

        /// <summary>Năm lớp và vũ khí của một bản ghi, tóc và mặt theo bộ lựa chọn.</summary>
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

        /// <summary>
        /// Vẽ <paramref name="look"/> với bảng màu tóc <paramref name="hairColor"/> và da <paramref name="skin"/> của chính nhân vật
        /// (người chơi khác: hai bảng màu trong khối ngoại hình của s2c/1167, dựng bằng <c>new CharacterChoice("", màu)</c>).
        /// <paramref name="fxEnabled"/> = false tắt hiệu ứng vũ khí, như game với người khác khi tắt cài đặt <c>sqlr.l()</c>.
        /// </summary>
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

        /// <summary>Số hiệu ứng vũ khí (<see cref="WeaponFx.Code"/>); 0 tắt. Gọi lại <see cref="Show(CharacterLook, CharacterChoice, CharacterChoice, bool)"/> cũng đặt lại.</summary>
        public void SetWeaponFx(int code)
        {
            fxCode = code;
            Part weapon = parts[WeaponSlot];
            if (code != 0 && weapon != null && fx == null)
            {
                CharacterFxArt fxArt = CharacterFxArt.Load();
                if (fxArt != null) fx = new WeaponFxView(canvas, fxArt, images[WeaponSlot].transform.GetSiblingIndex());
            }
            fx?.Set(weapon != null ? weapon.id + 99 : 0, code);
            fxFrame = -1;
        }

        public int WeaponFxCode => fxCode;

        /// <summary>
        /// Tên và thẻ sứ quân trên đầu (<see cref="CharacterLabel"/>), đặt theo khung nhân vật và hướng quay. <paramref name="self"/>:
        /// nhân vật của mình (tên CYAN), người khác tên trắng. <paramref name="clan"/> null là chưa vào sứ quân. Gọi lại để đổi chữ.
        /// </summary>
        public CharacterLabel ShowLabel(string name, bool self, ClanTag clan)
        {
            if (label == null) label = new CharacterLabel(parent, CharacterFxArt.Load(), StageUnit);
            label.Show(name, self, clan);
            PlaceLabel();
            return label;
        }

        void PlaceLabel() => label?.Place(FrameCenterX, FrameTopAbove);

        /// <summary>Chạy động tác <paramref name="motion"/> (0–9 trong .meta) theo bảng tick <paramref name="steps"/>, từ bước đầu.</summary>
        public void Play(int motion, int[] steps, bool loop = true)
        {
            if (motion == this.motion && steps == table) return;
            this.motion = motion;
            table = steps;
            this.loop = loop;
            startedAt = Time.unscaledTimeAsDouble;
            step = -1;
            Animate();
        }

        void Animate()
        {
            int next = CharacterMotion.Step(table, Time.unscaledTimeAsDouble - startedAt, loop);
            if (next != step)
            {
                step = next;
                Place(step);
            }
            else if (fx != null && fxCode != 0)
            {
                // Hiệu ứng chạy theo giờ chung, không theo bước động tác: vẽ lại khi sang khung vòng hoặc bước nhịp mới.
                double t = Time.unscaledTimeAsDouble;
                int frame = (int)(t * WeaponFx.LoopFps) * 1000 + (int)(t * WeaponFx.PulseFps) % 1000;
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

        /// <summary>Hiệu ứng theo khung vũ khí đang vẽ: số khung trong .meta là chỉ số mục <c>subs</c> của wfx (16 khung ↔ 16 mục).</summary>
        void PlaceFx(int s)
        {
            if (fx == null) return;
            double t = Time.unscaledTimeAsDouble;
            fxFrame = (int)(t * WeaponFx.LoopFps) * 1000 + (int)(t * WeaponFx.PulseFps) % 1000;
            Part p = parts[WeaponSlot];
            Sprite[] steps = p != null && motion < p.sprites.Length ? p.sprites[motion] : null;
            if (fxCode == 0 || steps == null || steps.Length == 0 || !images[WeaponSlot].enabled)
            {
                fx.Hide();
                return;
            }
            int k = Mathf.Min(s, steps.Length - 1);
            Sprite sprite = steps[k];
            Vector2 at = p.positions[motion][k];
            fx.Place(p.frames[motion][k], at.x, at.y, (int)sprite.rect.width, (int)sprite.rect.height, t);
        }

        /// <summary>Tấm theo số, đã cắt sẵn mọi khung của mọi động tác; null nếu không có tấm .meta phiên bản 3.</summary>
        Part Get(int id)
        {
            if (id <= 0 || art == null) return null;
            if (cache.TryGetValue(id, out Part cached)) return cached;
            CharacterSheets.Sheet sheet = art.Find(id);
            Part part = null;
            if (sheet != null && sheet.image != null && sheet.meta != null)
            {
                SpriteMeta meta = SpriteMeta.Parse(sheet.meta.bytes);
                if (meta.version == 3)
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
                            // Toạ độ trong .meta tính từ góc trên-trái của tấm; Unity tính từ góc dưới-trái.
                            var rect = new Rect(f.x, texture.height - f.y - f.height, f.width, f.height);
                            part.sprites[a][i] = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100);
                        }
                    }
                }
            }
            cache[id] = part;
            return part;
        }

        /// <summary>
        /// Đổi màu lớp <paramref name="i"/> theo kênh của ô (<see cref="CharacterLook.RecolorChannel"/>) khi lựa chọn có màu đích
        /// khác màu gốc và tấm có mặt nạ; không thì giữ màu vẽ.
        /// </summary>
        void Paint(int i)
        {
            Part p = parts[i];
            Image image = images[i];
            int channelId = CharacterLook.RecolorChannel(i);
            RecolorChannel channel = channelId == 2 ? RecolorChannel.Hair : RecolorChannel.Skin;
            CharacterChoice choice = channel == RecolorChannel.Hair ? hairColor : skin;
            if (p == null || channelId == 0 || art == null || art.recolor == null || p.mask == null
                || !choice.Recolors || !Recolor.Changes(channel, choice.palette[0]))
            {
                image.material = null;
                return;
            }
            if (materials[i] == null) materials[i] = new Material(art.recolor) { name = image.name + " Recolor" };
            materials[i].SetTexture("_MaskTex", p.mask);
            materials[i].SetTexture("_RampTex", Ramp(channel, choice.palette[0]));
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

        /// <summary>
        /// Huỷ các Material đổi màu và dải màu của nhân vật này khi khung bị huỷ (đổi bản đồ, đóng cửa sổ Bản thân): chúng tạo bằng
        /// <c>new</c> nên Unity không tự giải phóng theo GameObject.
        /// </summary>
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

        // Test EditMode huỷ bằng DestroyImmediate: khi đó Destroy báo lỗi, nên dùng DestroyImmediate ngoài chế độ chơi.
        static void Free(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        sealed class Ticker : MonoBehaviour
        {
            public System.Action tick, dispose;
            void Update() => tick?.Invoke();
            void OnDestroy() => dispose?.Invoke();
        }
    }
}
