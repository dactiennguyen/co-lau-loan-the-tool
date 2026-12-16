using System.IO;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    public class CharacterFxTests
    {
        [Test]
        public void Weapon_effect_code_packs_tier_element_and_the_plus_16_flash_like_sqi()
        {
            int[] tiers = { 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 4, 4 };
            for (int level = 0; level <= 16; level++) Assert.AreEqual(tiers[level], WeaponFx.Tier(level), $"+{level}");
            Assert.AreEqual(4, WeaponFx.Tier(17), "trên +16 giữ bậc 4");
            Assert.AreEqual(0, WeaponFx.Code(4, 2), "bậc 0: không có hiệu ứng");
            Assert.AreEqual(0, WeaponFx.Code(9, 2, false), "tắt cài đặt hiệu ứng người khác");

            int lightning9 = WeaponFx.Code(9, 2);
            Assert.AreEqual((2 << 2 | 1) + 1, lightning9);
            Assert.AreEqual(2, WeaponFx.TierOf(lightning9));
            Assert.AreEqual(1, WeaponFx.ElementOf(lightning9));
            Assert.AreEqual("lightning", WeaponFxSpec.Elements[WeaponFx.ElementOf(lightning9)]);
            Assert.IsFalse(WeaponFx.Flash(lightning9));

            int fire16 = WeaponFx.Code(16, 1);
            Assert.AreEqual(4, WeaponFx.TierOf(fire16));
            Assert.AreEqual(0, WeaponFx.ElementOf(fire16));
            Assert.IsTrue(WeaponFx.Flash(fire16));
            Assert.AreEqual(2, WeaponFx.ElementOf(WeaponFx.Code(5, 4)), "hệ 4 là frost");
            Assert.AreEqual(-1, WeaponFx.ElementOf(WeaponFx.Code(5, 0)), "không hệ: chỉ có quầng");
        }

        [Test]
        public void Glow_alpha_is_strength_times_0_8_and_pulses_only_on_tiers_3_and_4()
        {
            Assert.AreEqual(0.7f * 0.8f, WeaponFx.GlowAlpha(1, 0), 1e-5);
            Assert.AreEqual(0.7f * 0.8f, WeaponFx.GlowAlpha(1, 36), 1e-5, "bậc 1 không nhịp");
            Assert.AreEqual(0.9f * 0.8f * 0.85f, WeaponFx.GlowAlpha(3, 0), 1e-5);
            Assert.AreEqual(1f * 0.8f * 0.7f, WeaponFx.GlowAlpha(4, 36), 1e-5);
            Assert.AreEqual(WeaponFx.GlowAlpha(4, 12), WeaponFx.GlowAlpha(4, 60), 1e-6, "vòng 48 bước");
            Assert.AreEqual(0f, WeaponFx.GlowAlpha(0, 0));
        }

        [Test]
        public void Near_mask_keeps_pixels_within_reach_like_wfx_frag()
        {
            float edge = WeaponFx.Edge(14.8f, 10);
            Assert.AreEqual(107f, edge, 1e-3);
            Assert.AreEqual(1f, WeaponFx.Keep(255, edge));
            Assert.AreEqual(0.5f, WeaponFx.Keep(edge, edge), 1e-6);
            Assert.AreEqual(0f, WeaponFx.Keep(edge - 15, edge));
        }

        const string Wfx = @"{
 ""weapon"": ""83199"", ""tier"": ""a2"", ""artScale"": 2, ""pageId"": 83100, ""length"": 141.0,
 ""reach"": {""1"": 4.94, ""2"": 11.28, ""3"": 11.99, ""4"": 14.8},
 ""nearStep"": 10, ""glowPad"": 8, ""nearPad"": 52,
 ""subs"": [
  {""glow"": [64, 244, 160, 76], ""near"": [152, 332, 248, 164], ""mode"": ""loop"", ""affine"": [1.0, -0.0, 0.0, 0.0, 1.0, 0.0],
   ""flash"": [{""x"": 53.0, ""y"": 26.0, ""scale"": 0.65, ""delay"": 0.0}, {""x"": 27.0, ""y"": 41.0, ""scale"": 0.55, ""delay"": 0.12}, {""x"": 1.0, ""y"": 56.0, ""scale"": 1.0, ""delay"": 0.24}]},
  {""glow"": [225, 244, 130, 76], ""near"": [401, 332, 218, 164], ""mode"": ""loop"", ""affine"": [-1.00423, -0.0, 113.88999, -0.0, 1.00423, 0.00364]},
  {""glow"": [1, 1, 180, 242], ""near"": [1, 1, 268, 330], ""mode"": ""smear"", ""affine"": null, ""flash"": null}
 ],
 ""elements"": {
  ""fire"": {
   ""page"": ""wfx_83199_fire.png"",
   ""loop"": {""1"": [{""rect"": [1, 1092, 151, 65], ""origin"": [-4.25, -1.37]}, {""rect"": [309, 1024, 151, 66], ""origin"": [-4.25, -1.37]}]},
   ""smear"": {""2"": {""1"": {""rect"": [695, 1, 176, 239], ""origin"": [-9.46, -7.19]}}}
  }
 },
 ""flashStar"": {""image"": ""slotfx_glint (docs/slot-fx-kit, white star)"", ""rgb"": [255, 246, 224], ""periodSec"": 2.4, ""durSec"": 0.5,
  ""sizeLogical"": 46, ""rayTimesSize"": 2.2, ""smallRayBoost"": 1.4, ""turnDeg"": 45,
  ""halo"": {""fire"": [255, 150, 50], ""lightning"": [150, 140, 255], ""frost"": [150, 220, 255]}, ""band"": 4, ""level"": 16}
}";

        [Test]
        public void A_wfx_definition_gives_one_sub_per_weapon_frame_with_loop_and_smear_frames()
        {
            var s = WfxSheet.Parse(Wfx);
            Assert.AreEqual(83199, s.Weapon);
            Assert.AreEqual(83100, s.PageId);
            Assert.AreEqual(8, s.GlowPad);
            Assert.AreEqual(52, s.NearPad);
            Assert.AreEqual(14.8f, s.Reach[4], 1e-5);
            Assert.AreEqual(3, s.Subs.Count);
            Assert.AreEqual(160, s.Subs[0].Glow[2], "ô glow = khung 144 + 2 × 8");
            Assert.IsFalse(s.Subs[1].Smear);
            Assert.AreEqual(-1.00423f, s.Subs[1].Affine[0], 1e-5);
            Assert.IsTrue(s.Subs[2].Smear);
            Assert.IsNull(s.Subs[2].Affine);

            Assert.IsTrue(s.TryFrame("fire", 1, 0, 3, out WfxFrame f));
            Assert.AreEqual(309, f.X, "khung 3 của vòng 2 khung là khung 1");
            Assert.AreEqual(-4.25f, f.Ox, 1e-5);
            Assert.IsTrue(s.TryFrame("fire", 1, 2, 7, out WfxFrame smear));
            Assert.AreEqual(695, smear.X, "khung smear riêng của khung vũ khí 2");
            Assert.IsFalse(s.TryFrame("fire", 2, 0, 0, out _), "bậc không có trong file");
            Assert.IsFalse(s.TryFrame("frost", 1, 0, 0, out _));
        }

        [Test]
        public void Every_plus_level_maps_to_its_glow_colour_pulse_element_and_star()
        {
            uint[] colour = { 0, 0, 0, 0, 0, 0x46B0FF, 0x46B0FF, 0x46B0FF, 0x46B0FF, 0xC864FF, 0xC864FF, 0xC864FF, 0xC864FF, 0xFFB028, 0xFFB028, 0xFF562E, 0xFF562E };
            float[] steady = { 0, 0, 0, 0, 0, 0.56f, 0.56f, 0.56f, 0.56f, 0.64f, 0.64f, 0.64f, 0.64f, 0.72f, 0.72f, 0.8f, 0.8f };
            for (int level = 0; level <= 16; level++)
            {
                int code = WeaponFx.Code(level, 1);
                int tier = WeaponFx.TierOf(code);
                Assert.AreEqual(colour[level], WeaponFxSpec.TierColors[tier], $"+{level} màu quầng");
                bool pulses = level >= 13;
                Assert.AreEqual(steady[level] * (pulses ? WeaponFxSpec.Pulse[0] : 1f), WeaponFx.GlowAlpha(tier, 0), 1e-5, $"+{level} độ đục bước 0");
                Assert.AreEqual(steady[level] * (pulses ? WeaponFxSpec.Pulse[36] : 1f), WeaponFx.GlowAlpha(tier, 36), 1e-5, $"+{level} độ đục bước 36");
                Assert.AreEqual(level >= 5 ? 0 : -1, WeaponFx.ElementOf(code), $"+{level} vòng hệ");
                Assert.AreEqual(level == 16, WeaponFx.Flash(code), $"+{level} sao");
            }
            Assert.AreEqual(WeaponFx.TierOf(WeaponFx.Code(15, 2)), WeaponFx.TierOf(WeaponFx.Code(16, 2)), "+15 và +16 cùng bậc, +16 thêm sao");
            Assert.AreNotEqual(WeaponFx.TierOf(WeaponFx.Code(6, 2)), WeaponFx.TierOf(WeaponFx.Code(15, 2)));
        }

        [Test]
        public void Flash_star_window_size_rays_and_turn_follow_sqh_and_sqg_b()
        {
            Assert.AreEqual(98.68f, WeaponFx.StarTime(98.7), 1e-4, "tick 40 ms × 0,04");
            Assert.AreEqual(0.04f, WeaponFx.StarTime(900000 * 0.04 + 0.05), 1e-4, "vòng 900000 tick");
            Assert.AreEqual(0.6f, WeaponFx.StarPhase(98.7f, 0f, 2.4f, 0.5f), 1e-3);
            Assert.AreEqual(0.36f, WeaponFx.StarPhase(98.7f, 0.12f, 2.4f, 0.5f), 1e-3);
            Assert.AreEqual(-1f, WeaponFx.StarPhase(100f, 0f, 2.4f, 0.5f), "ngoài 0,5 s đầu của chu kỳ 2,4 s");
            Assert.AreEqual(0.2f, WeaponFx.StarPhase(0.1f, 0f, 2.4f, 0.5f), 1e-5);
            Assert.AreEqual(0.1f, WeaponFx.StarPhase(0.1f, 2.45f, 2.4f, 0.5f), 1e-4, "dư âm cộng chu kỳ");
            Assert.AreEqual(1f, WeaponFx.StarPulse(0.5f), 1e-6);
            Assert.AreEqual(0f, WeaponFx.StarPulse(-1f));
            Assert.AreEqual(46f * 0.65f * 0.35f, WeaponFx.StarSize(46, 0.65f, 0), 1e-4);
            Assert.AreEqual(46f, WeaponFx.StarSize(46, 1f, 1), 1e-4);

            WfxStar star = WfxSheet.Parse(Wfx).Star;
            Assert.AreEqual(10f * 2.2f * 1.4f, WeaponFx.StarRayLength(10, star, 0.55f), 1e-4, "sao nhỏ: tia dài thêm smallRayBoost");
            Assert.AreEqual(10f * 2.2f, WeaponFx.StarRayLength(10, star, 1f), 1e-4);
            Assert.AreEqual(22.5f, WeaponFx.StarTurn(0.5f, star), 1e-4);
            Assert.AreEqual(0.7f, WeaponFx.StarDotAlpha(1f), 1e-6);
            Assert.AreEqual(1f, WeaponFx.StarRayAlpha(0.7f), 1e-6, "min(1, 1,6k)");
            Assert.AreEqual(0.8f, WeaponFx.StarRayAlpha(0.5f), 1e-6);
        }

        [Test]
        public void Flash_star_textures_are_the_generated_disc_and_ray_of_sqg_a_and_b()
        {
            Assert.AreEqual(1f / (1f + (float)System.Math.Exp((0.7071 - 12.8) / 4.608)), WeaponFx.StarDot(31, 31), 1e-4, "tâm");
            Assert.AreEqual(0f, WeaponFx.StarDot(0, 0), 1e-6, "góc ngoài bán kính 32");
            Assert.Greater(WeaponFx.StarDot(31, 20), WeaponFx.StarDot(31, 5));
            Assert.AreEqual(0.68f * (float)System.Math.Exp(-0.25 / 15.68) * (float)System.Math.Pow(1 - 0.5 / 64, 1.5), WeaponFx.StarRay(63, 7), 1e-4);
            Assert.AreEqual(WeaponFx.StarRay(10, 3), WeaponFx.StarRay(117, 12), 1e-6, "đối xứng hai trục");
            Assert.AreEqual(255, WeaponFx.Alpha8(1.2f));
            Assert.AreEqual(128, WeaponFx.Alpha8(0.5f), "Math.round(127,5)");
        }

        [Test]
        public void Flash_star_and_flash_points_are_read_from_the_wfx_file_like_sqj_c()
        {
            var s = WfxSheet.Parse(Wfx);
            WfxStar star = s.Star;
            Assert.IsNotNull(star);
            Assert.AreEqual(0xFFF6E0u, star.Rgb);
            Assert.AreEqual(2.4f, star.Period, 1e-6);
            Assert.AreEqual(0.5f, star.Duration, 1e-6);
            Assert.AreEqual(46f, star.Size, 1e-6);
            Assert.AreEqual(1.4f, star.SmallRayBoost, 1e-6);
            Assert.AreEqual(45f, star.TurnDeg, 1e-6);
            Assert.AreEqual(0xFF9632u, star.HaloOf(0), "quầng lửa");
            Assert.AreEqual(0x968CFFu, star.HaloOf(1));
            Assert.AreEqual(0x96DCFFu, star.HaloOf(2));
            Assert.AreEqual(star.Rgb, star.HaloOf(-1), "không hệ: màu sao");
            Assert.AreEqual(3, s.Subs[0].Flash.Length);
            Assert.AreEqual(0.24f, s.Subs[0].Flash[2].Delay, 1e-6);
            Assert.AreEqual(56f, s.Subs[0].Flash[2].Y, 1e-6);
            Assert.IsNull(s.Subs[1].Flash);
            Assert.IsNull(s.Subs[2].Flash, "khung smear không có sao");
            Assert.IsNull(WfxSheet.Parse(@"{""subs"": [], ""flashStar"": {""level"": 16}}").Star, "thiếu periodSec");
        }

        [Test]
        public void Name_and_tag_sit_above_the_frame_like_sqlp_b_and_sqag()
        {
            int cx = CharacterLabelLayout.CenterX(300);
            Assert.AreEqual(342, cx, "mép trái + 84/2");
            int nameTop = CharacterLabelLayout.NameTop(100, 14);
            Assert.AreEqual(76, nameTop);
            Assert.AreEqual(20, CharacterLabelLayout.RowHeight(14), "Math.max(20, cao dòng)");
            Assert.AreEqual(24, CharacterLabelLayout.RowHeight(24));
            int rowTop = CharacterLabelLayout.RowTop(nameTop, 14);
            Assert.AreEqual(56, rowTop);
            Assert.AreEqual(342 - 27, CharacterLabelLayout.IconLeft(cx, 30));
            Assert.AreEqual(342 - 27 + 24, CharacterLabelLayout.TextLeft(cx, 30));
            Assert.AreEqual(342 - 27, CharacterLabelLayout.IconLeft(cx, 31), "chia nguyên như Java");
            Assert.AreEqual(56, CharacterLabelLayout.IconTop(rowTop, 14));
            Assert.AreEqual(59, CharacterLabelLayout.TextTop(rowTop, 14));
            Assert.AreEqual(0xFF00FFFFu, CharacterLabelLayout.NameColor(true), "của mình: Color.CYAN");
            Assert.AreEqual(17, LabelSpec.NameLineHeight);
            Assert.AreEqual(371 - 27, CharacterLabelLayout.NameTop(371, LabelSpec.NameLineHeight));
            Assert.AreEqual(1, CharacterLabelLayout.TextTop(0, 17), "chữ sứ quân: (20 − 17)/2");
            Assert.AreEqual("Chủ soái", new ClanTag { role = 4 }.RoleName);
            Assert.AreEqual(0xFFFFFFFFu, CharacterLabelLayout.NameColor(false));
            Assert.IsFalse(new ClanTag().Visible, "id 0: chưa vào sứ quân");
            var clan = new ClanTag { id = 3, name = "SuQuanA", icon = 0, role = 3 };
            Assert.IsTrue(clan.Visible);
            Assert.AreEqual("Quân sư", clan.RoleName, "com.mh.ad.sqy.a(3)");
            Assert.AreEqual("Quân sĩ", new ClanTag { role = 0 }.RoleName);
            Assert.AreEqual("", new ClanTag { role = 9 }.RoleName);
        }

        [Test]
        public void Honor_tag_is_gold_and_leader_gets_the_title()
        {
            var plain = new ClanTag { id = 3, name = "SuQuanA", icon = 0, role = 4 };
            Assert.AreEqual(LabelSpec.TagColor, CharacterLabelLayout.TagColor(plain), "không Uy danh: sqlp.af như gốc");
            Assert.AreEqual("SuQuanA", CharacterLabelLayout.TagText(plain));
            Assert.IsFalse(plain.HonoredLeader);

            var member = new ClanTag { id = 3, name = "SuQuanA", icon = 0, role = 1, honor = true };
            Assert.AreEqual(0xFFFFD700u, CharacterLabelLayout.TagColor(member), "Uy danh: Color.GOLD");
            Assert.AreEqual("SuQuanA", CharacterLabelLayout.TagText(member), "thành viên thường: không có danh hiệu");

            var leader = new ClanTag { id = 3, name = "SuQuanA", icon = 0, role = 4, honor = true };
            Assert.IsTrue(leader.HonoredLeader);
            Assert.AreEqual("SuQuanA · Danh tướng", CharacterLabelLayout.TagText(leader));
            Assert.AreEqual(true, new CharacterRecord { clan = leader }.Clone().clan.honor, "Clone giữ Uy danh");
        }

        [Test]
        public void Recolour_channel_follows_the_slot_not_the_sheet()
        {
            Assert.AreEqual(1, CharacterLook.RecolorChannel(0));
            Assert.AreEqual(1, CharacterLook.RecolorChannel(1));
            Assert.AreEqual(2, CharacterLook.RecolorChannel(2));
            Assert.AreEqual(0, CharacterLook.RecolorChannel(3));
            Assert.AreEqual(0, CharacterLook.RecolorChannel(4));
            var look = new CharacterLook { Weapon = 83100, WeaponLevel = 15, WeaponElement = 2 };
            Assert.AreEqual(WeaponFx.Code(15, 2), look.FxCode());
            Assert.AreEqual(0, look.FxCode(false));
        }
    }

    public class CharacterPoseTests
    {
        static SpriteMeta Load(int sheet)
        {
            string path = Path.Combine("Assets", "GameAssets", "characters", $"{sheet + 99}.meta.bytes");
            if (!File.Exists(path)) Assert.Ignore($"không có {path}");
            return SpriteMeta.Parse(File.ReadAllBytes(path));
        }

        static (int top, int bottom) Span(SpriteMeta m, int motion, int step)
        {
            SpriteStep st = m.Step(motion, step);
            SpriteFrame f = m.Frames[st.Frame];
            return (st.Y, st.Y + f.Height);
        }

        [Test]
        public void Jump_and_fall_steps_line_up_on_every_layer_and_the_body_always_has_a_frame()
        {
            int[] sheets = { 99000, 60000, 60300, 50000, 50100, 79800, 79900, 77400, 89900, 83100, 97400 };
            foreach (int motion in new[] { MotionSpec.JumpMotion, MotionSpec.FallMotion })
            {
                int count = Load(99000).Anims[motion].Steps.Count;
                Assert.AreEqual(motion == MotionSpec.JumpMotion ? 2 : 3, count);
                foreach (int sheet in sheets)
                    Assert.AreEqual(count, Load(sheet).Anims[motion].Steps.Count, $"tấm {sheet} động tác {motion}");
                SpriteMeta body = Load(99000);
                for (int s = 0; s < count; s++)
                    Assert.IsFalse(body.Frames[body.Step(motion, s).Frame].IsEmpty, $"thân động tác {motion} bước {s}");
            }
            foreach (int[] t in new[] { MotionSpec.JumpUp, MotionSpec.FallDown, MotionSpec.Landing })
                foreach (int s in t) Assert.Less(s, Load(99000).Anims[MotionSpec.FallMotion].Steps.Count);
        }

        [Test]
        public void Takeoff_crouches_three_ticks_then_rises_with_legs_out_like_sqci_G3()
        {
            for (int tick = 0; tick < 3; tick++)
                Assert.AreEqual(0, CharacterMotion.Step(MotionSpec.JumpUp, tick * PhysicsSpec.Tick + 0.001, false), $"tick {tick}");
            Assert.AreEqual(1, CharacterMotion.Step(MotionSpec.JumpUp, 3 * PhysicsSpec.Tick + 0.001, false));
            Assert.AreEqual(1, CharacterMotion.Step(MotionSpec.JumpUp, 2.0, false), "giữ bước 1 tới hết lúc lên");
            Assert.AreEqual(0, CharacterMotion.Step(MotionSpec.FallDown, PhysicsSpec.Tick + 0.001, false));
            Assert.AreEqual(1, CharacterMotion.Step(MotionSpec.FallDown, 2 * PhysicsSpec.Tick + 0.001, false));
            CollectionAssert.AreEqual(new[] { 2 }, MotionSpec.Landing);
        }

        [Test]
        public void Falling_legs_hang_below_the_default_outfits_but_the_rising_crouch_hides_them()
        {
            SpriteMeta body = Load(99000);
            foreach (int outfit in new[] { LookSpec.MaleClothing, LookSpec.FemaleClothing })
                Assert.Greater(Span(body, 4, 1).bottom, Span(Load(outfit), 4, 1).bottom + 10, $"áo {outfit}");
            Assert.AreEqual(Span(body, 3, 0).bottom, Span(Load(LookSpec.FemaleClothing), 3, 0).bottom, 2);
            Assert.GreaterOrEqual(Span(Load(77400), 4, 1).bottom + 4, Span(body, 4, 1).bottom);
        }
    }
}
