using System.Collections.Generic;
using System.IO;
using System.Linq;
using Games.Core.Art;
using Games.Core.Battle.Presentation;
using Games.Core.Map;
using Games.Core.Pet;
using NUnit.Framework;

namespace Games.Tests
{
    // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm — remake-only pet behaviours (event emotes, play, attack).
    public class PetActionTests
    {
        static string Asset(string path) => Path.Combine("Assets", "GameAssets", path);

        static string File(int id) => System.IO.File.ReadAllText(Asset($"pets-wings/pet_{id}.pet.bytes"));

        static PetSheet Sheet(int id) => PetSheet.Parse(File(id));

        // The real sheet without its remake `attack` state (the fallback path for art that has none).
        static PetSheet WithoutAttack(int id) =>
            PetSheet.Parse(System.Text.RegularExpressions.Regex.Replace(File(id), ",\"attack\":\\{[^{}]*\\}", ""));

        // An original file plus an attack state, as the art contract asks (docs/remake/pet-art.md).
        static PetSheet WithAttack(int id, string attack) => PetSheet.Parse(File(id).Replace("\"states\":{", "\"states\":{\"attack\":" + attack + ","));

        const string Frames = "[{\"x\":0,\"y\":0,\"w\":20,\"h\":20,\"ax\":10,\"ay\":20},{\"x\":20,\"y\":0,\"w\":20,\"h\":20,\"ax\":10,\"ay\":20}," +
            "{\"x\":40,\"y\":0,\"w\":20,\"h\":20,\"ax\":10,\"ay\":20},{\"x\":60,\"y\":0,\"w\":20,\"h\":20,\"ax\":10,\"ay\":20}," +
            "{\"x\":0,\"y\":20,\"w\":20,\"h\":20,\"ax\":10,\"ay\":20},{\"x\":20,\"y\":20,\"w\":20,\"h\":20,\"ax\":10,\"ay\":20}," +
            "{\"x\":40,\"y\":20,\"w\":20,\"h\":20,\"ax\":10,\"ay\":20},{\"x\":60,\"y\":20,\"w\":20,\"h\":20,\"ax\":10,\"ay\":20}]";

        // A small pet with no variants, no sleep and no idle_flavor emotes: base forever unless a remake trigger fires.
        static PetSheet Mini(string type, string extra = "") => PetSheet.Parse(
            "{\"id\":9399,\"type\":\"" + type + "\",\"size\":[80,40],\"frames\":" + Frames + ",\"states\":{" +
            "\"stand0\":{\"group\":\"idle\",\"role\":\"base\",\"frames\":[0,1],\"hold\":3}," +
            "\"move\":{\"group\":\"move\",\"frames\":[2,3],\"hold\":2}," +
            "\"jump\":{\"group\":\"move\",\"frames\":[4]}," +
            "\"cheer\":{\"group\":\"emote\",\"on\":[\"player_level_up\",\"player_chat\"],\"chance\":1,\"cooldown\":100,\"loops\":2,\"frames\":[5,6],\"hold\":2}," +
            "\"sulk\":{\"group\":\"emote\",\"on\":[\"pet_hungry\"],\"chance\":0,\"frames\":[7],\"hold\":5}" + extra + "}}");

        const string MiniAttack = ",\"attack\":{\"group\":\"emote\",\"on\":[\"owner_attack\"],\"hold\":2,\"frames\":[5,6,7]}";

        static MapLayout Flat()
        {
            const int rows = 12, cols = 60;
            var l = new MapLayout { rows = rows, cols = cols, tiles = new byte[rows * cols], types = new byte[rows * cols], extra = new byte[rows * cols] };
            for (int c = 0; c < cols; c++) l.types[10 * cols + c] = PetSpec.StandBit;
            return l;
        }

        static PetOwner Owner(int x, int state = 0, bool left = false) => new PetOwner
        {
            X = x, FeetY = 480, State = state, FacingLeft = left, Speed = 6, HalfWidth = 12, ReachX = 500, ReachY = 1111,
        };

        static Pet Standing(PetSheet sheet, long ownerId, MapLayout map, int ticks, bool playful = false)
        {
            var pet = new Pet(sheet, ownerId) { Playful = playful };
            for (int t = 0; t < ticks; t++) pet.Tick(Owner(1000), map);
            return pet;
        }

        static string Trace(Pet p) => string.Join(",", p.X, p.Y, p.Follow.Motion, p.Mirrored ? 1 : 0, p.Animator.Mode, p.Animator.State, p.Animator.Step, p.Animator.Hold, p.Animator.Gap);

        [Test]
        public void Sheet_reads_the_attack_state_and_whether_a_cooldown_was_written()
        {
            foreach (int id in new[] { 9300, 9301, 9302, 9310, 9311, 9312, 9319, 9320, 9321, 9322, 9323 })
            {
                PetSheet real = Sheet(id);
                Assert.That(real.AttackIndex, Is.GreaterThanOrEqualTo(0), id + ": art has the remake attack state");
                Assert.IsTrue(real.Answers(real.AttackIndex, PetSpec.Cue.OwnerAttack), id.ToString());
                Assert.IsFalse(real.States[real.AttackIndex].Flavor, id + ": attack never plays on its own when idle");
                Assert.AreEqual(-1, WithoutAttack(id).AttackIndex, id.ToString());
            }
            PetSheet s = Mini("walk", MiniAttack);
            Assert.AreEqual("attack", s.States[s.AttackIndex].Name);
            Assert.IsFalse(s.States[s.AttackIndex].CooldownSet);
            Assert.IsTrue(s.States[s.Emotes.First()].CooldownSet);
            Assert.IsTrue(s.Answers(s.AttackIndex, PetSpec.Cue.OwnerAttack));
            Assert.IsFalse(s.Answers(s.BaseIndex, PetSpec.Cue.OwnerAttack), "only emotes answer cues");
            Assert.IsFalse(s.States[s.AttackIndex].Flavor, "attack never plays on its own when idle");
        }

        [Test]
        public void An_event_cue_plays_an_emote_of_that_event_then_cools_down()
        {
            MapLayout map = Flat();
            PetSheet sheet = Mini("walk");
            Pet pet = Standing(sheet, 77, map, 20);
            int cheer = sheet.States.FindIndex(s => s.Name == "cheer");
            Assert.IsTrue(pet.Cue(PetSpec.Cue.LevelUp));
            Assert.AreEqual((PetSpec.Mode.Emote, cheer, 0, 2), (pet.Animator.Mode, pet.Animator.State, pet.Animator.Step, pet.Animator.Loops));
            Assert.IsFalse(pet.Cue(PetSpec.Cue.Chat), "same emote is cooling down (cooldown 100)");
            int back = -1;
            for (int t = 1; t <= 120 && back < 0; t++)
            {
                pet.Tick(Owner(1000), map);
                if (pet.Animator.Mode == PetSpec.Mode.Base) back = t;
            }
            Assert.AreEqual(8, back, "2 loops of 2 frames, hold 2");
            for (int t = back; t < 99; t++)
            {
                Assert.IsFalse(pet.Cue(PetSpec.Cue.Chat), "tick " + t);
                pet.Tick(Owner(1000), map);
            }
            pet.Tick(Owner(1000), map);
            Assert.IsTrue(pet.Cue(PetSpec.Cue.Chat), "cooldown over");
        }

        [Test]
        public void A_cue_rolls_chance_and_ignores_unknown_events_and_a_moving_pet()
        {
            MapLayout map = Flat();
            Pet pet = Standing(Mini("walk"), 77, map, 20);
            Assert.IsFalse(pet.Cue(PetSpec.Cue.Hungry), "chance 0");
            Assert.IsFalse(pet.Cue(PetSpec.Cue.Fed), "no emote answers it");
            Assert.AreEqual(PetSpec.Mode.Base, pet.Animator.Mode);
            pet.Tick(Owner(1200, 1), map);
            Assert.AreEqual(PetSpec.Mode.Move, pet.Animator.Mode);
            Assert.IsFalse(pet.Cue(PetSpec.Cue.LevelUp), "moving: the follow would cut it the same tick");
        }

        [Test]
        public void Original_emotes_answer_their_declared_events_with_their_chance()
        {
            MapLayout map = Flat();
            var names = new HashSet<string>();
            int fired = 0, tries = 0;
            for (long id = 1; id <= 400; id++)
            {
                Pet pet = Standing(Sheet(9300), id, map, 3);
                if (pet.Animator.Mode != PetSpec.Mode.Base) continue;
                tries++;
                if (!pet.Cue(PetSpec.Cue.LevelUp)) continue;
                fired++;
                names.Add(pet.Sheet.States[pet.Animator.State].Name);
            }
            CollectionAssert.AreEquivalent(new[] { "love", "alert" }, names);
            Assert.AreEqual(0.3, fired / (double)tries, 0.08, "chance 0.3 of love, alert");
        }

        // Chủ game 07/12: chủ bị đánh hay ngã thì thú khóc, thắng trận thì múa vui, luôn luôn.
        [Test]
        public void Hit_and_fall_always_cry_and_a_win_always_cheers()
        {
            MapLayout map = Flat();
            foreach (int id in new[] { 9300, 9301, 9302, 9310, 9311, 9312, 9319, 9320, 9321, 9322, 9323 })
                for (long owner = 1; owner <= 30; owner++)
                {
                    foreach (string cue in new[] { PetSpec.Cue.Hit, PetSpec.Cue.Dead })
                    {
                        Pet p = Standing(Sheet(id), owner, map, 3);
                        Assert.IsTrue(p.Cue(cue), $"{id} owner {owner} {cue}");
                        Assert.AreEqual("cry", p.Sheet.States[p.Animator.State].Name, id.ToString());
                        Assert.IsFalse(p.Cue(PetSpec.Cue.Hit), "already crying: not restarted");
                        int ticks = 0;
                        while (p.Animator.Mode == PetSpec.Mode.Emote && ticks++ < 500) p.Tick(Owner(1000), map);
                        Assert.IsTrue(p.Cue(PetSpec.Cue.Hit), $"{id}: no cooldown for the next hit");
                    }
                    Pet w = Standing(Sheet(id), owner, map, 3);
                    Assert.IsTrue(w.Cue(PetSpec.Cue.Win), $"{id} owner {owner} win");
                    Assert.That(new[] { "love", "alert" }, Does.Contain(w.Sheet.States[w.Animator.State].Name), id.ToString());
                }
            Pet mini = Standing(Mini("walk"), 77, Flat(), 20);
            Assert.IsFalse(mini.Cue(PetSpec.Cue.Hit), "no cry art: nothing plays");
        }

        // Chủ game 07/12: "chưa bị đánh đã khóc" — reaction emotes wait for their event on pets shown in the game.
        [Test]
        public void A_reactive_pet_never_cries_at_idle_but_a_bare_one_still_does()
        {
            MapLayout map = Flat();
            foreach (int id in new[] { 9300, 9301, 9302, 9310, 9311, 9312, 9319, 9320, 9321, 9322, 9323 })
            {
                PetSheet sheet = Sheet(id);
                var reactions = new HashSet<string>(sheet.Emotes.Select(e => sheet.States[e])
                    .Where(st => PetSpec.Cue.EventOnly.Contains(st.Name)).Select(st => st.Name));
                Assert.That(reactions, Does.Contain("cry"), id.ToString());
                var reactive = new HashSet<string>();
                var bare = new HashSet<string>();
                for (long owner = 1; owner <= 6; owner++)
                {
                    var a = new Pet(sheet, owner);
                    a.Animator.Reactive = true;
                    var b = new Pet(sheet, owner);
                    for (int t = 0; t < 12000; t++)
                    {
                        // A short step every 400 ticks keeps the pets awake.
                        PetOwner o = Owner(1000 + (t / 400 % 2) * 6, t % 400 == 0 ? 1 : 0);
                        a.Tick(o, map);
                        b.Tick(o, map);
                        if (a.Animator.Mode == PetSpec.Mode.Emote) reactive.Add(a.Sheet.States[a.Animator.State].Name);
                        if (b.Animator.Mode == PetSpec.Mode.Emote) bare.Add(b.Sheet.States[b.Animator.State].Name);
                    }
                }
                CollectionAssert.IsEmpty(reactive.Intersect(reactions), id + ": no cry at idle");
                Assert.That(reactive.Count, Is.GreaterThan(0), id + ": the other emotes still play");
                CollectionAssert.IsNotEmpty(bare.Intersect(reactions), id + ": a bare pet keeps the native idle pick");
            }
        }

        [Test]
        public void Without_a_trigger_the_native_sequence_is_unchanged()
        {
            MapLayout map = Flat();
            foreach (int id in new[] { 9300, 9301, 9302 })
            {
                var plain = new Pet(Sheet(id), 12345);
                var extra = new Pet(Sheet(id), 12345) { Playful = true };
                for (int t = 0; t < 4000; t++)
                {
                    // Owner never stands still long enough to play: one step every 60 ticks.
                    int x = 1000 + (t / 60 % 2) * 6;
                    PetOwner o = Owner(x, t % 60 == 0 ? 1 : 0);
                    plain.Tick(o, map);
                    extra.Cue("no_such_event");
                    extra.Tick(o, map);
                    Assert.AreEqual(Trace(plain), Trace(extra), $"{id} tick {t}");
                }
                Assert.AreEqual(PetActKind.None, extra.Act.Kind);
            }
        }

        [Test]
        public void Play_starts_only_after_the_owner_stands_still_and_is_the_same_for_every_viewer()
        {
            MapLayout map = Flat();
            var paths = new List<string>();
            foreach (long ownerId in new[] { 0L, 12345L })
            {
                var pet = new Pet(Mini("walk"), ownerId) { Playful = true };
                int start = -1;
                var path = new List<string>();
                int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue;
                for (int t = 1; t <= 600; t++)
                {
                    pet.Tick(Owner(1000), map);
                    if (pet.Act.Kind == PetActKind.Play && start < 0)
                    {
                        start = t;
                        Assert.AreEqual(pet.Act.PlayAt + 1, t, "still from tick 2, counted from 1: starts when the count reaches PlayAt");
                    }
                    if (start < 0) Assert.AreEqual(952, pet.X, "rests behind the owner until then");
                    if (start < 0 || path.Count > 0 && pet.Act.Kind == PetActKind.None) continue;
                    path.Add(pet.X + ":" + pet.Y + ":" + pet.Animator.State);
                    minX = System.Math.Min(minX, pet.X);
                    maxX = System.Math.Max(maxX, pet.X);
                    if (System.Math.Abs(pet.X - 1000) < PetSpec.Play.JumpHalf) minY = System.Math.Min(minY, pet.Y);
                }
                Assert.GreaterOrEqual(start, PetSpec.Play.After + 1);
                Assert.LessOrEqual(start, PetSpec.Play.After + PetSpec.Play.AfterJitter + 1);
                Assert.AreEqual(952, minX);
                Assert.That(maxX, Is.InRange(1000 + PetSpec.Play.RunMin, 1000 + PetSpec.Play.RunMax), "ran past the owner to the other side");
                Assert.AreEqual(PetActKind.None, pet.Act.Kind, "back home, done");
                Assert.AreEqual(952, pet.X);
                Assert.AreEqual(480, pet.Y);
                paths.Add(string.Join(";", path) + " jump " + (minY < 480));
            }
            Assert.AreEqual(paths[0], paths[1], "own view (owner id 0) and another player's view (real id) play the same run");
        }

        [Test]
        public void Play_jumps_over_the_owner_on_some_rest_spots()
        {
            MapLayout map = Flat();
            int jumps = 0, runs = 0;
            for (int spot = 900; spot < 1300; spot += 13)
            {
                var pet = new Pet(Mini("walk"), 5) { Playful = true };
                bool jumped = false, played = false;
                for (int t = 0; t < 600; t++)
                {
                    pet.Tick(Owner(spot), map);
                    played |= pet.Act.Kind == PetActKind.Play;
                    if (pet.Act.Kind == PetActKind.Play && pet.Y < 480)
                    {
                        jumped = true;
                        Assert.Less(System.Math.Abs(pet.X - spot), PetSpec.Play.JumpHalf);
                        Assert.AreEqual(pet.Sheet.JumpIndex, pet.Animator.State);
                    }
                }
                runs += played ? 1 : 0;
                jumps += jumped ? 1 : 0;
            }
            Assert.AreEqual(31, runs);
            Assert.That(jumps, Is.InRange(8, 23), "JumpChance 0.5");
        }

        [Test]
        public void Play_ends_the_instant_the_owner_moves()
        {
            MapLayout map = Flat();
            var pet = new Pet(Mini("walk"), 7) { Playful = true };
            int t = 0;
            while (pet.Act.Kind != PetActKind.Play && t++ < 600) pet.Tick(Owner(1000), map);
            for (int i = 0; i < 4; i++) pet.Tick(Owner(1000), map);
            Assert.AreEqual(PetActKind.Play, pet.Act.Kind);
            pet.Tick(Owner(1006, 1), map);
            Assert.AreEqual(PetActKind.None, pet.Act.Kind);
            Assert.AreNotEqual(PetSpec.Mode.Act, pet.Animator.Mode);
            Assert.AreEqual(0, pet.Act.StillTicks);
            for (int i = 0; i < 80; i++) pet.Tick(Owner(1006), map);
            Assert.AreEqual(958, pet.X, "normal follow brings it back behind the owner");
            Assert.AreEqual(PetActKind.None, pet.Act.Kind, "and it waits a full rest again before playing");
        }

        [Test]
        public void A_flying_pet_loops_around_the_owner_behind_then_in_front()
        {
            MapLayout map = Flat();
            foreach (PetSheet sheet in new[] { Mini("fly"), Sheet(9301) })
            {
                var pet = new Pet(sheet, 3) { Playful = true };
                int t = 0;
                while (pet.Act.Kind != PetActKind.Play && t++ < 3000) pet.Tick(Owner(1000), map);
                Assert.AreEqual(PetActKind.Play, pet.Act.Kind, sheet.Id.ToString());
                int front = 0, back = 0, left = 0, right = 0, minY = int.MaxValue, maxY = int.MinValue;
                while (true)
                {
                    pet.Tick(Owner(1000), map);
                    if (pet.Act.Kind != PetActKind.Play) break;
                    if (pet.InFront) front++;
                    else back++;
                    if (pet.X < 1000) left++;
                    if (pet.X > 1000) right++;
                    minY = System.Math.Min(minY, pet.Y);
                    maxY = System.Math.Max(maxY, pet.Y);
                    if (pet.Y != 460) Assert.AreEqual(pet.Y > 460, pet.InFront, "near half is the lower half");
                    Assert.AreEqual(sheet.MoveIndex, pet.Animator.State);
                }
                Assert.Greater(front, 10);
                Assert.Greater(back, 10);
                Assert.Greater(left, 10);
                Assert.Greater(right, 10);
                Assert.That(460 - minY, Is.InRange(PetSpec.Play.RiseMin, PetSpec.Play.RiseMax));
                Assert.That(maxY - 460, Is.InRange(PetSpec.Play.RiseMin, PetSpec.Play.RiseMax));
                Assert.AreEqual((925, 460, false), (pet.X, pet.Y, pet.InFront), "ends where it started");
            }
        }

        [Test]
        public void A_map_lunge_dashes_at_the_target_strikes_and_follow_brings_it_back()
        {
            MapLayout map = Flat();
            PetSheet sheet = Mini("walk", MiniAttack);
            Pet pet = Standing(sheet, 1, map, 10);
            Assert.AreEqual(952, pet.X);
            Assert.IsTrue(pet.Lunge(1100, 460));
            var xs = new List<int>();
            int strike = 0;
            for (int t = 0; t < 40 && (t == 0 || pet.Act.Kind != PetActKind.None); t++)
            {
                pet.Tick(Owner(1000, PetSpec.Owner.Slash), map);
                xs.Add(pet.X);
                if (pet.Animator.State == sheet.AttackIndex) strike++;
                else if (pet.Act.Kind == PetActKind.Lunge) Assert.AreEqual(sheet.MoveIndex, pet.Animator.State);
            }
            CollectionAssert.AreEqual(new[] { 966, 980, 994, 1008, 1022, 1032 }, xs.Take(6), "Speed 14, capped at Max 80 from 952");
            Assert.AreEqual(6, strike, "3 frames × hold 2, one loop");
            Assert.AreEqual(PetActKind.None, pet.Act.Kind);
            for (int t = 0; t < 40; t++) pet.Tick(Owner(1000), map);
            Assert.AreEqual((952, 480, PetSpec.Mode.Base), (pet.X, pet.Y, pet.Animator.Mode));
        }

        [Test]
        public void Map_lunges_cool_down_and_stop_when_the_owner_moves()
        {
            MapLayout map = Flat();
            Pet pet = Standing(Mini("walk", MiniAttack), 1, map, 10);
            Assert.IsTrue(pet.LungeAhead());
            for (int t = 1; t < PetSpec.Lunge.Cooldown; t++)
            {
                pet.Tick(Owner(1000, t < 3 ? PetSpec.Owner.Slash : 0), map);
                Assert.IsFalse(pet.LungeAhead(), "tick " + t);
            }
            pet.Tick(Owner(1000), map);
            Assert.IsTrue(pet.LungeAhead());
            pet.Tick(Owner(1000, PetSpec.Owner.Slash), map);
            Assert.AreEqual(PetActKind.Lunge, pet.Act.Kind);
            Assert.Greater(pet.X, 952);
            pet.Tick(Owner(1006, 1), map);
            Assert.AreEqual(PetActKind.None, pet.Act.Kind);
            Assert.AreNotEqual(PetSpec.Mode.Act, pet.Animator.Mode);
        }

        [Test]
        public void Without_an_attack_state_a_walking_pet_pounces_on_its_jump_frame_and_a_flying_pet_on_its_move_frames()
        {
            MapLayout map = Flat();
            Pet walk = Standing(WithoutAttack(9300), 1, map, 10);
            Assert.IsTrue(walk.Lunge(1100, 460));
            int high = 480, ticks = 0;
            while (ticks++ < 40 && (ticks == 1 || walk.Act.Kind != PetActKind.None))
            {
                walk.Tick(Owner(1000, PetSpec.Owner.Slash), map);
                if (walk.Act.Kind == PetActKind.None) break;
                Assert.AreEqual(walk.Sheet.JumpIndex, walk.Animator.State);
                high = System.Math.Min(high, walk.Y);
            }
            Assert.That(high, Is.InRange(480 - PetSpec.Lunge.HopHeight, 480 - PetSpec.Lunge.HopHeight + 1), "hop of HopHeight over the dash");
            Assert.AreEqual(6 + PetSpec.Lunge.FallbackTicks, ticks, "6 dash ticks, then the fallback frame");

            Pet fly = Standing(WithoutAttack(9301), 1, map, 10);
            Assert.AreEqual((925, 460), (fly.X, fly.Y));
            Assert.IsTrue(fly.Lunge(1100, 300));
            for (int t = 0; t < 6; t++)
            {
                fly.Tick(Owner(1000, PetSpec.Owner.Slash), map);
                Assert.AreEqual(fly.Sheet.MoveIndex, fly.Animator.State);
            }
            Assert.AreEqual((1005, 480 - PetSpec.Lunge.AirAbove), (fly.X, fly.Y), "Max 80 along x; y clamped to feet − AirAbove");
        }

        static (FighterMotion player, FighterMotion mob) Fighters() => (
            new FighterMotion(false, 0, 232, 420, BattleFighterSpec.Player.FrameW, BattleFighterSpec.Player.FrameH),
            new FighterMotion(true, 1, 860 - 117, 420, 117, 71, m => m == BattleFighterSpec.Swing ? 8 : m == BattleFighterSpec.Hurt ? 8 : m == BattleFighterSpec.Lunge ? 1 : 28, 5));

        [Test]
        public void The_battle_pet_hops_toward_the_enemy_and_attacks_as_the_hit_lands()
        {
            foreach (PetSheet sheet in new[] { Mini("walk", MiniAttack), Sheet(9300), Sheet(9301) })
            {
                (FighterMotion player, FighterMotion mob) = Fighters();
                var b = new BattlePet(new Pet(sheet, 0), 0, false);
                b.Place(BattlePet.OwnerPoint(player.HomeX, player.W), player.HomeY);
                int homeX = b.Pet.Follow.X, homeY = b.Pet.Follow.Y;
                player.StateSet += b.OwnerState;
                bool hit = false;
                player.Sound += s => hit |= s == BattleFighterSpec.Fx.Hit;
                Assert.IsTrue(b.StrikeWith());
                player.Attack(mob, BattleFighterSpec.Flags.SwordHits - BattleFighterSpec.Spark.Trim, false, false, false, false, false);
                Assert.AreEqual(BattlePetStrike.Out, b.Strike, "the owner's dash starts the hop");
                int expected = sheet.AttackIndex >= 0 ? sheet.AttackIndex : sheet.Flies ? sheet.MoveIndex : sheet.JumpIndex;
                int hitTick = -1, maxX = homeX, minY = homeY;
                for (int t = 0; t < 80; t++)
                {
                    player.Step();
                    mob.Step();
                    b.Step();
                    maxX = System.Math.Max(maxX, b.Pet.Follow.X);
                    minY = System.Math.Min(minY, b.Pet.Follow.Y);
                    if (hit && hitTick < 0)
                    {
                        hitTick = t;
                        Assert.AreEqual(BattlePetStrike.Hit, b.Strike, sheet.Id + " attacking as the first hit lands");
                        Assert.AreEqual(expected, b.Pet.Animator.State, sheet.Id.ToString());
                        Assert.AreEqual(homeX + PetSpec.Strike.Hop, b.Pet.Follow.X, "landed next to its spot, toward the enemy");
                    }
                }
                Assert.GreaterOrEqual(hitTick, 0);
                Assert.AreEqual(homeX + PetSpec.Strike.Hop, maxX);
                Assert.AreEqual(homeY - PetSpec.Strike.HopHeight, minY, "a hop, not a slide");
                Assert.AreEqual(BattlePetStrike.None, b.Strike);
                Assert.AreEqual((homeX, homeY), (b.Pet.Follow.X, b.Pet.Follow.Y), "back on its spot");
                Assert.AreNotEqual(PetSpec.Mode.Act, b.Pet.Animator.Mode);
            }
        }

        [Test]
        public void A_delayed_hit_waits_for_the_dash_and_a_hit_that_never_dashes_is_dropped()
        {
            (FighterMotion player, FighterMotion mob) = Fighters();
            var b = new BattlePet(new Pet(Mini("walk", MiniAttack), 0), 0, false);
            b.Place(BattlePet.OwnerPoint(player.HomeX, player.W), player.HomeY);
            player.StateSet += b.OwnerState;
            int homeX = b.Pet.Follow.X;
            b.StrikeWith();
            player.Attack(mob, 10, false, false, false, true, false);
            Assert.AreEqual(BattlePetStrike.Armed, b.Strike, "rage hit: owner waits BattleFighterSpec.Delay ticks");
            for (int t = 1; t < BattleFighterSpec.Delay; t++)
            {
                player.Step();
                b.Step();
                Assert.AreEqual((BattlePetStrike.Armed, homeX), (b.Strike, b.Pet.Follow.X), "tick " + t);
            }
            player.Step();
            b.Step();
            Assert.AreEqual(BattlePetStrike.Out, b.Strike);

            var idle = new BattlePet(new Pet(Mini("walk", MiniAttack), 0), 0, false);
            idle.Place(300, 420);
            idle.StrikeWith();
            for (int t = 0; t <= PetSpec.Strike.ArmTicks; t++) idle.Step();
            Assert.AreEqual(BattlePetStrike.None, idle.Strike);
            Assert.AreEqual(PetSpec.Mode.Base, idle.Pet.Animator.Mode);
        }

        // The win comes right after a killing blow, while the pet is still in its strike: it cheers once it is home.
        [Test]
        public void A_win_during_the_strike_plays_once_the_pet_is_home()
        {
            foreach (int id in new[] { 9300, 9301 })
            {
                (FighterMotion player, FighterMotion mob) = Fighters();
                var b = new BattlePet(new Pet(Sheet(id), 0), 0, false);
                b.Place(BattlePet.OwnerPoint(player.HomeX, player.W), player.HomeY);
                player.StateSet += b.OwnerState;
                Assert.IsTrue(b.StrikeWith());
                player.Attack(mob, BattleFighterSpec.Flags.SwordHits - BattleFighterSpec.Spark.Trim, false, false, false, false, false);
                Assert.AreEqual(BattlePetStrike.Out, b.Strike);
                Assert.IsFalse(b.Cue(PetSpec.Cue.Win), "mid-strike: kept for later");
                string played = null;
                for (int t = 0; t < 120 && played == null; t++)
                {
                    player.Step();
                    mob.Step();
                    b.Step();
                    if (b.Strike == BattlePetStrike.None && b.Pet.Animator.Mode == PetSpec.Mode.Emote) played = b.Pet.Sheet.States[b.Pet.Animator.State].Name;
                }
                Assert.That(new[] { "love", "alert" }, Does.Contain(played), id.ToString());
            }
        }

        [Test]
        public void The_battle_pet_answers_its_owner_being_hit_or_falling()
        {
            PetSheet sheet = Mini("walk", ",\"cry\":{\"group\":\"emote\",\"on\":[\"player_dead\"],\"chance\":0,\"frames\":[7],\"hold\":4}");
            (FighterMotion player, _) = Fighters();
            var b = new BattlePet(new Pet(sheet, 0), 0, false);
            b.Place(300, 420);
            player.StateSet += b.OwnerState;
            for (int t = 0; t < 5; t++) b.Step();
            player.Hit(false, false);
            Assert.AreEqual("cry", sheet.States[b.Pet.Animator.State].Name, "a hit always cries, whatever the file's chance");
            Assert.AreEqual(PetSpec.Mode.Emote, b.Pet.Animator.Mode);

            var miss = new BattlePet(new Pet(sheet, 0), 0, false);
            miss.Place(300, 420);
            (FighterMotion other, _) = Fighters();
            other.StateSet += miss.OwnerState;
            other.Hit(true, false);
            Assert.AreEqual(PetSpec.Mode.Base, miss.Pet.Animator.Mode, "a dodge is not a hit");
        }

        [Test]
        public void Watch_greets_a_new_pet_and_a_higher_level()
        {
            var w = new PetWatch();
            var cues = new List<string>();
            w.See("a", 10, 9300, cues);
            CollectionAssert.AreEqual(new[] { PetSpec.Cue.Summon }, cues, "first sight with a pet");
            cues.Clear();
            w.See("a", 10, 9300, cues);
            CollectionAssert.IsEmpty(cues);
            w.See("a", 11, 9300, cues);
            CollectionAssert.AreEqual(new[] { PetSpec.Cue.LevelUp }, cues);
            cues.Clear();
            w.See("a", 11, 9301, cues);
            CollectionAssert.AreEqual(new[] { PetSpec.Cue.Summon }, cues, "pet changed");
            cues.Clear();
            w.See("a", 11, 0, cues);
            w.See("b", 50, 0, cues);
            w.See("b", 49, 0, cues);
            CollectionAssert.IsEmpty(cues, "no pet, another character, a lower level");
        }

        [Test]
        public void Watch_does_not_greet_again_after_a_rename()
        {
            var w = new PetWatch();
            var cues = new List<string>();
            w.Renamed("x");
            w.See("a", 10, 9300, cues);
            cues.Clear();
            w.Renamed("b");
            w.See("b", 10, 9300, cues);
            CollectionAssert.IsEmpty(cues, "same character under a new name");
        }
    }
}
