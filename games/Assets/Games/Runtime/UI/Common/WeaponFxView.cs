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
        readonly FxQuad _glow, _element;
        readonly Material _glowMaterial, _fxMaterial;
        WfxSheet _sheet;
        CharacterFxArt.Weapon _weapon;
        int _code;

        public WeaponFxView(RectTransform canvas, CharacterFxArt art, int weaponSibling)
        {
            _art = art;
            _glow = FxQuad.Create("WeaponGlow", canvas);
            _element = FxQuad.Create("WeaponFx", canvas);
            _glow.transform.SetSiblingIndex(weaponSibling);
            _element.transform.SetSiblingIndex(weaponSibling + WeaponFxViewSpec.ElementSiblingOffset);
            if (art != null && art.glowShader != null) _glowMaterial = new Material(art.glowShader) { name = "WeaponGlow" };
            if (art != null && art.fxShader != null) _fxMaterial = new Material(art.fxShader) { name = "WeaponFx" };
            _glow.material = _glowMaterial;
            _element.material = _fxMaterial;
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
        }

        public void Release(System.Action<Object> free)
        {
            if (_glowMaterial != null) free(_glowMaterial);
            if (_fxMaterial != null) free(_fxMaterial);
        }

        static readonly Vector2[] CornerBuf = new Vector2[4], UvBuf = new Vector2[4], PosBuf = new Vector2[4], NearBuf = new Vector2[4];
        static readonly int[] RectBuf = new int[4];
        static readonly int NearTexId = Shader.PropertyToID(WeaponFxViewSpec.NearTexProperty), NearRectId = Shader.PropertyToID(WeaponFxViewSpec.NearRectProperty),
            EdgeId = Shader.PropertyToID(WeaponFxViewSpec.EdgeProperty);

        public void Place(int sub, float dx, float dy, int w, int h, double seconds)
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
                var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)Mathf.RoundToInt(alpha * 255));
                float gx = dx - _sheet.GlowPad, gy = dy - _sheet.GlowPad;
                _glow.texture = _weapon.glow;
                _glow.SetQuad(Corners(gx, gy, s.Glow[2], s.Glow[3], null, CornerBuf), Uv(_weapon.glow, s.Glow, UvBuf), null, color);
            }
            else _glow.Clear();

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
            readonly Vector2[] _pos = new Vector2[4], _uv = new Vector2[4], _nearUv = new Vector2[4];
            bool _shown, _hasNear;
            Texture _lastTexture;
            Color32 _tint;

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
                SetVerticesDirty();
            }

            public void SetQuad(Vector2[] corners, Vector2[] uvs, Vector2[] near, Color32 color)
            {
                System.Array.Copy(corners, _pos, 4);
                System.Array.Copy(uvs, _uv, 4);
                _hasNear = near != null;
                if (_hasNear) System.Array.Copy(near, _nearUv, 4);
                _tint = color;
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

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (!_shown) return;
                float z = rectTransform.parent is RectTransform p && p.sizeDelta.x > 0 ? p.sizeDelta.x / SpriteSpec.CanvasWidth : 1f;
                for (int i = 0; i < 4; i++)
                {
                    UIVertex v = UIVertex.simpleVert;
                    v.position = new Vector3(_pos[i].x * z, -_pos[i].y * z);
                    v.color = _tint;
                    v.uv0 = _uv[i];
                    if (_hasNear) v.uv1 = _nearUv[i];
                    vh.AddVert(v);
                }
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(2, 3, 0);
            }
        }
    }
}
