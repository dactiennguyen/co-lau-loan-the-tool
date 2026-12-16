using System.IO;
using Games.EditorTools;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Games.Tests
{
    public class TextureFilterTests
    {
        const string Root = TextureFilterSpec.Root;

        [TestCase("characters/99000.png", FilterMode.Point)]
        [TestCase("characters/400000.png", FilterMode.Point)]
        [TestCase("characters/m50000.png", FilterMode.Bilinear)]
        [TestCase("characters/99099.png", FilterMode.Bilinear)]
        [TestCase("characters/140700.png", FilterMode.Bilinear)]
        [TestCase("characters/140800.png", FilterMode.Bilinear)]
        [TestCase("characters/140900.png", FilterMode.Bilinear)]
        [TestCase("weapons/400100.png", FilterMode.Point)]
        [TestCase("maps/1.png", FilterMode.Point)]
        [TestCase("maps/10019.png", FilterMode.Point)]
        [TestCase("maps/10052.png", FilterMode.Bilinear)]
        [TestCase("maps/10053.png", FilterMode.Bilinear)]
        [TestCase("maps/10054.png", FilterMode.Bilinear)]
        [TestCase("maps/10056.png", FilterMode.Bilinear)]
        [TestCase("unclassified/text_win.png", FilterMode.Point)]
        [TestCase("unclassified/crystal_blue.png", FilterMode.Point)]
        [TestCase("unclassified/tab.png", FilterMode.Point)]
        [TestCase("unclassified/200000.png", FilterMode.Point)]
        [TestCase("unclassified/corner/corner_1.png", FilterMode.Point)]
        [TestCase("skills/skill_icons_legacy.png", FilterMode.Point)]
        [TestCase("fonts/libgdx/lsans-15.png", FilterMode.Point)]
        [TestCase("ui/hud_panel.png", FilterMode.Bilinear)]
        [TestCase("unclassified/slot-focus.png", FilterMode.Bilinear)]
        [TestCase("ui/x1/btn_blue.png", FilterMode.Bilinear)]
        [TestCase("ui/x1/tab.png", FilterMode.Bilinear)]
        [TestCase("mobs/100000.png", FilterMode.Bilinear)]
        [TestCase("vfx/battle/9220.png", FilterMode.Bilinear)]
        [TestCase("items/i0.png", FilterMode.Bilinear)]
        [TestCase("pets-wings/pet_9300.png", FilterMode.Bilinear)]
        [TestCase("skills/x1/skill_tree_bg.png", FilterMode.Bilinear)]
        public void Each_image_takes_the_filter_of_the_game_loader_that_draws_it(string rel, FilterMode mode)
        {
            Assert.AreEqual(mode, TextureFilterSpec.Filter(Root + rel), rel);
        }

        [Test]
        public void Only_msdf_fonts_get_mipmaps_like_MipMapLinearNearest()
        {
            Assert.IsTrue(TextureFilterSpec.Mipmaps(Root + "fonts/msdf/azuki.png"));
            Assert.IsFalse(TextureFilterSpec.Mipmaps(Root + "fonts/libgdx/lsans-15.png"));
            Assert.IsFalse(TextureFilterSpec.Mipmaps(Root + "characters/99000.png"));
        }

        [Test]
        public void Only_listed_level_151_sheets_skip_gpu_compression()
        {
            Assert.IsTrue(TextureFilterSpec.Uncompressed(Root + "characters/89800.png"));
            Assert.IsTrue(TextureFilterSpec.Uncompressed(Root + "characters/79100.png"));
            Assert.IsFalse(TextureFilterSpec.Uncompressed(Root + "characters/89100.png"), "vũ khí gốc vẫn nén");
            Assert.IsFalse(TextureFilterSpec.Uncompressed(Root + "characters/m94000.png"));
            Assert.IsFalse(TextureFilterSpec.Uncompressed("Assets/Other/characters/89800.png"));
            foreach (string name in TextureFilterSpec.UncompressedFiles)
                Assert.IsTrue(File.Exists(Root + name + ".png"), name);
        }

        [Test]
        public void Every_listed_point_file_exists()
        {
            foreach (string name in TextureFilterSpec.PointFiles)
                Assert.IsTrue(File.Exists(Root + name + ".png"), name);
            foreach (string folder in TextureFilterSpec.PointFolders)
                Assert.IsTrue(Directory.Exists(Root + folder), folder);
        }

        [TestCase("characters/99000.png", FilterMode.Point)]
        [TestCase("unclassified/text_win.png", FilterMode.Point)]
        [TestCase("ui/hud_panel.png", FilterMode.Bilinear)]
        public void The_importer_applies_the_rule(string rel, FilterMode mode)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + rel);
            if (tex == null) Assert.Ignore("GameAssets not imported");
            Assert.AreEqual(mode, tex.filterMode, rel);
        }

        [Test]
        public void The_recolor_ramp_is_sampled_nearest_like_the_game_lut()
        {
            Assert.AreEqual(FilterMode.Point, CharacterRigSpec.RampFilter);
        }
    }
}
