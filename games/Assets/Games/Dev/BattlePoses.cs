using System;
using Games.Core.Arena;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Match3;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    public static class BattlePoses
    {
        public static BattleTarget Target(int map = 1, int index = 0)
        {
            MapEntityArt art = MapEntityArt.Load();
            MapEntityArt.MapMobs list = art != null ? art.FindMap(map) : null;
            MapEntityArt.Mob m = list != null && list.mobs.Length > index ? list.mobs[index] : null;
            return m == null
                ? new BattleTarget { MobId = "mob10", Name = "Gà Điên", Level = 1, Sprite = 100000 }
                : new BattleTarget { MobId = "mob" + index, Name = m.name, Level = m.level, Sprite = m.sprite, Element = m.element };
        }

        public static CharacterRecord Rival(int index = 0)
        {
            var look = new CharacterRecord
            {
                name = MockPlayersSpec.Names[index], level = MockPlayersSpec.Level[index], element = MockPlayersSpec.Element[index],
                hat = MockPlayersSpec.Hat[index], clothing = MockPlayersSpec.Clothing[index], weapon = MockPlayersSpec.Weapon[index],
                wing = MockPlayersSpec.Wing[index], aura = MockPlayersSpec.Aura[index], costume = MockPlayers.CostumeOf(index),
            };
            look.appearance.gender = MockPlayersSpec.Gender[index];
            return look;
        }

        /// <param name="watch">xem trận (game-server/docs/rules/arena.md#xem-trận): bên trái vẽ bằng <paramref name="watch"/> thay nhân vật
        /// mình, kiểu trận 9, ở Đấu Trường.</param>
        public static BattleScreen Open(GameApp app, int seed, int stageWidth = 0, BattleTarget target = null, int boardScale = 0, CharacterRecord rival = null,
            CharacterRecord watch = null, int map = 0, Games.Core.Trials.TrialCharge trial = null)
        {
            var src = new OfflineBattleSource { Seed = seed };
            BattleStart start = null;
            src.Started += s => start = s;
            src.Challenge(target ?? Target(), app.Character);
            for (int i = 0; i < 1000 && start == null; i++) src.Tick();
            if (rival != null && start != null)
            {
                start.Opponent.IsMob = false;
                start.Opponent.Look = rival;
                start.Opponent.Name = rival.name;
                start.Opponent.Level = rival.level;
                start.Opponent.Element = (Element)rival.element;
            }
            if (watch != null && start != null)
            {
                start.Player.Look = watch;
                start.Player.Name = watch.name;
                start.Player.Level = watch.level;
                start.Player.Element = (Element)watch.element;
                start.Player.Skills = new FighterSkill[0];
                start.Items.Clear();
                start.Kind = BattleFlowSpec.WatchKind;
                map = ArenaSpec.Map;
            }
            if (start != null) (start.Map, start.Trial) = (map, trial);
            BattleScreen screen = app.Get<BattleScreen>();
            screen.StageWidth = stageWidth;
            screen.BoardScale = boardScale;
            screen.Begin(start, src);
            app.Show<BattleScreen>();
            return screen;
        }

        public static void Resize(BattleScreen s, int stageWidth)
        {
            s.StageWidth = stageWidth;
            s.Relayout();
        }

        public static BattleFlow Flow(BattleScreen s) => s.Controller?.Flow;

        public static void Step(BattleScreen s, int ticks)
        {
            for (int i = 0; i < ticks; i++) s.StepOnce();
            s.Controller?.Present(0);
        }

        public static bool StepUntil(BattleScreen s, Func<BattleFlow, bool> done, int max = 2000)
        {
            for (int i = 0; i < max; i++)
            {
                if (s.Controller == null) return false;
                if (done(s.Controller.Flow)) return true;
                s.StepOnce();
            }
            return false;
        }

        public static bool PlayerMove(BattleScreen s)
        {
            BattleFlow f = Flow(s);
            if (f == null || !f.AcceptsInput) return false;
            return f.TryMove(Rules.LegalMoves(f.Board)[0]);
        }

        public static bool KindMove(BattleScreen s, short kind)
        {
            BattleFlow f = Flow(s);
            if (f == null || !f.AcceptsInput) return false;
            int n = f.Board.Size;
            foreach (Move m in Rules.LegalMoves(f.Board))
            {
                Board b = f.Board.Clone();
                short t = b[m.From(n)];
                b[m.From(n)] = b[m.To(n)];
                b[m.To(n)] = t;
                bool[] hit = Rules.FindRuns(b, out _);
                for (int i = 0; i < hit.Length; i++)
                    if (hit[i] && Piece.Kind(b[i]) == kind) return f.TryMove(m);
            }
            return false;
        }

        public static Move? FourMove(BattleScreen s)
        {
            BattleFlow f = Flow(s);
            if (f == null || !f.AcceptsInput) return null;
            foreach (Move m in Rules.LegalMoves(f.Board))
            {
                Board b = f.Board.Clone();
                b.Swap(m);
                Rules.FindRuns(b, out int longest);
                if (longest >= Match3Spec.ExtraTurnRun) return m;
            }
            return null;
        }

        public static bool PlayUntilCount(BattleScreen s, Move m)
        {
            BattleFlow f = Flow(s);
            if (f == null || !f.TryMove(m)) return false;
            bool gained = false;
            return StepUntil(s, x =>
            {
                if (x.TurnsLeft > 0) gained = true;
                return gained && x.TurnsLeft == 0;
            });
        }

        public static void Count(BattleScreen s, int side, int count)
        {
            s.Controller.ShowCount(side, count);
            s.Controller.ShowTurn(side, false);
        }

        public static void Damage(BattleScreen s, int side, int amount, int flag = 0)
        {
            BattleStart start = s.Controller.Start;
            Fighter actor = start.Side(side), target = start.Side(1 - side);
            var r = new MoveResult { Side = side, ColorFlag = flag };
            r.Units.Add(new UnitChange(actor.Id, amount, actor.Hp, UnitChange.Same, UnitChange.Same));
            r.Units.Add(new UnitChange(target.Id, UnitChange.Same, Math.Max(1, target.Hp - amount), UnitChange.Same, UnitChange.Same));
            s.Controller.ApplyUnits(r);
        }

        /// <summary>Một đòn làm bên <paramref name="side"/> về 0 rồi sống lại với 30% HP (cờ hồi sinh của gói, giao thức 7).</summary>
        public static void Revive(BattleScreen s, int side)
        {
            BattleStart start = s.Controller.Start;
            Fighter target = start.Side(side), actor = start.Side(1 - side);
            var r = new MoveResult { Side = 1 - side };
            r.Units.Add(new UnitChange(actor.Id, target.Hp, actor.Hp, UnitChange.Same, UnitChange.Same));
            r.Units.Add(new UnitChange(target.Id, UnitChange.Same, Math.Max(1, target.HpMax * 30 / 100), UnitChange.Same, UnitChange.Same)
            {
                Revive = true,
            });
            s.Controller.ApplyUnits(r);
        }

        public static void Skills(BattleScreen s, int mana)
        {
            s.Controller.Start.Player.Mana = mana;
            s.Stage.Panel(0).Set(s.Controller.Start.Player, true);
            s.ShowSkills();
        }

        public static void Bag(BattleScreen s, int hp)
        {
            Fighter p = s.Controller.Start.Player;
            p.Hp = hp;
            if (s.Source is OfflineBattleSource src && src.Battle != null) src.Battle.Start.Player.Hp = hp;
            s.Stage.Panel(0).Set(p, true);
            s.ShowBag();
        }

        public static void HpBonus(BattleScreen s, int bonus)
        {
            for (int side = 0; side < 2; side++)
            {
                Fighter f = s.Controller.Start.Side(side);
                f.HpBonus = bonus;
                f.Hp = Math.Max(1, f.HpMax / (side + 2));
                s.Stage.Panel(side).Set(f, true);
            }
        }

        public static void FullBars(BattleScreen s, bool power, bool mana)
        {
            for (int side = 0; side < 2; side++)
            {
                Fighter f = s.Controller.Start.Side(side);
                if (power) f.Power = f.PowerMax;
                if (mana) f.Mana = f.ManaMax;
                s.Stage.Panel(side).Set(f, true);
            }
        }

        // docs/app/battle-screen.md#đủ-mana-thanh-mana-nháy
        /// <summary>Mana của mình chạy từ 0 lên 2 cọc (50) rồi chạy thêm <paramref name="ticks"/> tick: thanh mana chớp rồi nháy 3 nhịp.</summary>
        public static void ManaCue(BattleScreen s, int ticks)
        {
            Fighter p = s.Controller.Start.Player;
            p.Mana = 0;
            s.Stage.Panel(0).Set(p, true);
            s.Stage.Advance();
            p.Mana = System.Math.Min(p.ManaMax, 2 * Games.Core.Skills.BattleSkillSpec.ManaPerStep);
            s.Stage.Panel(0).Set(p);
            for (int i = 0; i < ticks; i++) s.Stage.Advance();
            s.Controller?.Present(0);
        }

        public static void BlinkTo(BattleScreen s, bool hidden)
        {
            for (int i = 0; i < 4 && s.Stage.Panel(0).PowerHidden != hidden; i++) s.Stage.Advance();
            s.Controller?.Present(0);
        }

        public static GameObject Surrender(BattleScreen s, int focus)
        {
            s.ShowSurrender();
            UiAskKeys keys = s.Dialog != null ? s.Dialog.GetComponent<UiAskKeys>() : null;
            if (keys != null && focus > 0) keys.Focus(focus == 1);
            return s.Dialog;
        }

        public static void Wound(BattleScreen s, int hp)
        {
            Fighter p = s.Controller.Start.Player;
            p.Hp = hp;
            p.Mana = 0;
            p.Power = 0;
            if (s.Source is OfflineBattleSource src && src.Battle != null)
            {
                src.Battle.Start.Player.Hp = hp;
                src.Battle.Start.Player.Mana = 0;
                src.Battle.Start.Player.Power = 0;
            }
            s.Stage.Panel(0).Set(p, true);
        }

        public static void Charge(BattleScreen s, int belowMax)
        {
            Fighter p = s.Controller.Start.Player;
            p.Power = Math.Max(0, p.PowerMax - belowMax);
            if (s.Source is OfflineBattleSource src && src.Battle != null) src.Battle.Start.Player.Power = p.Power;
            s.Stage.Panel(0).Set(p, true);
        }

        public static bool UseItem(BattleScreen s, int index)
        {
            BattleStart start = s.Controller.Start;
            return index < start.Items.Count && s.Controller.Use(start.Items[index].Slot);
        }

        public static void Attack(BattleScreen s, int side, int flag = 0, bool rage = false)
        {
            s.Stage.Fighter(side).Attack(s.Stage.Fighter(1 - side), BattleFighterSpec.Flags.SwordHits, flag, rage);
            s.Stage.Struck(1 - side, BattleFighterSpec.Flags.SwordHits, BattleFighterSpec.Flags.SwordHold, true);
        }

        public static void Die(BattleScreen s, int side) => s.Stage.Fighter(side).Die();

        public static void Chat(BattleScreen s) => s.ShowChat();

        public static void Settings(BattleScreen s) => s.ShowSettings();

        public static bool Cast(BattleScreen s, int mana)
        {
            Fighter p = s.Controller.Start.Player;
            p.Mana = mana;
            SyncMana(s, mana);
            return p.Skills.Length > 0 && s.Controller.Cast(p.Skills[0].Id);
        }

        static void SyncMana(BattleScreen s, int mana)
        {
            if (s.Source is OfflineBattleSource src && src.Battle != null) src.Battle.Start.Player.Mana = mana;
        }

        public static void End(BattleScreen s, bool won) => s.Controller.ShowEnd(won);

        public static string RoundTrip(GameApp app, WorldScreen w, int mob, int maxTicks)
        {
            w.View?.Fight(mob);
            if (w.Transition == null) return "no transition";
            for (int i = 0; i < 1000 && w.Transition != null; i++) w.Transition.Step();
            BattleScreen b = app.Get<BattleScreen>();
            if (b.Controller == null) return "battle did not open";
            b.Controller.SetAuto(true);
            int ticks = 0;
            while (ticks < maxTicks && b.Controller != null)
            {
                b.StepOnce();
                ticks++;
            }
            if (b.Controller != null) return "battle still running after " + ticks + " ticks";
            return w.Root.gameObject.activeSelf && w.View != null ? null : "world not back";
        }

        public static bool Enter(GameApp app, WorldScreen w, int mob, int ticks)
        {
            MapView v = w.View;
            PlatformBody body = v?.Body;
            if (body == null || !body.StartAttack()) return false;
            v.ShowAttackPose();
            v.Fight(mob);
            if (w.Transition == null) return false;
            long tick = GameTicker.LogicTick;
            v.Entities?.Update(tick);
            BattleScreen b = app.Get<BattleScreen>();
            for (int i = 0; i < ticks; i++)
            {
                if (w.Transition == null && b.Controller != null)
                {
                    b.StepOnce();
                    continue;
                }
                if (body.State == MoveState.Attack) body.Step(0, false);
                v.Move(0f, 0, 0, false);
                v.Entities?.Update(++tick);
                w.Transition?.Step();
            }
            w.Transition?.Dialog?.Present();
            b.Controller?.Present(0);
            return true;
        }

        public static bool Fight(WorldScreen w, int mob, int ticks)
        {
            w.View?.Fight(mob);
            if (w.Transition == null) return false;
            for (int i = 0; i < ticks; i++) w.Transition.Step();
            w.Transition.Dialog?.Present();
            return true;
        }
    }
}
