using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Nhân vật xem trước của màn tạo nhân vật, ghép như lớp <c>com.mh.sqci</c> của game (docs/app/character-sprites.md#công-thức-dựng-khung):
    /// nhân vật mới chưa mặc gì nên vẽ đồ mặc định của ô trống (kiếm gỗ 89900; áo 79800 nam, 79900 nữ). Các lớp vẽ theo thứ tự
    /// mảng lớp của game: thân 99000, mặt, tóc, áo, kiếm (kiếm cuối cùng, đè lên tay). Mỗi lớp lấy bước của động tác đứng
    /// (động tác 0) theo nhịp <see cref="CharacterMotion.Stand"/>, cắt khung và đặt ở toạ độ ghi trong <c>.meta</c> cho bước đó
    /// trên khung chung 168 × 162, phóng ×zoom. Gốc của <c>stage</c> là điểm chân: giữa đáy khung thân ở bước 0
    /// (x 101, y 164 trên khung chung). Tóc, mặt, áo theo giới tính đang chọn.
    /// Tóc đổi theo màu tóc; thân và vùng da của mặt đổi theo màu da, bằng shader Games/UI Recolor, mặt nạ của từng tấm
    /// và dải màu của game (<see cref="Recolor"/>).
    /// </summary>
    sealed class CharacterCreatePreview
    {
        /// <summary>Điểm chân trên khung chung khi không có thân 99000: giữa đáy khung thân của bước đứng đầu.</summary>
        const float DefaultFootX = 101, DefaultFootY = 164;

        readonly float Zoom;

        sealed class Layer
        {
            public Image image;
            public Material material;
        }

        /// <summary>Một tấm: khung và toạ độ của từng bước động tác đứng.</summary>
        sealed class Part
        {
            public Sprite[] sprites;
            public Vector2[] positions;
            public Texture2D mask;
        }

        readonly Layer weapon, body, clothing, face, hair;
        readonly Dictionary<Layer, Part> shown = new Dictionary<Layer, Part>();
        int step = -1;
        readonly Part weaponPart, bodyPart, maleClothing, femaleClothing;
        readonly Dictionary<int, Part> sheets = new Dictionary<int, Part>();
        readonly Shader shader;
        readonly Dictionary<long, Texture2D> ramps = new Dictionary<long, Texture2D>();

        public CharacterCreatePreview(RectTransform stage, CharacterCreateArt art, float zoom)
        {
            Zoom = zoom;
            RectTransform canvas = UiKit.Node("Character", stage);
            shader = art.recolor;

            // Thứ tự tạo = thứ tự vẽ, như mảng lớp sqci.x của màn tạo nhân vật: thân, mặt, tóc, áo, kiếm.
            body = NewLayer(canvas, "Body");
            face = NewLayer(canvas, "Eyes");
            hair = NewLayer(canvas, "Hair");
            clothing = NewLayer(canvas, "Clothing");
            weapon = NewLayer(canvas, "Weapon");
            canvas.gameObject.AddComponent<Ticker>().tick = Animate;

            bodyPart = art.body != null && art.bodyFrames != null ? Load(art.body, art.bodyFrames, art.bodyMask, out _) : null;
            maleClothing = Load(art.clothing, art.clothingFrames, null, out _);
            femaleClothing = art.clothingFemale != null && art.clothingFemaleFrames != null
                ? Load(art.clothingFemale, art.clothingFemaleFrames, null, out _) : maleClothing;
            LoadAll(art.hair, art.hairFrames, art.hairMasks);
            LoadAll(art.faces, art.faceFrames, art.faceMasks);

            weaponPart = art.weapon != null && art.weaponFrames != null ? Load(art.weapon, art.weaponFrames, null, out _) : null;
            Show(weapon, weaponPart);
            Show(body, bodyPart);

            // Khung chung có góc trên-trái lệch sao cho điểm chân rơi đúng gốc của stage.
            float footX = bodyPart != null ? bodyPart.positions[0].x + bodyPart.sprites[0].rect.width / 2 : DefaultFootX;
            float footY = bodyPart != null ? bodyPart.positions[0].y + bodyPart.sprites[0].rect.height : DefaultFootY;
            canvas.anchorMin = canvas.anchorMax = new Vector2(0.5f, 0.5f);
            canvas.pivot = new Vector2(0, 1);
            canvas.sizeDelta = new Vector2(SpriteMeta.CanvasWidth * Zoom, SpriteMeta.CanvasHeight * Zoom);
            canvas.anchoredPosition = new Vector2(-footX * Zoom, footY * Zoom);
        }

        public void Show(Appearance appearance, CharacterOptionSet options)
        {
            int gender = CharacterOptionSet.GenderOf(appearance);
            Part hairPart = Sheet(options.Get(CharacterOptionSet.Hair, appearance.hair, gender).sheet);
            Part facePart = Sheet(options.Get(CharacterOptionSet.Face, appearance.face, gender).sheet);
            Show(hair, hairPart);
            Show(face, facePart);
            Show(clothing, gender == CharacterChoice.Female ? femaleClothing : maleClothing);

            CharacterChoice skin = options.Get(CharacterOptionSet.Skin, appearance.skin);
            CharacterChoice hairColor = options.Get(CharacterOptionSet.HairColor, appearance.hairTint);
            Paint(hair, hairPart, hairColor, RecolorChannel.Hair);
            Paint(face, facePart, skin, RecolorChannel.Skin);
            if (bodyPart != null) Paint(body, bodyPart, skin, RecolorChannel.Skin);
        }

        /// <summary>Tấm theo số; số lạ (0 hoặc chưa có trong art) thì không vẽ lớp đó.</summary>
        Part Sheet(int id) => sheets.TryGetValue(id, out Part p) ? p : null;

        void Show(Layer layer, Part part)
        {
            layer.image.enabled = part != null;
            shown[layer] = part;
            if (part != null) Place(layer, part, Mathf.Max(step, 0));
        }

        /// <summary>Đổi bước động tác đứng theo đồng hồ, như bộ đếm tick sqfa.o của game.</summary>
        void Animate()
        {
            int next = CharacterMotion.Step(CharacterMotion.Stand, Time.unscaledTimeAsDouble);
            if (next == step) return;
            step = next;
            foreach (KeyValuePair<Layer, Part> p in shown)
                if (p.Value != null) Place(p.Key, p.Value, step);
        }

        sealed class Ticker : MonoBehaviour
        {
            public System.Action tick;
            void Update() => tick?.Invoke();
        }

        static Layer NewLayer(Transform parent, string name)
        {
            Image image = UiKit.Image(name, parent, Color.white);
            image.raycastTarget = false;
            return new Layer { image = image };
        }

        /// <summary>Đặt bước <paramref name="i"/> của tấm: khung của bước đó ở toạ độ (dx, dy) của nó trên khung chung.</summary>
        void Place(Layer layer, Part part, int i)
        {
            i = Mathf.Min(i, part.sprites.Length - 1);
            Sprite sprite = part.sprites[i];
            layer.image.sprite = sprite;
            UiKit.Place(layer.image.rectTransform, new Rect(part.positions[i].x * Zoom, part.positions[i].y * Zoom,
                sprite.rect.width * Zoom, sprite.rect.height * Zoom));
        }

        /// <summary>Đổi màu lớp khi lựa chọn có màu đích khác màu gốc và tấm có mặt nạ; không thì vẽ đúng màu gốc.</summary>
        void Paint(Layer layer, Part part, CharacterChoice choice, RecolorChannel channel)
        {
            if (part == null || shader == null || part.mask == null || !choice.Recolors || !Recolor.Changes(channel, choice.palette[0]))
            {
                layer.image.material = null;
                return;
            }
            if (layer.material == null) layer.material = new Material(shader) { name = layer.image.name + " Recolor" };
            layer.material.SetTexture("_MaskTex", part.mask);
            layer.material.SetTexture("_RampTex", Ramp(channel, choice.palette[0]));
            layer.image.material = layer.material;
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

        void LoadAll(Sprite[] art, TextAsset[] metas, Texture2D[] masks)
        {
            if (art == null || metas == null) return;
            for (int i = 0; i < art.Length && i < metas.Length; i++)
            {
                if (art[i] == null || metas[i] == null) continue;
                Part part = Load(art[i], metas[i], masks != null && i < masks.Length ? masks[i] : null, out int id);
                sheets[id] = part;
            }
        }

        /// <summary>Các bước của động tác đứng: cắt khung từng bước trên tấm và lấy toạ độ của nó trên khung chung.</summary>
        static Part Load(Sprite sheet, TextAsset metadata, Texture2D mask, out int id)
        {
            SpriteMeta meta = SpriteMeta.Parse(metadata.bytes);
            id = meta.id;
            // Phiên bản 1 (đồ sự kiện vẽ pixel) cắt khung theo ảnh riêng từng động tác, cách ghép khác hẳn.
            if (meta.version != 3 || meta.anims.Count == 0 || meta.anims[0].steps.Count == 0)
                throw new System.ArgumentException($"{metadata.name}: cần .meta phiên bản 3 có động tác đứng (tấm {meta.id}, phiên bản {meta.version})");
            Texture2D texture = sheet.texture;
            int n = meta.anims[0].steps.Count;
            var part = new Part { sprites = new Sprite[n], positions = new Vector2[n], mask = mask };
            for (int i = 0; i < n; i++)
            {
                SpriteStep s = meta.Step(0, i);
                SpriteFrame f = meta.frames[s.frame];
                // Toạ độ trong .meta tính từ góc trên-trái của tấm; Unity tính từ góc dưới-trái.
                var rect = new Rect(f.x, texture.height - f.y - f.height, f.width, f.height);
                part.sprites[i] = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100);
                part.positions[i] = new Vector2(s.x, s.y);
            }
            return part;
        }
    }
}
