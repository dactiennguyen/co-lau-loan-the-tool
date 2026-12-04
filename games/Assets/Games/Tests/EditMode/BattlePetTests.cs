using System.IO;
using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattlePetTests
    {
        static string Asset(string path) => Path.Combine(UnityEngine.Application.dataPath, "GameAssets", path);

        static Pet MakePet(int id) => new Pet(PetSheet.Parse(File.ReadAllText(Asset($"pets-wings/pet_{id}.pet.bytes"))), 0);

        [Test]
        public void The_battle_pet_stands_behind_the_owner_point_like_z_sqc()
        {
            (int pet, int side, bool wings, int x, int y, bool left, bool grounded)[] cases =
            {
                (9300, 0, false, 252, 400, false, true), (9300, 1, false, 348, 400, true, true), (9301, 0, false, 225, 380, false, false),
                (9300, 0, true, 204, 400, false, true), (9301, 1, true, 408, 380, true, false),
            };
            foreach (var c in cases)
            {
                var b = new BattlePet(MakePet(c.pet), c.side, c.wings);
                b.Place(300, 400);
                PetFollow f = b.Pet.Follow;
                Assert.AreEqual((c.x, c.y, c.left, c.grounded), (f.X, f.Y, f.FacingLeft, f.Grounded), $"{c.pet} side {c.side} wings {c.wings}");
                for (int t = 0; t < 50; t++) b.Step();
                Assert.AreEqual((c.x, c.y, c.left), (f.X, f.Y, f.FacingLeft));
                Assert.AreEqual(PetSpec.Motion.Idle, f.Motion);
                Assert.AreEqual(50, b.Pet.Animator.Ticks);
            }
        }

        [Test]
        public void The_battle_pet_owner_is_the_middle_of_the_box_and_ignores_the_lunge()
        {
            var player = new FighterMotion(false, 0, 232, 420, BattleFighterSpec.Player.FrameW, BattleFighterSpec.Player.FrameH);
            var mob = new FighterMotion(true, 1, 860 - 117, 420, 117, 71, m => m == BattleFighterSpec.Swing ? 8 : m == BattleFighterSpec.Hurt ? 8 : m == BattleFighterSpec.Lunge ? 1 : 28, 5);
            var b = new BattlePet(MakePet(9300), 0, false);
            b.Place(BattlePet.OwnerPoint(player.HomeX, player.W), player.HomeY);
            Assert.AreEqual((274, 420), (b.OwnerX, b.OwnerY));
            int x = b.Pet.Follow.X;
            player.Attack(mob, BattleFighterSpec.Flags.SwordHits - BattleFighterSpec.Spark.Trim, false, false, false, false, false);
            int maxX = player.X;
            for (int t = 0; t < 40; t++)
            {
                player.Step();
                mob.Step();
                b.Step();
                maxX = System.Math.Max(maxX, player.X);
                Assert.AreEqual(x, b.Pet.Follow.X);
            }
            Assert.Greater(maxX, player.HomeX);
            Assert.AreEqual((274, 420), (b.OwnerX, b.OwnerY));
        }
    }
}
