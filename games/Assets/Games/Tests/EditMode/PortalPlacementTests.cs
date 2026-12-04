using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class PortalPlacementTests
    {
        [Test]
        public void Gate_box_is_the_place_record_and_overlap_is_strict_like_sqno_b()
        {
            var p = new MapPlace { type = MapPlace.Portal, id = 1013, name = "Lạc Cốc", x = 1183, y = 704 };
            Assert.AreEqual((1727, 984, 48, 48), PortalPlacement.Record(p), "bản ghi 32 × 32: d = ceil(3x/2) − f/2 (Frida 1167 → 1727), f = g = 48");
            Assert.AreEqual((NpcPlacement.RecordLeft(p.x), NpcPlacement.RecordTop(p.y)), (PortalPlacement.Record(p).left, PortalPlacement.Record(p).top));
            // MT1 (03/12, Frida game 1.2.0 + s2c/11 cùng phiên): biển "Bản đồ" M1 x 0, y 656, w 64, h 32 → (−48, 960, 96, 48); chân = (16, 688).
            var map = new MapPlace { type = MapPlace.Portal, id = 0, name = "Bản đồ", x = 16, y = 688, w = 64, h = 32 };
            Assert.AreEqual((-48, 960, 96, 48), PortalPlacement.Record(map), "bản ghi rộng 64: d = ceil(1,5·x) − f/2, không lệch theo w");
            var gate = new MapPlace { type = MapPlace.Portal, id = 1010, name = "Cổ Phong", x = 34 + 16, y = 336 + 32 };
            Assert.AreEqual((27, 480, 48, 48), PortalPlacement.Record(gate), "Frida MT1: Cổ Phong x 34, y 336 → d 27, e 480");
            var r = (left: 125, top: 200, width: 48, height: 48);
            Assert.IsFalse(PortalPlacement.Touches(r, 100, 200), "nob.py: m (100,200,25,48) vs (125,200,48,48) → 0");
            Assert.IsTrue(PortalPlacement.Touches((124, 200, 48, 48), 100, 200));
            Assert.IsFalse(PortalPlacement.Touches((52, 200, 48, 48), 100, 200));
            Assert.IsTrue(PortalPlacement.Touches((53, 200, 48, 48), 100, 200));
            Assert.IsFalse(PortalPlacement.Touches((100, 248, 48, 48), 100, 200));
            Assert.IsTrue(PortalPlacement.Touches((100, 247, 48, 48), 100, 200));
            Assert.IsFalse(PortalPlacement.Touches((100, 152, 48, 48), 100, 200));
            Assert.IsTrue(PortalPlacement.Touches((100, 153, 48, 48), 100, 200));
        }

        [Test]
        public void Portal_direction_follows_the_map_half_and_picks_the_entry_key()
        {
            var west = new MapPlace { type = MapPlace.Portal, x = 100, y = 300 };
            var east = new MapPlace { type = MapPlace.Portal, x = 3000, y = 300 };
            Assert.AreEqual(MapEntitySpec.Portal.FacesLeft, PortalPlacement.Dir(west, 100), "sqfu.<init>: jn.d / 48 < cột / 2 → b(0)");
            Assert.AreEqual(MapEntitySpec.Portal.FacesRight, PortalPlacement.Dir(east, 100), "nửa phải → b(1)");
            const int L = MapEntitySpec.Portal.FacesLeft, R = MapEntitySpec.Portal.FacesRight;
            Assert.IsTrue(PortalPlacement.EntersByKey(MapPlace.Portal, L, AttackSpec.Key.Left, 24, 0, 48), "keysweep ks1: d = 0, phím 97, m.a ≤ N.A + N.C/2 (24 gửi)");
            Assert.IsFalse(PortalPlacement.EntersByKey(MapPlace.Portal, L, AttackSpec.Key.Left, 25, 0, 48), "ks1b: 25 không gửi");
            Assert.IsTrue(PortalPlacement.EntersByKey(MapPlace.Portal, L, AttackSpec.Key.Left, 30, 0, 60), "ks1c: N.C = 60 → 30 gửi");
            Assert.IsFalse(PortalPlacement.EntersByKey(MapPlace.Portal, L, AttackSpec.Key.Left, 31, 0, 60));
            Assert.IsTrue(PortalPlacement.EntersByKey(MapPlace.Portal, R, AttackSpec.Key.Right, 3989, 4000, 48), "ks0: d = 1, phím 96, m.a + 25 ≥ N.A + N.C/2 − 10");
            Assert.IsFalse(PortalPlacement.EntersByKey(MapPlace.Portal, R, AttackSpec.Key.Right, 3988, 4000, 48));
            Assert.IsTrue(PortalPlacement.EntersByKey(MapPlace.Portal, R, AttackSpec.Key.Right, 3995, 4000, 60), "ks0c: N.C = 60 → −5 gửi");
            Assert.IsFalse(PortalPlacement.EntersByKey(MapPlace.Portal, R, AttackSpec.Key.Right, 3994, 4000, 60));
            Assert.IsFalse(PortalPlacement.EntersByKey(MapPlace.Portal, L, AttackSpec.Key.Right, 0, 0, 48), "ks3: d = 0, phím 96 không gửi");
            Assert.IsFalse(PortalPlacement.EntersByKey(MapPlace.Portal, R, AttackSpec.Key.Left, 4000, 4000, 48), "ks2: d = 1, phím 97 không gửi");
            foreach (int k in new[] { AttackSpec.Key.Up, AttackSpec.Key.Down })
                Assert.IsFalse(PortalPlacement.EntersByKey(MapPlace.Portal, R, k, 4000, 4000, 48), "98, 99 không gửi");
            Assert.IsFalse(PortalPlacement.EntersByKey(MapPlace.Vortex, R, AttackSpec.Key.Right, 4000, 4000, 48), "ks4: loại 1 (sqii) không vào bằng phím");
        }
    }
}
