using Games.Core.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>
    /// Vẽ hiệu ứng vũ khí quanh lớp vũ khí của <see cref="CharacterRig"/>, như <c>sqci.a(sql, x, y, lật, …)</c> 0x95b030 của game:
    /// trước lớp vũ khí là quầng (<c>af.sqg.a(sql, O, v, khung, …)</c> 0x23337d8), sau lớp vũ khí là vòng lửa/sét/băng
    /// (<c>af.sqg.a(sql, O, v, khung, bước, …)</c> 0x23368dc) vẽ cộng sáng qua shader wfx.
    /// Toạ độ là điểm ảnh của khung chung 168 × 162 (tấm ×2), cùng hệ với các lớp của rig.
    /// <para>Chưa làm: sao lấp lánh của +16 (<c>af.sqg.b</c> 0x2344080, mục flashStar của JSON). [Chưa rõ]</para>
    /// </summary>
    sealed class WeaponFxView
    {
        readonly CharacterFxArt art;
        readonly FxQuad glow, element;
        readonly Material glowMaterial, fxMaterial;
        WfxSheet sheet;
        CharacterFxArt.Weapon weapon;
        int code;

        public WeaponFxView(RectTransform canvas, CharacterFxArt art, int weaponSibling)
        {
            this.art = art;
            glow = FxQuad.Create("WeaponGlow", canvas);
            element = FxQuad.Create("WeaponFx", canvas);
            glow.transform.SetSiblingIndex(weaponSibling);
            element.transform.SetSiblingIndex(weaponSibling + 2);
            if (art != null && art.glowShader != null) glowMaterial = new Material(art.glowShader) { name = "WeaponGlow" };
            if (art != null && art.fxShader != null) fxMaterial = new Material(art.fxShader) { name = "WeaponFx" };
            glow.material = glowMaterial;
            element.material = fxMaterial;
            element.uv1 = true;
            Hide();
        }

        /// <summary>Đặt vũ khí (mã <c>.meta</c> = tấm + 99) và số hiệu ứng (<see cref="WeaponFx.Code"/>); 0 là tắt.</summary>
        public void Set(int weaponMeta, int fxCode)
        {
            code = fxCode;
            sheet = art != null && fxCode != 0 ? art.Sheet(weaponMeta) : null;
            weapon = sheet != null ? art.Find(weaponMeta) : null;
            if (sheet == null || WeaponFx.TierOf(code) == 0) Hide();
        }

        public void Hide()
        {
            glow.Clear();
            element.Clear();
        }

        /// <summary>Huỷ hai Material tạo bằng <c>new</c> (Unity không tự giải phóng theo GameObject); gọi từ CharacterRig khi khung bị huỷ.</summary>
        public void Release(System.Action<Object> free)
        {
            if (glowMaterial != null) free(glowMaterial);
            if (fxMaterial != null) free(fxMaterial);
        }

        // Bộ đệm dùng lại mỗi khung hình (PlaceFx chạy ~37 lần/giây mỗi nhân vật); FxQuad chép ra mảng riêng của nó.
        static readonly Vector2[] cornerBuf = new Vector2[4], uvBuf = new Vector2[4], posBuf = new Vector2[4], nearBuf = new Vector2[4];
        static readonly int[] rectBuf = new int[4];
        static readonly int NearTexId = Shader.PropertyToID("_NearTex"), NearRectId = Shader.PropertyToID("_NearRect"),
            EdgeId = Shader.PropertyToID("_Edge");

        /// <summary>
        /// Vẽ cho khung vũ khí <paramref name="sub"/> đặt ở (<paramref name="dx"/>, <paramref name="dy"/>) cỡ
        /// <paramref name="w"/> × <paramref name="h"/> (điểm ảnh khung chung), lúc <paramref name="seconds"/>.
        /// </summary>
        public void Place(int sub, float dx, float dy, int w, int h, double seconds)
        {
            int tier = WeaponFx.TierOf(code);
            if (sheet == null || weapon == null || tier == 0 || sub < 0 || sub >= sheet.subs.Count)
            {
                Hide();
                return;
            }
            WfxSub s = sheet.subs[sub];
            // Quầng: ô glow của khung = khung vũ khí nới glowPad mỗi phía, tô màu bậc, độ đục có nhịp.
            if (weapon.glow != null && glowMaterial != null && s.glow[2] > 0)
            {
                uint rgb = WeaponFx.TierColors[tier];
                float alpha = WeaponFx.GlowAlpha(tier, (int)(seconds * WeaponFx.PulseFps));
                var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)Mathf.RoundToInt(alpha * 255));
                float gx = dx - sheet.glowPad, gy = dy - sheet.glowPad;
                glow.texture = weapon.glow;
                glow.SetQuad(Corners(gx, gy, s.glow[2], s.glow[3], null, cornerBuf), Uv(weapon.glow, s.glow, uvBuf), null, color);
            }
            else glow.Clear();

            int e = WeaponFx.ElementOf(code);
            Texture2D page = e >= 0 && e < WeaponFx.Elements.Length ? weapon.Page(WeaponFx.Elements[e]) : null;
            int loopFrame = (int)(seconds * WeaponFx.LoopFps);
            if (page == null || weapon.near == null || fxMaterial == null
                || !sheet.TryFrame(WeaponFx.Elements[e], tier, sub, loopFrame, out WfxFrame f))
            {
                element.Clear();
                return;
            }
            // Khung loop vẽ theo toạ độ khung 0 rồi biến đổi affine sang khung này; khung smear đã ở toạ độ khung này.
            float[] affine = s.smear ? null : s.affine;
            Vector2[] local = Corners(f.ox, f.oy, f.w, f.h, affine, cornerBuf);
            Vector2[] pos = posBuf, near = nearBuf;
            float nw = weapon.near.width, nh = weapon.near.height;
            for (int i = 0; i < 4; i++)
            {
                pos[i] = new Vector2(dx + local[i].x, dy + local[i].y);
                // Ảnh độ gần của khung = khung vũ khí nới nearPad mỗi phía; toạ độ ảnh y xuống, UV Unity y lên.
                float px = s.near[0] + sheet.nearPad + local[i].x, py = s.near[1] + sheet.nearPad + local[i].y;
                near[i] = new Vector2(px / nw, 1 - py / nh);
            }
            fxMaterial.SetTexture(NearTexId, weapon.near);
            fxMaterial.SetVector(NearRectId, new Vector4(s.near[0] / nw, 1 - (s.near[1] + s.near[3]) / nh,
                (s.near[0] + s.near[2]) / nw, 1 - s.near[1] / nh));
            fxMaterial.SetFloat(EdgeId, WeaponFx.Edge(sheet.reach[tier], sheet.nearStep));
            element.texture = page;
            rectBuf[0] = f.x; rectBuf[1] = f.y; rectBuf[2] = f.w; rectBuf[3] = f.h;
            element.SetQuad(pos, Uv(page, rectBuf, uvBuf), near, Color.white);
        }

        /// <summary>Bốn góc (trên-trái, trên-phải, dưới-phải, dưới-trái) của chữ nhật, qua affine 2 × 3 nếu có, ghi vào <paramref name="c"/>.</summary>
        static Vector2[] Corners(float x, float y, float w, float h, float[] a, Vector2[] c)
        {
            c[0] = new Vector2(x, y); c[1] = new Vector2(x + w, y); c[2] = new Vector2(x + w, y + h); c[3] = new Vector2(x, y + h);
            if (a != null)
                for (int i = 0; i < 4; i++)
                    c[i] = new Vector2(a[0] * c[i].x + a[1] * c[i].y + a[2], a[3] * c[i].x + a[4] * c[i].y + a[5]);
            return c;
        }

        static Vector2[] Uv(Texture t, int[] r, Vector2[] uv)
        {
            float u0 = r[0] / (float)t.width, u1 = (r[0] + r[2]) / (float)t.width;
            float v1 = 1 - r[1] / (float)t.height, v0 = 1 - (r[1] + r[3]) / (float)t.height;
            uv[0] = new Vector2(u0, v1); uv[1] = new Vector2(u1, v1); uv[2] = new Vector2(u1, v0); uv[3] = new Vector2(u0, v0);
            return uv;
        }

        /// <summary>Một tứ giác bất kỳ của uGUI với UV0 (trang hiệu ứng) và UV1 (ảnh độ gần), toạ độ khung chung × zoom.</summary>
        sealed class FxQuad : MaskableGraphic
        {
            public Texture texture;
            public bool uv1;
            // Mảng riêng của quad (SetQuad chép vào): bộ đệm của WeaponFxView dùng chung giữa các quad.
            readonly Vector2[] pos = new Vector2[4], uv = new Vector2[4], nearUv = new Vector2[4];
            bool shown, hasNear;
            Texture lastTexture;
            Color32 tint;

            public static FxQuad Create(string name, RectTransform parent)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(FxQuad));
                var q = go.GetComponent<FxQuad>();
                RectTransform rt = q.rectTransform;
                rt.SetParent(parent, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = parent.sizeDelta;
                q.raycastTarget = false;
                return q;
            }

            public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

            public void Clear()
            {
                if (!shown) return;
                shown = false;
                SetVerticesDirty();
            }

            public void SetQuad(Vector2[] corners, Vector2[] uvs, Vector2[] near, Color32 color)
            {
                System.Array.Copy(corners, pos, 4);
                System.Array.Copy(uvs, uv, 4);
                hasNear = near != null;
                if (hasNear) System.Array.Copy(near, nearUv, 4);
                tint = color;
                shown = true;
                Canvas c = canvas;
                if (uv1 && c != null) c.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
                // Material chỉ cần làm bẩn khi đổi trang ảnh; thông số shader đặt thẳng lên Material dùng chung của quad.
                if (texture != lastTexture)
                {
                    lastTexture = texture;
                    SetMaterialDirty();
                }
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (!shown) return;
                // Khung chung dùng điểm ảnh, y xuống; rect của FxQuad cùng cỡ canvas của rig, gốc ở góc trên-trái.
                float z = rectTransform.parent is RectTransform p && p.sizeDelta.x > 0 ? p.sizeDelta.x / SpriteMeta.CanvasWidth : 1f;
                for (int i = 0; i < 4; i++)
                {
                    var v = UIVertex.simpleVert;
                    v.position = new Vector3(pos[i].x * z, -pos[i].y * z);
                    v.color = tint;
                    v.uv0 = uv[i];
                    if (hasNear) v.uv1 = nearUv[i];
                    vh.AddVert(v);
                }
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(2, 3, 0);
            }
        }
    }
}
