using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using Games.Core.Pet;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    public class PetSmoothingTests
    {
        static MapLayout Floor(int rows = 8, int cols = 20, int ground = 6)
        {
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[ground * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static MobWalker Walker(int a, int speed, int dir) => new MobWalker { X = a, PrevX = a, Y = 400, PrevY = 400, Width = 82, Height = 61, Speed = speed, Dir = dir };

        static T WithView<T>(System.Func<MapView, T> body)
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                return body(new MapView(rt, map, null, null));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Mob_is_drawn_old_plus_the_eased_gap_and_jumps_over_96()
        {
            var lanes = new MobLanes(Floor(30, 60, 20));
            MobWalker w = Walker(1000, 6, MobSpec.Walker.DirRight);
            w.Record();
            w.Tick(lanes);
            Assert.AreEqual((1000, 1006), (w.PrevX, w.X));
            Assert.AreEqual(1000, w.X + PetSmoothing.Offset(w.PrevX, w.X, 0, PetSpec.Smooth.Limit), "α 0: còn ở chỗ cũ");
            Assert.AreEqual(1003, w.X + PetSmoothing.Offset(w.PrevX, w.X, 0.5f, PetSpec.Smooth.Limit));
            Assert.AreEqual(1006, w.X + PetSmoothing.Offset(w.PrevX, w.X, 1, PetSpec.Smooth.Limit));
            Assert.AreEqual(0, PetSmoothing.Offset(0, 97, 0.5f, PetSpec.Smooth.Limit), "lệch quá 96 thì vẽ ngay");
            WithView(view =>
            {
                Assume.That(view.Entities != null && view.Entities.Mobs.Count > 0);
                MapEntityLayer.MobView m = view.Entities.Mobs[0];
                m.Walker.Speed = 6;
                m.Walker.SpeedScale = 1;
                view.Entities.Tick();
                int a = m.Walker.X, prev = m.Walker.PrevX;
                view.Entities.Update(1, 0.5f);
                Assert.AreEqual(a + PetSmoothing.Offset(prev, a, 0.5f, PetSpec.Smooth.Limit), m.DrawnA);
                return 0;
            });
        }

        [Test]
        public void Smoothing_ignores_a_teleport_over_96()
        {
            Assert.AreEqual(0, PetSmoothing.Offset(0, 97, 0.5f, PetSpec.Smooth.Limit));
            Assert.AreEqual(-48, PetSmoothing.Offset(0, 96, 0.5f, PetSpec.Smooth.Limit));
        }

        static (List<float> raw, List<float> drawnX, List<float> drawnY) RunSmoothed(PlatformBody b, int frames, Func<int, (int dir, bool jump)> input)
        {
            var smooth = new PetSmoothing();
            b.AfterStep = () => smooth.Record(Mathf.RoundToInt(b.PrevX), Mathf.RoundToInt(b.PrevY), b.Steps);
            var raw = new List<float>();
            var xs = new List<float>();
            var ys = new List<float>();
            for (int f = 0; f < frames; f++)
            {
                (int dir, bool jump) = input(f);
                b.Update(1 / 60f, dir, 0, jump);
                int x = Mathf.RoundToInt(b.X), y = Mathf.RoundToInt(b.Y);
                raw.Add(b.X);
                xs.Add(smooth.X(x, b.Alpha, b.Steps));
                ys.Add(smooth.Y(y, b.Alpha, b.Steps));
            }
            return (raw, xs, ys);
        }

        [Test]
        public void Hero_drawn_position_is_smooth_at_60_fps_while_running()
        {
            var b = new PlatformBody(Floor(8, 60), 100, 6 * 48);
            (List<float> raw, List<float> xs, _) = RunSmoothed(b, 120, f => (1, false));
            int rawStill = 0, drawnStill = 0;
            float maxStep = 0;
            for (int i = 31; i < xs.Count; i++)
            {
                if (raw[i] == raw[i - 1]) rawStill++;
                if (xs[i] == xs[i - 1]) drawnStill++;
                Assert.GreaterOrEqual(xs[i], xs[i - 1], "không lùi, khung " + i);
                maxStep = Mathf.Max(maxStep, xs[i] - xs[i - 1]);
            }
            Assert.Greater(rawStill, 30, "không làm mượt: hơn nửa số khung đứng yên rồi nhảy 13");
            Assert.Less(drawnStill, 5);
            Assert.LessOrEqual(maxStep, 8, "mỗi khung đi ≈ 13 × 25 / 60 ≈ 5,4");
        }

        [Test]
        public void Hero_drawn_height_is_smooth_while_jumping()
        {
            var b = new PlatformBody(Floor(8, 60), 100, 6 * 48);
            (_, _, List<float> ys) = RunSmoothed(b, 90, f => (0, f == 0));
            int top = ys.IndexOf(Mathf.Min(ys.ToArray()));
            Assert.Greater(top, 10);
            for (int i = 2; i < top; i++) Assert.LessOrEqual(ys[i], ys[i - 1], "đang lên không tụt, khung " + i);
            for (int i = 1; i < ys.Count; i++) Assert.LessOrEqual(Mathf.Abs(ys[i] - ys[i - 1]), 15, "khung " + i);
        }
    }
}
