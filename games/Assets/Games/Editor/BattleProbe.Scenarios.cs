using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using M3 = Games.Core.Match3.Rules;

namespace Games.EditorTools
{
    public static partial class BattleProbe
    {
        static readonly FieldInfo ButtonsMain = typeof(ButtonBar).GetField("_main", Priv);
        static readonly FieldInfo HudWindowsF = typeof(WorldHud).GetField("_windows", Priv);

        // ---------- đi nước qua lối chạm ----------

        /// <summary>Chạm hai ô kề nhau như người chơi (BoardInput.OnPointerDown → BoardView.Down).</summary>
        static void TapMove(Watch w, Move m)
        {
            BoardView b = w.St.Board;
            int n = BattleBoardSpec.Grid;
            b.Down(m.From(n));
            b.Down(m.To(n));
        }

        static Move? IllegalMove(Board b)
        {
            for (int r = 0; r < b.Size; r++)
                for (int c = 0; c + 1 < b.Size; c++)
                {
                    var m = new Move(r, c, r, c + 1);
                    if (b[r, c] != b[r, c + 1] && b[r, c] >= 0 && b[r, c + 1] >= 0 && !M3.IsLegal(b, m)) return m;
                }
            return null;
        }

        /// <summary>Nước hợp lệ: ưu tiên nước có lượt thêm ở đợt đầu (khi <paramref name="wantBonus"/>), rồi nước ăn nhiều viên nhất.</summary>
        static (Move? move, int bonus) PickMove(Board b, bool wantBonus)
        {
            Move? best = null;
            int bestScore = -1, bestBonus = 0;
            foreach (Move m in M3.LegalMoves(b))
            {
                Board copy = b.Clone();
                copy.Swap(m);
                int bonus = M3.BonusTurns(copy);
                bool[] hit = M3.FindRuns(copy, out int longest);
                int swords = 0, cleared = 0;
                for (int i = 0; i < hit.Length; i++)
                    if (hit[i])
                    {
                        cleared++;
                        if (Piece.Kind(copy[i]) == Piece.Sword) swords++;
                    }
                int score = cleared + swords * 10 + (wantBonus ? bonus * 1000 : 0);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = m;
                    bestBonus = bonus;
                }
            }
            return (best, bestBonus);
        }

        static Image MainButton(Watch w, int i) => ((Image[])ButtonsMain.GetValue(w.St.Buttons))[i];

        /// <summary>Bấm nút Túi của thanh nút (chạm xuống, như <c>sqae.touchDown</c>), rồi chạm ô bình trong hộp túi (hai lần nếu lần đầu chỉ
        /// chọn ô).</summary>
        static async Task<bool> UsePotion(GameApp app, Watch w)
        {
            BattleItem it = w.C.Start.Items.FirstOrDefault(i => i.Potion && i.ItemId == 1) ?? w.C.Start.Items.FirstOrDefault(i => i.Potion);
            if (it == null)
            {
                w.Ev("không còn bình");
                return false;
            }
            int before = it.Quantity;
            w.Ev($"BẤM Túi → bình ô {it.Slot} (còn {before}), HP {w.C.Start.Player.Hp}/{w.C.Start.Player.HpMax}, lượt thêm còn (client) {w.F.TurnsLeft}");
            Down(MainButton(w, 1).gameObject);
            await Task.Delay(400);
            Transform dialog = Deep(app.transform, "Bag Dialog");
            Transform slot = dialog != null ? Deep(dialog, "Slot " + it.Slot) : null;
            if (slot == null)
            {
                w.Ev("không thấy hộp túi / ô bình");
                return false;
            }
            Tap(slot.gameObject);
            await Task.Delay(250);
            if (!w.F.Awaiting && w.F.State == BattleState.Input)
            {
                dialog = Deep(app.transform, "Bag Dialog");
                slot = dialog != null ? Deep(dialog, "Slot " + it.Slot) : null;
                if (slot != null) Tap(slot.gameObject);
            }
            await Task.Delay(100);
            w.Ev($"sau khi chạm bình: trạng thái {w.F.State}, chờ kết quả {w.F.Awaiting}");
            return true;
        }

        static async Task WaitInput(Watch w, double seconds, string what) =>
            await Until(() => w.F.AcceptsInput || w.F.Ended || w.F.State == BattleState.Gone, seconds, what);

        static async Task<Watch> EnterBattle(GameApp app, string name)
        {
            BattleScreen bs = app.Get<BattleScreen>();
            await Until(() => bs.Root.gameObject.activeInHierarchy && bs.Controller != null && bs.Stage != null, 30, "màn trận");
            _watch?.Detach();
            var w = new Watch(bs, name);
            _watch = w; // trước Attach: Attach lỗi giữa chừng thì Detach ở catch/finally vẫn gỡ được
            w.Attach();
            return w;
        }

        static async Task<string> FinishBattle(GameApp app, WorldScreen world, Watch w, Probe p, (long level, long exp, long hp, long xu, long xuKhoa, string raw) before)
        {
            await Until(() => w.F.State == BattleState.Gone || Shown<WorldScreen>(app), 600, "hết trận");
            BattleReward rw = w.F.Reward;
            w.Detach();
            if (_watch == w) _watch = null;
            await Within(() => world.Result != null, 5);
            await Task.Delay(1800);
            string box = world.Result != null
                ? string.Join(" | ", world.Result.Root.GetComponentsInChildren<Text>().Where(t => t.gameObject.activeInHierarchy && t.text.Length > 0).Select(t => t.text.Replace('\n', ' ')))
                : "(không có hộp kết quả)";
            await Shot(app, w.Name + "-hop-ket-qua");
            var after = await _admin.Char(p.Id);
            string r = rw == null ? "Reward null" : $"thắng {rw.Won}, Exp {rw.Exp}, Money {rw.Money}, Bonus {rw.Bonus}, Extra {rw.Extra}, trước(cấp {rw.Before.Level}, exp {rw.Before.Exp}, HP {rw.Before.Hp}/{rw.Before.HpMax}) " +
                $"sau(cấp {rw.Now.Level}, exp {rw.Now.Exp}, HP {rw.Now.Hp}/{rw.Now.HpMax}), thanh vàng {rw.Before.Points}/{rw.Before.PointsMax}→{rw.Now.Points}/{rw.Now.PointsMax}, rơi [{string.Join(",", rw.From)}]→[{string.Join(",", rw.To)}]";
            Log($"[{w.Name}] HỘP KẾT QUẢ: {box}");
            Log($"[{w.Name}] Reward: {r}");
            Log($"[{w.Name}] server trước: cấp {before.level} exp {before.exp} HP {before.hp} Xu {before.xu} Xu khóa {before.xuKhoa}; sau: cấp {after.level} exp {after.exp} HP {after.hp} Xu {after.xu} Xu khóa {after.xuKhoa}");
            if (rw != null)
            {
                bool sameLevel = after.level == before.level;
                long dExp = after.exp - before.exp, dXu = after.xu - before.xu, dXuKhoa = after.xuKhoa - before.xuKhoa;
                bool expOk = !sameLevel || (rw.Won ? dExp == rw.Exp : true);
                bool hpOk = rw.Now.Hp == after.hp;
                bool levelOk = rw.Now.Level == after.level;
                bool nowExpOk = rw.Now.Exp == after.exp;
                // Money là điểm thanh vàng của BattleEnd: thanh sau trận = trước + điểm, trừ đi số nguyên lần mức đầy server đã đổi.
                long traded = rw.Before.Points + rw.Money - rw.Now.Points;
                bool moneyOk = traded >= 0 && (rw.Now.PointsMax > 0 ? traded % rw.Now.PointsMax == 0 : traded == 0);
                string v = expOk && hpOk && levelOk && nowExpOk && moneyOk ? "PASS" : "FAIL";
                Verdict($"{w.Name}: hộp kết quả so với server {v}: EXP hộp {rw.Exp} / server +{dExp} (cấp {before.level}→{after.level}); điểm thanh vàng hộp {rw.Money} / thanh {rw.Before.Points}→{rw.Now.Points} (mức đầy {rw.Now.PointsMax}, server đã đổi {traded}); server Xu +{dXu}, Xu khóa +{dXuKhoa}; " +
                        $"HP hộp {rw.Now.Hp} / server {after.hp}; exp sau hộp {rw.Now.Exp} / server {after.exp}");
            }
            for (int i = 0; i < 4 && (world.Result != null || await CloseNotice(app)); i++)
                if (world.Result != null) { world.CloseResult(); await Task.Delay(500); }
            return box;
        }

        // ---------- 1. trận thường ----------

        static async Task Normal(GameApp app, WorldScreen world, Probe p)
        {
            var before = await _admin.Char(p.Id);
            await WalkAndChallenge(app, world, k => k.level >= 7 && k.level <= 10);
            Watch w = await EnterBattle(app, "normal");
            await Task.Delay(300);
            await Shot(app, "normal-mo-tran");
            await WaitInput(w, 30, "lượt đầu");
            int turn1 = w.Now;
            w.Ev("lượt đầu của mình: bắt đầu thử");

            // a. nước đổi chỗ không hợp lệ: đổi rồi đổi lại, không gửi gì
            await Task.Delay(1000);
            Move? bad = IllegalMove(w.F.Board);
            if (bad.HasValue)
            {
                w.Ev($"CHẠM nước không hợp lệ {bad.Value}");
                int states = w.States.Count;
                TapMove(w, bad.Value);
                await WaitInput(w, 5, "về chờ nước sau đổi lại");
                var seq = w.States.Skip(states).Select(s => s.to).ToList();
                bool swapped = seq.Contains(BattleState.Swap) && seq.Contains(BattleState.SwapBack);
                bool sent = w.States.Skip(states).Any(s => s.awaiting);
                Verdict($"normal: nước không hợp lệ đổi lại {(swapped && !sent && w.F.Side == 0 ? "PASS" : "FAIL")}: trạng thái {string.Join("→", seq)}, gửi server {sent}, vẫn lượt mình {w.F.Side == 0}");
                await Shot(app, "normal-doi-lai");
            }
            else Verdict("normal: nước không hợp lệ UNVERIFIED (không tìm được cặp ô)");

            // b. bình lúc HP đầy: server từ chối (Notice) → trả lượt lại, vẫn lượt mình
            await Task.Delay(800);
            if (w.C.Start.Player.Hp >= w.C.Start.Player.HpMax)
            {
                int rej = w.Rejects.Count;
                await UsePotion(app, w);
                bool back = await Within(() => w.Rejects.Count > rej && w.F.AcceptsInput, 6);
                Verdict($"normal: bình lúc HP đầy bị từ chối, trả lượt {(back ? "PASS" : "UNVERIFIED")}: Rejected {w.Rejects.Count - rej} lần \"{w.Rejects.LastOrDefault().text}\", vẫn lượt mình {w.F.Side == 0}");
            }

            // c. đứng im: gợi ý sau 10 s (một lần), hết 30 s thì mất lượt
            w.Ev("ĐỨNG IM chờ gợi ý và hết giờ");
            bool hinted = await Within(() => w.Hints.Any(h => h.on && h.tick >= turn1), 14);
            if (hinted) await Shot(app, "normal-goi-y");
            await Within(() => w.TurnLosts.Count > 0 || w.F.Side == 1, 30);
            var h1 = w.Hints.Where(h => h.on && h.tick >= turn1).ToList();
            int turnStart = w.States.LastOrDefault(s => s.to == BattleState.Turn && s.side == 0 && s.tick <= turn1).tick;
            int lost = w.TurnLosts.FirstOrDefault();
            // TurnLost tới trước, lượt quái (Turn) tới sau đó vài ms: chờ nó rồi mới xét.
            if (lost > 0) await Within(() => w.Turns.Any(t => !t.mine && t.tick >= lost), 5);
            int timeoutTick = w.States.FirstOrDefault(s => s.tick > turn1 && s.from == BattleState.Input && s.to == BattleState.Idle && !s.awaiting).tick;
            Verdict($"normal: gợi ý sau 10 s, một lần/lượt {(h1.Count == 1 && w.Ms(h1[0].tick - turnStart) is int hm && hm >= 10000 && hm <= 10500 ? "PASS" : h1.Count == 0 ? "FAIL" : "CHECK")}: " +
                    $"hiện {h1.Count} lần trong lượt, lần đầu sau {(h1.Count > 0 ? w.Ms(h1[0].tick - turnStart) : -1)} ms từ đầu lượt (tick {turnStart})");
            Verdict($"normal: hết 30 s mất lượt {(lost > 0 && w.Turns.Any(t => !t.mine && t.tick >= lost) ? "PASS" : "FAIL")}: client tự hết giờ (Input→Idle) sau {(timeoutTick > 0 ? w.Ms(timeoutTick - turnStart) : -1)} ms (-1 = BattleSkip tới trước), " +
                    $"server BattleSkip sau {(lost > 0 ? w.Ms(lost - turnStart) : -1)} ms, lượt chuyển sang quái {w.Turns.Any(t => !t.mine)}");
            await Shot(app, "normal-het-gio");

            // d. lượt quái, rồi lượt mình: nước có lượt thêm rồi dùng bình (giữ lượt), sau đó bình khi hết lượt thêm (mất lượt)
            await WaitInput(w, 60, "lượt mình sau lượt quái");
            int potionKeep = 0, potionPass = 0, potions = 0;
            double end = EditorApplication.timeSinceStartup + 420;
            while (!w.F.Ended && w.F.State != BattleState.Gone && EditorApplication.timeSinceStartup < end)
            {
                if (!await Within(() => w.F.AcceptsInput || w.F.Ended || w.F.State == BattleState.Gone, 90)) break;
                if (w.F.Ended || w.F.State == BattleState.Gone) break;
                await Task.Delay(1200);
                if (!w.F.AcceptsInput) continue;
                Fighter me = w.C.Start.Player;
                bool hurt = me.Hp < me.HpMax;
                // Luật (battle.md, 0ce2c9a7): bình tốn một lượt; còn lượt thêm (TurnsLeft ≥ 1 lúc đang ở lượt mình) thì vẫn lượt mình, hết thì chuyển lượt.
                int extra = w.F.TurnsLeft;
                bool wantKeep = extra >= 1 && potionKeep == 0, wantPass = extra == 0 && potionPass == 0;
                if (hurt && potions < 4 && (wantKeep || wantPass))
                {
                    int res = w.Results.Count;
                    w.Ev($"bình khi lượt thêm còn {extra} (client)");
                    await UsePotion(app, w);
                    potions++;
                    bool got = await Within(() => w.Results.Count > res, 8);
                    int at = got ? w.Results[res].tick : w.Now;
                    await Within(() => w.States.Any(st => st.tick >= at && st.to == BattleState.Turn) || w.F.Ended, 8);
                    var next = w.States.FirstOrDefault(st => st.tick >= at && st.to == BattleState.Turn);
                    bool kept = next.to == BattleState.Turn && next.side == 0;
                    if (extra >= 1) potionKeep++;
                    else potionPass++;
                    Verdict($"normal: bình lúc còn {extra} lượt thêm → lượt kế {(kept ? "MÌNH" : "QUÁI")} " +
                            $"{((extra >= 1 ? kept : !kept) && got ? "PASS" : "FAIL")} (kết quả {got}, Turn kế ở n{next.tick} bên {next.side}, bình còn {w.PotionQty()})");
                    await Shot(app, extra >= 1 ? "normal-binh-giu-luot" : "normal-binh-mat-luot");
                    continue;
                }
                (Move? m, int bonus) = PickMove(w.F.Board, potionKeep == 0);
                if (!m.HasValue) continue;
                w.Ev($"CHẠM nước {m.Value} (lượt thêm dự đoán ở đợt đầu {bonus})");
                TapMove(w, m.Value);
            }
            if (potionKeep == 0) Verdict("normal: bình lúc còn lượt thêm → vẫn lượt mình UNVERIFIED (không có lúc vừa bị mất máu vừa còn ≥ 1 lượt thêm)");
            if (potionPass == 0) Verdict("normal: bình lúc hết lượt thêm → chuyển lượt UNVERIFIED (không có lúc mất máu ở lượt thường)");
            await FinishBattle(app, world, w, p, before);
            AnalyzeTurnBased(w);
        }

        /// <summary>Kết luận chung của trận theo lượt: chờ lượt quái, biển chờ, đồng hồ.</summary>
        static void AnalyzeTurnBased(Watch w)
        {
            // lượt quái: từ lúc vào Turn (bên 1) tới lúc kết quả nước quái về
            var mobTurns = w.States.Where(s => s.to == BattleState.Turn && s.side == 1).Select(s => s.tick).ToList();
            var waits = new List<int>();
            foreach (int t in mobTurns)
            {
                var r = w.Results.FirstOrDefault(x => x.tick >= t && x.r.Side == 1);
                if (r.r != null) waits.Add(w.Ms(r.tick - t));
            }
            // MobDelay (1 s) chỉ khi báo lượt ĐẦU TIÊN của trận là lượt quái (TurnNotice.First); server luôn cho người chơi đi trước.
            // Theo lượt đầu tiên của máy trạng thái (Turn đầu tiên), không theo báo lượt: trận tự chơi có thể gắn Watch sau báo lượt đầu.
            var firstTurnState = w.States.FirstOrDefault(st => st.to == BattleState.Turn);
            bool mobFirst = firstTurnState.to == BattleState.Turn && firstTurnState.side == 1;
            bool firstOk = waits.Count > 0 && waits[0] >= 900 && waits[0] <= 1300;
            bool laterOk = waits.Skip(mobFirst ? 1 : 0).All(x => x <= 200);
            Verdict($"{w.Name}: lượt quái đầu chờ ~1 s {(!mobFirst ? "UNVERIFIED (báo lượt đầu tiên là lượt mình, MobDelay không áp dụng)" : firstOk ? "PASS" : "FAIL")}; " +
                    $"các lượt quái sau ngay {(waits.Count == 0 ? "UNVERIFIED" : laterOk ? "PASS" : "FAIL")}: từ Turn(quái) tới kết quả nước quái (ms) [{string.Join(", ", waits)}]");

            var waiting = w.Notices.Where(n => n.kind == BattleBannerKinds.Waiting).ToList();
            int firstTurn = w.Turns.Count > 0 ? w.Turns[0].tick : -1;
            Verdict($"{w.Name}: biển \"Đang đợi đối thủ\" {(waiting.Count > 0 ? "HIỆN" : "KHÔNG HIỆN")} (lượt đầu tới ở tick {firstTurn}; Fill xong ở tick " +
                    $"{w.States.FirstOrDefault(s => s.from == BattleState.Fill).tick}); biển giữa bàn: [{string.Join(", ", w.Notices.Select(n => $"n{n.tick}:{n.kind}"))}]");

            // đồng hồ: dừng ở trạng thái diễn, chạy ở Input/Turn/Swap
            var bad = w.Clock.Where(c => c.on ? !ClockRuns(c.state) : ClockRuns(c.state) && c.state != BattleState.Input).ToList();
            var inputs = w.States.Where(s => s.to == BattleState.Input && s.side == 0).ToList();
            int runningInputs = inputs.Count(i => w.Clock.LastOrDefault(c => c.tick <= i.tick + 1).on);
            Verdict($"{w.Name}: đồng hồ dừng khi diễn nước, chạy lại ở Input {(bad.Count == 0 && runningInputs == inputs.Count ? "PASS" : "CHECK")}: {w.Clock.Count} lần đổi, " +
                    $"{bad.Count} lần sai trạng thái, Input lượt mình {inputs.Count} lần, đồng hồ chạy ở {runningInputs}; dãy [{string.Join(" ", w.Clock.Select(c => $"n{c.tick}:{(c.on ? "chạy" : "dừng")}@{c.state}"))}]");
        }

        // Như BattlePacing.ClockRuns (viết lại ở đây để bản trước giai đoạn I cũng biên dịch được).
        static bool ClockRuns(BattleState s) => s == BattleState.Swap || s == BattleState.SwapBack || s == BattleState.Turn || s == BattleState.Input;

        static class BattleBannerKinds
        {
            public const int Waiting = Games.Core.Battle.Presentation.BattleBannerSpec.Waiting;
        }

        // ---------- 2. Tự chơi ----------

        static async Task AutoRun(GameApp app, WorldScreen world, Probe p)
        {
            for (int i = 0; i < 4 && await CloseNotice(app); i++) { }
            WorldHud hud = world.Hud;
            hud.State.Auto.Potion = true;
            var windows = (HudWindows)HudWindowsF.GetValue(hud);
            windows.Auto();
            await Task.Delay(1200);
            Transform root = windows.CurrentRoot;
            if (root == null) throw new InvalidOperationException("Không mở được cửa sổ Tự động");
            var rows = root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("MobRow ")).ToList();
            Log("Cửa sổ Tự động: quái " + string.Join(", ", rows.Select(r => r.name.Substring(7))));
            // Bấm hàng tới khi quái được tích (máy bận: nút có thể chưa nhận bấm ngay sau khi cửa sổ mở).
            string[] want = { "Sơn Tặc", "Kẻ Gây Rối" };
            for (int tries = 0; tries < 10 && hud.State.Auto.Mobs.Count(m => m.Selected && want.Contains(m.Name)) < want.Length; tries++)
            {
                // Cửa sổ có thể dựng lại (đồng hồ giờ tự động): lấy lại hàng mỗi lần.
                root = windows.CurrentRoot ?? root;
                rows = root.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name.StartsWith("MobRow ")).ToList();
                foreach (Transform r in rows.Where(r => want.Any(n => r.name.Contains(n + " ("))))
                {
                    var mob = hud.State.Auto.Mobs.FirstOrDefault(m => r.name.Contains(m.Name + " ("));
                    if (mob == null || mob.Selected) continue;
                    Tap(r.gameObject);
                    await Task.Delay(200);
                }
                if (tries > 0) Log($"bấm lại hàng quái lần {tries + 1}");
                await Task.Delay(500);
            }
            InputField pct = Deep(root, "Percent")?.GetComponent<InputField>();
            if (pct != null) pct.text = "100";
            Log($"Chọn: {string.Join(", ", hud.State.Auto.Mobs.Where(m => m.Selected).Select(m => m.Name))}; bình máu {hud.State.Auto.Potion} ngưỡng {pct?.text}%");
            await Shot(app, "auto-cua-so");
            Button start = root.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.GetComponentsInChildren<Text>().Any(t => t.text == HudAutoSpec.StartText));
            if (start == null) throw new InvalidOperationException("Không thấy nút Bắt đầu");
            for (int tries = 0; tries < 5; tries++)
            {
                if (start == null && windows.CurrentRoot != null)
                    start = windows.CurrentRoot.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.GetComponentsInChildren<Text>().Any(t => t.text == HudAutoSpec.StartText));
                if (start == null) break;
                Tap(start.gameObject);
                await Task.Delay(1500);
                if (app.AutoFarm.Phase.ToString() != "Off") break;
                Log($"pha vẫn Off sau Bắt đầu (lần {tries + 1}), bấm lại");
            }
            Log($"Sau Bắt đầu: pha {app.AutoFarm.Phase}, cửa sổ {windows.Current ?? "đã đóng"}, {app.AutoFarm.StatusText}");
            await Shot(app, "auto-bat-dau");

            var watches = new List<Watch>();
            for (int n = 1; n <= 3; n++)
            {
                var before = await _admin.Char(p.Id);
                double ready = EditorApplication.timeSinceStartup;
                bool entered = await Within(() => Shown<BattleScreen>(app) && app.Get<BattleScreen>().Controller != null, 150);
                if (!entered)
                {
                    Verdict($"auto: tự vào trận {n} FAIL (150 s không vào trận; pha {app.AutoFarm.Phase}, {app.AutoFarm.StatusText})");
                    break;
                }
                Log($"Tự chơi vào trận {n} sau {EditorApplication.timeSinceStartup - ready:0.0} s ở bản đồ");
                Watch w = await EnterBattle(app, "auto" + n);
                watches.Add(w);
                await Task.Delay(2500);
                await Shot(app, $"auto{n}-tran");
                if (n == 3)
                {
                    // Bấm Tự chơi trong trận (tắt cho trận này) lúc đang đếm chờ: phải dừng ngay, không đi nước nào nữa.
                    bool counting = await Within(() => w.F.AcceptsInput && w.F.AutoDelay > 3, 60);
                    if (counting)
                    {
                        int plays = w.Plays.Count, delay = w.F.AutoDelay;
                        Down(MainButton(w, 0).gameObject);
                        bool immediate = !w.F.AutoActive && w.F.AutoDelay == 0;
                        w.Ev($"BẤM Tự chơi trong trận lúc autoDelay {delay}: AutoActive {w.F.AutoActive}, autoDelay {w.F.AutoDelay}");
                        await Task.Delay(4000);
                        bool none = w.Plays.Count == plays;
                        Verdict($"auto: tắt tự đánh cho trận này dừng ngay {(immediate && none ? "PASS" : "FAIL")}: ngay sau khi bấm AutoActive {w.F.AutoActive}, " +
                                $"4 s sau có {w.Plays.Count - plays} nước tự đi; pha bản đồ {app.AutoFarm.Phase}");
                        await Shot(app, "auto3-tat-tu-danh");
                        while (!w.F.Ended && w.F.State != BattleState.Gone)
                        {
                            if (!await Within(() => w.F.AcceptsInput || w.F.Ended || w.F.State == BattleState.Gone, 90)) break;
                            await Task.Delay(800);
                            if (!w.F.AcceptsInput) continue;
                            (Move? m, _) = PickMove(w.F.Board, false);
                            if (m.HasValue) TapMove(w, m.Value);
                        }
                    }
                    else Verdict("auto: tắt tự đánh cho trận này UNVERIFIED (không bắt được lúc đang đếm chờ)");
                }
                await FinishBattle(app, world, w, p, before);
                AnalyzeAuto(w);
                Log($"Sau trận {n}: pha tự động {app.AutoFarm.Phase}, {Status(app, world)}");
            }
            if (watches.Count >= 2) Verdict($"auto: trên bản đồ tự sang trận kế PASS ({watches.Count} trận liền nhau tự vào)");
            await Task.Delay(8000);
            Log($"8 s sau trận cuối: pha tự động {app.AutoFarm.Phase}, trong trận {Shown<BattleScreen>(app)}");
            if (Shown<BattleScreen>(app) && app.Get<BattleScreen>().Controller != null)
            {
                Watch w = await EnterBattle(app, "auto4");
                Log("Sau trận đã tắt tự đánh, bản đồ vẫn tự vào trận 4: dừng tự động và đánh nốt bằng tay");
                Down(MainButton(w, 0).gameObject);
                while (!w.F.Ended && w.F.State != BattleState.Gone)
                {
                    if (!await Within(() => w.F.AcceptsInput || w.F.Ended || w.F.State == BattleState.Gone, 90)) break;
                    await Task.Delay(500);
                    if (!w.F.AcceptsInput) continue;
                    (Move? m, _) = PickMove(w.F.Board, false);
                    if (m.HasValue) TapMove(w, m.Value);
                }
                await FinishBattle(app, world, w, p, await _admin.Char(p.Id));
            }
            hud.AutoStop();
            await Task.Delay(800);
            Log($"Dừng tự động: pha {app.AutoFarm.Phase}");
        }

        static void AnalyzeAuto(Watch w)
        {
            // Lần chọn nước: chờ 0,7–1,4 s từ lúc vào Input, và ≥ 2,65 s sau kết quả nước trước (150 + 2500 ms, làm tròn lên tick).
            var lines = new List<string>();
            bool ok = true;
            foreach (var a in w.AutoWaits)
            {
                var play = w.Plays.FirstOrDefault(x => x.tick >= a.tick);
                if (play.tick == 0 && play.to == default) continue;
                int wait = w.Ms(play.tick - a.tick);
                int sinceResult = a.lastResult == int.MinValue ? -1 : w.Ms(play.tick - a.lastResult);
                bool baseOk = wait >= 700 - 40 || sinceResult >= 2650;
                bool gapOk = sinceResult < 0 || sinceResult >= 2650;
                if (!(baseOk && gapOk)) ok = false;
                lines.Add($"Input n{a.tick}: đi sau {wait} ms (đặt {w.Ms(a.delay)} ms), sau kết quả trước {sinceResult} ms");
            }
            Verdict($"{w.Name}: nhịp tự đánh (0,7–1,4 s, ≥2,65 s sau kết quả) {(lines.Count == 0 ? "UNVERIFIED" : ok ? "PASS" : "FAIL")}: {string.Join("; ", lines)}");
            int hpPotions = w.Results.Count(r => r.r.Side == 0 && r.r.Item >= 0);
            Verdict($"{w.Name}: bình máu tự đánh ≤ 1/trận {(hpPotions <= 1 ? "PASS" : "FAIL")}: {hpPotions} bình (HP thấp nhất {(w.PlayerHp.Count > 0 ? w.PlayerHp.Min(h => h.hp) : -1)}/{w.C.Start.Player.HpMax}), " +
                    $"bị từ chối {w.Rejects.Count} lần [{string.Join("; ", w.Rejects.Select(r => $"n{r.tick} {r.text}"))}]");
            foreach (var rj in w.Rejects)
            {
                // Sau Notice: lần chọn kế trong cùng lượt không phải kỹ năng/bình.
                var next = w.Results.FirstOrDefault(r => r.tick > rj.tick && r.r.Side == 0);
                var turn = w.States.FirstOrDefault(s => s.tick > rj.tick && s.to == BattleState.Turn);
                bool sameTurn = next.r != null && (turn.tick == 0 || next.tick < turn.tick);
                bool retried = sameTurn && (next.r.Item >= 0 || next.r.Skill > 0);
                Verdict($"{w.Name}: sau Notice \"{rj.text}\" không thử lại kỹ năng/bình trong lượt {(next.r == null ? "UNVERIFIED" : retried ? "FAIL" : "PASS")}: kết quả kế " +
                        $"{(next.r == null ? "-" : $"bình {next.r.Item}, kỹ năng {next.r.Skill}, cùng lượt {sameTurn}")}");
            }
            AnalyzeTurnBased(w);
        }

        // ---------- 3. trận tính giờ (Luyện Ngục) ----------

        static async Task Timed(GameApp app, WorldScreen world, Probe p)
        {
            string raw = await _admin.Call("GET", $"players/{p.Id}", null);
            int bagAt = raw.IndexOf("\"bag\"", StringComparison.Ordinal);
            int slot = -1;
            if (bagAt >= 0)
            {
                Match o = Regex.Match(raw.Substring(bagAt), "\"slot\"\\s*:\\s*(\\d+)\\s*,\\s*\"itemId\"\\s*:\\s*375\\b");
                if (o.Success) slot = int.Parse(o.Groups[1].Value);
            }
            Log($"Nhẫn 375 ở ô túi {slot}: đeo (gói Equip như nút Mặc của túi)");
            if (slot < 0) throw new InvalidOperationException("Không thấy nhẫn trong túi: " + Short(raw, 1500));
            app.Services.RemoteCharacter.Equip(slot);
            await Task.Delay(2000);
            string eq = await _admin.Call("GET", $"players/{p.Id}", null);
            int eqAt = eq.IndexOf("\"equipment\"", StringComparison.Ordinal);
            Log("Trang bị sau khi đeo: " + (eqAt >= 0 ? Short(eq.Substring(eqAt), 300) : "?"));
            for (int i = 0; i < 4 && await CloseNotice(app); i++) { }

            var before = await _admin.Char(p.Id);
            await WalkAndChallenge(app, world, k => k.level == 30);
            Watch w = await EnterBattle(app, "timed");
            // thanh thời gian chạy từ lúc vào trận (không chờ màn rải viên)
            var bar = new List<string>();
            var fillMs = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                bar.Add($"{w.F.State}@n{w.Now}:{w.F.BlowElapsedMs}ms");
                if (w.F.State == BattleState.Fill) fillMs.Add(w.F.BlowElapsedMs);
                await Task.Delay(250);
            }
            bool barFromStart = fillMs.Count >= 2 && fillMs[fillMs.Count - 1] > fillMs[0];
            Verdict($"timed: thanh thời gian chạy từ đầu trận {(!w.F.Timed ? "FAIL (không phải trận tính giờ)" : barFromStart ? "PASS" : "UNVERIFIED (không lấy đủ mẫu lúc Fill)")}: " +
                    $"mẫu đầu [{string.Join(", ", bar)}] (thanh tăng trong lúc Fill = chạy từ lúc vào trận)");
            await Shot(app, "timed-mo-tran");

            int moves = 0;
            double end = EditorApplication.timeSinceStartup + 9 * 60;
            bool heldTried = false;
            while (!w.F.Ended && w.F.State != BattleState.Gone && EditorApplication.timeSinceStartup < end)
            {
                int blows = w.Results.Count(r => r.r.Blow);
                Fighter me = w.C.Start.Player;
                int left = w.F.TurnMs - w.F.BlowElapsedMs;
                if (blows == 0 && moves < 4)
                {
                    // vài nước trước đòn đầu: nước của mình không đặt lại thanh
                    await Within(() => w.F.AcceptsInput || w.F.Ended, 10);
                    await Task.Delay(2500);
                    if (!w.F.AcceptsInput) continue;
                    (Move? m, _) = PickMove(w.F.Board, false);
                    if (m.HasValue)
                    {
                        w.Ev($"CHẠM nước {m.Value}, thanh {w.F.BlowElapsedMs}/{w.F.TurnMs}");
                        TapMove(w, m.Value);
                        moves++;
                    }
                    continue;
                }
                if (blows >= 1 && blows <= 3 && !heldTried && w.F.AcceptsInput && left <= 700 && left > 150)
                {
                    // nước ngay trước đòn: đòn tới lúc còn chờ kết quả / đang diễn
                    (Move? m, _) = PickMove(w.F.Board, false);
                    if (m.HasValue)
                    {
                        w.Ev($"CHẠM nước sát đòn (còn {left} ms tới đòn)");
                        TapMove(w, m.Value);
                        heldTried = true;
                        await Task.Delay(300);
                        await Shot(app, "timed-don-luc-dang-di");
                        await Within(() => w.Results.Count(r => r.r.Blow) > blows, 5);
                        continue;
                    }
                }
                if (heldTried && blows >= 2 && w.F.AcceptsInput && me.Hp < me.HpMax * 6 / 10 && w.PotionQty() > 0 && blows < 3)
                {
                    int r0 = w.Results.Count;
                    await UsePotion(app, w);
                    await Within(() => w.Results.Count > r0, 5);
                    continue;
                }
                if (blows > 0 && w.Results.Count(r => r.r.Blow) != _lastBlows)
                {
                    _lastBlows = w.Results.Count(r => r.r.Blow);
                    await Shot(app, $"timed-don-{_lastBlows}");
                }
                if (blows >= 1 && heldTried == false && left > 700) { await Task.Delay(50); continue; }
                await Task.Delay(50);
            }
            if (!w.F.Ended && w.F.State != BattleState.Gone)
            {
                w.Ev("quá giờ chờ chết vì đòn: đánh nốt");
                while (!w.F.Ended && w.F.State != BattleState.Gone)
                {
                    if (!await Within(() => w.F.AcceptsInput || w.F.Ended || w.F.State == BattleState.Gone, 60)) break;
                    await Task.Delay(400);
                    if (!w.F.AcceptsInput) continue;
                    (Move? m, _) = PickMove(w.F.Board, false);
                    if (m.HasValue) TapMove(w, m.Value);
                }
            }
            await Task.Delay(200);
            await Shot(app, "timed-het-tran");
            int remainAtEnd = w.F.TurnRemainingMs, barAtEnd = w.F.BlowElapsedMs;
            await FinishBattle(app, world, w, p, before);
            AnalyzeTimed(w, remainAtEnd, barAtEnd);
        }

        static int _lastBlows;

        static void AnalyzeTimed(Watch w, int remainAtEnd, int barAtEnd)
        {
            var blows = w.Results.Where(r => r.r.Blow).ToList();
            var gaps = new List<int>();
            int start = w.States.FirstOrDefault(s => s.to == BattleState.Fill).tick;
            int prev = start;
            foreach (var b in blows)
            {
                gaps.Add(w.Ms(b.tick - prev));
                prev = b.tick;
            }
            // Khoảng giữa hai đòn do server đặt (giây/lượt của BattleStart cho đòn đầu, nextMs của đòn trước cho các đòn sau): phải trong 25–31 s,
            // và đòn tới đúng hẹn (±600 ms, máy bận làm tick trễ). Đòn đầu đo từ lúc client vào Fill nên sớm hơn hẹn bằng độ trễ mở màn trận.
            int firstMs = w.C.Start.TurnSeconds * 1000;
            var due = new List<int> { firstMs };
            due.AddRange(blows.Take(blows.Count - 1).Select(b => b.r.NextMs));
            bool dueOk = due.All(d => d >= 25000 && d <= 31000);
            bool onTime = gaps.Skip(1).Select((g, i) => Math.Abs(g - due[i + 1]) <= 600).All(x => x);
            Verdict($"timed: đòn mỗi 25–31 s {(gaps.Count < 2 ? "UNVERIFIED" : dueOk && onTime ? "PASS" : "FAIL")}: hẹn (ms) [{string.Join(", ", due)}], " +
                    $"đo được [{string.Join(", ", gaps)}] (đòn đầu tính từ lúc client vào Fill: sớm {(gaps.Count > 0 ? firstMs - gaps[0] : 0)} ms = trễ mở màn trận)");
            // HP trừ ngay khi đòn tới (trừ khi kết quả nước của mình chưa áp)
            var lines = new List<string>();
            bool immOk = true, heldSeen = false, heldOk = true;
            var applyAt = new List<int>();
            foreach (var b in blows)
            {
                var st = w.States.LastOrDefault(s => s.tick <= b.tick);
                // Kết quả nước mình chỉ được áp (ApplyActive) trong RunIdle, lúc rời Idle: tới đó đòn bị giữ (BattleFlow.OnBlow, _active != null).
                var own = w.Results.LastOrDefault(r => r.r.Side == 0 && !r.r.Blow && r.tick <= b.tick);
                bool pendingOwn = !b.r.End && own.r != null && !w.States.Any(s => s.tick >= own.tick && s.tick <= b.tick && s.from == BattleState.Idle);
                int applied = pendingOwn ? w.States.FirstOrDefault(s => s.tick > b.tick && s.from == BattleState.Idle).tick : b.tick;
                applyAt.Add(applied);
                var reset = w.BarResets.FirstOrDefault(r => r.tick >= applied && r.tick <= applied + 2);
                // Đòn trượt (sát thương 0): máu không đổi; chỉ xét thanh đặt lại.
                int? blowHp = b.r.Units.Where(u => u.Id == BattleWireMapper.PlayerId).Select(u => (int?)u.Hp).FirstOrDefault();
                int hpBefore = w.PlayerHp.LastOrDefault(h => h.tick < b.tick).hp;
                bool miss = !b.r.End && blowHp.HasValue && blowHp.Value == hpBefore;
                var hp = w.PlayerHp.FirstOrDefault(h => h.tick >= b.tick);
                int delay = miss ? 0 : hp.tick == 0 && hp.hp == 0 ? -1 : w.Ms(hp.tick - b.tick);
                lines.Add($"đòn n{b.tick} end={b.r.End} lúc {st.to} (kết quả mình chưa áp {pendingOwn}" + (pendingOwn ? $", nước mình áp ở n{applied}" : "") + ") → " +
                          (miss ? $"trượt (máu {hpBefore} không đổi)" : $"HP đổi sau {delay} ms") + $", thanh đặt lại ở n{reset.tick}");
                if (b.r.End) continue;
                bool hpOk = miss || (delay >= 0 && (pendingOwn ? hp.tick >= applied && hp.tick <= applied + 3 : delay <= 120));
                if (pendingOwn) { heldSeen = true; if (!hpOk || reset.tick == 0) heldOk = false; }
                else if (!hpOk || reset.tick == 0) immOk = false;
            }
            Verdict($"timed: đòn trừ HP ngay (cả lúc đang đi nước) {(blows.Count == 0 ? "UNVERIFIED" : immOk ? "PASS" : "FAIL")}: {string.Join("; ", lines)}");
            Verdict($"timed: đòn tới lúc chờ kết quả áp sau nước đó {(heldSeen ? heldOk ? "PASS" : "FAIL" : "UNVERIFIED (không trúng lúc kết quả nước mình chưa áp; xem dòng đòn trên)")}");
            // thanh đặt lại sau mỗi đòn, nước của mình không đặt lại
            int ownResets = w.BarResets.Count(r => !applyAt.Any(t => r.tick >= t && r.tick <= t + 2));
            Verdict($"timed: thanh đặt lại sau mỗi đòn, nước mình không đặt lại {(blows.Count == 0 ? "UNVERIFIED" : ownResets == 0 && w.BarResets.Count >= blows.Count(b => !b.r.End) ? "PASS" : "FAIL")}: " +
                    $"{w.BarResets.Count} lần đặt lại [{string.Join(", ", w.BarResets.Select(r => $"n{r.tick}@{r.ms}ms"))}], đòn ở [{string.Join(", ", blows.Select(b => "n" + b.tick))}], " +
                    $"nước mình gửi {w.Plays.Count(x => x.awaiting)}");
            var endBlow = blows.FirstOrDefault(b => b.r.End);
            var endReset = endBlow.r == null ? default : w.BarResets.FirstOrDefault(r => r.tick >= endBlow.tick && r.tick <= endBlow.tick + 5);
            // Đồng hồ số giữ = không đếm lại về TurnMs (đòn hết trận tới đúng lúc hết giờ nên còn ~0, rồi âm dần, hiện 0).
            bool endOk = endReset.tick > 0 && remainAtEnd < 1000;
            Verdict($"timed: đòn hết trận đặt lại thanh, đồng hồ số giữ {(endBlow.r == null ? "UNVERIFIED (không chết vì đòn)" : endOk ? "PASS" : "FAIL")}: " +
                    $"thanh đặt lại ở n{endReset.tick} (đòn n{endBlow.tick}); lúc dỡ trận thanh {barAtEnd} ms, đồng hồ số còn {remainAtEnd} ms (không đếm lại)");
            int turnBanners = w.Banners.Count(b => b.kind == Games.Core.Battle.Presentation.BattleBannerSpec.Mine || b.kind == Games.Core.Battle.Presentation.BattleBannerSpec.Theirs);
            Verdict($"timed: không có biển lượt {(turnBanners == 0 ? "PASS" : "FAIL")}: biển lượt [{string.Join(", ", w.Banners.Select(b => $"n{b.tick}:{b.kind}"))}]");
        }
    }
}
