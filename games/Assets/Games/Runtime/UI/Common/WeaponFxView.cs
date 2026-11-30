using Games.Core.Art;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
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
            element.transform.SetSiblingIndex(weaponSibling + WeaponFxViewSpec.ElementSiblingOffset);
            if (art != null && art.glowShader != null) glowMaterial = new Material(art.glowShader) { name = "WeaponGlow" };
            if (art != null && art.fxShader != null) fxMaterial = new Material(art.fxShader) { name = "WeaponFx" };
            glow.material = glowMaterial;
            element.material = fxMaterial;
            element.uv1 = true;
            Hide();
        }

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

        public void Release(System.Action<Object> free)
        {
            if (glowMaterial != null) free(glowMaterial);
            if (fxMaterial != null) free(fxMaterial);
        }

        static readonly Vector2[] cornerBuf = new Vector2[4], uvBuf = new Vector2[4], posBuf = new Vector2[4], nearBuf = new Vector2[4];
        static readonly int[] rectBuf = new int[4];
        static readonly int NearTexId = Shader.PropertyToID(WeaponFxViewSpec.NearTexProperty), NearRectId = Shader.PropertyToID(WeaponFxViewSpec.NearRectProperty),
            EdgeId = Shader.PropertyToID(WeaponFxViewSpec.EdgeProperty);

        public void Place(int sub, float dx, float dy, int w, int h, double seconds)
        {
            int tier = WeaponFx.TierOf(code);
            if (sheet == null || weapon == null || tier == 0 || sub < 0 || sub >= sheet.subs.Count)
            {
                Hide();
                return;
            }
            WfxSub s = sheet.subs[sub];
            if (weapon.glow != null && glowMaterial != null && s.glow[2] > 0)
            {
                uint rgb = WeaponFxSpec.TierColors[tier];
                float alpha = WeaponFx.GlowAlpha(tier, (int)(seconds * WeaponFxSpec.PulseFps));
                var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)Mathf.RoundToInt(alpha * 255));
                float gx = dx - sheet.glowPad, gy = dy - sheet.glowPad;
                glow.texture = weapon.glow;
                glow.SetQuad(Corners(gx, gy, s.glow[2], s.glow[3], null, cornerBuf), Uv(weapon.glow, s.glow, uvBuf), null, color);
            }
            else glow.Clear();

            int e = WeaponFx.ElementOf(code);
            Texture2D page = e >= 0 && e < WeaponFxSpec.Elements.Length ? weapon.Page(WeaponFxSpec.Elements[e]) : null;
            int loopFrame = (int)(seconds * WeaponFxSpec.LoopFps);
            if (page == null || weapon.near == null || fxMaterial == null
                || !sheet.TryFrame(WeaponFxSpec.Elements[e], tier, sub, loopFrame, out WfxFrame f))
            {
                element.Clear();
                return;
            }
            float[] affine = s.smear ? null : s.affine;
            Vector2[] local = Corners(f.ox, f.oy, f.w, f.h, affine, cornerBuf);
            Vector2[] pos = posBuf, near = nearBuf;
            float nw = weapon.near.width, nh = weapon.near.height;
            for (int i = 0; i < 4; i++)
            {
                pos[i] = new Vector2(dx + local[i].x, dy + local[i].y);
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

        sealed class FxQuad : MaskableGraphic
        {
            public Texture texture;
            public bool uv1;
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
                float z = rectTransform.parent is RectTransform p && p.sizeDelta.x > 0 ? p.sizeDelta.x / SpriteSpec.CanvasWidth : 1f;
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
