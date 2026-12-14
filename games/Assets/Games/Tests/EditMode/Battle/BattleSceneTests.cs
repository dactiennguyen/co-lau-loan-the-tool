using System.Linq;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Nền trận theo bản đồ (docs/app/battle-screen.md#nền-theo-bản-đồ-remake).</summary>
    public sealed class BattleSceneTests
    {
        [Test]
        public void Every_scene_is_used_by_a_map_and_has_both_pictures()
        {
            string[] used = Enumerable.Range(1, 31).Select(BattleSceneSpec.ForMap).Where(s => s != null).Distinct().ToArray();
            CollectionAssert.AreEquivalent(BattleSceneSpec.Addresses, used);
            foreach (int map in Enumerable.Range(1, 31).Where(m => BattleSceneSpec.ForMap(m) != null))
            {
                BattleSceneArt art = BattleSceneArt.ForMap(map);
                Assert.IsNotNull(art, $"M{map}");
                Assert.AreEqual(new Vector2(2148, 1200), art.For(false).rect.size, $"M{map} ngang");
                Assert.AreEqual(new Vector2(1024, 1024), art.For(true).rect.size, $"M{map} dọc");
            }
        }

        static BattleStage Stage(GameObject host, int map, bool arena = false)
        {
            BattleStart start = null;
            var src = new OfflineBattleSource { Seed = 7 };
            src.Started += s => start = s;
            src.Challenge(BattlePoses.Target(), new CharacterRecord { name = "test", level = 15, element = 1 });
            for (int i = 0; i < 1000 && start == null; i++) src.Tick();
            start.Map = map;
            start.Arena = arena;
            return new BattleStage(UiKit.Node(host.transform, "Stage"), start, null, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, new System.Random(7));
        }

        [TestCase(17, false, "Highlands")]
        [TestCase(29, true, "Arena")]
        [TestCase(10, false, "bkplay")]
        public void The_stage_draws_the_scene_of_the_map_over_the_whole_screen(int map, bool arena, string picture)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var back = Stage(host, map, arena).Center.Find("Background").GetComponent<Image>();
                Assert.AreEqual(picture, back.sprite.texture.name);
                Vector2 size = back.rectTransform.sizeDelta / HudStageSpec.Scale;
                Assert.AreEqual(1068, size.x, 0.5f);
                Assert.AreEqual(1068 * 1200f / 2148, size.y, 0.5f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void A_map_without_its_own_scene_keeps_the_shared_backdrop()
        {
            foreach (int map in new[] { 0, 10, 14 }) Assert.IsNull(BattleSceneArt.ForMap(map), $"M{map}");
        }

        [Test]
        public void Scenes_are_downloaded_with_the_rest_but_never_preloaded()
        {
            CollectionAssert.IsSubsetOf(ContentSpec.OnDemand, ContentSpec.Addresses);
            CollectionAssert.IsEmpty(ContentSpec.OnDemand.Intersect(ContentSpec.BootLoad));
        }

        [Test]
        public void Caves_and_the_night_arena_are_not_darkened_at_night()
        {
            foreach (int map in new[] { 15, 18, 21, 22, 23, 24, 29 }) Assert.IsFalse(BattleSceneSpec.FollowsDayNight(BattleSceneSpec.ForMap(map)), $"M{map}");
            foreach (int map in new[] { 1, 4, 7, 16, 17, 30, 31 }) Assert.IsTrue(BattleSceneSpec.FollowsDayNight(BattleSceneSpec.ForMap(map)), $"M{map}");
        }
    }
}
