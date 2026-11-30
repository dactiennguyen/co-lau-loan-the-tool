using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    sealed class WeaponFxView
    {
        readonly CharacterFxArt _art;
        readonly FxQuad _glow, _element, _starDot, _starRay, _starGlint;
        readonly Material _glowMaterial, _fxMaterial, _starMaterial;
        WfxSheet _sheet;
        CharacterFxArt.Weapon _weapon;
        int _code;

        static Texture2D _dotTexture, _rayTexture;

        public WeaponFxView(RectTransform canvas, CharacterFxArt art, int weaponSibling)
        {
            _art = art;
            _glow = FxQuad.Create("WeaponGlow", canvas);
            _element = FxQuad.Create("WeaponFx", canvas);
            _starDot = FxQuad.Create("WeaponStarHalo", canvas);
            _starRay = FxQuad.Create("WeaponStarRays", canvas);
            _starGlint = FxQuad.Create("WeaponStarGlint", canvas);
            _glow.transform.SetSiblingIndex(weaponSibling);
            _element.transform.SetSiblingIndex(weaponSibling + WeaponFxViewSpec.ElementSiblingOffset);
            int star = weaponSibling + WeaponFxViewSpec.ElementSiblingOffset + 1;
            _starDot.transform.SetSiblingIndex(star);
            _starRay.transform.SetSiblingIndex(star + 1);
            _starGlint.transform.SetSiblingIndex(star + 2);
            if (art != null && art.glowShader != null) _glowMaterial = new Material(art.glowShader) { name = "WeaponGlow" };
            if (art != null && art.fxShader != null) _fxMaterial = new Material(art.fxShader) { name = "WeaponFx" };
            if (art != null && art.starShader != null) _starMaterial = new Material(art.starShader) { name = "WeaponStar" };
            _glow.material = _glowMaterial;
            _element.material = _fxMaterial;
            _starDot.material = _starRay.material = _starGlint.material = _starMaterial;
            _element.uv1 = true;
            Hide();
        }

        public void Set(int weaponMeta, int fxCode)
        {
            _code = fxCode;
            _sheet = _art != null && fxCode != 0 ? _art.Sheet(weaponMeta) : null;
            _weapon = _sheet != null ? _art.Find(weaponMeta) : null;
            if (_sheet == null || WeaponFx.TierOf(_code) == 0) Hide();
        }

        public void Hide()
        {
            _glow.Clear();
            _element.Clear();
            HideStar();
        }

        void HideStar()
        {
            _starDot.Clear();
            _starRay.Clear();
            _starGlint.Clear();
        }

        public void Release(System.Action<Object> free)
        {
            if (_glowMaterial != null) free(_glowMaterial);
            if (_fxMaterial != null) free(_fxMaterial);
            if (_starMaterial != null) free(_starMaterial);
        }

        static readonly Vector2[] CornerBuf = new Vector2[4], UvBuf = new Vector2[4], PosBuf = new Vector2[4], NearBuf = new Vector2[4];
        static readonly Vector2[] FullUv = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) };
        static readonly int[] RectBuf = new int[4];
        static readonly int NearTexId = Shader.PropertyToID(WeaponFxViewSpec.NearTexProperty), NearRectId = Shader.PropertyToID(WeaponFxViewSpec.NearRectProperty),
            EdgeId = Shader.PropertyToID(WeaponFxViewSpec.EdgeProperty);

        public void Place(int sub, float dx, float dy, int w, int h, double seconds, bool mirrored)
        {
            int tier = WeaponFx.TierOf(_code);
            if (_sheet == null || _weapon == null || tier == 0 || sub < 0 || sub >= _sheet.Subs.Count)
            {
                Hide();
                return;
            }
            WfxSub s = _sheet.Subs[sub];
            if (_weapon.glow != null && _glowMaterial != null && s.Glow[2] > 0)
            {
                uint rgb = WeaponFxSpec.TierColors[tier];
                float alpha = WeaponFx.GlowAlpha(tier, (int)(seconds * WeaponFxSpec.PulseFps));
                float gx = dx - _sheet.GlowPad, gy = dy - _sheet.GlowPad;
                _glow.texture = _weapon.glow;
                _glow.SetQuad(Corners(gx, gy, s.Glow[2], s.Glow[3], null, CornerBuf), Uv(_weapon.glow, s.Glow, UvBuf), null, Tint(rgb, alpha));
            }
            else _glow.Clear();

            PlaceElement(s, sub, tier, dx, dy, seconds);
            PlaceStar(s, dx, dy, seconds, mirrored);
        }

        void PlaceElement(WfxSub s, int sub, int tier, float dx, float dy, double seconds)
        {
            int e = WeaponFx.ElementOf(_code);
            Texture2D page = e >= 0 && e < WeaponFxSpec.Elements.Length ? _weapon.Page(WeaponFxSpec.Elements[e]) : null;
            int loopFrame = (int)(seconds * WeaponFxSpec.LoopFps);
            if (page == null || _weapon.near == null || _fxMaterial == null
                || !_sheet.TryFrame(WeaponFxSpec.Elements[e], tier, sub, loopFrame, out WfxFrame f))
            {
                _element.Clear();
                return;
            }
            float[] affine = s.Smear ? null : s.Affine;
            Vector2[] local = Corners(f.Ox, f.Oy, f.W, f.H, affine, CornerBuf);
            Vector2[] pos = PosBuf, near = NearBuf;
            float nw = _weapon.near.width, nh = _weapon.near.height;
            for (int i = 0; i < 4; i++)
            {
                pos[i] = new Vector2(dx + local[i].x, dy + local[i].y);
                float px = s.Near[0] + _sheet.NearPad + local[i].x, py = s.Near[1] + _sheet.NearPad + local[i].y;
                near[i] = new Vector2(px / nw, 1 - py / nh);
            }
            _fxMaterial.SetTexture(NearTexId, _weapon.near);
            _fxMaterial.SetVector(NearRectId, new Vector4(s.Near[0] / nw, 1 - (s.Near[1] + s.Near[3]) / nh,
                (s.Near[0] + s.Near[2]) / nw, 1 - s.Near[1] / nh));
            _fxMaterial.SetFloat(EdgeId, WeaponFx.Edge(_sheet.Reach[tier], _sheet.NearStep));
            _element.texture = page;
            RectBuf[0] = f.X; RectBuf[1] = f.Y; RectBuf[2] = f.W; RectBuf[3] = f.H;
            _element.SetQuad(pos, Uv(page, RectBuf, UvBuf), near, Color.white);
        }

        void PlaceStar(WfxSub s, float dx, float dy, double seconds, bool mirrored)
        {
            WfxStar star = _sheet.Star;
            Sprite glint = _art.glint;
            if (!WeaponFx.Flash(_code) || star == null || s.Flash == null || s.Flash.Length == 0 || glint == null || _starMaterial == null)
            {
                HideStar();
                return;
            }
            EnsureStarTextures();
            _starDot.texture = _dotTexture;
            _starRay.texture = _rayTexture;
            _starGlint.texture = glint.texture;
            _starDot.Begin();
            _starRay.Begin();
            _starGlint.Begin();
            Rect gr = glint.textureRect;
            float tw = glint.texture.width, th = glint.texture.height;
            var glintUv = new[]
            {
                new Vector2(gr.xMin / tw, gr.yMax / th), new Vector2(gr.xMax / tw, gr.yMax / th),
                new Vector2(gr.xMax / tw, gr.yMin / th), new Vector2(gr.xMin / tw, gr.yMin / th),
            };
            float time = WeaponFx.StarTime(seconds), unit = _sheet.ArtScale, spin = mirrored ? -1f : 1f;
            Color32 halo = Tint(star.HaloOf(WeaponFx.ElementOf(_code)), 1), rays = Tint(star.Rgb, 1);
            foreach (WfxFlash pt in s.Flash)
            {
                float phase = WeaponFx.StarPhase(time, pt.Delay, star.Period, star.Duration);
                if (!(phase > 0)) continue;
                float pulse = WeaponFx.StarPulse(phase);
                float size = WeaponFx.StarSize(star.Size, pt.Scale, pulse);
                float turn = WeaponFx.StarTurn(phase, star) * spin;
                float ray = WeaponFx.StarRayLength(size, star, pt.Scale);
                var center = new Vector2(dx + pt.X, dy + pt.Y);
                halo.a = WeaponFx.Alpha8(WeaponFx.StarDotAlpha(pulse));
                _starDot.AddQuad(Box(center, size * unit, size * unit, 0, CornerBuf), FullUv, halo);
                rays.a = WeaponFx.Alpha8(WeaponFx.StarRayAlpha(pulse));
                float half = WeaponStarSpec.RayThickness / 2 * unit;
                _starRay.AddQuad(Box(center, ray / 2 * unit, half, turn, CornerBuf), FullUv, rays);
                _starRay.AddQuad(Box(center, ray / 2 * unit, half, turn + WeaponStarSpec.CrossTurnDeg * spin, CornerBuf), FullUv, rays);
                rays.a = WeaponFx.Alpha8(pulse);
                _starGlint.AddQuad(Box(center, size / 2 * unit, size / 2 * unit, turn, CornerBuf), glintUv, rays);
            }
            _starDot.End();
            _starRay.End();
            _starGlint.End();
        }

        static void EnsureStarTextures()
        {
            if (_dotTexture == null) _dotTexture = AlphaTexture("WeaponStarDot", WeaponStarSpec.DotTexSize, WeaponStarSpec.DotTexSize, WeaponFx.StarDot);
            if (_rayTexture == null) _rayTexture = AlphaTexture("WeaponStarRay", WeaponStarSpec.RayTexWidth, WeaponStarSpec.RayTexHeight, WeaponFx.StarRay);
        }

        static Texture2D AlphaTexture(string name, int w, int h, System.Func<int, int, float> value)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[(h - 1 - y) * w + x] = new Color32(255, 255, 255, WeaponFx.Alpha8(value(x, y)));
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static Color32 Tint(uint rgb, float alpha) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, WeaponFx.Alpha8(alpha));

        static Vector2[] Box(Vector2 c, float hx, float hy, float degrees, Vector2[] o)
        {
            float r = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(r), sin = Mathf.Sin(r);
            o[0] = new Vector2(-hx, -hy); o[1] = new Vector2(hx, -hy); o[2] = new Vector2(hx, hy); o[3] = new Vector2(-hx, hy);
            for (int i = 0; i < 4; i++)
                o[i] = new Vector2(c.x + o[i].x * cos + o[i].y * sin, c.y - o[i].x * sin + o[i].y * cos);
            return o;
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
            struct Quad
            {
                public Vector2 P0, P1, P2, P3, U0, U1, U2, U3, N0, N1, N2, N3;
                public Color32 Tint;
                public bool HasNear;
            }

            public Texture texture;
            public bool uv1;
            readonly List<Quad> _quads = new List<Quad>();
            bool _shown;
            Texture _lastTexture;

            public static FxQuad Create(string name, RectTransform parent)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(FxQuad));
                FxQuad q = go.GetComponent<FxQuad>();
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
                if (!_shown) return;
                _shown = false;
                _quads.Clear();
                SetVerticesDirty();
            }

            public void Begin() => _quads.Clear();

            public void AddQuad(Vector2[] corners, Vector2[] uvs, Color32 color, Vector2[] near = null)
            {
                _quads.Add(new Quad
                {
                    P0 = corners[0], P1 = corners[1], P2 = corners[2], P3 = corners[3],
                    U0 = uvs[0], U1 = uvs[1], U2 = uvs[2], U3 = uvs[3],
                    N0 = near?[0] ?? default, N1 = near?[1] ?? default, N2 = near?[2] ?? default, N3 = near?[3] ?? default,
                    Tint = color,
                    HasNear = near != null,
                });
            }

            public void End()
            {
                if (_quads.Count == 0)
                {
                    Clear();
                    return;
                }
                _shown = true;
                Canvas c = canvas;
                if (uv1 && c != null) c.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
                if (texture != _lastTexture)
                {
                    _lastTexture = texture;
                    SetMaterialDirty();
                }
                SetVerticesDirty();
            }

            public void SetQuad(Vector2[] corners, Vector2[] uvs, Vector2[] near, Color32 color)
            {
                Begin();
                AddQuad(corners, uvs, color, near);
                End();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (!_shown) return;
                float z = rectTransform.parent is RectTransform p && p.sizeDelta.x > 0 ? p.sizeDelta.x / SpriteSpec.CanvasWidth : 1f;
                foreach (Quad q in _quads)
                {
                    int start = vh.currentVertCount;
                    Add(vh, q.P0, q.U0, q.N0, q, z);
                    Add(vh, q.P1, q.U1, q.N1, q, z);
                    Add(vh, q.P2, q.U2, q.N2, q, z);
                    Add(vh, q.P3, q.U3, q.N3, q, z);
                    vh.AddTriangle(start, start + 1, start + 2);
                    vh.AddTriangle(start + 2, start + 3, start);
                }
            }

            static void Add(VertexHelper vh, Vector2 pos, Vector2 uv, Vector2 near, Quad q, float z)
            {
                UIVertex v = UIVertex.simpleVert;
                v.position = new Vector3(pos.x * z, -pos.y * z);
                v.color = q.Tint;
                v.uv0 = uv;
                if (q.HasNear) v.uv1 = near;
                vh.AddVert(v);
            }
        }
    }
}
