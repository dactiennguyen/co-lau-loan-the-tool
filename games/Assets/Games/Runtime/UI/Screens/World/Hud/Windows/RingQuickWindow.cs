using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Geo = Games.UI.Specs.HudSmithSpec.RingQuick;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ "Ghép nhanh" mở từ nút cùng tên của cửa sổ Ghép Nhẫn Luyện Ngục (như <c>com.g.s.sqa</c> của game gốc 1.2.1, đủ 6 tầng; project
    /// đặt: game-server/docs/rules/smith.md#ghép-nhanh-nhẫn-luyện-ngục-client). Nằm trên cửa sổ Pháp sư (con của gốc cửa sổ đang mở, như
    /// hộp số lượng), dùng chung dịch vụ Pháp sư của nó: client tự gửi lần lượt gói Ghép Nhẫn 2 ô thường (<see cref="RingBatch"/>), mỗi
    /// lần chờ gói túi rồi đợi thêm <see cref="SmithSpec.RingQuick.StepDelaySeconds"/>. Đang mở thì cửa sổ Pháp sư bên dưới bỏ qua trả lời
    /// của dịch vụ (<see cref="IsOpen"/>).
    /// </summary>
    sealed class RingQuickWindow : HudWindowBase
    {
        GameObject _dialog;
        ISmithService _service;
        RingQuickPlan _plan;
        RingBatch _batch;
        int _rate;
        bool _askingRate;
        /// <summary>Đã có tỉ lệ thật của server (báo giá có tỉ lệ &gt; 0); chưa có thì hỏi lại mỗi khi túi đổi.</summary>
        bool _rateKnown;
        /// <summary>
        /// Đóng cửa sổ khi lần ghép cuối còn chờ server: kết quả về sau là của Ghép nhanh, cửa sổ Pháp sư bên dưới bỏ qua nó
        /// (<see cref="TakeOrphan"/>) thay vì coi như người chơi tự ghép. Hết hạn sau <see cref="OrphanSeconds"/>.
        /// </summary>
        float _orphanUntil = -1;
        const float OrphanSeconds = 5f;
        string _result = "";
        /// <summary>Đợt dừng vì bấm Dừng hay server từ chối: dòng kết quả màu đỏ.</summary>
        bool _resultBad;

        Image[] _cards;
        Text[] _counts;
        Text _from, _to, _want, _keep, _estimate, _resultText, _goLabel;
        Button _fromMinus, _fromPlus, _toMinus, _toPlus, _wantMinus, _wantPlus, _keepMinus, _keepPlus, _go, _close;
        GameObject _useRow;
        Button[] _modes;

        public RingQuickWindow(HudWindows host) : base(host) { }

        /// <summary>Cửa sổ đang mở: cửa sổ Pháp sư bên dưới không xử lý trả lời của dịch vụ.</summary>
        public bool IsOpen => _dialog != null;

        /// <summary>Đợt đang chạy (test, mock).</summary>
        internal RingBatch Batch => _batch;

        /// <summary>Lựa chọn đang có (test, mock).</summary>
        internal RingQuickPlan Plan => _plan;

        /// <summary>Tỉ lệ đang dùng cho ước tính và câu hỏi xác nhận (test).</summary>
        internal int Rate => _rate;

        /// <summary>Nút Ghép / Dừng bấm được (test).</summary>
        internal bool GoEnabled => _go != null && _go.interactable;

        /// <summary>Bấm nút Ghép / Dừng (test; lúc rảnh thì hỏi xác nhận như người chơi bấm).</summary>
        internal void PressGo() => GoPressed();

        /// <summary>Bấm nút Đóng (test).</summary>
        internal void PressClose() => CloseQuick();

        static ItemDef Def(int id) => Items?.Get(id);

        RingStock Stock() => RingBatch.Count(Hud.State.Items.Bag, Hud.State.Items.BagOpen, Def);

        /// <summary>Mở trên cửa sổ đang mở (Ghép Nhẫn Luyện Ngục), hỏi giá một cặp nhẫn để lấy tỉ lệ của server.</summary>
        public void Open(ISmithService service)
        {
            Detach();
            if (_dialog != null) UnityEngine.Object.Destroy(_dialog);
            _dialog = null;
            if (CurrentRoot == null) return;
            _service = service;
            _batch = null;
            _result = "";
            _resultBad = false;
            _rate = SmithSpec.RingQuick.DefaultRate;
            _rateKnown = false;
            _orphanUntil = -1;
            RingStock stock = Stock();
            int from = RingBatch.DefaultFrom(stock);
            _plan = new RingQuickPlan { From = from, To = from + 1 };
            Build();
            if (_service != null)
            {
                _service.Quoted += OnQuote;
                _service.Finished += OnResult;
                _service.Refused += OnRefused;
            }
            AskRate();
            Sync();
        }

        /// <summary>
        /// Báo giá chỉ mang tỉ lệ khi gửi một cặp nhẫn hợp lệ (game-server <c>smith::pair::quote_ring</c>): hỏi với cặp đầu tiên có trong túi.
        /// Không có cặp (hay không có trả lời) thì giữ <see cref="SmithSpec.RingQuick.DefaultRate"/>; túi đổi thì hỏi lại
        /// (<see cref="ServerUpdated"/>) tới khi có tỉ lệ thật.
        /// </summary>
        void AskRate()
        {
            if (_service == null || _rateKnown) return;
            var any = new RingQuickPlan { From = 1, To = RingBatch.TopTier, Mode = RingLockMode.Both };
            RingStep step = RingBatch.NextStep(Hud.State.Items.Bag, Hud.State.Items.BagOpen, Def, any);
            if (step == null) return;
            var q = new SmithRequest { Job = SmithJob.RingMerge, Start = false };
            q.Slots.Add(step.SlotA);
            q.Slots.Add(step.SlotB);
            _askingRate = true;
            if (!_service.Send(q)) _askingRate = false;
        }

        void Build()
        {
            Image block = UiKit.Image("Ring Quick", CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            _dialog = block.gameObject;
            block.gameObject.AddComponent<RingQuickLife>().Window = this;
            const float w = Geo.W, h = Geo.H;
            RectTransform box = UiKit.Node(block.transform, "Window", (HudStageSpec.Width - w) / 2, (HudStageSpec.Height - h) / 2, w, h, Edge.C);
            RectTransform f = DialogFrame(box, new Rect(0, 0, w, h), SmithSpec.RingQuick.Title, CloseQuick).Frame.rectTransform;
            UiKit.Txt(f, "Intro", SmithSpec.RingQuick.Intro, TextStyle.Body(Geo.IntroFont, TextInk, TextAnchor.MiddleLeft).Wrapped(), Geo.Pad, Geo.IntroTop, w - 2 * Geo.Pad,
                Geo.IntroH);

            int tiers = RingBatch.TopTier;
            _cards = new Image[tiers + 1];
            _counts = new Text[tiers + 1];
            float x0 = Geo.StripLeft(tiers);
            for (int t = 1; t <= tiers; t++)
            {
                int tier = t;
                Image card = Card(f, "Tier " + t, HudCommonSpec.RowCard, x0 + Geo.CardStep * (t - 1), Geo.StripTop, Geo.CardW, Geo.CardH);
                UiKit.Click(card, () => PickTier(tier));
                Image slot = UiKit.Img(card.transform, "Slot", HudListSpec.SlotEmpty, (Geo.CardW - Geo.Icon) / 2, Geo.IconTop, Geo.Icon, Geo.Icon);
                slot.raycastTarget = false;
                Image icon = ItemSlot(slot.transform, "Ring", new ItemStack { ItemId = RingBatch.ItemOf(t) }, 0, 0, Geo.Icon, null);
                icon.raycastTarget = false;
                _counts[t] = Corner(slot.transform, "Count", "0", Color.white, Geo.Icon, Geo.Icon / HudItemInfoSpec.Slot.Base);
                UiKit.Txt(card.transform, "Name", SmithSpec.RingQuick.TierShort(t), TextStyle.Body(Geo.TierFont, TextInk, TextAnchor.MiddleCenter), 0, Geo.TierTop,
                    Geo.CardW, Geo.TierH).raycastTarget = false;
                _cards[t] = card;
            }

            _from = StepRow(f, 0, SmithSpec.RingQuick.From, out _fromMinus, out _fromPlus, () => SetFrom(_plan.From - 1), () => SetFrom(_plan.From + 1));
            _to = StepRow(f, 1, SmithSpec.RingQuick.To, out _toMinus, out _toPlus, () => SetTo(_plan.To - 1), () => SetTo(_plan.To + 1));
            _want = StepRow(f, 2, SmithSpec.RingQuick.Want, out _wantMinus, out _wantPlus, () => SetWant(_plan.Want - 1), () => SetWant(_plan.Want + 1));
            _keep = StepRow(f, 3, SmithSpec.RingQuick.Keep, out _keepMinus, out _keepPlus, () => SetKeep(_plan.Keep - 1), () => SetKeep(_plan.Keep + 1));

            RectTransform use = UiKit.Node(f, "Use", 0, Geo.RowY(4), w, Geo.RowH);
            _useRow = use.gameObject;
            UiKit.Txt(use, "Label", SmithSpec.RingQuick.Use, TextStyle.Body(Geo.LabelFont, TextInk, TextAnchor.MiddleLeft), Geo.Pad, 0, Geo.LabelW, Geo.RowH);
            _modes = new Button[3];
            foreach (RingLockMode mode in new[] { RingLockMode.Unlocked, RingLockMode.Locked, RingLockMode.Both })
            {
                RingLockMode m = mode;
                int i = (int)mode;
                _modes[i] = ModeButton(use, mode, Geo.StepX + (Geo.ModeW + Geo.ModeGap) * i, () => SetMode(m));
            }

            _estimate = UiKit.Txt(f, "Estimate", "", TextStyle.Body(Geo.TextFont, TextInk, TextAnchor.UpperLeft).Wrapped(), Geo.Pad, Geo.EstimateTop, w - 2 * Geo.Pad,
                Geo.EstimateH);
            _estimate.verticalOverflow = VerticalWrapMode.Truncate;
            _resultText = UiKit.Txt(f, "Result", "", TextStyle.Body(Geo.TextFont, ForestInk, TextAnchor.UpperLeft).Wrapped(), Geo.Pad, Geo.ResultTop, w - 2 * Geo.Pad,
                Geo.ResultH);
            _resultText.verticalOverflow = VerticalWrapMode.Truncate;

            float bx = (w - 2 * Geo.ButtonW - Geo.ButtonGap) / 2;
            _go = Btn(f, SmithSpec.RingQuick.Go, true, bx, Geo.ButtonTop, Geo.ButtonW, Geo.ButtonH, GoPressed);
            _goLabel = _go.GetComponentInChildren<Text>();
            _close = Btn(f, SmithSpec.RingQuick.Close, false, bx + Geo.ButtonW + Geo.ButtonGap, Geo.ButtonTop, Geo.ButtonW, Geo.ButtonH, CloseQuick);
        }

        /// <summary>Hàng "Nhãn  − [giá trị] +".</summary>
        static Text StepRow(RectTransform f, int row, string label, out Button minus, out Button plus, Action less, Action more)
        {
            float y = Geo.RowY(row);
            UiKit.Txt(f, "Label " + row, label, TextStyle.Body(Geo.LabelFont, TextInk, TextAnchor.MiddleLeft), Geo.Pad, y, Geo.LabelW, Geo.RowH);
            minus = Btn(f, "-", true, Geo.StepX, y, Geo.StepW, Geo.RowH, less);
            float vx = Geo.StepX + Geo.StepW + Geo.Gap;
            Image box = UiKit.Nine(f, "Value " + row, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, vx, y, Geo.ValueW, Geo.RowH);
            Text value = UiKit.Txt(box.transform, "Value", "", TextStyle.Body(Geo.LabelFont, TextInk, TextAnchor.MiddleCenter), 0, 0, Geo.ValueW, Geo.RowH);
            plus = Btn(f, "+", true, vx + Geo.ValueW + Geo.Gap, y, Geo.StepW, Geo.RowH, more);
            return value;
        }

        /// <summary>Nút chế độ: đang chọn thì xanh và không bấm được (như game gốc: nút đang chọn bị disable), còn lại xám.</summary>
        static Button ModeButton(RectTransform row, RingLockMode mode, float x, Action click)
        {
            Button b = Btn(row, SmithSpec.RingQuick.ModeLabel(mode), false, x, 0, Geo.ModeW, Geo.RowH, click);
            ColorBlock c = b.colors;
            c.disabledColor = Color.white;
            b.colors = c;
            return b;
        }

        bool Running => _batch != null;

        void PickTier(int tier)
        {
            if (Running) return;
            SetFrom(Math.Min(tier, RingBatch.TopTier - 1));
        }

        void SetFrom(int from)
        {
            if (Running) return;
            _plan.From = Mathf.Clamp(from, 1, RingBatch.TopTier - 1);
            _plan.To = Mathf.Clamp(_plan.To, _plan.From + 1, RingBatch.TopTier);
            Sync();
        }

        void SetTo(int to)
        {
            if (Running) return;
            _plan.To = Mathf.Clamp(to, _plan.From + 1, RingBatch.TopTier);
            Sync();
        }

        void SetWant(int want)
        {
            if (Running) return;
            _plan.Want = Mathf.Clamp(want, 0, SmithSpec.RingQuick.MaxWant);
            Sync();
        }

        void SetKeep(int keep)
        {
            if (Running) return;
            _plan.Keep = Mathf.Clamp(keep, 0, SmithSpec.RingQuick.MaxKeep);
            Sync();
        }

        void SetMode(RingLockMode mode)
        {
            if (Running) return;
            _plan.Mode = mode;
            Sync();
        }

        /// <summary>Cập nhật mọi chữ, thẻ, nút theo túi và lựa chọn hiện tại (giữ node).</summary>
        void Sync()
        {
            if (_dialog == null || _plan == null) return;
            RingStock stock = Stock();
            for (int t = 1; t <= RingBatch.TopTier; t++)
            {
                int n = stock.Total(t);
                _counts[t].text = n.ToString();
                _cards[t].sprite = UiKit.Sliced(t == _plan.From ? HudCommonSpec.RowCardSelected : n > 0 ? HudCommonSpec.RowCard : HudCommonSpec.RowCardDim,
                    HudCommonSpec.RowCardSlice);
            }
            _from.text = SmithSpec.RingQuick.Tier(_plan.From);
            _to.text = SmithSpec.RingQuick.Tier(_plan.To);
            _want.text = _plan.Want > 0 ? _plan.Want.ToString() : SmithSpec.RingQuick.WantAll;
            _keep.text = SmithSpec.RingQuick.KeepValue(_plan.Keep, _plan.From);
            bool idle = !Running;
            _fromMinus.interactable = idle && _plan.From > 1;
            _fromPlus.interactable = idle && _plan.From < RingBatch.TopTier - 1;
            _toMinus.interactable = idle && _plan.To > _plan.From + 1;
            _toPlus.interactable = idle && _plan.To < RingBatch.TopTier;
            _wantMinus.interactable = idle && _plan.Want > 0;
            _wantPlus.interactable = idle && _plan.Want < SmithSpec.RingQuick.MaxWant;
            _keepMinus.interactable = idle && _plan.Keep > 0;
            _keepPlus.interactable = idle && _plan.Keep < SmithSpec.RingQuick.MaxKeep;
            bool showUse = RingBatch.ShowsLockRow(stock, _plan.From);
            _useRow.SetActive(showUse);
            for (int i = 0; i < _modes.Length; i++)
            {
                bool chosen = (int)_plan.Mode == i;
                _modes[i].image.sprite = UiKit.Sliced(chosen ? HudFrameSpec.Button.Blue : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice);
                _modes[i].interactable = idle && !chosen;
            }
            _estimate.text = EstimateText(stock);
            _resultText.text = _result;
            _resultText.color = _resultBad ? GdxRed : ForestInk;
            _goLabel.text = Running ? SmithSpec.RingQuick.Stop : SmithSpec.RingQuick.Go;
            _go.interactable = Running ? !_batch.Stopped : RingBatch.CanStart(stock, _plan);
        }

        /// <summary>Nhãn ước tính (<c>sqa.i()</c> 0x36bdcb4): dòng ước tính + tỉ lệ, hay lời "chưa có tầng nào đủ".</summary>
        string EstimateText(RingStock stock)
        {
            if (!RingBatch.AnyPair(stock)) return SmithSpec.RingQuick.None;
            long x = RingBatch.Estimate(_rate, stock, _plan);
            string line = _plan.Want > 0 ? SmithSpec.RingQuick.Estimate(x, _plan.From, _plan.Want, _plan.To)
                : SmithSpec.RingQuick.EstimateEach(x, _plan.From, _plan.To);
            return line + "\n" + SmithSpec.RingQuick.RateLine(_rate);
        }

        void GoPressed()
        {
            if (Running)
            {
                // Bấm lần hai khi lần cuối còn chờ server: không bỏ lần đó (tóm tắt sẽ đếm thiếu), nút đã khoá ở Sync; muốn
                // thoát ngay thì Đóng.
                if (_batch.Stopped) return;
                _batch.Stop();
                if (_batch.Idle) End();
                else Sync();
                return;
            }
            if (!RingBatch.CanStart(Stock(), _plan)) return;
            if (_service == null) { HudToast(RemoteWorldSource.NotConnected); return; }
            // Chế độ Dùng nhẫn chốt theo túi lúc hiện hộp: túi đổi trong lúc hộp mở (kết quả của lần ghép trước tới) không được đổi đợt sang
            // dùng nhẫn khác với điều hộp đã hỏi.
            Confirm(RingBatch.EffectiveMode(Stock(), _plan));
        }

        /// <summary>Hộp xác nhận cho đợt chạy chế độ <paramref name="mode"/>; lời cảnh báo mất đá / sao khi đợt có thể ăn nhẫn đã khảm.</summary>
        void Confirm(RingLockMode mode)
        {
            string ask = _plan.Want > 0 ? SmithSpec.RingQuick.Confirm(_plan.From, _plan.To, _plan.Want, _rate)
                : SmithSpec.RingQuick.ConfirmAll(_plan.From, _plan.To, _rate);
            // Nhẫn đã khảm đá / nâng sao cũng là nguyên liệu của đợt: đá, sao mất theo (docs/remake/bao-thach-plan.md B7).
            bool warned = RingBatch.MayEatGems(Hud.State.Items.Bag, Hud.State.Items.BagOpen, Def, _plan, mode);
            ask = SmithSpec.Gem.WarnLoss(ask, warned);
            UiKit.Ask(_dialog.transform, ask, () => Run(mode, warned), null, ItemActionSpec.ConfirmYes, ItemActionSpec.ConfirmNo);
        }

        /// <summary>Bắt đầu đợt với lựa chọn hiện tại, gửi lần đầu ngay.</summary>
        internal void StartRun() => Run(null, true);

        /// <param name="mode">Chế độ Dùng nhẫn đã chốt lúc hiện hộp; null: theo túi lúc này.</param>
        /// <param name="warned">Hộp đã cảnh báo mất đá / sao. Chưa mà túi lúc bấm đồng ý có nhẫn đã khảm sẽ bị dùng: hỏi lại kèm cảnh báo.</param>
        void Run(RingLockMode? mode, bool warned)
        {
            if (_dialog == null || Running || _service == null) return;
            if (!warned && RingBatch.MayEatGems(Hud.State.Items.Bag, Hud.State.Items.BagOpen, Def, _plan, mode))
            {
                Confirm(mode ?? RingBatch.EffectiveMode(Stock(), _plan));
                return;
            }
            _batch = new RingBatch(_plan, Stock(), mode);
            _result = "";
            _resultBad = false;
            SendNext();
            Sync();
        }

        void SendNext()
        {
            if (_batch == null) return;
            SmithRequest q = _batch.NextRequest(Hud.State.Items.Bag, Hud.State.Items.BagOpen, Def);
            if (q == null)
            {
                End();
                return;
            }
            _result = SmithSpec.RingQuick.Running(_batch.Steps + 1) + (_batch.Steps > 0 ? " " + Tally(_batch) : "");
            if (_service == null || !_service.Send(q))
            {
                _batch?.Abort();
                HudToast(RemoteWorldSource.Lost);
                End();
            }
        }

        /// <summary>"Ghép 3 lần: 2 thành công, 1 thất bại. Nhận 1 Nhẫn LN2. Mất 1 Nhẫn LN1." (câu của <c>com.mh.ae.sqc.a(sqb)</c> 0x22f3a18).</summary>
        static string Tally(RingBatch b)
        {
            string text = SmithSpec.RingQuick.Summary(b.Steps, b.Successes, b.Failures);
            string got = RingList(b.Received);
            text += got.Length > 0 ? SmithSpec.RingQuick.Gets(got) : SmithSpec.RingQuick.Nothing;
            string lost = RingList(b.Lost);
            if (lost.Length > 0) text += SmithSpec.RingQuick.Lost(lost);
            return text;
        }

        /// <summary>"1 Nhẫn LN3, 5 Nhẫn LN2": tầng cao trước.</summary>
        static string RingList(int[] perTier)
        {
            var parts = new List<string>();
            for (int t = perTier.Length - 1; t >= 1; t--)
                if (perTier[t] > 0) parts.Add(SmithSpec.RingQuick.Amount(perTier[t], t));
            return string.Join(", ", parts);
        }

        /// <summary>Hết đợt: dòng lý do + tóm tắt.</summary>
        void End()
        {
            if (_batch == null) return;
            RingBatch b = _batch;
            _batch = null;
            string head = b.Reason switch
            {
                RingStopReason.Target => SmithSpec.RingQuick.Reached(b.Plan.Want, b.Plan.To),
                RingStopReason.NoPair => SmithSpec.RingQuick.OutOfPairs,
                RingStopReason.Refused => SmithSpec.RingQuick.Refused,
                _ => SmithSpec.RingQuick.Stopped,
            };
            _result = head + " " + Tally(b);
            _resultBad = b.Reason == RingStopReason.Stopped || b.Reason == RingStopReason.Refused;
            Sync();
        }

        void OnQuote(SmithQuote q)
        {
            // Báo giá tỉ lệ 0 (lời từ chối, hay báo giá cũ của lần lấy nhẫn khỏi ô trước khi mở) không phải trả lời của lần
            // hỏi này: vẫn chờ báo giá có tỉ lệ.
            if (!_askingRate || q.Job != SmithJob.RingMerge || q.Rate <= 0) return;
            _askingRate = false;
            _rateKnown = true;
            _rate = Math.Min(100, (int)q.Rate);
            Sync();
        }

        void OnResult(SmithResult r)
        {
            if (_batch == null || _batch.Pending == null) return;
            _batch.Finished(r.Success);
            Hud.Refresh();
            _batch.BagCaughtUp(Hud.State.Items.Bag, Hud.State.Items.BagOpen, Def); // nguồn giả Offline sửa túi trước kết quả
            AfterProgress();
        }

        /// <summary>Gói túi của server vừa tới: đếm lại nhẫn, bắt đầu đếm thời gian chờ của lần sau.</summary>
        public void ServerUpdated()
        {
            if (_dialog == null) return;
            _batch?.BagCaughtUp(Hud.State.Items.Bag, Hud.State.Items.BagOpen, Def);
            if (!_rateKnown && !Running) AskRate(); // lúc mở chưa có cặp nào, hay lần hỏi trước bị từ chối
            AfterProgress();
        }

        void AfterProgress()
        {
            if (_batch != null)
            {
                if (_batch.Stopped && _batch.Idle)
                {
                    End();
                    return;
                }
                _result = SmithSpec.RingQuick.Running(_batch.Steps + 1) + " " + Tally(_batch);
            }
            Sync();
        }

        void OnRefused(string text)
        {
            if (_askingRate) _askingRate = false;
            if (_batch == null) return;
            _batch.Abort();
            if (_service?.RefusalShown != true) HudToast(text);
            End();
        }

        /// <summary>Mỗi khung: đếm thời gian chờ giữa hai lần, tới lúc thì gửi lần sau.</summary>
        internal void Advance(float dt)
        {
            if (_batch == null) return;
            _batch.Advance(dt);
            if (_batch.TimedOut)
            {
                // Rớt mạng (RemoteSmith.Reset bỏ yêu cầu đang chờ, không báo) hay server không trả lời: dừng đợt, tóm tắt tới lần cuối
                // đã có kết quả. Kết quả tới muộn của lần đó là của đợt này, cửa sổ Pháp sư bỏ qua như sau khi bấm Đóng.
                _orphanUntil = _batch.Pending != null ? GameClock.UnscaledTime + OrphanSeconds : -1;
                _batch.Abort();
                HudToast(RemoteWorldSource.Lost);
                End();
                return;
            }
            if (!_batch.Due) return;
            SendNext();
            Sync();
        }

        /// <summary>Nút Đóng / nút đóng góc: thôi gửi (lần đang chờ vẫn được server làm), bỏ cửa sổ, cửa sổ Pháp sư bên dưới vẽ lại.</summary>
        void CloseQuick()
        {
            _orphanUntil = _batch?.Pending != null ? GameClock.UnscaledTime + OrphanSeconds : -1;
            _batch?.Abort(RingStopReason.Stopped);
            _batch = null;
            Detach();
            if (_dialog != null) UnityEngine.Object.Destroy(_dialog);
            _dialog = null;
            Host.RefreshSmith();
        }

        /// <summary>
        /// Kết quả hay lời từ chối vừa tới là của lần Ghép nhanh còn chờ lúc bấm Đóng (một lần, trong <see cref="OrphanSeconds"/>):
        /// cửa sổ Pháp sư bỏ qua, không đưa nhẫn mới vào ô Ghép Nhẫn như người chơi tự ghép.
        /// </summary>
        internal bool TakeOrphan()
        {
            if (_orphanUntil < 0) return false;
            bool fresh = GameClock.UnscaledTime <= _orphanUntil;
            _orphanUntil = -1;
            return fresh;
        }

        /// <summary>Cửa sổ Pháp sư đóng hay mất kết nối: kết quả còn chờ không còn ai nhận nhầm, bỏ cờ.</summary>
        internal void ForgetOrphan() => _orphanUntil = -1;

        /// <summary>Gỡ nghe dịch vụ (đóng, hay gốc cửa sổ Pháp sư bị huỷ cùng cửa sổ này).</summary>
        internal void Detach()
        {
            if (_service != null)
            {
                _service.Quoted -= OnQuote;
                _service.Finished -= OnResult;
                _service.Refused -= OnRefused;
            }
            _service = null;
            _askingRate = false;
        }

        /// <summary>Gốc cửa sổ bị huỷ không qua <see cref="CloseQuick"/> (mở cửa sổ khác, đóng Pháp sư, HUD huỷ).</summary>
        internal void Destroyed(GameObject root)
        {
            if (root != _dialog) return;
            _batch = null;
            _orphanUntil = -1; // cửa sổ Pháp sư cũng đóng: không còn ai nhận nhầm kết quả
            Detach();
            _dialog = null;
        }
    }

    /// <summary>Mỗi khung gọi <see cref="RingQuickWindow.Advance"/>; bị huỷ cùng gốc thì gỡ nghe dịch vụ.</summary>
    sealed class RingQuickLife : MonoBehaviour
    {
        public RingQuickWindow Window;

        void Update() => Window?.Advance(Time.unscaledDeltaTime);

        void OnDestroy() => Window?.Destroyed(gameObject);
    }
}
