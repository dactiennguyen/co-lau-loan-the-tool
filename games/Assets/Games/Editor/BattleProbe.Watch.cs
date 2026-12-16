using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class BattleProbe
    {
        /// <summary>
        /// Nghe một trận: sự kiện của <see cref="BattleFlow"/> (Entered) và nguồn trận (Turn, Moved, Rejected, TurnLost), và mỗi khung hình
        /// (sau bước logic) đọc các thứ người chơi thấy: biển chờ/biển lượt, gợi ý, đồng hồ, HP, thanh thời gian, số bình. Chỉ đọc, không
        /// đổi gì của trận. Giờ ghi theo tick của trận (40 ms) và giờ máy.
        /// </summary>
        internal sealed class Watch
        {
            internal static readonly FieldInfo HintOn = typeof(BoardView).GetField("_hintOn", Priv);

            public readonly string Name;
            public readonly BattleScreen Screen;
            public readonly BattleController C;
            public readonly BattleFlow F;
            public readonly BattleStage St;
            public readonly IBattleSource Src;
            readonly DateTime _t0 = DateTime.Now;

            // nhật ký có cấu trúc để kết luận
            public readonly List<(int tick, BattleState from, BattleState to, int side, bool awaiting)> States = new List<(int, BattleState, BattleState, int, bool)>();
            public readonly List<(int tick, bool mine)> Turns = new List<(int, bool)>();
            public readonly List<(int tick, MoveResult r)> Results = new List<(int, MoveResult)>();
            public readonly List<(int tick, string text)> Rejects = new List<(int, string)>();
            public readonly List<int> TurnLosts = new List<int>();
            public readonly List<(int tick, bool on)> Hints = new List<(int, bool)>();
            public readonly List<(int tick, bool on, BattleState state)> Clock = new List<(int, bool, BattleState)>();
            public readonly List<(int tick, int kind)> Notices = new List<(int, int)>(), Banners = new List<(int, int)>();
            public readonly List<(int tick, int ms)> BarResets = new List<(int, int)>();
            public readonly List<(int tick, int delay, int lastResult)> AutoWaits = new List<(int, int, int)>();
            public readonly List<(int tick, BattleState to, bool awaiting)> Plays = new List<(int, BattleState, bool)>();
            public readonly List<(int tick, int hp, BattleState state, bool awaiting)> PlayerHp = new List<(int, int, BattleState, bool)>();
            public int LastOwnResult = int.MinValue;
            public int MaxFrameMs, Frames;
            public double FrameSum;

            BattleState _state;
            int _notice = -1, _banner = -1, _hp = -1, _opHp = -1, _bar = -1, _mobDelay, _autoDelay, _side = -1;
            bool _hint, _clock, _auto, _awaiting;
            bool _attached;

            public Watch(BattleScreen screen, string name)
            {
                Name = name;
                Screen = screen;
                C = screen.Controller;
                F = C.Flow;
                St = screen.Stage;
                Src = screen.Source;
            }

            public int Now => F.Now;
            string T => $"n{F.Now} +{(DateTime.Now - _t0).TotalSeconds:0.000}s";

            public void Ev(string s) => Log($"[{Name} {T}] {s}");

            public void Attach()
            {
                if (_attached) return;
                _attached = true;
                _state = F.State;
                F.Entered += OnEntered;
                Src.Turn += OnTurn;
                Src.Moved += OnMoved;
                Src.Rejected += OnRejected;
                Src.TurnLost += OnTurnLost;
                GameTicker.Main.Add(TickPhase.Fx, Poll);
                BattleStart s = C.Start;
                Ev($"BẮT ĐẦU kiểu {s.Kind} (tính giờ {F.Timed}), giây/lượt {s.TurnSeconds}, mình đi trước {s.PlayerFirst}, tự đánh {s.AutoFight}; " +
                   $"mình {s.Player.Name} cấp {s.Player.Level} HP {s.Player.Hp}/{s.Player.HpMax}; đối thủ {s.Opponent.Name} cấp {s.Opponent.Level} HP {s.Opponent.Hp}/{s.Opponent.HpMax}; " +
                   $"bình {string.Join(",", s.Items.Select(i => $"ô{i.Slot}:{i.ItemId}x{i.Quantity}{(i.Potion ? "b" : "")}"))}; trạng thái {F.State}, TurnMs {F.TurnMs}; " +
                   $"cài đặt tự chơi: bình máu {F.AutoConfig.Potion} {F.AutoConfig.PotionPct}% mỗi trận {F.AutoConfig.PotionMin}–{F.AutoConfig.PotionMax} đã uống {F.AutoConfig.PotionsTaken}, bình mana {F.AutoConfig.MpPotion} {F.AutoConfig.MpPotionPct}% mỗi trận {F.AutoConfig.MpPotionMin}–{F.AutoConfig.MpPotionMax}, kỹ năng {string.Join(",", F.AutoConfig.Skills)}, mức {F.AutoConfig.Level}");
            }

            public void Detach()
            {
                if (!_attached) return;
                _attached = false;
                F.Entered -= OnEntered;
                Src.Turn -= OnTurn;
                Src.Moved -= OnMoved;
                Src.Rejected -= OnRejected;
                Src.TurnLost -= OnTurnLost;
                GameTicker.Main.Remove(TickPhase.Fx, Poll);
                Ev($"THÔI NGHE. khung hình {Frames}, trung bình {(Frames > 0 ? FrameSum / Frames : 0):0.0} ms, lớn nhất {MaxFrameMs} ms");
            }

            void OnEntered(BattleState s)
            {
                BattleState from = _state;
                _state = s;
                States.Add((F.Now, from, s, F.Side, F.Awaiting));
                string extra = "";
                if (s == BattleState.Input)
                {
                    extra = $" còn {F.TurnRemainingMs} ms, autoDelay {F.AutoDelay}";
                    if (F.AutoActive && F.Side == 0)
                    {
                        AutoWaits.Add((F.Now, F.AutoDelay, LastOwnResult));
                        extra += $" (tự đánh chờ {F.AutoDelay * BattleFlowSpec.TickMs} ms; sau kết quả nước trước {(LastOwnResult == int.MinValue ? "-" : ((F.Now + F.AutoDelay - LastOwnResult) * BattleFlowSpec.TickMs).ToString())} ms)";
                    }
                }
                if (s == BattleState.Turn) extra = $" mobDelay {F.MobDelay}, còn lượt thêm {F.TurnsLeft}";
                if (F.Timed) extra += $" thanh {F.BlowElapsedMs}/{F.TurnMs} ms";
                if (from == BattleState.Input && (s == BattleState.Swap || s == BattleState.Idle))
                {
                    Plays.Add((F.Now, s, F.Awaiting));
                    extra += F.Awaiting ? " [ĐÃ GỬI nước]" : " [không gửi]";
                }
                Ev($"trạng thái {from} → {s}, bên {F.Side}, chờ kết quả {F.Awaiting}, wait {F.Wait}{extra}");
            }

            void OnTurn(bool mine)
            {
                Turns.Add((F.Now, mine));
                Ev($"Turn: {(mine ? "MÌNH" : "QUÁI")}");
            }

            void OnMoved(MoveResult r)
            {
                if (r == null) return;
                Results.Add((F.Now, r));
                if (r.Side == 0 && r.Skill <= 0 && !r.Blow) LastOwnResult = r.ArrivedTick;
                string units = string.Join(" ", r.Units.Select(u => $"{u.Id}:hp{u.Hp}/dmg{u.Damage}"));
                Ev($"Moved: bên {r.Side}{(r.Blow ? " ĐÒN THEO GIỜ" : "")}{(r.Item >= 0 ? $" BÌNH ô{r.Item}" : "")}{(r.Skill > 0 ? $" kỹ năng {r.Skill}" : "")}" +
                   $"{(r.End ? $" HẾT TRẬN thắng={r.Won}" : "")}{(r.Aborted ? " aborted" : "")} lượt thêm {r.ExtraTurns}, bên kế {r.NextSide}, nextMs {r.NextMs}; {units}; " +
                   $"lúc tới: trạng thái {F.State}, chờ kết quả {F.Awaiting}, thanh {F.BlowElapsedMs} ms");
            }

            void OnRejected(string text)
            {
                Rejects.Add((F.Now, text));
                Ev($"Rejected: \"{text}\" trạng thái {F.State}");
            }

            void OnTurnLost()
            {
                TurnLosts.Add(F.Now);
                Ev($"TurnLost (BattleSkip): đã qua {F.TurnElapsedMs} ms của lượt, trạng thái {F.State}");
            }

            void Poll()
            {
                if (!_attached) return;
                int dt = (int)(Time.unscaledDeltaTime * 1000);
                Frames++;
                FrameSum += dt;
                MaxFrameMs = Math.Max(MaxFrameMs, dt);
                if (St == null) return;
                int notice = St.Notice.Kind;
                if (notice != _notice)
                {
                    Notices.Add((F.Now, notice));
                    Ev($"biển giữa bàn: {_notice} → {notice} ({KindName(notice)})");
                    _notice = notice;
                }
                int banner = St.TurnBanner.Kind;
                if (banner != _banner)
                {
                    Banners.Add((F.Now, banner));
                    Ev($"biển lượt: {_banner} → {banner} ({KindName(banner)})");
                    _banner = banner;
                }
                bool hint = (bool)HintOn.GetValue(St.Board);
                if (hint != _hint)
                {
                    Hints.Add((F.Now, hint));
                    Ev($"gợi ý {(hint ? "HIỆN" : "ẩn")}; đã qua {F.TurnElapsedMs} ms của lượt");
                    _hint = hint;
                }
                bool clock = St.Clock.Running;
                if (clock != _clock)
                {
                    Clock.Add((F.Now, clock, F.State));
                    Ev($"đồng hồ {(clock ? "CHẠY" : "DỪNG")} ở {F.State}, còn {F.TurnRemainingMs} ms");
                    _clock = clock;
                }
                int hp = C.Start.Player.Hp, op = C.Start.Opponent.Hp;
                if (hp != _hp || op != _opHp)
                {
                    if (hp != _hp) PlayerHp.Add((F.Now, hp, F.State, F.Awaiting));
                    Ev($"HP mình {_hp} → {hp}/{C.Start.Player.HpMax}, đối thủ {_opHp} → {op}/{C.Start.Opponent.HpMax} (trạng thái {F.State}, chờ kết quả {F.Awaiting})");
                    _hp = hp;
                    _opHp = op;
                }
                if (F.Timed)
                {
                    int bar = F.BlowElapsedMs;
                    if (_bar >= 0 && bar < _bar - 200)
                    {
                        BarResets.Add((F.Now, _bar));
                        Ev($"thanh thời gian ĐẶT LẠI {_bar} → {bar} ms (TurnMs {F.TurnMs}); đồng hồ số còn {F.TurnRemainingMs} ms");
                    }
                    _bar = bar;
                }
                if (F.MobDelay != _mobDelay)
                {
                    if (F.MobDelay > _mobDelay) Ev($"mobDelay = {F.MobDelay} tick");
                    else if (F.MobDelay == 0) Ev("mobDelay hết: hỏi nước quái");
                    _mobDelay = F.MobDelay;
                }
                if (F.AutoDelay > _autoDelay) Ev($"autoDelay = {F.AutoDelay} tick");
                _autoDelay = F.AutoDelay;
                if (F.AutoActive != _auto)
                {
                    Ev($"tự đánh của trận: {(F.AutoActive ? "BẬT" : "TẮT")} (Auto {F.Auto}, dừng trận này {F.AutoStopped}, autoDelay {F.AutoDelay})");
                    _auto = F.AutoActive;
                }
                if (F.Awaiting != _awaiting)
                {
                    Ev($"chờ kết quả: {F.Awaiting} (trạng thái {F.State})");
                    _awaiting = F.Awaiting;
                }
                if (F.Side != _side)
                {
                    Ev($"bên giữ lượt: {_side} → {F.Side}");
                    _side = F.Side;
                }
            }

            static string KindName(int k) => k switch
            {
                BattleBannerSpec.None => "không",
                BattleBannerSpec.Mine => "Lượt của bạn",
                BattleBannerSpec.Theirs => "Lượt đối thủ",
                BattleBannerSpec.Count => "Còn N lượt",
                BattleBannerSpec.NoMove => "Hết nước",
                BattleBannerSpec.Waiting => "Đang đợi đối thủ",
                _ => "?",
            };

            public int PotionQty() => C.Start.Items.Where(i => i.Potion).Sum(i => i.Quantity);

            public int Ms(int ticks) => ticks * BattleFlowSpec.TickMs;
        }
    }
}
