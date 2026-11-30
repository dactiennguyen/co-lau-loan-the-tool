using System;
using System.Linq;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class ArtTests
    {
        static readonly byte[] Version3 =
        {
            3, 0, 0, 0xEB, 0x8C, 0, 64, 0x01, 0x1E, 1, 0, 1,
            0, 0, 0, 150, 0, 64, 0, 42,
            1, 0, 0, 168, 0, 162, 2,
            0, 0, 0, 60, 0, 44,
            0, 0, 0, 60, 0, 40,
        };

        static readonly byte[] Version1 = { 1, 0, 1, 0x64, 0xA4, 1, 0, 1, 2, 0, 0, 12, 0xFF, 0xEE, 0, 0, 12, 0xFF, 0xED };

        [Test]
        public void A_version_3_meta_gives_frames_and_steps_on_the_shared_canvas()
        {
            SpriteMeta m = SpriteMeta.Parse(Version3);
            Assert.AreEqual(60300, m.id);
            Assert.AreEqual(286, m.sheetHeight);
            Assert.AreEqual(1, m.Scale);
            Assert.AreEqual(150, m.frames[0].y);
            Assert.AreEqual(168, m.anims[0].canvasWidth);
            Assert.AreEqual(44, m.Step(0, 0).y);
            Assert.AreEqual(40, m.Step(0, 3).y, "steps loop");
        }

        [Test]
        public void A_version_1_meta_reads_signed_offsets_and_is_drawn_three_times_larger()
        {
            SpriteMeta m = SpriteMeta.Parse(Version1);
            Assert.AreEqual(91300, m.id);
            Assert.AreEqual(3, m.Scale);
            Assert.AreEqual(1, m.anims[0].count);
            Assert.AreEqual(12, m.Step(0, 0).x);
            Assert.AreEqual(-19, m.Step(0, 1).y);
        }

        [Test]
        public void A_meta_with_bytes_left_over_or_cut_short_is_rejected()
        {
            var longer = new byte[Version1.Length + 1];
            Version1.CopyTo(longer, 0);
            Assert.Throws<FormatException>(() => SpriteMeta.Parse(longer));
            Assert.Throws<FormatException>(() => SpriteMeta.Parse(new byte[] { 3, 0, 0 }));
        }

        [Test]
        public void The_ramp_puts_the_target_at_the_anchor_and_keeps_outlines_dark_and_shine_white()
        {
            uint[] ramp = Recolor.Approximate(0xFFCA1C19, 0.4f);
            Assert.AreEqual(256, ramp.Length);
            Assert.AreEqual(0xFF000000u, ramp[0]);
            Assert.AreEqual(0xFFFFFFFFu, ramp[255]);
            Assert.AreEqual(0xFFCA1C19u, ramp[102]);
            Assert.AreEqual(1f, Recolor.Luma(0xFFFFFFFF), 1e-5);
            Assert.AreEqual(0.299f, Recolor.Luma(0xFFFF0000), 1e-3);
        }

        [Test]
        public void Colours_of_the_option_list_use_the_ramp_the_game_built()
        {
            uint[] hair = Recolor.Ramp(RecolorChannel.Hair, 0xFFD1F9FF);
            Assert.IsTrue(Recolor.IsExact(RecolorChannel.Hair, 0xD1F9FF));
            Assert.AreEqual(0xFFCCF9FFu, hair[112]);
            Assert.AreEqual(0xFF000000u, hair[0]);
            Assert.AreEqual(0xFFFFFFFFu, hair[255]);
            Assert.IsFalse(Recolor.IsExact(RecolorChannel.Skin, 0xD1F9FF), "the same colour on the other channel is another ramp");
            for (int i = 1; i < CharacterOptionSpec.HairColors.Length; i++)
                Assert.IsTrue(Recolor.IsExact(RecolorChannel.Hair, CharacterOptionSpec.HairColors[i]), "hair " + (i + 1));
            for (int i = 1; i < CharacterOptionSpec.SkinColors.Length; i++)
                Assert.IsTrue(Recolor.IsExact(RecolorChannel.Skin, CharacterOptionSpec.SkinColors[i]), "skin " + (i + 1));
            uint[] grey = Recolor.Ramp(RecolorChannel.Hair, 0xFF82817E);
            Assert.AreEqual(0xFF000000u, grey[0]);
            Assert.AreEqual(0xFFFFFFFFu, grey[255]);
        }

        [Test]
        public void Colour_options_follow_the_server_numbering()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            Assert.AreEqual(15, o.Count(CharacterOptionSet.HairColor));
            Assert.AreEqual(5, o.Count(CharacterOptionSet.Skin));
            Assert.AreEqual("Đen", o.Get(CharacterOptionSet.HairColor, 0).name);
            Assert.AreEqual(0xFFCA1C19u, o.Get(CharacterOptionSet.HairColor, 3).palette[0]);
            Assert.AreEqual(0xFFE2E1E6u, o.Get(CharacterOptionSet.Skin, 3).palette[0]);
        }

        [Test]
        public void The_target_sits_at_the_brightness_of_the_main_source_colour()
        {
            Assert.AreEqual(0x77778Du, Recolor.MainColor(RecolorChannel.Hair));
            Assert.AreEqual(0xFED3BAu, Recolor.MainColor(RecolorChannel.Skin));
            Assert.IsFalse(Recolor.Changes(RecolorChannel.Hair, 0xFF77778D), "the game builds no ramp for the main colour itself");
            uint[] ramp = Recolor.Ramp(RecolorChannel.Hair, 0xFF123456);
            int at = (int)(Recolor.Anchor(RecolorChannel.Hair) * 255);
            foreach (int i in new[] { at, at + 1 })
                for (int shift = 0; shift < 24; shift += 8)
                    Assert.AreEqual((0x123456 >> shift) & 0xFF, (int)(ramp[i] >> shift) & 0xFF, 2.0);
        }

        [Test]
        public void Only_a_one_colour_palette_recolours()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            Assert.IsFalse(o.Get(CharacterOptionSet.HairColor, 0).Recolors, "default keeps the drawn colours");
            Assert.IsTrue(o.Get(CharacterOptionSet.HairColor, 1).Recolors);
            Assert.IsFalse(o.Get(CharacterOptionSet.Skin, 0).Recolors);
            Assert.IsTrue(o.Get(CharacterOptionSet.Skin, 1).Recolors);
        }
    }
}
