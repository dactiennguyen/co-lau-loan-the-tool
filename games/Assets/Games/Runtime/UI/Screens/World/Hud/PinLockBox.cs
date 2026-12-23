using System;
using Games.Core.PinLock;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudPinLockSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hộp Khoá đồ (docs/app/hud-windows.md#khoá-đồ; luật: game-server/docs/rules/pin-lock.md): nhập mã 4 số để mở, đặt mã,
    /// đổi, bỏ, quên mã, chọn giờ tự khoá. Gõ bằng bàn phím số của hộp hay bàn phím máy tính, đủ số thì tự đi tiếp. Server kiểm mọi thứ.
    /// </summary>
    [ExecuteAlways]
    sealed class PinLockBox : MonoBehaviour
    {
        internal enum Step
        {
            /// <summary>Đồ đang mở khoá: Khoá ngay, Tự động khoá, Đổi mã, Bỏ mã.</summary>
            Choose,
            /// <summary>Chọn giờ tự khoá, rồi nhập mã đang dùng.</summary>
            Auto,
            /// <summary>Nhập mã đang dùng.</summary>
            Current,
            /// <summary>Nhập mã mới, rồi nhập lại.</summary>
            New,
            Again,
            /// <summary>Nhập mã 6 số gửi tới Gmail.</summary>
            Mail,
        }

        Func<PinLockState> _state;
        Func<PinLockOp, string[], string> _send;
        PinLockOp _job;
        /// <summary>Lệnh mà việc đang làm chờ trả lời; None: chưa gửi.</summary>
        PinLockOp _sent;
        Step _step;
        string _old = "", _new = "";
        int _minutes;
        bool _busy;

        RectTransform _typing, _choices, _autos;
        Text _prompt, _message, _bottomLabel, _left, _autoNow;
        Image _icon;
        Button _bottom, _back;
        readonly Image[] _cells = new Image[PinRules.CodeDigits];
        readonly Text[] _digits = new Text[PinRules.CodeDigits];
        string _shown = "";
        float _typedAt = float.NegativeInfinity;
        /// <summary>Câu của lần trả lời gần nhất; trống thì hiện số lần thử hay giờ còn bị chặn.</summary>
        string _said = "";
        bool _saidOk;

        internal Step Now => _step;

        /// <summary>Đang đặt mã lần đầu.</summary>
        internal bool Setting => _job == PinLockOp.Set;

        /// <summary>Dựng hộp phủ cả canvas của <paramref name="root"/>: theo trạng thái khoá mà hỏi mã, đặt mã hay hiện các nút.</summary>
        /// <param name="send">gửi lệnh; trả câu lỗi khi chưa gửi được.</param>
        public static PinLockBox Open(Transform root, Func<PinLockState> state, Func<PinLockOp, string[], string> send)
        {
            Image block = UiKit.Image("PinLock", UiKit.Overlay(root), Spec.Dim);
            UiKit.Stretch(block.rectTransform);
            block.raycastTarget = true;
            block.gameObject.AddComponent<UiModal>();
            var box = block.gameObject.AddComponent<PinLockBox>();
            (box._state, box._send) = (state, send);
            box.Build(block.transform);
            box.First();
            return box;
        }

        /// <summary>Bước đầu theo trạng thái khoá; nút Quay lại cũng về đây.</summary>
        void First()
        {
            switch (_state().At(GameClock.UtcNowMs))
            {
                case PinLockKind.Unset: Begin(PinLockOp.Set, Step.New); break;
                case PinLockKind.Open: Begin(PinLockOp.Close, Step.Choose); break;
                default: Begin(PinLockOp.Unlock, Step.Current); break;
            }
        }

        public void Close()
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject); // test EditMode, UiMock
        }

        void Build(Transform root)
        {
            RectTransform f = DialogFrame(root, new Rect(0, 0, Spec.W, Spec.H), L.T("pinlock.title"), Close).Frame.rectTransform;
            UiKit.Put(f, Edge.C, (HudStageSpec.Width - Spec.W) / 2, (HudStageSpec.Height - Spec.H) / 2, Spec.W, Spec.H);
            RectTransform c = UiKit.Node(f, "Content", HudPortraitDialogSpec.PadX, HudPortraitDialogSpec.PadTop, Spec.ContentW, Spec.ContentH);
            BuildTyping(_typing = UiKit.Node(c, "Typing", 0, 0, Spec.ContentW, Spec.ContentH));
            BuildChoices(_choices = UiKit.Node(c, "Choices", 0, 0, Spec.ContentW, Spec.ContentH));
            _autos = Panel(c, "AutoChoices", Spec.Auto.Panel).rectTransform;
            _prompt = UiKit.Txt(c, "Prompt", "", TextStyle.Heading(Spec.PromptSize, Ink, TextAnchor.MiddleCenter).Wrapped(), Spec.Prompt);
            _back = UiKit.Click(UiKit.Img(c, "Back", Spec.BackArt, Spec.Back), () =>
            {
                if (!_busy) First();
            });
        }

        void BuildTyping(RectTransform c)
        {
            _icon = UiKit.Img(c, "Icon", Spec.LockArt, Spec.MailIcon);
            _message = UiKit.Txt(c, "Message", "", TextStyle.Heading(Spec.MessageSize, SlateInk, TextAnchor.MiddleCenter).Wrapped(), Spec.Message);
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = UiKit.Nine(c, "Cell " + i, CommonSpec.Field.Background, Vector4.one * CommonSpec.Field.Slice, Spec.Cell(i, _cells.Length));
                _cells[i].raycastTarget = false;
                _digits[i] = UiKit.Txt(_cells[i].transform, "Digit", "", TextStyle.Heading(Spec.DigitSize, Ink, TextAnchor.MiddleCenter), 0, 0, 0, 0);
                UiKit.Stretch(_digits[i].rectTransform);
            }
            _bottom = SkinBtn(c, "PinLockBottom", HudFrameSpec.Button.Blue, Spec.Bottom.x, Spec.Bottom.y, Spec.Bottom.width, Spec.Bottom.height, Bottom, Spec.ButtonSize);
            _bottomLabel = _bottom.GetComponentInChildren<Text>();

            RectTransform pad = Panel(c, "Pad", Spec.Pad.Panel).rectTransform;
            for (int n = 1; n <= 9; n++) DigitKey(pad, n, n - 1);
            DigitKey(pad, 0, Spec.Pad.ZeroCell);
            Key(pad, "Erase", L.T("pinlock.button.erase"), Spec.Pad.EraseSize, Spec.Pad.Key(Spec.Pad.EraseCell), Erase);
        }

        void DigitKey(RectTransform pad, int n, int cell) =>
            Key(pad, "Key " + n, n.ToString(), Spec.Pad.DigitSize, Spec.Pad.Key(cell), () => Typed(_shown + n));

        /// <summary>Phím nền nhạt, chữ xanh đậm: nhiều nút cạnh nhau mà không nặng như nút chính.</summary>
        static void Key(RectTransform parent, string name, string label, float size, Rect r, Action click)
        {
            Image bg = UiKit.Nine(parent, name, CommonSpec.RowCard, HudFrameSpec.Panel.Slice, r);
            UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(size, Ink, TextAnchor.MiddleCenter), 0, 0, r.width, r.height);
            UiKit.Click(bg, click);
        }

        void BuildChoices(RectTransform c)
        {
            RectTransform card = UiKit.Nine(c, "Status", CommonSpec.RowCardSelected, HudFrameSpec.Panel.Slice, Spec.Manage.Status).rectTransform;
            UiKit.Img(card, "Icon", Spec.OpenArt, Spec.Padlock(true, Spec.Manage.IconX, Spec.Manage.IconBottom, Spec.Manage.IconW));
            UiKit.Txt(card, "StatusTitle", L.T("pinlock.status.title"), TextStyle.Heading(Spec.Manage.TitleSize, Ink, TextAnchor.MiddleLeft), Spec.Manage.Title);
            _left = UiKit.Txt(card, "StatusLeft", "", TextStyle.Heading(Spec.Manage.LeftSize, SlateInk, TextAnchor.MiddleLeft), Spec.Manage.Left);
            Rect now = Spec.Manage.LockNow;
            SkinBtn(card, L.T("pinlock.button.close"), HudFrameSpec.Button.Yellow, now.x, now.y, now.width, now.height, () => Send(PinLockOp.Close), HudFrameSpec.Button.FontSize);
            _autoNow = Choice(0, "pinlock.button.auto", ChooseAuto);
            Choice(1, "pinlock.button.change", () => Begin(PinLockOp.Change, Step.Current));
            Choice(2, "pinlock.button.remove", () => Begin(PinLockOp.Remove, Step.Current));
        }

        /// <returns>chữ bên phải của dòng.</returns>
        Text Choice(int i, string key, Action click)
        {
            Image row = Panel(_choices, L.T(key), Spec.Manage.Row(i));
            UiKit.Txt(row.transform, "Label", L.T(key), TextStyle.Heading(Spec.Manage.LabelSize, Ink, TextAnchor.MiddleLeft), Spec.Manage.Label);
            UiKit.Img(row.transform, "Next", Spec.NextArt, Spec.Manage.Next).raycastTarget = false;
            UiKit.Click(row, click);
            return UiKit.Txt(row.transform, "Value", "", TextStyle.Heading(Spec.Manage.ValueSize, GroupInk, TextAnchor.MiddleRight), Spec.Manage.Value);
        }

        /// <summary>Các mức giờ tự khoá, mức đang dùng màu vàng; chọn xong thì hỏi mã.</summary>
        void ChooseAuto()
        {
            int now = _state().AutoMinutes;
            for (int i = _autos.childCount - 1; i >= 0; i--) DestroyImmediate(_autos.GetChild(i).gameObject);
            for (int i = 0; i < PinRules.AutoChoices.Length; i++)
            {
                int minutes = PinRules.AutoChoices[i];
                Rect r = Spec.Auto.Choice(i);
                string label = AutoText(minutes);
                void Pick()
                {
                    _minutes = minutes;
                    Begin(PinLockOp.Auto, Step.Current);
                }
                if (minutes == now) SkinBtn(_autos, label, HudFrameSpec.Button.Yellow, r.x, r.y, r.width, r.height, Pick, Spec.Auto.Size);
                else Key(_autos, label, label, Spec.Auto.Size, r, Pick);
            }
            Go(Step.Auto);
        }

        internal static string AutoText(int minutes) => minutes == 0 ? L.T("pinlock.auto.off") : HudLogic.EffectLeft(minutes * 60_000L);

        void Begin(PinLockOp job, Step step)
        {
            _job = job;
            _sent = PinLockOp.None;
            Go(step);
        }

        void Go(Step step, string say = "", bool ok = false)
        {
            _step = step;
            (_said, _saidOk) = (say, ok);
            bool typing = Typing;
            int digits = Digits;
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i].gameObject.SetActive(i < digits);
                if (i < digits) UiKit.Put(_cells[i].rectTransform, Spec.Cell(i, digits));
            }
            bool mail = step == Step.Mail, open = _state().At(GameClock.UtcNowMs) == PinLockKind.Open;
            UiKit.SetSprite(_icon, mail ? Spec.MailArt : open ? Spec.OpenArt : Spec.LockArt);
            UiKit.Put(_icon.rectTransform, mail ? Spec.MailIcon : Spec.Padlock(open, Spec.IconX, Spec.IconBottom, Spec.IconW));
            UiKit.Put(_prompt.rectTransform, step == Step.Auto ? Spec.Auto.Prompt : Spec.Prompt);
            _typing.gameObject.SetActive(typing);
            _choices.gameObject.SetActive(step == Step.Choose);
            _autos.gameObject.SetActive(step == Step.Auto);
            _prompt.gameObject.SetActive(step != Step.Choose);
            _bottom.gameObject.SetActive(step == Step.Current || mail);
            _back.gameObject.SetActive(step == Step.Auto || _job != PinLockOp.Unlock && _job != PinLockOp.Set && step != Step.Choose);
            _shown = "";
            Refresh();
        }

        bool Typing => _step != Step.Choose && _step != Step.Auto;

        int Digits => _step == Step.Mail ? PinRules.CodeDigits : PinRules.Digits;

        long BlockedMs => _step == Step.Current ? _state().BlockedUntil - GameClock.UtcNowMs : 0;

        bool Blocked => BlockedMs > 0;

        /// <summary>Các số đã gõ thành <paramref name="text"/>; đủ số thì đi tiếp.</summary>
        internal void Typed(string text)
        {
            if (_busy || Blocked || !Typing || text.Length > Digits) return;
            if (text.Length > _shown.Length) _typedAt = GameClock.UnscaledTime;
            _shown = text;
            if (text.Length > 0) _said = "";
            if (text.Length == Digits) Filled(text);
            Refresh();
        }

        void Erase()
        {
            if (_shown.Length > 0) Typed(_shown.Substring(0, _shown.Length - 1));
        }

        /// <summary>Số đang hiện trong các ô.</summary>
        internal string Shown => _shown;

        void Filled(string text)
        {
            switch (_step)
            {
                case Step.Current when _job == PinLockOp.Change:
                    _old = text;
                    Go(Step.New);
                    break;
                case Step.Current when _job == PinLockOp.Auto:
                    Send(_job, text, _minutes.ToString());
                    break;
                case Step.Current:
                    Send(_job, text);
                    break;
                case Step.New when PinRules.Weak(text):
                    Go(Step.New, L.T("pinlock.weak"));
                    break;
                case Step.New:
                    _new = text;
                    Go(Step.Again);
                    break;
                case Step.Again when text != _new:
                    Go(Step.New, L.T("pinlock.mismatch"));
                    break;
                case Step.Again when _job == PinLockOp.Reset:
                    Go(Step.Mail);
                    break;
                case Step.Again when _job == PinLockOp.Change:
                    Send(_job, _old, _new);
                    break;
                case Step.Again:
                    Send(_job, _new);
                    break;
                case Step.Mail:
                    Send(_job, text, _new);
                    break;
            }
        }

        /// <summary>Nút dưới cùng: Quên mã ở bước nhập mã đang dùng, Gửi mã ở bước Gmail.</summary>
        void Bottom()
        {
            if (_step == Step.Mail) Send(PinLockOp.SendCode);
            else if (_state().Email.Length == 0) Send(PinLockOp.SendCode); // không có Gmail nhận mã: server nói lý do
            else Begin(PinLockOp.Reset, Step.New);
        }

        void Send(PinLockOp op, params string[] texts)
        {
            if (_busy) return;
            _busy = true;
            _sent = op;
            string error = _send(op, texts);
            if (string.IsNullOrEmpty(error)) return;
            Failed(error);
        }

        /// <summary>Chưa gửi được, hay quá lâu không có trả lời: giữ bước đang đứng, nhập lại.</summary>
        internal void Failed(string error)
        {
            _busy = false;
            Go(_step, error);
        }

        /// <summary>Server trả lời; xong việc thì hộp đóng, hộp nào còn lại thì tự hiện câu trả lời.</summary>
        /// <returns>true: đã đóng.</returns>
        internal bool Answered(PinLockOp op, bool ok, string text)
        {
            if (ok && op != PinLockOp.SendCode)
            {
                Close();
                return true;
            }
            // Trả lời muộn của lệnh đã bỏ (quá giờ chờ rồi đi bước khác): không đụng tới việc đang nhập.
            if (op != _sent) return false;
            _busy = false;
            Step back = op switch
            {
                PinLockOp.Set => Step.New,
                PinLockOp.Change => Step.Current, // mã cũ sai: hỏi lại từ đầu
                _ => _step,
            };
            Go(back, text, ok);
            return false;
        }

        internal void Update()
        {
            if (Application.isPlaying && Input.anyKeyDown && Typing && UiKit.TopModal(gameObject))
                foreach (char key in Input.inputString)
                    if (key >= '0' && key <= '9') Typed(_shown + key);
                    else if (key == '\b') Erase();
            // Hết giờ mở ngay trong lúc đang xem các nút: hỏi mã.
            if (!Typing && !_busy && _state().At(GameClock.UtcNowMs) != PinLockKind.Open) First();
            else Refresh();
        }

        internal void Refresh()
        {
            long now = GameClock.UtcNowMs, blocked = BlockedMs;
            PinLockState s = _state();
            _prompt.text = Prompt(s);
            _left.text = s.Kept ? L.T("pinlock.status.kept") : L.F("pinlock.status.open", ("left", HudLogic.EffectLeft(Math.Max(0, s.OpenUntil - now))));
            _autoNow.text = AutoText(s.AutoMinutes);
            for (int i = 0; i < Digits; i++)
            {
                bool typed = i < _shown.Length;
                bool plain = _step == Step.Mail || i == _shown.Length - 1 && GameClock.UnscaledTime - _typedAt < Spec.ShowSeconds;
                _digits[i].text = !typed ? "" : plain ? _shown[i].ToString() : "•";
                _cells[i].color = i == _shown.Length && blocked <= 0 && !_busy ? Spec.ActiveCell : Color.white;
            }
            if (blocked > 0) Say(L.F("pinlock.blocked", ("time", Countdown(blocked))), false);
            else if (_said.Length > 0) Say(_said, _saidOk);
            else
            {
                _message.text = _step == Step.Current ? L.F("pinlock.tries", ("left", s.Tries)) : _step == Step.New ? L.T("pinlock.avoid") : "";
                _message.color = SlateInk;
            }
            long wait = _step == Step.Mail ? s.ResendAt - now : 0;
            _bottom.interactable = !_busy && wait <= 0;
            _bottomLabel.text = _step != Step.Mail ? L.T("pinlock.button.forgot")
                : wait > 0 ? L.F("pinlock.button.wait", ("seconds", (wait + 999) / 1000)) : L.T("pinlock.button.send");
        }

        void Say(string text, bool ok)
        {
            _message.text = text;
            _message.color = ok ? OwnedInk : UiColor.Of(AuthArtSpec.ErrorRed);
        }

        string Prompt(PinLockState s) => _step switch
        {
            Step.Choose => "",
            Step.Auto => L.T("pinlock.prompt.auto"),
            Step.Current when _job == PinLockOp.Auto => _minutes == 0 ? L.T("pinlock.prompt.auto_off") : L.F("pinlock.prompt.auto_set", ("time", AutoText(_minutes))),
            Step.New => L.T("pinlock.prompt.new"),
            Step.Again => L.T("pinlock.prompt.again"),
            Step.Mail => L.F("pinlock.prompt.mail", ("email", s.Email)),
            _ => L.T(_job switch
            {
                PinLockOp.Change => "pinlock.prompt.change",
                PinLockOp.Remove => "pinlock.prompt.remove",
                _ => "pinlock.prompt.unlock",
            }),
        };

        /// <summary>14:59, hay 23:59:59 khi từ một giờ.</summary>
        internal static string Countdown(long ms)
        {
            TimeSpan t = TimeSpan.FromSeconds((ms + 999) / 1000);
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes:00}:{t.Seconds:00}";
        }
    }

    /// <summary>
    /// Nút Khoá đồ trước nút Sắp xếp của Hành trang, Kho đồ: ổ khoá mở hay đóng theo trạng thái; ẩn khi server chưa có Khoá đồ. Hết giờ mở
    /// thì tự đổi (chạy cả ngoài Play: mock, test EditMode).
    /// </summary>
    [ExecuteAlways]
    sealed class PinLockRow : MonoBehaviour
    {
        WorldHud _hud;
        GameObject _row;
        Text _label;
        Image _icon;
        PinLockKind? _drawn;

        public static void Build(RectTransform page, WorldHud hud, Rect button)
        {
            RectTransform row = UiKit.Fill(page, "PinLockRow");
            var r = page.gameObject.AddComponent<PinLockRow>();
            (r._hud, r._row) = (hud, row.gameObject);
            Button b = Btn(row, "PinLockButton", true, button, hud.OpenPinLock);
            r._label = b.GetComponentInChildren<Text>();
            UiKit.Put(r._label.rectTransform, Spec.Row.LabelX, 0, button.width - Spec.Row.LabelX - Spec.Row.LabelRight, button.height);
            r._icon = UiKit.Img(b.transform, "Icon", Spec.LockArt, 0, 0, 0, 0);
            r._icon.raycastTarget = false;
            r.Update();
        }

        internal void Update()
        {
            PinLockState s = _hud.State.PinLock;
            if (_row.activeSelf != (s != null)) _row.SetActive(s != null);
            if (s == null) return;
            PinLockKind kind = s.At(GameClock.UtcNowMs);
            if (kind == _drawn) return;
            _drawn = kind;
            _label.text = L.T(kind == PinLockKind.Locked ? "pinlock.button.unlock" : "pinlock.button.set");
            bool open = kind != PinLockKind.Locked;
            UiKit.SetSprite(_icon, open ? Spec.OpenArt : Spec.LockArt);
            float bottom = ((RectTransform)_icon.transform.parent).sizeDelta.y / HudStageSpec.Scale - Spec.Row.IconLift;
            UiKit.Put(_icon.rectTransform, Spec.Padlock(open, Spec.Row.IconX, bottom, Spec.Row.IconW));
        }
    }
}
