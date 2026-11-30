using Games.Core.Auth;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudInfoSpec;

namespace Games.Tests
{
    public class HudPortraitTests
    {
        [TestCase(620, 1240, 150, 12, 75)]
        [TestCase(1, 1240, 150, 12, 12)]
        [TestCase(0, 1240, 150, 12, 0)]
        [TestCase(1240, 1240, 150, 12, 150)]
        [TestCase(1239, 1240, 150, 12, 149)]
        [TestCase(5, 0, 150, 12, 0)]
        [TestCase(374, 1000, 142, 8, 53)]
        [TestCase(1, 1000, 142, 8, 8)]
        public void Bar_width_matches_sqh_a(long value, long max, int full, int min, int expected)
        {
            Assert.AreEqual(expected, HudInfo.BarWidth(value, max, full, min), "com.mh.o.sqh.a(JJII)I 0x1cbdaf0");
        }

        [Test]
        public void Portrait_is_the_standing_still_head_without_weapon_wings_or_aura()
        {
            if (CharacterSheets.Load() == null) Assert.Ignore("no CharacterSheets resource");
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var info = new HudInfo((RectTransform)host.transform, () => { });
                var c = new CharacterRecord { name = "test", level = 55, weapon = 83100, weaponLevel = 16, weaponElement = 1, wing = 130000, aura = 4 };
                info.Show(c, null, new HudState { Hp = 1240, MaxHp = 1240, ExpPercent = 37.4f });
                Transform portrait = host.transform.Find("Info/Portrait");
                Assert.NotNull(portrait);
                Assert.AreEqual(Spec.CircleRadius * 2 * HudStageSpec.Scale, ((RectTransform)portrait).sizeDelta.x, 0.01f);
                Transform rig = portrait.Find("Character");
                Assert.NotNull(rig);
                Assert.Less(rig.localScale.x, 0, "sqr.a(true) = vùng lật ngang");
                foreach (Image img in rig.GetComponentsInChildren<Image>(true))
                {
                    if (img.name == "Weapon") Assert.IsFalse(img.enabled, "sqci.a(sql, x, y) vẽ 4 lớp, không có vũ khí");
                    if (img.name.StartsWith("Wing") || img.name.StartsWith("Aura")) Assert.IsFalse(img.enabled && img.gameObject.activeInHierarchy, "không có cánh, hào quang");
                }
                Assert.IsFalse(host.transform.Find("Info/Fallback").gameObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
