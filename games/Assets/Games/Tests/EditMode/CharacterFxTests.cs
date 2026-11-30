using System.IO;
using Games.Core.Art;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Tên, thẻ sứ quân và hiệu ứng vũ khí quanh nhân vật bản đồ (docs/app/character-sprites.md#tên-và-thẻ, #hiệu-ứng-vũ-khí).</summary>
    public class CharacterFxTests
    {
        [Test]
        public void Weapon_effect_code_packs_tier_element_and_the_plus_16_flash_like_sqi()
        {
            // Bậc theo q.sqe.d: +1…+4 không sáng, +5…+8 bậc 1, +9…+12 bậc 2, +13, +14 bậc 3, +15, +16 bậc 4.
            int[] tiers = { 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 4, 4 };
            for (int level = 0; level <= 16; level++) Assert.AreEqual(tiers[level], WeaponFx.Tier(level), $"+{level}");
            Assert.AreEqual(0, WeaponFx.Tier(17), "ngoài bảng");
            Assert.AreEqual(0, WeaponFx.Code(4, 2), "bậc 0: không có hiệu ứng");
            Assert.AreEqual(0, WeaponFx.Code(9, 2, false), "tắt cài đặt hiệu ứng người khác");

            int lightning9 = WeaponFx.Code(9, 2);
            Assert.AreEqual((2 << 2 | 1) + 1, lightning9);
            Assert.AreEqual(2, WeaponFx.TierOf(lightning9));
            Assert.AreEqual(1, WeaponFx.ElementOf(lightning9));
            Assert.AreEqual("lightning", WeaponFx.Elements[WeaponFx.ElementOf(lightning9)]);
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

        // Rút gọn từ wfx_83199.dat (GameAssets/vfx/world): hai khung loop, một khung smear.
        const string Wfx = @"{
 ""weapon"": ""83199"", ""tier"": ""a2"", ""artScale"": 2, ""pageId"": 83100, ""length"": 141.0,
 ""reach"": {""1"": 4.94, ""2"": 11.28, ""3"": 11.99, ""4"": 14.8},
 ""nearStep"": 10, ""glowPad"": 8, ""nearPad"": 52,
 ""subs"": [
  {""glow"": [64, 244, 160, 76], ""near"": [152, 332, 248, 164], ""mode"": ""loop"", ""affine"": [1.0, -0.0, 0.0, 0.0, 1.0, 0.0], ""flash"": []},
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
 ""flashStar"": {""image"": ""slotfx_glint (docs/slot-fx-kit, white star)"", ""halo"": {""fire"": [255, 150, 50]}, ""level"": 16}
}";

        [Test]
        public void A_wfx_definition_gives_one_sub_per_weapon_frame_with_loop_and_smear_frames()
        {
            WfxSheet s = WfxSheet.Parse(Wfx);
            Assert.AreEqual(83199, s.weapon);
            Assert.AreEqual(83100, s.pageId);
            Assert.AreEqual(8, s.glowPad);
            Assert.AreEqual(52, s.nearPad);
            Assert.AreEqual(14.8f, s.reach[4], 1e-5);
            Assert.AreEqual(3, s.subs.Count);
            Assert.AreEqual(160, s.subs[0].glow[2], "ô glow = khung 144 + 2 × 8");
            Assert.IsFalse(s.subs[1].smear);
            Assert.AreEqual(-1.00423f, s.subs[1].affine[0], 1e-5);
            Assert.IsTrue(s.subs[2].smear);
            Assert.IsNull(s.subs[2].affine);

            Assert.IsTrue(s.TryFrame("fire", 1, 0, 3, out WfxFrame f));
            Assert.AreEqual(309, f.x, "khung 3 của vòng 2 khung là khung 1");
            Assert.AreEqual(-4.25f, f.ox, 1e-5);
            Assert.IsTrue(s.TryFrame("fire", 1, 2, 7, out WfxFrame smear));
            Assert.AreEqual(695, smear.x, "khung smear riêng của khung vũ khí 2");
            Assert.IsFalse(s.TryFrame("fire", 2, 0, 0, out _), "bậc không có trong file");
            Assert.IsFalse(s.TryFrame("frost", 1, 0, 0, out _));
        }

        [Test]
        public void Name_and_tag_sit_above_the_frame_like_sqlp_b_and_sqag()
        {
            // Khung có đỉnh ở y = 100 (y xuống), mép trái 300; phông 14: tên ở 100 − 14 − 10.
            int cx = CharacterLabelLayout.CenterX(300);
            Assert.AreEqual(342, cx, "mép trái + 84/2");
            int nameTop = CharacterLabelLayout.NameTop(100, 14);
            Assert.AreEqual(76, nameTop);
            Assert.AreEqual(20, CharacterLabelLayout.RowHeight(14), "Math.max(20, cao dòng)");
            Assert.AreEqual(24, CharacterLabelLayout.RowHeight(24));
            int rowTop = CharacterLabelLayout.RowTop(nameTop, 14);
            Assert.AreEqual(56, rowTop);
            // Chữ "Chiến" rộng 30: cả hàng 20 + 4 + 30 = 54 căn giữa.
            Assert.AreEqual(342 - 27, CharacterLabelLayout.IconLeft(cx, 30));
            Assert.AreEqual(342 - 27 + 24, CharacterLabelLayout.TextLeft(cx, 30));
            Assert.AreEqual(342 - 27, CharacterLabelLayout.IconLeft(cx, 31), "chia nguyên như Java");
            Assert.AreEqual(56, CharacterLabelLayout.IconTop(rowTop, 14));
            Assert.AreEqual(59, CharacterLabelLayout.TextTop(rowTop, 14));
            Assert.AreEqual(0xFF00FFFFu, CharacterLabelLayout.NameColor(true), "của mình: Color.CYAN");
            // Frida 30/11: chelthmsd14 getLineHeight 14,583 → b() = (int)(× 1,2) = 17; tên vẽ ở y(sqlp.b) − 27.
            Assert.AreEqual(17, CharacterLabelLayout.NameLineHeight);
            Assert.AreEqual(371 - 27, CharacterLabelLayout.NameTop(371, CharacterLabelLayout.NameLineHeight));
            Assert.AreEqual(1, CharacterLabelLayout.TextTop(0, 17), "chữ sứ quân: (20 − 17)/2");
            Assert.AreEqual("Chủ soái", new ClanTag { role = 4 }.RoleName);
            Assert.AreEqual(0xFFFFFFFFu, CharacterLabelLayout.NameColor(false));
            Assert.IsFalse(new ClanTag().Visible, "id 0: chưa vào sứ quân");
            var clan = new ClanTag { id = 3, name = "Chiến", icon = 0, role = 3 };
            Assert.IsTrue(clan.Visible);
            Assert.AreEqual("Quân sư", clan.RoleName, "com.mh.ad.sqy.a(3)");
            Assert.AreEqual("Quân sĩ", new ClanTag { role = 0 }.RoleName);
            Assert.AreEqual("", new ClanTag { role = 9 }.RoleName);
        }

        [Test]
        public void Recolour_channel_follows_the_slot_not_the_sheet()
        {
            // com.mh.ac.sqa.a(ô): thân, mặt da; ô tóc/mũ màu tóc; áo, vũ khí không đổi.
            Assert.AreEqual(1, CharacterLook.RecolorChannel(0));
            Assert.AreEqual(1, CharacterLook.RecolorChannel(1));
            Assert.AreEqual(2, CharacterLook.RecolorChannel(2));
            Assert.AreEqual(0, CharacterLook.RecolorChannel(3));
            Assert.AreEqual(0, CharacterLook.RecolorChannel(4));
            var look = new CharacterLook { weapon = 83100, weaponLevel = 15, weaponElement = 2 };
            Assert.AreEqual(WeaponFx.Code(15, 2), look.FxCode());
            Assert.AreEqual(0, look.FxCode(false));
        }
    }

    /// <summary>
    /// Tư thế nhảy (động tác 3) và rơi (động tác 4) đọc từ chính các tấm trong GameAssets/characters: chân là của lớp thân 99000,
    /// mọi lớp có cùng số bước nên không lớp nào bị kẹp sang bước khác (docs/app/character-sprites.md#nhảy-và-rơi).
    /// </summary>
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
            SpriteFrame f = m.frames[st.frame];
            return (st.y, st.y + f.height);
        }

        [Test]
        public void Jump_and_fall_steps_line_up_on_every_layer_and_the_body_always_has_a_frame()
        {
            int[] sheets = { 99000, 60000, 60300, 50000, 50100, 79800, 79900, 77400, 89900, 83100, 97400 };
            foreach (int motion in new[] { CharacterMotion.JumpMotion, CharacterMotion.FallMotion })
            {
                int count = Load(99000).anims[motion].steps.Count;
                Assert.AreEqual(motion == CharacterMotion.JumpMotion ? 2 : 3, count);
                foreach (int sheet in sheets)
                    Assert.AreEqual(count, Load(sheet).anims[motion].steps.Count, $"tấm {sheet} động tác {motion}");
                SpriteMeta body = Load(99000);
                for (int s = 0; s < count; s++)
                    Assert.IsFalse(body.frames[body.Step(motion, s).frame].IsEmpty, $"thân động tác {motion} bước {s}");
            }
            foreach (int[] t in new[] { CharacterMotion.JumpUp, CharacterMotion.FallDown, CharacterMotion.Landing })
                foreach (int s in t) Assert.Less(s, Load(99000).anims[CharacterMotion.FallMotion].steps.Count);
        }

        [Test]
        public void Takeoff_crouches_three_ticks_then_rises_with_legs_out_like_sqci_G3()
        {
            // sqci G3: m[0] = {0, 0, 0} (Frida), rồi hàng 1 giữ bước 1; G4: m[0] = {0, 0}, rồi bước 1; chạm đất bước 2.
            for (int tick = 0; tick < 3; tick++)
                Assert.AreEqual(0, CharacterMotion.Step(CharacterMotion.JumpUp, tick * CharacterMotion.Tick + 0.001, false), $"tick {tick}");
            Assert.AreEqual(1, CharacterMotion.Step(CharacterMotion.JumpUp, 3 * CharacterMotion.Tick + 0.001, false));
            Assert.AreEqual(1, CharacterMotion.Step(CharacterMotion.JumpUp, 2.0, false), "giữ bước 1 tới hết lúc lên");
            Assert.AreEqual(0, CharacterMotion.Step(CharacterMotion.FallDown, CharacterMotion.Tick + 0.001, false));
            Assert.AreEqual(1, CharacterMotion.Step(CharacterMotion.FallDown, 2 * CharacterMotion.Tick + 0.001, false));
            CollectionAssert.AreEqual(new[] { 2 }, CharacterMotion.Landing);
        }

        [Test]
        public void Falling_legs_hang_below_the_default_outfits_but_the_rising_crouch_hides_them()
        {
            SpriteMeta body = Load(99000);
            // Rơi bước 1 (tay dang, chân duỗi, như video ở 3,85 s): chân thân 99000 thò dưới áo mặc định của cả hai giới.
            foreach (int outfit in new[] { CharacterLook.MaleClothing, CharacterLook.FemaleClothing })
                Assert.Greater(Span(body, 4, 1).bottom, Span(Load(outfit), 4, 1).bottom + 10, $"áo {outfit}");
            // Lên bước 0 (3 tick thu chân lúc bật): đáy thân trùng đáy áo 79900, chân nằm sau váy và kiếm, đúng như tấm vẽ.
            Assert.AreEqual(Span(body, 3, 0).bottom, Span(Load(CharacterLook.FemaleClothing), 3, 0).bottom, 2);
            // Bộ 77400 của nhân vật trong video có giày đỏ ngay trong tấm áo: đáy áo xuống tới đáy thân khi rơi.
            Assert.GreaterOrEqual(Span(Load(77400), 4, 1).bottom + 4, Span(body, 4, 1).bottom);
        }
    }
}
