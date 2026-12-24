using System.Collections.Generic;
using System.Linq;
using Games.Core.Donate;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudDonateSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ Nạp Kim (docs/app/hud-windows.md#nút-nạp-kim) [project đặt]: chọn số tiền (mỗi mức ghi số Kim nhận được kèm icon Kim, có thưởng
    /// thì nhãn "+N%"; tự nhập thì số Kim hiện dưới ô nhập), mã VietQR dựng
    /// ngay trên máy, số tài khoản và nội dung kèm nút Chép. Mở là hỏi server (<see cref="WorldHud.DonateAsk"/>) nên luôn là cấu hình mới
    /// nhất; quản trị đổi cấu hình khi đang mở thì hỏi lại, giữ số tiền đang chọn. Số Kim theo tỉ lệ server gửi (<see cref="DonateInfo.Kim"/>);
    /// server cũ không gửi tỉ lệ thì không ghi Kim.
    /// </summary>
    sealed class DonateWindow : HudWindowBase
    {
        const string Name = "Donate";

        Texture2D _qr;
        /// <summary>Mã đang hiện (null khi số tiền chưa hợp lệ) và nút Lưu ảnh QR của nó.</summary>
        QrCode _code;
        Button _save;
        bool _saving;
        /// <summary>Số tiền đang chọn (−1: ô nhập chưa phải số) và chữ đang gõ ở ô nhập ("" khi chọn mức có sẵn).</summary>
        long _amount;
        string _typed;

        public DonateWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            _amount = 0;
            _typed = "";
            _saving = false;
            if (Hud.DonateAsk != null)
            {
                Hud.State.Donate = null;
                if (!Hud.DonateAsk())
                {
                    HudToast(Offline);
                    return;
                }
            }
            Draw();
        }

        /// <summary>Quản trị vừa lưu cấu hình Donate: hỏi lại, hay đóng khi nút không còn hiện cho máy này.</summary>
        public void ConfigChanged()
        {
            if (Current != Name) return;
            if (Hud.State.DonateButton) Hud.DonateAsk?.Invoke();
            else Close();
        }

        /// <summary>Server vừa trả thông tin chuyển khoản vào <see cref="HudState.Donate"/>; null là donate đang đóng.</summary>
        public void Arrived()
        {
            if (Current != Name) return;
            if (Hud.State.Donate != null)
            {
                Draw();
                return;
            }
            Close();
            HudToast(L.T("donate.closed"));
        }

        protected internal override void OnHide()
        {
            if (_qr != null) Discard(_qr);
            _qr = null;
        }

        void Draw()
        {
            DonateInfo info = Hud.State.Donate;
            int presets = info?.Presets.Length ?? 0;
            bool portrait = StageMode.Portrait;
            float w = portrait ? Spec.Portrait.W : Spec.Landscape.W;
            float noteRoom = (w - 2 * HudPortraitDialogSpec.PadX - 2 * Spec.RowPadX) * Spec.NoteFill;
            string noteText = info != null ? Note(info, noteRoom) : "";
            int noteLines = noteText.Split('\n').Sum(l => Mathf.Max(1, Mathf.CeilToInt(NoteWidth(l) / noteRoom)));
            float h = Spec.BoxH(presets, portrait, noteLines);
            (int sw, int sh) = StageSize.Current();
            // Ngang: cửa sổ cao quá sân khấu (nhiều mức gợi ý, lời dài) thì thu lại cho cả bảng tên và nút đóng nằm trong màn.
            float scale = portrait ? HudPortraitDialogSpec.Scale(w, sw) : Spec.Landscape.FitScale(h);
            Rect box = portrait ? FromStage(HudPortraitDialogSpec.Box(w, h, sw, sh))
                : new Rect((HudStageSpec.Width - w * scale) / 2, (HudStageSpec.Height - h * scale) / 2, w, h);
            string title = L.T("donate.title");
            RectTransform f = Win(Name, title, box, scale);
            if (info == null)
            {
                UiKit.Txt(f, "Loading", L.T("donate.loading"), TextStyle.Body(Spec.TextSize, Muted, TextAnchor.MiddleCenter), 0, 0, w, h);
                return;
            }
            // Mở lần đầu, hay quản trị vừa bỏ mức đang chọn.
            if (_typed.Length == 0 && System.Array.IndexOf(info.Presets, _amount) < 0) _amount = info.First;

            const float x = HudPortraitDialogSpec.PadX;
            float noteW = w - 2 * x, noteH = Spec.NoteH(noteLines), top = HudPortraitDialogSpec.PadTop + noteH + Spec.NoteGap;
            Image note = UiKit.Image("Note", f, Spec.NoteBack, UiKit.Rounded);
            UiKit.Put(note.rectTransform, x, HudPortraitDialogSpec.PadTop, noteW, noteH);
            UiKit.Txt(note.transform, "Text", noteText, TextStyle.Heading(Spec.TextSize, Ink, TextAnchor.MiddleCenter).Wrapped(),
                Spec.RowPadX, 0, noteW - 2 * Spec.RowPadX, noteH);
            float pickW = portrait ? Spec.Portrait.ContentW : Spec.Landscape.LeftW, pickH = Spec.PickH(presets);
            RectTransform pick = UiKit.Node(f, "Pick", x, top, pickW, pickH);
            float qrX = portrait ? (w - Spec.QrCard) / 2 : Spec.Landscape.RightX + (Spec.Landscape.RightW - Spec.QrCard) / 2;
            float qrY = portrait ? top + pickH : top;
            float amountX = portrait ? x : Spec.Landscape.RightX, amountW = portrait ? pickW : Spec.Landscape.RightW;
            Image card = Panel(f, "QrCard", qrX, qrY, Spec.QrCard, Spec.QrCard);
            RawImage code = UiKit.Node("Code", card.transform).gameObject.AddComponent<RawImage>();
            code.raycastTarget = false;
            UiKit.Put(code.rectTransform, Spec.QrPad, Spec.QrPad, Spec.QrCard - 2 * Spec.QrPad, Spec.QrCard - 2 * Spec.QrPad);
            Text noCode = UiKit.Txt(card.transform, "NoCode", L.T("donate.no_code"), TextStyle.Body(Spec.TextSize, Muted, TextAnchor.MiddleCenter).Wrapped(),
                Spec.RowPadX, 0, Spec.QrCard - 2 * Spec.RowPadX, Spec.QrCard);
            Text amount = UiKit.Txt(f, "Amount", "", TextStyle.Heading(Spec.AmountSize, GdxRed, TextAnchor.MiddleCenter), amountX, qrY + Spec.QrCard, amountW, Spec.AmountH);
            var kim = new KimLine(f, "Kim", new Rect(amountX, qrY + Spec.QrCard + Spec.AmountH, amountW, Spec.KimH), TextStyle.Heading(Spec.KimSize, GroupInk), false);

            float saveY = qrY + Spec.QrCard + Spec.AmountH + Spec.KimH + Spec.SaveGap;
            _save = Btn(f, L.T("donate.save"), true, amountX + (amountW - Spec.SaveW) / 2, saveY, Spec.SaveW, Spec.SaveH, Save);

            float rowsY = portrait ? saveY + Spec.SaveH + Spec.Portrait.Gap : top + pickH;
            Rows(f, info, new Rect(x, rowsY, pickW, portrait ? Spec.RowsH : h - HudPortraitDialogSpec.PadBottom - rowsY));
            float hintY = portrait ? rowsY + Spec.RowsH + Spec.Portrait.Gap : saveY + Spec.SaveH + Spec.HintGap;
            UiKit.Txt(f, "Hint", L.T("donate.hint"), TextStyle.Body(Spec.HintSize, SlateInk, TextAnchor.UpperLeft).Wrapped(), amountX, hintY, amountW,
                h - HudPortraitDialogSpec.PadBottom - hintY);

            Pick(pick, info, pickW, () => Show(info, code, noCode, amount, kim));
            Show(info, code, noCode, amount, kim);
        }

        /// <summary>Các mức gợi ý, ô nhập số khác và dòng mức tối thiểu.</summary>
        void Pick(RectTransform pick, DonateInfo info, float width, System.Action changed)
        {
            UiKit.Txt(pick, "Title", L.T("donate.pick"), TextStyle.Heading(Spec.TitleSize, Ink), 0, 0, width, Spec.TitleH);
            var chips = new Image[info.Presets.Length];
            float below = Spec.ChipsTop + Spec.ChipRows(chips.Length) * Spec.ChipStep;
            InputField field = Field(pick, "Custom", L.T("donate.custom"), Spec.FieldMax, 0, below + Spec.FieldTop, width, Spec.FieldH);
            field.contentType = InputField.ContentType.IntegerNumber;
            field.SetTextWithoutNotify(_typed);
            string rule = info.Step > 1 ? L.F("donate.rule_step", ("min", Dots(info.Min)), ("step", Dots(info.Step))) : L.F("donate.rule", ("min", Dots(info.Min)));
            Text line = UiKit.Txt(pick, "Rule", rule, TextStyle.Body(Spec.HintSize, Muted), 0, below + Spec.RuleTop, width, Spec.LineH);
            // Tự nhập số hợp lệ: chỗ dòng mức tối thiểu ghi số Kim sẽ nhận; số sai thì dòng mức tối thiểu đỏ lên.
            var typedKim = new KimLine(pick, "Typed", new Rect(0, below + Spec.RuleTop, width, Spec.LineH), TextStyle.Heading(Spec.HintSize, GroupInk), true);

            void Mark()
            {
                for (int i = 0; i < chips.Length; i++)
                    chips[i].sprite = UiKit.Sliced(_typed.Length == 0 && info.Presets[i] == _amount ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Blue,
                        HudFrameSpec.Button.Slice);
                bool typedOk = _typed.Length > 0 && info.Accepts(_amount), kimOn = typedOk && info.HasKim;
                line.color = _typed.Length > 0 && !typedOk ? GdxRed : Muted;
                line.gameObject.SetActive(!kimOn);
                (string lead, string tail) = kimOn ? Gain(info, _amount) : ("", "");
                typedKim.Set(lead, tail);
            }

            for (int i = 0; i < chips.Length; i++)
            {
                long v = info.Presets[i];
                // Như thẻ của các cửa sổ khác: đang chọn màu vàng, còn lại xanh.
                Rect chip = Spec.Chip(i, width);
                chips[i] = UiKit.Nine(pick, "Preset " + i, HudFrameSpec.Button.Blue, HudFrameSpec.Button.Slice, chip);
                float moneyH = info.HasKim ? chip.height * 0.56f : chip.height;
                UiKit.Txt(chips[i].transform, "Label", Money(v), TextStyle.Heading(Spec.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                    0, info.HasKim ? 2 : 0, chip.width, moneyH);
                if (info.HasKim)
                {
                    new KimLine(chips[i].transform, "Kim", new Rect(0, moneyH - 2, chip.width, chip.height - moneyH),
                        TextStyle.Heading(Spec.ChipKimSize, Color.white).Outlined(HudFontSpec.Outline), false).Set(Dots(info.Kim(v)), "");
                    int bonus = info.BonusPercent(v);
                    if (bonus > 0) Tag(chips[i].transform, chip.width, bonus);
                }
                UiKit.Click(chips[i], () =>
                {
                    _amount = v;
                    _typed = "";
                    field.SetTextWithoutNotify("");
                    Mark();
                    changed();
                }).transition = Selectable.Transition.None;
            }
            field.onValueChanged.AddListener(text =>
            {
                _typed = text;
                _amount = text.Length == 0 ? info.First : DonateInfo.Parse(text);
                Mark();
                changed();
            });
            Mark();
        }

        void Show(DonateInfo info, RawImage code, Text noCode, Text amount, KimLine kim)
        {
            OnHide();
            bool valid = _typed.Length == 0 || info.Accepts(_amount);
            QrCode qr = valid && VietQr.Payload(info.Bin, info.AccountNumber, _amount, info.Memo) is string payload ? QrCode.Make(payload) : null;
            if (qr != null) _qr = Texture(qr, 1);
            _code = qr;
            _save.gameObject.SetActive(qr != null);
            code.texture = _qr;
            code.gameObject.SetActive(qr != null);
            noCode.gameObject.SetActive(qr == null);
            amount.text = valid ? Money(_amount) : "";
            (string lead, string tail) = valid && info.HasKim ? Gain(info, _amount) : ("", "");
            kim.Set(lead, tail);
        }

        /// <summary>"Nhận N" (icon Kim đứng sau), có % thêm (bậc thưởng hay đợt khuyến mại) thì "(tặng X%)" sau icon.</summary>
        static (string lead, string tail) Gain(DonateInfo info, long amount)
        {
            int bonus = info.BonusPercent(amount);
            return (L.F("donate.get", ("kim", Dots(info.Kim(amount)))), bonus > 0 ? L.F("donate.bonus", ("percent", bonus.ToString())) : "");
        }

        /// <summary>Nhãn đỏ "+N%" nhô lên ở góc trên phải thẻ mức tiền.</summary>
        static void Tag(Transform chip, float chipW, int percent)
        {
            Image tag = UiKit.Image("Bonus", chip, GdxRed, UiKit.Rounded);
            tag.raycastTarget = false;
            Text t = UiKit.Txt(tag.transform, "Text", L.F("donate.tag", ("percent", percent.ToString())), TextStyle.Heading(Spec.TagSize, Color.white, TextAnchor.MiddleCenter),
                0, 0, chipW, Spec.TagH);
            float w = UiKit.TextWidth(t) + 2 * Spec.TagPadX;
            UiKit.Put(tag.rectTransform, chipW - w - Spec.TagInset, -Spec.TagRise, w, Spec.TagH);
            UiKit.Put(t.rectTransform, 0, 0, w, Spec.TagH);
        }

        /// <summary>Chữ, icon Kim (<see cref="HudCommonSpec.Gold"/>), chữ xếp liền một hàng trong ô, giữa hay sát trái; chữ đầu trống thì không vẽ gì.</summary>
        sealed class KimLine
        {
            readonly Text _lead, _tail;
            readonly Image _icon;
            readonly float _width, _height, _iconSize, _gap;
            readonly bool _left;

            public KimLine(Transform parent, string name, Rect r, TextStyle style, bool left)
            {
                RectTransform root = UiKit.Node(parent, name, r);
                _width = r.width;
                _height = r.height;
                _left = left;
                _iconSize = style.Size * Spec.KimIcon;
                _gap = style.Size * Spec.KimIconGap;
                TextStyle s = style.WithAlign(TextAnchor.MiddleLeft).Wrapped(false);
                _lead = UiKit.Txt(root, "Lead", "", s, 0, 0, r.width, r.height);
                _icon = UiKit.Img(root, "Icon", HudCommonSpec.Gold, 0, 0, _iconSize, _iconSize);
                _tail = UiKit.Txt(root, "Tail", "", s, 0, 0, r.width, r.height);
                Set("", "");
            }

            public void Set(string lead, string tail)
            {
                _lead.text = lead;
                _tail.text = tail;
                bool on = lead.Length > 0;
                _icon.gameObject.SetActive(on);
                _tail.gameObject.SetActive(on && tail.Length > 0);
                if (!on) return;
                float a = UiKit.TextWidth(_lead), b = tail.Length > 0 ? UiKit.TextWidth(_tail) : 0;
                float total = a + _gap + _iconSize + (b > 0 ? _gap + b : 0), x = _left ? 0 : (_width - total) / 2;
                UiKit.Put(_lead.rectTransform, x, 0, a + 1, _height);
                UiKit.Put(_icon.rectTransform, x + a + _gap, (_height - _iconSize) / 2, _iconSize, _iconSize);
                if (b > 0) UiKit.Put(_tail.rectTransform, x + a + 2 * _gap + _iconSize, 0, b + 1, _height);
            }
        }

        /// <summary>Lưu mã đang hiện vào thư viện ảnh (máy tính: thư mục Pictures) để mở bằng app ngân hàng.</summary>
        void Save()
        {
            if (_code == null || _saving) return;
            _saving = true;
            Texture2D t = Texture(_code, Spec.SavePixels);
            byte[] png = t.EncodeToPNG();
            Discard(t);
            Hud.SaveImage(png, $"nap-kim-thap-nhi-su-quan-{_amount}.png", ok =>
            {
                _saving = false;
                HudToast(L.T(!ok ? "donate.save_failed" : Application.isMobilePlatform ? "donate.saved_gallery" : "donate.saved_folder"));
            });
        }

        /// <summary>Ảnh mã, mỗi ô <paramref name="scale"/> điểm, viền trắng của chuẩn; lọc Point để ô vuông sắc cạnh khi phóng.</summary>
        static Texture2D Texture(QrCode qr, int scale)
        {
            int n = (qr.Size + 2 * Spec.QrQuiet) * scale;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int cx = x / scale - Spec.QrQuiet, cy = y / scale - Spec.QrQuiet;
                    bool dark = cx >= 0 && cy >= 0 && cx < qr.Size && cy < qr.Size && qr[cx, cy];
                    pixels[(n - 1 - y) * n + x] = dark ? new Color32(0, 0, 0, 255) : new Color32(255, 255, 255, 255);
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "DonateQr", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(pixels);
            t.Apply(false);
            return t;
        }

        static void Discard(Texture2D t)
        {
            if (Application.isPlaying) Object.Destroy(t);
            else Object.DestroyImmediate(t);
        }

        void Rows(RectTransform f, DonateInfo info, Rect r)
        {
            Image card = Panel(f, "Account", r.x, r.y, r.width, r.height);
            (string label, string value, string copied)[] rows =
            {
                (L.T("donate.bank"), info.Bank, null),
                (L.T("donate.number"), info.AccountNumber, L.T("donate.number_copied")),
                (L.T("donate.holder"), info.AccountName, null),
                (L.T("donate.memo"), info.Memo, L.T("donate.memo_copied")),
            };
            float rowH = (r.height - 2 * Spec.RowsPad) / rows.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                (string label, string value, string copied) = rows[i];
                RectTransform row = UiKit.Node(card.transform, "Row " + i, 0, Spec.RowsPad + i * rowH, r.width, rowH);
                UiKit.Txt(row, "Label", label, TextStyle.Body(Spec.TextSize, Muted), Spec.RowPadX, 0, Spec.LabelW, rowH);
                float valueX = Spec.RowPadX + Spec.LabelW, valueW = r.width - valueX - Spec.RowPadX - (copied != null ? Spec.CopyW + Spec.RowPadX : 0);
                Text text = UiKit.Txt(row, "Value", "", TextStyle.Heading(Spec.TextSize, Ink), valueX, 0, valueW, rowH);
                text.text = HudLogic.Ellipsize(value, s => UiKit.TextWidth(text, s), valueW, "...");
                if (copied == null) continue;
                Btn(row, L.T("donate.copy"), true, r.width - Spec.RowPadX - Spec.CopyW, (rowH - Spec.CopyH) / 2, Spec.CopyW, Spec.CopyH, () =>
                {
                    GUIUtility.systemCopyBuffer = value;
                    HudToast(copied);
                });
            }
        }

        /// <summary>
        /// Cách nạp, rồi đợt khuyến mại đang được (có thì ưu tiên) hay tỉ lệ Kim, rồi các bậc thưởng của quản trị còn lợi hơn đợt khuyến mại
        /// (xếp nối nhau, hết bề ngang <paramref name="room"/> thì sang dòng mới); server cũ không gửi tỉ lệ thì chỉ dòng đầu.
        /// </summary>
        static string Note(DonateInfo info, float room)
        {
            string how = L.T("donate.note");
            if (!info.HasKim) return how;
            string more = info.PromoPercent > 0
                ? L.F("donate.promo", ("name", info.PromoName), ("percent", info.PromoPercent.ToString()))
                : L.F("donate.rate", ("kim", Dots(info.KimPerThousand)));
            var lines = new List<string> { how, more };
            var tiers = info.Bonus.Where(b => b.Percent > info.PromoPercent).OrderBy(b => b.Min).ToList();
            string row = "";
            for (int i = 0; i < tiers.Count; i++)
            {
                string part = L.F(i == 0 ? "donate.tier_first" : "donate.tier_next", ("amount", Dots(tiers[i].Min)), ("percent", tiers[i].Percent.ToString()));
                string joined = row.Length == 0 ? part : row + ", " + part;
                if (row.Length > 0 && NoteWidth(joined) > room)
                {
                    lines.Add(row);
                    row = part;
                }
                else row = joined;
            }
            if (row.Length > 0) lines.Add(row);
            return string.Join("\n", lines);
        }

        /// <summary>Bề ngang một dòng của lời (phông in đậm, cỡ <see cref="HudDonateSpec.TextSize"/>), đơn vị sân khấu.</summary>
        static float NoteWidth(string s) => TextMeasure.Width(s, UiArt.Heading ?? UiKit.Font, Spec.TextSize);

        static string Money(long v) => L.F("donate.money", ("amount", Dots(v)));
    }
}
