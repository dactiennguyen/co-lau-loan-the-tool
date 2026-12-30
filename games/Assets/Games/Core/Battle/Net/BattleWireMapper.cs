using System;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Skills;

namespace Games.Core.Battle.Net
{
    /// <summary>
    /// Đổi gói trận của server (BattleStart, BattleTurn, BattleCast, BattleItem, BattleBlow, BattleEnd, CharacterInfo) sang mô hình của
    /// <see cref="BattleFlow"/> (<see cref="BattleStart"/>, <see cref="MoveResult"/>, <see cref="BattleReward"/>). Hàm thuần;
    /// <see cref="RemoteBattleSession"/> quyết định lúc nào dùng.
    /// </summary>
    public static class BattleWireMapper
    {
        /// <summary>Mã hai bên trong <see cref="UnitChange.Id"/> và <see cref="Fighter.Id"/> của trận Online.</summary>
        public const string PlayerId = "player", MobId = "mob";

        /// <summary>Đổi BattleStart của server sang <see cref="BattleStart"/>; tên, cấp, ngoại hình, kỹ năng, túi của người chơi và hình
        /// của quái do lớp gọi điền thêm.</summary>
        public static BattleStart ToStart(BattleStartInfo s)
        {
            var b = new BattleStart
            {
                Uuid = s.Spawn.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Board = (short[])s.Board.Clone(),
                TurnSeconds = s.TurnSeconds,
                PlayerFirst = s.First == 0,
                Kind = s.Kind,
                Trial = s.Trial,
            };
            b.Player.Id = PlayerId;
            Fill(b.Player, s.Player);
            b.Opponent.Id = MobId;
            b.Opponent.Name = s.Name;
            b.Opponent.Level = s.Level;
            b.Opponent.Element = (Element)s.Element;
            b.Opponent.Sprite = s.Sprite;
            b.Opponent.IsMob = true;
            Fill(b.Opponent, s.Mob);
            MobSkills(b.Opponent);
            return b;
        }

        // game-server/docs/rules/battle.md#quái-dùng-kỹ-năng
        /// <summary>
        /// Kỹ năng của quái theo luật mặc định của server: mọi kỹ năng cùng hệ, cấp <see cref="RemoteBattleSpec.MobSkillLevel"/>
        /// (quái khai <c>skills</c> riêng trong world.toml thì khác: gói BattleStart không gửi). Tự đánh dùng để đoán đòn kỹ năng của quái
        /// (<c>AutoAi.MobSkill</c>); thiếu thì tự đánh tưởng quái chỉ đánh kiếm và không uống bình máu kịp.
        /// </summary>
        static void MobSkills(Fighter f)
        {
            if (BattleSkillSpec.Elements.IndexOf(f.Element) < 0) return;
            f.Skills = new FighterSkill[SkillTreeSpec.Slots];
            for (int i = 0; i < SkillTreeSpec.Slots; i++)
                f.Skills[i] = new FighterSkill((int)f.Element * BattleSkillSpec.Stride + i, RemoteBattleSpec.MobSkillLevel);
        }

        static void Fill(Fighter f, BattleSideInfo s)
        {
            f.Hp = (int)s.Hp;
            f.HpMax = (int)s.MaxHp;
            f.Mana = (int)s.Mp;
            f.ManaMax = (int)s.MaxMp;
            f.Power = (int)s.Rage;
            f.PowerMax = RemoteBattleSpec.RageFull;
        }

        /// <summary>Đổi BattleTurn / BattleCast sang <see cref="MoveResult"/>; <see cref="MoveResult.NextSide"/> giữ bên đi tiếp.</summary>
        public static MoveResult Result(BattleOutcomeInfo o)
        {
            var r = new MoveResult
            {
                Side = o.Side,
                Refill = (short[])o.Spawns.Clone(),
                Reshuffle = o.Reshuffled != null ? (short[])o.Reshuffled.Clone() : null,
                ExtraTurns = o.ExtraTurns,
                End = o.Next == BattleOutcomeInfo.Over,
                NextSide = o.Next == BattleOutcomeInfo.Over ? -1 : o.Next,
                ColorFlag = o.Missed ? BattleFighterSpec.Flags.Miss
                    : o.Blocked ? BattleFighterSpec.Flags.Block
                    : o.Crit ? BattleFighterSpec.Flags.Heavy : 0,
                Crc = o.Crc,
                Trial = o.Trial,
                Unusual = o.Unusual,
            };
            if (o is BattleTurnInfo t) r.Move = t.Move;
            if (o is BattleCastInfo c)
            {
                r.Skill = (int)c.Skill;
                r.Fire = c.Mode == BattleCastInfo.FireSwords;
                if (c.Mode != BattleCastInfo.NoBoard) r.Cells.AddRange(c.Cells);
                r.Targets.AddRange(SkillTargets.Anchors(r.Skill, c.Cells));
                if (c.Weakened) r.SkillArg = 0;
            }
            BattleSideInfo actor = o.Side == 0 ? o.Player : o.Mob, target = o.Side == 0 ? o.Mob : o.Player;
            r.Units.Add(new UnitChange(o.Side == 0 ? PlayerId : MobId, (int)o.Damage, (int)actor.Hp, (int)actor.Mp, (int)actor.Rage));
            r.Units.Add(new UnitChange(o.Side == 0 ? MobId : PlayerId, UnitChange.Same, (int)target.Hp, (int)target.Mp, (int)target.Rage)
            {
                Revive = o.Revived,
            });
            return r;
        }

        /// <summary>Đổi BattleItem (bình) sang <see cref="MoveResult"/>: bên dùng bình đổi máu, nội lực, nộ; <paramref name="bagSlot"/> là ô
        /// túi của bình mình vừa dùng (bình của quái: −1).</summary>
        public static MoveResult ItemResult(BattleItemInfo it, int bagSlot)
        {
            var r = new MoveResult
            {
                Side = it.Side,
                Item = it.Side == 0 ? bagSlot : -1,
                Skill = 0,
                ItemUsed = true,
                ItemBar = PotionBars.Of((int)it.Hp, (int)it.Mp),
            };
            r.Units.Add(new UnitChange(it.Side == 0 ? PlayerId : MobId, UnitChange.Same, (int)it.Player.Hp, (int)it.Player.Mp, (int)it.Player.Rage));
            return r;
        }

        /// <summary>Đổi BattleBlow sang <see cref="MoveResult"/> (bên quái, <see cref="MoveResult.Blow"/>).</summary>
        public static MoveResult BlowResult(BattleBlowInfo b)
        {
            bool end = b.Next == BattleOutcomeInfo.Over;
            var r = new MoveResult
            {
                Side = 1,
                Blow = true,
                End = end,
                NextSide = end ? -1 : b.Next,
                NextMs = b.NextSeconds * BattleFlowSpec.SecondMs,
                ColorFlag = b.Missed ? BattleFighterSpec.Flags.Miss
                    : b.Blocked ? BattleFighterSpec.Flags.Block
                    : b.Crit ? BattleFighterSpec.Flags.Heavy : 0,
            };
            r.Units.Add(new UnitChange(MobId, (int)b.Damage, (int)b.Mob.Hp, (int)b.Mob.Mp, (int)b.Mob.Rage));
            r.Units.Add(new UnitChange(PlayerId, UnitChange.Same, (int)b.Player.Hp, (int)b.Player.Mp, (int)b.Player.Rage)
            {
                Revive = b.Revived,
            });
            return r;
        }

        /// <summary>
        /// Hộp kết quả: EXP và điểm thanh vàng của BattleEnd (dòng hạt đậu, <see cref="BattleReward.Money"/>); chỉ số trước trận là
        /// CharacterInfo lúc thách đấu. Server tính EXP theo cấp (về 0 khi lên cấp, mốc là "EXP lên cấp"), nên chỉ có một mốc
        /// (0, EXP lên cấp). EXP bị trừ khi thua server không gửi. Xu riêng của quái (<see cref="BattleEndInfo.Xu"/>) hộp không có dòng.
        /// </summary>
        public static BattleReward Reward(BattleEndInfo e, CharacterInfo? before)
        {
            bool won = e.Result == BattleEndInfo.Won;
            var w = new BattleReward
            {
                Won = won,
                Exp = (int)Math.Min(e.Exp, int.MaxValue),
                Money = (int)Math.Min(e.GoldBar, int.MaxValue),
                From = new[] { 0 },
                To = new[] { before != null ? (int)Math.Min(before.ExpNext, int.MaxValue) : 0 },
                Before = before != null ? Stats(before) : default,
            };
            w.Now = w.Before;
            return w;
        }

        /// <summary>
        /// CharacterInfo tới sau BattleEnd: chỉ số mới của hộp kết quả, và số thật của thanh vàng sau trận
        /// (<see cref="BattleReward.PointsEnd"/>) để thanh chạy tới đúng số của server kể cả khi server vừa đổi thanh lấy thưởng.
        /// </summary>
        public static void Settle(BattleReward w, CharacterInfo now)
        {
            w.Now = Stats(now);
            w.PointsEnd = w.Now.Points;
        }

        /// <summary>Chỉ số của hộp kết quả từ CharacterInfo (trước trận, hay CharacterInfo tới sau BattleEnd); thanh thứ ba là thanh vàng.</summary>
        public static ResultStats Stats(CharacterInfo c) => new ResultStats
        {
            Level = c.Character != null ? c.Character.Level : 0,
            Exp = (long)Math.Min(c.Exp, long.MaxValue),
            Points = (long)Math.Min(c.GoldBar, long.MaxValue),
            PointsMax = (long)Math.Min(c.GoldBarCap, long.MaxValue),
            Hp = c.Hp,
            HpMax = c.MaxHp,
        };
    }
}
