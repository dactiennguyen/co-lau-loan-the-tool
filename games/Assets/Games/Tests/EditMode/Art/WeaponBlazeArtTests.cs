using System.Linq;
using Games.Core.Art;
using Games.UI;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests.Art
{
    public class WeaponBlazeArtTests
    {
        static readonly int[] Level151 = { 88900, 89400, 89500, 89600, 89700, 89800 };

        [Test]
        public void Only_the_level_151_weapons_have_effects_above_16_and_every_frame_has_flame_roots()
        {
            WeaponBlazeArt art = WeaponBlazeArt.Load();
            Assert.IsNotNull(art);
            Assert.IsNotNull(art.blazeShader);
            Assert.IsNotNull(art.rimShader);
            Assert.AreEqual(WeaponFxSpec.Elements.Count, art.crescents.Length);
            Assert.IsTrue(art.crescents.All(c => c != null));
            CharacterFxArt pages = CharacterFxArt.Load();
            foreach (CharacterFxArt.Weapon w in pages.weapons)
            {
                BlazeWeapon blaze = art.Find(w.id);
                if (!Level151.Contains(w.id - 99))
                {
                    Assert.IsNull(blaze, $"tấm {w.id}");
                    continue;
                }
                Assert.AreEqual(pages.Sheet(w.id).Subs.Count, blaze.Subs.Count, $"tấm {w.id}");
                Assert.IsTrue(blaze.Subs.All(s => s != null), $"tấm {w.id}");
            }
            foreach (int sheet in Level151) Assert.IsNotNull(art.Find(sheet + 99), $"tấm {sheet}");
        }

        [Test]
        public void The_rig_adds_the_layers_at_17_and_drops_them_when_the_weapon_changes()
        {
            var host = new GameObject("Host", typeof(RectTransform), typeof(Canvas));
            try
            {
                var rig = new CharacterRig((RectTransform)host.transform, CharacterSheets.Load(), 0.5f);
                CharacterLook Look(int weapon, int level) => new CharacterLook { Hair = 50100, Face = 60300, Weapon = weapon, WeaponLevel = level, WeaponElement = 1 };
                int Shown() => host.GetComponentsInChildren<BlazeMesh>(true).Count(m => !m.IsEmpty);
                rig.Show(Look(89800, 16), null, null);
                Assert.AreEqual(0, Shown());
                rig.Show(Look(89800, 17), null, null);
                int flames = Shown();
                Assert.Greater(flames, 0);
                rig.Show(Look(89800, 18), null, null);
                Assert.Greater(Shown(), flames, "+18 thêm vệt sáng");
                rig.Show(Look(83100, 20), null, null);
                Assert.AreEqual(0, Shown(), "vũ khí cấp thấp không có");
                rig.Show(Look(89500, 20), null, null);
                Assert.Greater(Shown(), flames);
                rig.DrawnLayers = 4;
                Assert.AreEqual(0, Shown(), "chân dung không vẽ vũ khí");
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
