using System.IO;
using System.Text.RegularExpressions;
using Games.Core.Art;
using Games.Core.Map;
using Games.Core.Pet;
using NUnit.Framework;

namespace Games.Tests
{
    // docs/app/character-sprites.md#thú-cưng-tệp (`lift`, chỉ có ở bản làm lại)
    public class PetLiftTests
    {
        static readonly int[] Originals = { 9300, 9301, 9302 };

        static string Json(int id) =>
            File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "GameAssets", $"pets-wings/pet_{id}.pet.bytes"));

        static int LiftOf(int frame) => frame % 5 + 3;

        static PetSheet Lifted(int id)
        {
            PetSheet s = PetSheet.Parse(Json(id));
            for (int i = 0; i < s.Frames.Length; i++)
            {
                PetFrame f = s.Frames[i];
                s.Frames[i] = new PetFrame(f.X, f.Y, f.Width, f.Height, f.AnchorX, f.AnchorY, f.HoldMin, f.HoldMax, LiftOf(i));
            }
            s.Lifts = true;
            return s;
        }

        static MapLayout Flat(int cols)
        {
            var l = new MapLayout { rows = 30, cols = cols, tiles = new byte[30 * cols], types = new byte[30 * cols], extra = new byte[30 * cols] };
            for (int c = 0; c < cols; c++) l.types[10 * cols + c] = PetSpec.StandBit;
            return l;
        }

        static PetOwner Owner(int t) => new PetOwner
        {
            X = 300 + (t % 160 < 80 ? t % 80 : 80 - t % 80) * 6,
            FeetY = t % 160 >= 120 ? 380 : 480,
            State = t % 40 < 30 ? PetSpec.Owner.Run : PetSpec.Owner.Stand,
            FacingLeft = t % 160 >= 80,
            Flying = t % 160 >= 120,
            Speed = PetSpec.Owner.Speed,
            HalfWidth = 12,
            ReachX = 500,
            ReachY = 1111,
        };

        [Test]
        public void Lift_is_read_per_frame_and_defaults_to_zero()
        {
            const string json = "{\"id\":9399,\"size\":[100,50],\"frames\":[{\"x\":0,\"y\":0,\"w\":30,\"h\":20,\"ax\":15,\"ay\":19}," +
                "{\"x\":30,\"y\":0,\"w\":30,\"h\":26,\"ax\":15,\"ay\":25,\"lift\":12},{\"x\":60,\"y\":0,\"w\":30,\"h\":20,\"ax\":15,\"ay\":19,\"hold\":4,\"lift\":-2}]," +
                "\"states\":{\"stand\":{\"group\":\"idle\",\"role\":\"base\",\"frames\":[0,1,2]},\"move\":{\"group\":\"move\",\"frames\":[0,1,2,1]}}}";
            PetSheet s = PetSheet.Parse(json);
            Assert.AreEqual(new[] { 0, 12, -2 }, System.Array.ConvertAll(s.Frames, f => f.Lift));
            Assert.AreEqual((15, 25), (s.Frames[1].AnchorX, s.Frames[1].AnchorY), "lift không đổi neo");
            Assert.AreEqual((4, 4), (s.Frames[2].HoldMin, s.Frames[2].HoldMax));
            Assert.IsTrue(s.Lifts);
            PetSheet none = PetSheet.Parse(json.Replace(",\"lift\":12", "").Replace(",\"lift\":-2", ""));
            Assert.AreEqual(new[] { 0, 0, 0 }, System.Array.ConvertAll(none.Frames, f => f.Lift));
            Assert.IsFalse(none.Lifts);
            Assert.AreEqual(0, new PetFrame(1, 2, 3, 4, 5, 6).Lift);
        }

        [Test]
        public void Original_sheets_have_no_lift_and_draw_as_before()
        {
            foreach (int id in Originals)
            {
                PetSheet s = PetSheet.Parse(Json(id));
                Assert.IsFalse(s.Lifts, $"{id}");
                foreach (PetFrame f in s.Frames) Assert.AreEqual(0, f.Lift, $"{id}");
                var pet = new Pet(s, 77);
                MapLayout map = Flat(40);
                for (int t = 0; t < 400; t++)
                {
                    pet.Tick(Owner(t), map);
                    int bob = !s.Flies && pet.Follow.Motion == PetSpec.Motion.Fly && (pet.Animator.Step & 1) != 0 ? pet.Follow.Bob : 0;
                    Assert.AreEqual(0, pet.FrameLift, $"{id} tick {t}");
                    Assert.AreEqual(bob, pet.DrawLift, $"{id} tick {t}");
                }
            }
        }

        [Test]
        public void Json_lift_reaches_every_frame_of_a_real_sheet()
        {
            string json = Regex.Replace(Json(9302), "\"ay\":(-?\\d+)", "\"ay\":$1,\"lift\":7");
            PetSheet s = PetSheet.Parse(json);
            Assert.IsTrue(s.Lifts);
            foreach (PetFrame f in s.Frames) Assert.AreEqual(7, f.Lift);
            PetSheet plain = PetSheet.Parse(Json(9302));
            Assert.AreEqual((plain.BaseIndex, plain.MoveIndex, plain.States.Count, plain.Frames.Length), (s.BaseIndex, s.MoveIndex, s.States.Count, s.Frames.Length));
        }

        [Test]
        public void Drawn_y_rises_by_the_lift_of_the_current_frame_on_the_map_on_top_of_the_fly_bob()
        {
            foreach (int id in Originals)
            {
                var plain = new Pet(PetSheet.Parse(Json(id)), 77);
                var lifted = new Pet(Lifted(id), 77);
                MapLayout map = Flat(40);
                var seen = new System.Collections.Generic.HashSet<int>();
                bool bobbed = false;
                for (int t = 0; t < 400; t++)
                {
                    plain.Tick(Owner(t), map);
                    lifted.Tick(Owner(t), map);
                    Assert.AreEqual((plain.X, plain.Y, plain.Frame), (lifted.X, lifted.Y, lifted.Frame), $"{id} tick {t}: lift không đổi logic");
                    int lift = LiftOf(lifted.Frame);
                    seen.Add(lift);
                    bobbed |= plain.DrawLift != 0;
                    Assert.AreEqual(plain.DrawLift + lift, lifted.DrawLift, $"{id} tick {t}");
                    foreach (float a in new[] { 0f, 0.5f, 1f })
                        Assert.AreEqual(plain.DrawY(a) - lift, lifted.DrawY(a), $"{id} tick {t} α {a}");
                }
                Assert.Greater(seen.Count, 1, $"{id}: nhiều khung, nhiều lift");
                if (id == 9302) Assert.IsTrue(bobbed, "Slime có lúc nhún kiểu bay (DrawLift cũ) để kiểm tra cộng dồn");
            }
        }

        [Test]
        public void Battle_pet_is_drawn_higher_by_the_lift()
        {
            foreach (int id in Originals)
            {
                var plain = new BattlePet(new Pet(PetSheet.Parse(Json(id)), 0), 0, false);
                var lifted = new BattlePet(new Pet(Lifted(id), 0), 0, false);
                plain.Place(300, 400);
                lifted.Place(300, 400);
                for (int t = 0; t < 300; t++)
                {
                    plain.Step();
                    lifted.Step();
                    Assert.AreEqual(plain.Pet.Frame, lifted.Pet.Frame);
                    Assert.AreEqual(plain.Pet.DrawY(1) - LiftOf(lifted.Pet.Frame), lifted.Pet.DrawY(1), $"{id} tick {t}");
                }
            }
        }
    }
}
