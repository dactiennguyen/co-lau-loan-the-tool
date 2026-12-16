using System;
using System.Linq;
using Games.Core.Art;
using NUnit.Framework;

namespace Games.Tests.Art
{
    public class WeaponBlazeTests
    {
        static readonly float[] Root = { 4, 192, 60, 65, 60, 44, 33, 27, 27, 22, 16 };

        [Test]
        public void Each_level_above_16_adds_one_stage_and_keeps_the_plus_16_star()
        {
            Assert.AreEqual(BlazeStage.None, WeaponFx.Blaze(WeaponFx.Code(16, 1)));
            Assert.AreEqual(BlazeStage.Flames, WeaponFx.Blaze(WeaponFx.Code(17, 1)));
            Assert.AreEqual(BlazeStage.Crescent, WeaponFx.Blaze(WeaponFx.Code(18, 1)));
            Assert.AreEqual(BlazeStage.Sparks, WeaponFx.Blaze(WeaponFx.Code(19, 1)));
            Assert.AreEqual(BlazeStage.Storm, WeaponFx.Blaze(WeaponFx.Code(20, 1)));
            Assert.AreEqual(BlazeStage.Storm, WeaponFx.Blaze(WeaponFx.Code(25, 1)), "quá bảng: giữ bậc cao nhất");
            for (int level = 17; level <= 20; level++)
            {
                int code = WeaponFx.Code(level, 2);
                Assert.AreEqual(4, WeaponFx.TierOf(code));
                Assert.AreEqual(1, WeaponFx.ElementOf(code));
                Assert.IsTrue(WeaponFx.Flash(code));
                Assert.AreEqual(-1, WeaponFx.ElementOf(WeaponFx.Code(level, 0)), "không hệ");
                Assert.AreEqual(0, WeaponFx.Code(level, 1, false), "tắt cài đặt hiệu ứng");
            }
        }

        [Test]
        public void Flames_stay_on_the_weapon_and_loop_without_a_jump()
        {
            int count = WeaponBlaze.TongueCount(Root);
            Assert.AreEqual(27, count);
            int lit = 0;
            for (int tick = 0; tick < WeaponBlazeSpec.LoopTicks; tick++)
                for (int i = 0; i < count; i++)
                {
                    if (!WeaponBlaze.Tongue(Root, i, count, 1, WeaponBlaze.LoopTime(tick), 0, out BlazeTongue t)) continue;
                    lit++;
                    Assert.GreaterOrEqual(t.X, Root[0]);
                    Assert.LessOrEqual(t.X, Root[1]);
                    Assert.LessOrEqual(t.Y, Root.Skip(2).Max() + 3, "chân lửa không thấp hơn vũ khí");
                    Assert.AreEqual(0, t.HalfWidth(1), 1e-4, "ngọn nhọn");
                    Assert.AreEqual(0, t.HalfWidth(-1), 1e-3, "chân bo tròn");
                    Assert.That(t.Heat(0.2f), Is.InRange(0f, 1f));
                }
            Assert.Greater(lit, count * WeaponBlazeSpec.LoopTicks / 2);
            Assert.AreEqual(WeaponBlaze.LoopTime(0), WeaponBlaze.LoopTime(WeaponBlazeSpec.LoopTicks));
            Assert.AreEqual(WeaponBlaze.LoopTime(59), WeaponBlaze.LoopTime(-1), 1e-6);
        }

        [Test]
        public void Short_weapons_burn_lower()
        {
            Assert.AreEqual(1, WeaponBlaze.SizeOf(197), 1e-5);
            Assert.AreEqual(0.751f, WeaponBlaze.SizeOf(117), 1e-3);
            Assert.AreEqual(WeaponBlazeSpec.MinSize, WeaponBlaze.SizeOf(20));
        }

        [Test]
        public void The_crescent_only_shows_inside_the_slash()
        {
            Assert.AreEqual(0, WeaponBlaze.CrescentAlpha(-1, 0.5f));
            Assert.AreEqual(0, WeaponBlaze.CrescentAlpha(0.05f, 0.5f));
            Assert.AreEqual(0, WeaponBlaze.CrescentAlpha(0.6f, 0.5f));
            Assert.Greater(WeaponBlaze.CrescentAlpha(0.18f, 0.5f), 0.9f);
            Assert.Greater(WeaponBlaze.CrescentAlpha(0.4f, 0.95f), WeaponBlaze.CrescentAlpha(0.4f, 0.2f), "tan từ đỉnh xuống");
            Assert.AreEqual(0.08f, WeaponBlaze.SlashAge(1), 1e-5);
            Assert.AreEqual(0.16f, WeaponBlaze.SlashAge(2), 1e-5);
        }

        [Test]
        public void Bolts_start_at_19_grow_at_20_and_burst_on_a_slash()
        {
            var bolts = new WeaponBolts();
            int Total(BlazeStage stage, float ago = -1)
            {
                int n = 0;
                for (int tick = 0; tick < WeaponBlazeSpec.LoopTicks; tick++)
                {
                    bolts.Build(stage, WeaponBlaze.LoopTime(tick), ago, 103, 75, false);
                    n += bolts.Count;
                }
                return n;
            }
            Assert.AreEqual(0, Total(BlazeStage.Flames));
            Assert.AreEqual(0, Total(BlazeStage.Crescent));
            Assert.Greater(Total(BlazeStage.Sparks), 0);
            Assert.Greater(Total(BlazeStage.Storm), Total(BlazeStage.Sparks) * 4);
            Assert.Greater(Total(BlazeStage.Storm, 0.16f), Total(BlazeStage.Storm) * 1.5f);
            bolts.Build(BlazeStage.Storm, 1, 0.12f, 103, 75, false);
            Assert.That(bolts.Flash, Is.InRange(0.5f, 1f));
        }

        [Test]
        public void Bolts_are_the_same_every_time_and_stay_near_the_body()
        {
            var a = new WeaponBolts();
            var b = new WeaponBolts();
            for (int tick = 0; tick < WeaponBlazeSpec.LoopTicks; tick++)
            {
                float time = WeaponBlaze.LoopTime(tick), ago = tick < 20 ? tick * 0.04f : -1;
                a.Build(BlazeStage.Storm, time, ago, 103, 75, true);
                b.Build(BlazeStage.Storm, time, ago, 103, 75, true);
                Assert.AreEqual(a.Count, b.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.That(a[i].Count, Is.InRange(2, WeaponBolts.MaxPoints));
                    Assert.AreEqual(a[i].Behind, b[i].Behind);
                    for (int k = 0; k < a[i].Count; k++)
                    {
                        Assert.AreEqual(a[i].X[k], b[i].X[k]);
                        Assert.Less(Math.Sqrt(Math.Pow(a[i].X[k] - 103, 2) + Math.Pow(a[i].Y[k] - 75, 2)), 300);
                        Assert.That(a[i].Light[k], Is.InRange(0f, 1f));
                        Assert.Greater(a[i].Width[k], 0);
                    }
                }
            }
        }

        [Test]
        public void Flame_roots_are_read_per_weapon_frame()
        {
            var all = BlazeWeapon.Parse("{\"weapons\":[{\"id\":89899,\"reach\":0.9,\"subs\":[[4,192,60,65,60,44,33,27,27,22,16],[]]}]}");
            BlazeWeapon w = all[89899];
            Assert.AreEqual(0.9f, w.Reach, 1e-5);
            CollectionAssert.AreEqual(Root, w.Subs[0]);
            Assert.IsNull(w.Subs[1], "khung trống");
            Assert.AreEqual(60, WeaponBlaze.RootY(w.Subs[0], 0), 1e-4);
            Assert.AreEqual(16, WeaponBlaze.RootY(w.Subs[0], 1), 1e-4);
            Assert.AreEqual(62.5f, WeaponBlaze.RootY(w.Subs[0], 1 / 16f), 1e-3);
            Assert.Throws<FormatException>(() => BlazeWeapon.Parse("{}"));
        }
    }
}
