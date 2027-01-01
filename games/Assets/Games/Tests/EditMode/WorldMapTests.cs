using Games.Core.Common;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Spec = Games.UI.Specs.HudWorldMapSpec;

namespace Games.Tests
{
    public class WorldMapTests
    {
        const int ThanhKhe = 0, VanSon = 1, CoPhong = 2, LamLinh = 8;

        [Test]
        public void Seventeen_regions_in_sqbx_order_then_m30_m31_m33_m34()
        {
            Assert.AreEqual(21, Spec.Regions.Length);
            Assert.AreEqual("Thanh Khê", Spec.Regions[ThanhKhe].Name);
            Assert.AreEqual("Cổ Phong", Spec.Regions[CoPhong].Name);
            Assert.AreEqual("Mẫu Sơn", Spec.Regions[16].Name);
            Assert.AreEqual("Tuyết Lĩnh", Spec.Regions[17].Name);
            Assert.AreEqual("Hỏa Diệm Sơn", Spec.Regions[18].Name);
            Assert.AreEqual("Vạn Độc Trạch", Spec.Regions[19].Name);
            Assert.AreEqual("Bích Hải Đảo", Spec.Regions[20].Name);
            for (int i = 0; i < 17; i++) Assert.AreEqual(i, Spec.Regions[i].Row, Spec.Regions[i].Name);
            foreach (Spec.Region r in Spec.Regions)
            {
                Assert.IsTrue(r.Hit.xMin >= 0 && r.Hit.xMax <= Spec.MapW && r.Hit.yMin >= 0 && r.Hit.yMax <= Spec.MapH, r.Name);
                Assert.AreEqual(60, r.Hit.height, r.Name);
            }
        }

        [Test]
        public void M30_m31_m33_m34_regions_read_rows_29_30_32_33_of_the_packet()
        {
            Assert.AreEqual(29, WorldMapRules.RowOf(17));
            Assert.AreEqual(30, WorldMapRules.RowOf(18));
            Assert.AreEqual(32, WorldMapRules.RowOf(19));
            Assert.AreEqual(33, WorldMapRules.RowOf(20));
            Assert.AreEqual(-1, WorldMapRules.RowOf(21));
            Assert.AreEqual(17, WorldMapRules.RegionOfRow(29));
            Assert.AreEqual(18, WorldMapRules.RegionOfRow(30));
            Assert.AreEqual(-1, WorldMapRules.RegionOfRow(31)); // M32 Chiến Trường Tranh Bá: đóng, không có ô
            Assert.AreEqual(19, WorldMapRules.RegionOfRow(32));
            Assert.AreEqual(20, WorldMapRules.RegionOfRow(33));
            Assert.AreEqual(-1, WorldMapRules.RegionOfRow(17)); // Luyện Ngục 1: không có ô
            Assert.AreEqual(-1, WorldMapRules.RegionOfRow(-1));

            var s = new HudState();
            for (int row = 0; row < 34; row++)
                s.WorldMap.Regions.Add(new WorldMapState.WorldRegion { Level = row == 29 ? 190 : row == 30 ? 210 : row == 32 ? 230 : row == 33 ? 250 : row, Locked = row == 30 || row >= 32 });
            Assert.AreEqual(190, WorldMapRules.LevelOf(s, 17));
            Assert.IsFalse(WorldMapRules.LockedOf(s, 17));
            Assert.AreEqual(210, WorldMapRules.LevelOf(s, 18));
            Assert.IsTrue(WorldMapRules.LockedOf(s, 18));
            Assert.AreEqual(230, WorldMapRules.LevelOf(s, 19));
            Assert.IsTrue(WorldMapRules.LockedOf(s, 19));
            Assert.AreEqual(250, WorldMapRules.LevelOf(s, 20));
            Assert.IsTrue(WorldMapRules.LockedOf(s, 20));
            Assert.AreEqual(2, WorldMapRules.LevelOf(s, CoPhong));
            s.WorldMap.Regions.RemoveAt(33); // server chưa có M34: 33 dòng, ô M34 không có số, bị khoá
            Assert.AreEqual(0, WorldMapRules.LevelOf(s, 20));
            Assert.IsTrue(WorldMapRules.LockedOf(s, 20));
            Assert.IsFalse(WorldMapRules.EnterEnabled(20, WorldMapRules.LockedOf(s, 20)));
            Assert.AreEqual(WorldMapTap.None, WorldMapRules.Tap(20, 20, WorldMapRules.LockedOf(s, 20), false));
            s.WorldMap.Regions.RemoveRange(31, 2); // server cũ chưa có M32, M33: 31 dòng, ô M33 không có số, bị khoá
            Assert.AreEqual(0, WorldMapRules.LevelOf(s, 19));
            Assert.IsTrue(WorldMapRules.LockedOf(s, 19));
            Assert.IsFalse(WorldMapRules.LockedOf(s, 17));
            s.WorldMap.Regions.RemoveRange(25, 6); // server cũ: 25 dòng
            Assert.AreEqual(0, WorldMapRules.LevelOf(s, 17));
            Assert.IsTrue(WorldMapRules.LockedOf(s, 17));
            Assert.IsFalse(WorldMapRules.LockedOf(s, CoPhong));
        }

        [Test]
        public void Level_hidden_on_current_region_and_at_one_or_below()
        {
            Assert.IsFalse(WorldMapRules.LevelVisible(ThanhKhe, ThanhKhe, 50));
            Assert.IsFalse(WorldMapRules.LevelVisible(VanSon, ThanhKhe, 1));
            Assert.IsFalse(WorldMapRules.LevelVisible(VanSon, ThanhKhe, 0));
            Assert.IsTrue(WorldMapRules.LevelVisible(VanSon, ThanhKhe, 2));
            Assert.IsTrue(WorldMapRules.LevelVisible(ThanhKhe, -1, 10));
            Assert.AreEqual("(Lv.130)", WorldMapRules.LevelText(130));
        }

        [Test]
        public void Level_colour_ff7366_only_when_above_the_character()
        {
            Assert.AreEqual(UiColor.Of(0xFF7366), WorldMapRules.LevelColor(130, 121));
            Assert.AreEqual(UiColor.Of(Palette.Black), WorldMapRules.LevelColor(120, 121));
            Assert.AreEqual(UiColor.Of(Palette.Black), WorldMapRules.LevelColor(121, 121));
        }

        [Test]
        public void Name_red_for_selected_white_otherwise()
        {
            Assert.AreEqual(Color.red, WorldMapRules.NameColor(CoPhong, CoPhong));
            Assert.AreEqual(Color.white, WorldMapRules.NameColor(ThanhKhe, CoPhong));
        }

        [Test]
        public void Enter_button_follows_the_lock_not_the_level()
        {
            Assert.IsTrue(WorldMapRules.EnterEnabled(ThanhKhe, false));
            Assert.IsFalse(WorldMapRules.EnterEnabled(LamLinh, true));
            Assert.IsFalse(WorldMapRules.EnterEnabled(-1, false));
            Assert.IsFalse(WorldMapRules.EnterEnabled(Spec.Regions.Length, false));
        }

        [Test]
        public void Tap_selects_another_region_and_enters_the_selected_unlocked_one()
        {
            Assert.AreEqual(WorldMapTap.Select, WorldMapRules.Tap(CoPhong, ThanhKhe, false, false));
            Assert.AreEqual(WorldMapTap.Select, WorldMapRules.Tap(ThanhKhe, CoPhong, true, false));
            Assert.AreEqual(WorldMapTap.Enter, WorldMapRules.Tap(ThanhKhe, ThanhKhe, false, false));
            Assert.AreEqual(WorldMapTap.None, WorldMapRules.Tap(CoPhong, CoPhong, true, false));
            Assert.AreEqual(WorldMapTap.None, WorldMapRules.Tap(CoPhong, ThanhKhe, false, true));
            Assert.AreEqual(WorldMapTap.None, WorldMapRules.Tap(Spec.Regions.Length, ThanhKhe, false, false));
        }

        [Test]
        public void Open_scroll_centres_the_selected_region_clamped()
        {
            Assert.AreEqual(new Vector2(0, 220), WorldMapRules.ScrollFor(Spec.Regions[ThanhKhe].Hit, HudStageSpec.Width, HudStageSpec.Height));
            Assert.AreEqual(new Vector2(0, 220), WorldMapRules.ScrollFor(Spec.Regions[CoPhong].Hit, HudStageSpec.Width, HudStageSpec.Height));
            Assert.AreEqual(new Vector2(0, 0), WorldMapRules.ScrollFor(Spec.Regions[16].Hit, HudStageSpec.Width, HudStageSpec.Height));
            Vector2 mid = WorldMapRules.ScrollFor(Spec.Regions[VanSon].Hit, 600, 300);
            Assert.AreEqual(new Vector2(701 + 37 - 300, 420 + 30 - 150), mid);
            Assert.AreEqual(new Vector2(0, 0), WorldMapRules.ScrollFor(Spec.Regions[VanSon].Hit, 1200, 800));
        }

        [Test]
        public void Markers_hand_at_hit_centre_hero_above_hit_box_bobbing_two_units()
        {
            Rect hit = Spec.Regions[ThanhKhe].Hit;
            Assert.AreEqual(new Vector2(423, 475), WorldMapRules.HandTopLeft(hit));
            Assert.AreEqual(new Vector2(403, 399), WorldMapRules.HeroTopLeft(hit));
            Assert.AreEqual(0, WorldMapRules.Bob(0), 1e-5f);
            Assert.AreEqual(2, WorldMapRules.Bob(0.6f), 1e-5f);
            Assert.AreEqual(0, WorldMapRules.Bob(1.2f), 1e-4f);
            Assert.AreEqual(WorldMapRules.Bob(0.3f), WorldMapRules.Bob(1.5f), 1e-4f);
        }

        [Test]
        public void Region_data_is_empty_safe()
        {
            var s = new HudState { WorldMap = { Regions = new System.Collections.Generic.List<WorldMapState.WorldRegion>(), CurrentRegion = 40 } };
            Assert.AreEqual(0, WorldMapRules.LevelOf(s, CoPhong));
            Assert.IsFalse(WorldMapRules.LockedOf(s, CoPhong));
            Assert.AreEqual(-1, WorldMapRules.CurrentOf(s));
            Assert.AreEqual(Spec.DefaultRegion, WorldMapRules.FirstSelected(-1));
            Assert.AreEqual(CoPhong, WorldMapRules.FirstSelected(CoPhong));
            s.WorldMap.Regions.Add(new WorldMapState.WorldRegion { Level = 0 });
            s.WorldMap.Regions.Add(new WorldMapState.WorldRegion { Level = 10 });
            s.WorldMap.Regions.Add(new WorldMapState.WorldRegion { Level = 130, Locked = true });
            Assert.AreEqual(130, WorldMapRules.LevelOf(s, CoPhong));
            Assert.IsTrue(WorldMapRules.LockedOf(s, CoPhong));
            Assert.IsFalse(WorldMapRules.LockedOf(null, CoPhong));
        }
    }
}
