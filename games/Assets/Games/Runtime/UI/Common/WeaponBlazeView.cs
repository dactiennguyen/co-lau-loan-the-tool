using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Games.UI
{
    /// <summary>
    /// Hiệu ứng vũ khí +17…+20, vẽ thêm quanh hiệu ứng +16 (<see cref="WeaponFxView"/>): sau người là ánh sét, quầng, lửa, viền sáng
    /// và vầng chém; trước người là vệt sáng, tàn lửa và tia sét. docs/app/character-sprites.md#vũ-khí-17-20
    /// </summary>
    sealed class WeaponBlazeView
    {
        readonly WeaponBlazeArt _art;
        readonly CharacterFxArt _pages;
        readonly RectTransform _backRoot, _frontRoot;
        readonly BlazeMesh _back, _rim, _crescent, _band, _front;
        readonly Material _blazeMaterial, _rimMaterial;
        readonly WeaponBolts _bolts = new WeaponBolts();
        BlazeWeapon _weapon;
        WfxSheet _sheet;
        Texture2D _near;
        BlazeStage _stage;
        WeaponBlazeViewSpec.Palette _palette;
        Texture2D _wave;
        long _slashAt = long.MinValue;
        int _motion = -1, _step = -1;

        public WeaponBlazeView(RectTransform canvas, WeaponBlazeArt art, CharacterFxArt pages, float zoom, int bodySibling)
        {
            _art = art;
            _pages = pages;
            _blazeMaterial = new Material(art.blazeShader) { name = "WeaponBlaze" };
            _rimMaterial = new Material(art.rimShader) { name = "WeaponRim" };
            _backRoot = Root("WeaponBlazeBack", canvas);
            _frontRoot = Root("WeaponBlazeFront", canvas);
            _back = BlazeMesh.Create("Flames", _backRoot, zoom, _blazeMaterial);
            _rim = BlazeMesh.Create("Rim", _backRoot, zoom, _rimMaterial);
            _crescent = BlazeMesh.Create("Crescent", _backRoot, zoom, null);
            _band = BlazeMesh.Create("Band", _frontRoot, zoom, _rimMaterial);
            _front = BlazeMesh.Create("Sparks", _frontRoot, zoom, _blazeMaterial);
            _backRoot.SetSiblingIndex(bodySibling);
        }

        /// <summary>Đặt nhóm trước người ngay trên lớp hiệu ứng cuối của vũ khí (dưới hào quang).</summary>
        public void PlaceFront(int sibling) => _frontRoot.SetSiblingIndex(sibling);

        static RectTransform Root(string name, RectTransform canvas)
        {
            RectTransform rt = UiKit.Node(name, canvas);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = canvas.sizeDelta;
            return rt;
        }

        public void Set(int weaponMeta, int fxCode)
        {
            _stage = WeaponFx.Blaze(fxCode);
            _weapon = _stage != BlazeStage.None ? _art.Find(weaponMeta) : null;
            _sheet = _weapon != null ? _pages.Sheet(weaponMeta) : null;
            _near = _sheet != null ? _pages.Find(weaponMeta)?.near : null;
            int element = Math.Max(0, WeaponFx.ElementOf(fxCode));
            _palette = WeaponBlazeViewSpec.Palettes[Math.Min(element, WeaponBlazeViewSpec.Palettes.Count - 1)];
            _wave = element < _art.crescents.Length ? _art.crescents[element] : null;
            _rimMaterial.SetColor(WeaponBlazeViewSpec.RimColorProperty, _palette.Rim);
            _rimMaterial.SetColor(WeaponBlazeViewSpec.WideColorProperty, _palette.Wide);
            _rimMaterial.SetColor(WeaponBlazeViewSpec.BandColorProperty, _palette.Band);
            if (_near == null) Hide();
        }

        public void Hide()
        {
            _back.Clear();
            _rim.Clear();
            _crescent.Clear();
            _band.Clear();
            _front.Clear();
            (_motion, _step, _slashAt) = (-1, -1, long.MinValue);
        }

        public void Release(Action<Object> free)
        {
            free(_blazeMaterial);
            free(_rimMaterial);
        }

        /// <summary>Vẽ lại một tick. (<paramref name="dx"/>, <paramref name="dy"/>) là góc khung vũ khí <paramref name="sub"/> trong khung nhân vật.</summary>
        public void Place(int motion, int step, int sub, float dx, float dy, long tick, bool winged)
        {
            float[] root = _weapon != null && sub >= 0 && sub < _weapon.Subs.Count ? _weapon.Subs[sub] : null;
            if (_near == null || root == null || sub >= _sheet.Subs.Count)
            {
                Hide();
                return;
            }
            float ago = SlashAge(motion, step, tick), time = WeaponBlaze.LoopTime(tick), size = WeaponBlaze.SizeOf(_sheet.Length);
            float fierce = WeaponBlaze.Fierce(ago), beat = .5f + .5f * Mathf.Sin(4 * Mathf.PI * time / WeaponBlazeSpec.LoopSeconds);
            float shift = motion == MotionSpec.SlashMotion ? WeaponBlazeSpec.SlashBodyShift[Mathf.Clamp(step, 0, WeaponBlazeSpec.SlashBodyShift.Count - 1)] : 0;
            var body = new Vector2(WeaponBlazeSpec.BodyX + shift, WeaponBlazeSpec.BodyY);
            _bolts.Build(_stage, time, ago, body.x, body.y, winged);

            _back.Begin();
            if (_stage >= BlazeStage.Sparks)
                Blob(_back, body, WeaponBlazeViewSpec.BodyLightX * (winged ? WeaponBlazeSpec.WingRing : 1), WeaponBlazeViewSpec.BodyLightY,
                    WeaponBlazeViewSpec.BodyLight, WeaponBlazeViewSpec.BodyLightRest + WeaponBlazeViewSpec.BodyLightFlash * _bolts.Flash, 0);
            Bolts(_back, behind: true);
            Halo(root, dx, dy, size, .85f + .15f * beat + .35f * fierce);
            Flames(root, dx, dy, size, time, fierce);
            _back.End();
            Rim(sub, dx, dy, .90f + .10f * beat);

            bool crescent = _stage >= BlazeStage.Crescent;
            if (crescent) Crescent(ago);
            else _crescent.Clear();
            if (crescent) Band(sub, dx, dy, time, size);
            else _band.Clear();

            _front.Begin();
            if (crescent) Impact(ago);
            Embers(root, dx, dy, size, time, crescent ? ago : -1);
            Bolts(_front, behind: false);
            _front.End();
        }

        /// <summary>Giây từ lúc giơ tay của nhát chém gần nhất, âm khi không có. Nhát mới tính từ lúc sang bước vung.</summary>
        float SlashAge(int motion, int step, long tick)
        {
            bool swing = motion == MotionSpec.SlashMotion && step >= 1;
            if (swing && !(_motion == MotionSpec.SlashMotion && _step >= 1)) _slashAt = tick - (long)Math.Round(WeaponBlaze.SlashAge(step) / WeaponBlazeSpec.TickSeconds);
            (_motion, _step) = (motion, step);
            if (_slashAt == long.MinValue) return -1;
            float ago = (tick - _slashAt) * WeaponBlazeSpec.TickSeconds;
            if (ago >= 0 && ago < WeaponBlazeSpec.SlashSeconds) return ago;
            _slashAt = long.MinValue;
            return -1;
        }

        void Halo(float[] root, float dx, float dy, float size, float strength)
        {
            for (int i = 0; i < WeaponBlazeViewSpec.HaloBlobs; i++)
            {
                float along = (i + .5f) / WeaponBlazeViewSpec.HaloBlobs, r = WeaponBlazeViewSpec.HaloRadius * (.4f + .6f * size);
                var at = new Vector2(dx + Mathf.Lerp(root[0], root[1], along), dy + WeaponBlaze.RootY(root, along) - 8 * size);
                Blob(_back, at, r, r, _palette.Halo, strength, 0);
            }
        }

        void Flames(float[] root, float dx, float dy, float size, float time, float fierce)
        {
            int count = WeaponBlaze.TongueCount(root);
            IReadOnlyList<float> rows = WeaponBlazeViewSpec.TongueRows;
            foreach (WeaponBlazeViewSpec.HeatBand band in _palette.Flame)
            {
                Color32 tint = band.Color;
                var look = new Vector4(band.From, band.Soft, 0, 0);
                for (int i = 0; i < count; i++)
                {
                    if (!WeaponBlaze.Tongue(root, i, count, size, time, fierce, out BlazeTongue t)) continue;
                    int last = -1;
                    foreach (float k in rows)
                    {
                        float half = t.HalfWidth(k), heat = t.Heat(k), x = dx + t.Middle(k), y = dy + t.Row(k);
                        int a = _back.Add(new Vector2(x - half, y), new Vector4(-1, 0, heat, 0), look, tint);
                        _back.Add(new Vector2(x + half, y), new Vector4(1, 0, heat, 0), look, tint);
                        if (last >= 0) _back.Join(last, a);
                        last = a;
                    }
                }
            }
        }

        void Rim(int sub, float dx, float dy, float strength)
        {
            _rim.Begin(_near);
            NearQuad(_rim, sub, dx, dy, null, new Vector4(0, 0, 1, 0), new Color(1, 1, 1, strength));
            _rim.End();
        }

        void Band(int sub, float dx, float dy, float time, float size)
        {
            _band.Begin(_near);
            WfxSub s = _sheet.Subs[sub];
            float at = s.Smear ? -9 : WeaponBlaze.BandAt(time), wide = WeaponBlazeSpec.BandWidth * (1 + .5f * (1 - size));
            NearQuad(_band, sub, dx, dy, s.Smear ? null : s.Affine, new Vector4(0, at, wide, 1), Color.white);
            _band.End();
        }

        /// <summary>Ô "độ gần" của khung; có <paramref name="affine"/> thì ghi chỗ dọc vũ khí (0 chuôi, 1 mũi) vào look.x.</summary>
        void NearQuad(BlazeMesh mesh, int sub, float dx, float dy, float[] affine, Vector4 look, Color tint)
        {
            int[] near = _sheet.Subs[sub].Near, first = _sheet.Subs[0].Near;
            float pad = _sheet.NearPad, w = near[2], h = near[3], length = Mathf.Max(1, first[2] - 2 * pad);
            float tw = _near.width, th = _near.height;
            float det = affine != null ? affine[0] * affine[4] - affine[1] * affine[3] : 0;
            int start = -1;
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 2; col++)
                {
                    float x = col * w - pad, y = row * h - pad;
                    if (Mathf.Abs(det) > 1e-4f)
                        look.x = 1 - (affine[4] * (x - affine[2]) - affine[1] * (y - affine[5])) / det / length;
                    int v = mesh.Add(new Vector2(dx + x, dy + y), new Vector4((near[0] + col * w) / tw, 1 - (near[1] + row * h) / th), look, tint);
                    if (start < 0) start = v;
                }
            mesh.Join(start, start + 2);
        }

        void Crescent(float ago)
        {
            if (_wave == null || ago <= WeaponBlazeSpec.CrescentFrom || ago >= WeaponBlazeSpec.CrescentTo)
            {
                _crescent.Clear();
                return;
            }
            float go = WeaponBlaze.Smooth(0, WeaponBlazeSpec.CrescentTo - WeaponBlazeSpec.CrescentFrom, ago - WeaponBlazeSpec.CrescentFrom);
            _crescent.Begin(_wave);
            int strips = WeaponBlazeViewSpec.CrescentStrips, last = -1;
            for (int i = 0; i <= strips; i++)
            {
                float v = i / (float)strips;
                Color32 tint = new Color(1, 1, 1, WeaponBlaze.CrescentAlpha(ago, v));
                int a = _crescent.Add(CrescentPoint(0, v, go), new Vector4(0, 1 - v), default, tint);
                _crescent.Add(CrescentPoint(1, v, go), new Vector4(1, 1 - v), default, tint);
                if (last >= 0) _crescent.Join(last, a);
                last = a;
            }
            _crescent.End();
        }

        Vector2 CrescentPoint(float u, float v, float go)
        {
            float height = WeaponBlazeSpec.CrescentHeight * _weapon.Reach * (1 + WeaponBlazeSpec.CrescentGrow * go);
            float width = _wave != null ? height * _wave.width / _wave.height : height;
            float x = (u - WeaponBlazeSpec.CrescentPivotX) * width, y = (v - .5f) * height, r = WeaponBlazeSpec.CrescentTurn * Mathf.Deg2Rad;
            Vector2 at = Reached(WeaponBlazeSpec.CrescentX, WeaponBlazeSpec.CrescentY);
            return new Vector2(at.x - WeaponBlazeSpec.CrescentTravel * _weapon.Reach * go + x * Mathf.Cos(r) - y * Mathf.Sin(r),
                at.y + x * Mathf.Sin(r) + y * Mathf.Cos(r));
        }

        Vector2 Reached(float x, float y) => new Vector2(WeaponBlazeSpec.HandX + (x - WeaponBlazeSpec.HandX) * _weapon.Reach,
            WeaponBlazeSpec.HandY + (y - WeaponBlazeSpec.HandY) * _weapon.Reach);

        void Impact(float ago)
        {
            float a = (ago - WeaponBlazeSpec.ImpactFrom) / WeaponBlazeSpec.ImpactSeconds;
            if (a <= 0 || a >= 1) return;
            Vector2 at = Reached(WeaponBlazeSpec.ImpactX, WeaponBlazeSpec.ImpactY);
            float r = 105 * _weapon.Reach * (.45f + a);
            Blob(_front, at, r, r, _palette.Impact, Mathf.Pow(1 - a, 1.5f), 1);
            float ray = _weapon.Reach * (35 + 75 * Mathf.Pow(a, .6f));
            for (int i = 0; i < WeaponBlazeViewSpec.ImpactRays; i++)
            {
                float turn = .3f + i * 2 * Mathf.PI / WeaponBlazeViewSpec.ImpactRays, reach = ray * (i % 2 == 0 ? 1 : .6f);
                var d = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                Streak(_front, at, at + d * reach, 3 * (1 - a) + 1, _palette.Impact, .7f * Mathf.Pow(1 - a, 1.3f));
            }
        }

        void Embers(float[] root, float dx, float dy, float size, float time, float ago)
        {
            var r = new BlazeRandom(7);
            for (int i = 0; i < WeaponBlazeViewSpec.Embers; i++)
            {
                float turns = 1 + (int)(r.Next() * 2), u = (time / (WeaponBlazeSpec.LoopSeconds / turns) + r.Next()) % 1, along = r.Next(), wave = r.Next(), side = r.Next(), big = r.Next();
                float x = dx + Mathf.Lerp(root[0], root[1], along) + 13 * Mathf.Sin(2 * Mathf.PI * (u * (1 + wave) + side)) * u + (big - .5f) * 14;
                float y = dy + WeaponBlaze.RootY(root, along) - 8 - u * (54 + 46 * wave) * size;
                Ember(new Vector2(x, y), (4.5f + 3.5f * big) * (.5f + .5f * size) * Mathf.Sin(Mathf.PI * Mathf.Min(1, u * 1.05f + .05f)) * (1 - .5f * u), Vector2.up);
            }
            float a = ago - .08f;
            if (a <= 0 || a > .8f) return;
            for (int i = 0; i < WeaponBlazeViewSpec.SlashEmbers; i++)
            {
                float along = r.Next(), push = r.Next(), stay = .40f + .35f * r.Next(), late = a - .10f * r.Next(), lean = r.Next(), big = r.Next();
                if (late <= 0 || late >= stay) continue;
                float edge = 2 * along - 1, u = .5f - .42f * Mathf.Sqrt(Mathf.Max(0, 1 - edge * edge));
                float turn = (150 + 75 * (along - .2f) + 60 * (lean - .5f)) * Mathf.Deg2Rad, speed = (130 + 300 * push) * _weapon.Reach, drag = Mathf.Exp(-late * 5);
                Vector2 from = CrescentPoint(u, .1f + .8f * along, 0), d = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                var v = new Vector2(d.x * speed * drag, d.y * speed * drag + 260 * late);
                Ember(from + d * (speed * (1 - drag) / 5) + new Vector2(0, 130 * late * late), (3.5f + 7 * big * big) * (1 - late * late / (stay * stay)) * (.4f + .6f * _weapon.Reach), v.normalized);
            }
        }

        void Ember(Vector2 at, float r, Vector2 along)
        {
            if (r < .4f) return;
            Blob(_front, at, r * 1.8f, r * 1.8f, _palette.Ember, .35f, 1);
            Streak(_front, at - along * r * 1.2f, at + along * r * 1.2f, r * .55f, _palette.Ember, 1);
        }

        /// <summary>Đốm tròn mềm.</summary>
        static void Blob(BlazeMesh mesh, Vector2 at, float rx, float ry, Color color, float strength, float add)
        {
            color.a = Mathf.Clamp01(color.a * strength);
            if (color.a < .004f) return;
            Color32 tint = color;
            var look = new Vector4(WeaponBlazeViewSpec.SoftMiddle, WeaponBlazeViewSpec.SoftHalf, add, 0);
            int a = mesh.Add(at + new Vector2(-rx, -ry), new Vector4(-1, -1, 1, 0), look, tint);
            mesh.Add(at + new Vector2(rx, -ry), new Vector4(1, -1, 1, 0), look, tint);
            int b = mesh.Add(at + new Vector2(-rx, ry), new Vector4(-1, 1, 1, 0), look, tint);
            mesh.Add(at + new Vector2(rx, ry), new Vector4(1, 1, 1, 0), look, tint);
            mesh.Join(a, b);
        }

        /// <summary>Hạt thuôn hai đầu, lõi trắng.</summary>
        static void Streak(BlazeMesh mesh, Vector2 from, Vector2 to, float half, Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            Color32 tint = color;
            Vector2 d = (to - from).normalized, n = new Vector2(-d.y, d.x) * half;
            var look = new Vector4(.22f, .22f, .35f, 0);
            int a = mesh.Add(from - n, new Vector4(-1, -1, 1, .34f), look, tint);
            mesh.Add(from + n, new Vector4(1, -1, 1, .34f), look, tint);
            int b = mesh.Add(to - n, new Vector4(-1, 1, 1, .34f), look, tint);
            mesh.Add(to + n, new Vector4(1, 1, 1, .34f), look, tint);
            mesh.Join(a, b);
        }

        void Bolts(BlazeMesh mesh, bool behind)
        {
            for (int i = 0; i < _bolts.Count; i++)
                if (_bolts[i].Behind == behind) BoltGlow(mesh, _bolts[i]);
            for (int i = 0; i < _bolts.Count; i++)
                if (_bolts[i].Behind == behind) BoltLine(mesh, _bolts[i]);
        }

        static void BoltGlow(BlazeMesh mesh, BoltRun run)
        {
            Color glow = WeaponBlazeViewSpec.BoltGlow;
            var look = new Vector4(WeaponBlazeViewSpec.SoftMiddle, WeaponBlazeViewSpec.SoftHalf, 0, 0);
            int last = -1, end = run.Count - 1, step = WeaponBlazeViewSpec.BoltGlowStep;
            for (int i = 0; i <= end; i += step)
            {
                Vector2 n = Normal(run, i, step) * WeaponBlazeViewSpec.BoltGlowRadius;
                float v = i / (float)end, heat = Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(v * 4, (1 - v) * 3)));
                glow.a = WeaponBlazeViewSpec.BoltGlow.a * run.Light[i];
                var at = new Vector2(run.X[i], run.Y[i]);
                int a = mesh.Add(at - n, new Vector4(-1, 0, heat, 0), look, glow);
                mesh.Add(at + n, new Vector4(1, 0, heat, 0), look, glow);
                if (last >= 0) mesh.Join(last, a);
                last = a;
            }
        }

        static void BoltLine(BlazeMesh mesh, BoltRun run)
        {
            Color edge = WeaponBlazeViewSpec.Bolt;
            var look = new Vector4(.16f, .16f, 0, 0);
            int last = -1;
            for (int i = 0; i < run.Count; i++)
            {
                float w = run.Width[i];
                float full = w + WeaponBlazeViewSpec.BoltEdge * (WeaponBlazeViewSpec.BoltEdgeFloor + (1 - WeaponBlazeViewSpec.BoltEdgeFloor) * Mathf.Min(1, w / WeaponBlazeViewSpec.BoltFullWidth));
                Vector2 n = Normal(run, i, 1) * (full / 2), at = new Vector2(run.X[i], run.Y[i]);
                edge.a = run.Light[i];
                float core = Mathf.Max(.02f, w / full);
                int a = mesh.Add(at - n, new Vector4(-1, 0, 1, core), look, edge);
                mesh.Add(at + n, new Vector4(1, 0, 1, core), look, edge);
                if (last >= 0) mesh.Join(last, a);
                last = a;
            }
        }

        /// <summary>Pháp tuyến ở điểm i, dài ra ở góc gãy (tối đa 1,6 lần) để nét không bị thắt.</summary>
        static Vector2 Normal(BoltRun run, int i, int step)
        {
            int a = Mathf.Max(0, i - step), b = Mathf.Min(run.Count - 1, i + step);
            var at = new Vector2(run.X[i], run.Y[i]);
            Vector2 before = (at - new Vector2(run.X[a], run.Y[a])).normalized, after = (new Vector2(run.X[b], run.Y[b]) - at).normalized;
            if (a == i) before = after;
            if (b == i) after = before;
            Vector2 along = before + after;
            if (along.sqrMagnitude < 1e-4f) along = before;
            along.Normalize();
            var n = new Vector2(-along.y, along.x);
            float cos = Mathf.Abs(Vector2.Dot(n, new Vector2(-before.y, before.x)));
            return n / Mathf.Max(.62f, cos);
        }
    }
}
