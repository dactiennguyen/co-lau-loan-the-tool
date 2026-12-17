using System;
using System.Collections.Generic;
using Games.Core.AutoFarm;
using Games.Core.Items;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using SetSpec = Games.UI.Specs.HudSettingsSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class SettingsWindow : HudWindowBase
    {
        public SettingsWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            bool portrait = StageMode.Portrait;
            _sliderNarrow = portrait ? SetSpec.Portrait.SliderNarrow : 0;
            Rect box = SetSpec.Box, body = SetSpec.Body;
            if (portrait)
            {
                float h = StageSize.Current().h - SetSpec.Portrait.Top - SetSpec.Portrait.Bottom;
                box = FromStage(new Rect(0, SetSpec.Portrait.Top, SetSpec.Portrait.W, h));
                body = new Rect(SetSpec.Portrait.BodyX, SetSpec.Portrait.BodyY, SetSpec.Portrait.BodyW, h - SetSpec.Portrait.BodyY - SetSpec.Portrait.BodyBottom);
            }
            RectTransform f = Dialog("Settings", L.T("settings.title"), box);
            RectTransform c = Scroll(f, "Body", body, out _);
            ContentHeight(c, SetSpec.ContentHeight);
            Color headInk = UiColor.Of(SetSpec.Header.Ink), lineInk = UiColor.Of(SetSpec.Header.Line);
            lineInk.a = SetSpec.Header.LineAlpha;
            void Sec(string t, float y)
            {
                Text head = UiKit.Txt(c, t, t, TextStyle.Heading(SetSpec.Header.Size, headInk, TextAnchor.UpperLeft), SetSpec.SectionX, y, SetSpec.SectionW, SetSpec.LabelH);
                float x = SetSpec.SectionX + ScaleFreeWidth(head) + SetSpec.Header.LineGap;
                Image line = UiKit.Image(t + " Line", c, lineInk);
                line.raycastTarget = false;
                UiKit.Put(line.rectTransform, x, y + SetSpec.Header.LineDy, body.width - SetSpec.Header.LineRightPad - x, SetSpec.Header.LineH);
            }
            void Row(string t, float y, float x = SetSpec.RowX) => UiKit.Txt(c, t, t, TextStyle.Body(SetSpec.LabelSize, LabelInk, TextAnchor.UpperLeft), x, y, SetSpec.RowW, SetSpec.LabelH);
            Image Check(string t, bool on, Vector2 at, Action<bool> set)
            {
                float x = at.x, y = at.y;
                Image box = UiKit.Img(c, "Check " + t, on ? SetSpec.Check.On : SetSpec.Check.Off, x, y, SetSpec.Check.Size, SetSpec.Check.Size);
                UiKit.Txt(c, t + " Label", t, TextStyle.Body(SetSpec.LabelSize, LabelInk, TextAnchor.UpperLeft), x + SetSpec.Check.LabelDx, y + SetSpec.Check.LabelDy,
                    SetSpec.Check.LabelW, SetSpec.LabelH);
                bool v = on;
                UiKit.Click(box, () => { v = !v; UiKit.SetSprite(box, v ? SetSpec.Check.On : SetSpec.Check.Off); set?.Invoke(v); });
                return box;
            }

            Sec(L.T("settings.section.control"), SetSpec.RowY.ControlSection);
            Row(L.T("settings.row.move"), SetSpec.RowY.Move);
            Segments(c, "Move", new[] { L.T("settings.move.joystick"), L.T("settings.move.dpad") }, HudPrefs.Dpad ? 1 : 0, SetSpec.MoveSegments, i =>
            {
                HudPrefs.Dpad = i == 1;
                Hud.SetControlMode(i == 1);
            });
            Sec(L.T("settings.section.screen"), SetSpec.RowY.ScreenSection);
            Row(L.T("settings.row.orientation"), SetSpec.RowY.Orientation);
            Segments(c, "Orientation", new[] { L.T("settings.orientation.landscape"), L.T("settings.orientation.portrait") }, HudPrefs.Orientation, SetSpec.OrientationSegments, i =>
            {
                // docs/remake/portrait-mode.md#cài-đặt: lưu ngay (sqlr "screen_orient"), áp dụng khi mở lại game; hộp com.g.e.sqam Thoát | Hủy.
                HudPrefs.Orientation = i;
                if (StageMode.NeedsRestart(i))
                    UiKit.Ask(f, i == StageMode.PortraitValue ? SetSpec.RestartPortrait : SetSpec.RestartLandscape, Hud.QuitGame, null,
                        SetSpec.RestartQuit, SetSpec.RestartCancel);
            });
            Sec(L.T("settings.section.scene"), SetSpec.RowY.SceneSection);
            Row(L.T("settings.row.time"), SetSpec.RowY.Time);
            Segments(c, "Time", new[] { L.T("settings.time.auto"), L.T("settings.time.day"), L.T("settings.time.dusk"), L.T("settings.time.night") },
                HudPrefs.TimeOfDay, portrait ? SetSpec.Portrait.TimeSegments : SetSpec.TimeSegments, i => HudPrefs.TimeOfDay = i);
            Check(L.T("settings.check.weapon_fx"), HudPrefs.OtherWeaponFx, SetSpec.Check.WeaponFx, v => HudPrefs.OtherWeaponFx = v);
            Sec(L.T("settings.section.battle"), SetSpec.RowY.BattleSection);
            Row(L.T("battle.settings.row.board"), SetSpec.RowY.Board);
            SliderRow(c, "Board", SetSpec.Slider.Board, SetSpec.Slider.BoardMin, portrait ? SetSpec.Portrait.BoardMax : SetSpec.Slider.BoardMax, HudPrefs.BoardScale, v => HudPrefs.BoardScale = v);
            Marks(c, SetSpec.Slider.BoardMarkY, "50 %", portrait ? SetSpec.Portrait.BoardMark : L.T("battle.settings.max_mark.board"), SetSpec.Slider.BoardMarkW);
            Row(L.T("battle.settings.row.character"), SetSpec.RowY.Character);
            SliderRow(c, "Character", SetSpec.Slider.Character, SetSpec.Slider.CharacterMin, SetSpec.Slider.CharacterMax, HudPrefs.CharacterScale,
                v => HudPrefs.CharacterScale = v);
            Marks(c, SetSpec.Slider.CharacterMarkY, "50 %", L.T("battle.settings.max_mark.character"), SetSpec.Slider.CharacterMarkW);
            Row(L.T("battle.settings.row.notice"), SetSpec.RowY.Notice);
            SliderRow(c, "Notice", SetSpec.Slider.Notice, SetSpec.Slider.NoticeMin, SetSpec.Slider.NoticeMax, HudPrefs.NoticeScale, v => HudPrefs.NoticeScale = v);
            Marks(c, SetSpec.Slider.NoticeMarkY, "25 %", L.T("battle.settings.max_mark.notice"), SetSpec.Slider.NoticeMarkW);
            // Như nút Mặc định của hộp cài đặt trong trận: ba thanh về 100 % rồi dựng lại cửa sổ.
            Btn(c, L.T("battle.settings.default"), true, SetSpec.DefaultButton, () =>
            {
                HudPrefs.BoardScale = HudPrefs.CharacterScale = HudPrefs.NoticeScale = SetSpec.DefaultPercent;
                Open();
            });
            // Cùng tệp với ô rung máy của hộp cài đặt trong trận (crit_vibrate).
            Check(L.T("battle.settings.vibrate"), HudPrefs.CritVibrate, SetSpec.Check.Vibrate, v => HudPrefs.CritVibrate = v);
            // Mục "TỰ ĐỘNG" của game gốc thay bằng NHẶT ĐỒ (docs/app/auto-fight-original.md#khác-với-bản-làm-lại dòng 10): nhặt rương sau mọi
            // trận, đánh tay lẫn tự động; sửa đồ vẫn ở cửa sổ Tự động. Tắt ô đầu thì các ô dưới mờ đi (vẫn bấm được, giữ lựa chọn); lọc trang bị
            // là mục con của ô Đồ, tích thì trượt xuống, bỏ thì thu lên, mọi dòng bên dưới (nằm trong rest) dời theo.
            Sec(L.T("settings.section.pickup"), SetSpec.RowY.PickSection);
            AutoState auto = Hud.State.Auto;
            var pickBoxes = new List<Image>();
            void DimPicks()
            {
                foreach (Image p in pickBoxes) p.color = new Color(1, 1, 1, auto.PickChest ? 1 : HudColorSpec.DisabledAlpha);
            }
            Check(L.T("settings.pickup.chest"), auto.PickChest, SetSpec.Check.PickChest, v =>
            {
                auto.PickChest = v;
                DimPicks();
            });
            bool Picks(AutoPickKind k) => (auto.PickKinds & AutoPickKinds.Bit(k)) != 0;
            void Kind(string name, AutoPickKind k, Vector2 at) => pickBoxes.Add(Check(name, Picks(k), at,
                v => auto.PickKinds = v ? auto.PickKinds | AutoPickKinds.Bit(k) : auto.PickKinds & ~AutoPickKinds.Bit(k)));
            Kind(HudAutoSpec.PickKinds.Item, AutoPickKind.Item, SetSpec.Check.PickItem);

            RectTransform content = c;
            RectTransform gear = UiKit.Node(content, "PickGear", 0, SetSpec.Check.GearY, body.width, SetSpec.Check.GearH);
            RectMask2D gearMask = gear.gameObject.AddComponent<RectMask2D>();
            RectTransform rest = UiKit.Node(content, "Rest", 0, 0, body.width, SetSpec.ContentHeight);
            c = gear;
            void Gender(string name, int gender, float x) => pickBoxes.Add(Check(name, (auto.PickGenders & AutoPickGear.GenderBit(gender)) != 0, new Vector2(x, 0),
                v => auto.PickGenders = v ? auto.PickGenders | AutoPickGear.GenderBit(gender) : auto.PickGenders & ~AutoPickGear.GenderBit(gender)));
            Gender(L.T("settings.pickup.male"), AutoPickGear.Male, SetSpec.Check.GearX);
            Gender(L.T("settings.pickup.female"), AutoPickGear.Female, SetSpec.Check.GearX + SetSpec.Check.GearStep);
            for (int i = 0; i < AutoPickGear.Order.Count; i++)
            {
                int bit = AutoPickGear.Bit(AutoPickGear.Order[i]);
                pickBoxes.Add(Check(ItemSpec.Quality.Names[(int)AutoPickGear.Order[i]], (auto.PickQualities & bit) != 0,
                    new Vector2(SetSpec.Check.GearX + SetSpec.Check.GearStep * i, SetSpec.Check.PickRowStep),
                    v => auto.PickQualities = v ? auto.PickQualities | bit : auto.PickQualities & ~bit));
            }
            c = rest;
            var slide = new UiSlide(Picks(AutoPickKind.Item));
            void PlaceGear()
            {
                float shown = SetSpec.Check.GearH * slide.Open, hidden = SetSpec.Check.GearH - shown;
                gear.gameObject.SetActive(slide.Open > 0);
                gearMask.enabled = slide.Moving;
                UiKit.Put(gear, 0, SetSpec.Check.GearY, body.width, shown);
                UiKit.Put(rest, 0, -hidden, body.width, SetSpec.ContentHeight);
                ContentHeight(content, SetSpec.ContentHeight - hidden);
            }
            PlaceGear();
            f.gameObject.AddComponent<SettingsWindowTick>().Tick = () =>
            {
                if (slide.Step(Picks(AutoPickKind.Item), GameClock.UnscaledDeltaTime, HudAutoSpec.SlideSeconds, GameClock.Frozen)) PlaceGear();
            };

            string[] kindNames =
            {
                HudAutoSpec.PickKinds.Item, HudAutoSpec.PickKinds.Material, HudAutoSpec.PickKinds.Stone, HudAutoSpec.PickKinds.Xu, HudAutoSpec.PickKinds.XuKhoa,
            };
            for (int i = 1; i < AutoPickKinds.Order.Count; i++)
                Kind(kindNames[i], AutoPickKinds.Order[i],
                    new Vector2(SetSpec.Check.PickKindX + SetSpec.Check.PickKindStep * ((i - 1) % SetSpec.Check.PickKindColumns),
                        SetSpec.Check.PickOtherY + SetSpec.Check.PickRowStep * ((i - 1) / SetSpec.Check.PickKindColumns)));
            DimPicks();
            Sec(L.T("settings.section.sound"), SetSpec.RowY.SoundSection);
            // docs/app/sound-settings.md: bản làm lại tự thiết kế; tắt "Bật âm thanh" thì hai ô dưới mờ đi (vẫn bấm được, giữ lựa chọn).
            var soundParts = new List<Image>();
            void DimSound(bool on)
            {
                foreach (Image p in soundParts) p.color = new Color(1, 1, 1, on ? 1 : HudColorSpec.DisabledAlpha);
            }
            Check(L.T("settings.sound.on"), HudPrefs.SoundOn, SetSpec.Check.Sound, v =>
            {
                HudPrefs.SoundOn = v;
                DimSound(v);
            });
            soundParts.Add(Check(L.T("settings.sound.music"), HudPrefs.MusicOn, SetSpec.Check.Music, v => HudPrefs.MusicOn = v));
            soundParts.Add(Check(L.T("settings.sound.effects"), HudPrefs.EffectsOn, SetSpec.Check.Effects, v => HudPrefs.EffectsOn = v));
            DimSound(HudPrefs.SoundOn);
            Row(L.T("settings.row.volume"), SetSpec.RowY.Volume);
            SliderRow(c, "Volume", SetSpec.Slider.Volume, SetSpec.Slider.VolumeMin, SetSpec.Slider.VolumeMax, HudPrefs.Volume, v => HudPrefs.Volume = v);
            Sec(L.T("settings.section.notice"), SetSpec.RowY.NoticeSection);
            Check(L.T("settings.notice.boss"), true, SetSpec.Check.BossNotice, null);
            // docs/app/auto-power-saver.md: giữ màn hình sáng và màn treo máy khi tự động (bản làm lại tự thiết kế).
            Sec(L.T("settings.section.idle"), SetSpec.RowY.IdleSection);
            Check(L.T("settings.idle.keep_awake"), HudPrefs.KeepScreenOnInAuto, SetSpec.Check.KeepAwake, v => HudPrefs.KeepScreenOnInAuto = v);
            Row(L.T("settings.row.power_saver"), SetSpec.RowY.PowerSaver);
            var saverOptions = new string[PowerSaverSpec.DelayChoices.Count];
            for (int i = 0; i < saverOptions.Length; i++)
            {
                int seconds = PowerSaverSpec.DelayChoices[i];
                saverOptions[i] = seconds == 0 ? L.T("settings.idle.off") : L.F("settings.idle.minutes", ("minutes", seconds / 60));
            }
            Segments(c, "PowerSaver", saverOptions, HudPrefs.PowerSaverDelay, SetSpec.PowerSaverSegments, i => HudPrefs.PowerSaverDelay = i);
            Sec(L.T("settings.section.account"), SetSpec.RowY.AccountSection);
            HudState s = Hud.State;
            Row(L.T("settings.row.character_id"), SetSpec.RowY.Id);
            UiKit.Txt(c, "Id", SelfWindow.ShownId(s), TextStyle.Body(SetSpec.LabelSize, LabelInk, TextAnchor.UpperLeft), SetSpec.IdValue);
            Image copy = UiKit.Img(c, "Copy", HudCommonSpec.Copy, SetSpec.CopyRect);
            UiKit.Click(copy, () => SelfWindow.CopyId(f, s));
            Btn(c, L.T("settings.button.block_list"), true, SetSpec.BlockButton, null);
            Image del = UiKit.Nine(c, L.T("settings.button.delete_account"), SetSpec.Delete, SetSpec.DeleteSlice, SetSpec.DeleteRect);
            UiKit.Txt(del.transform, "Label", L.T("settings.button.delete_account"), TextStyle.Heading(SetSpec.DeleteSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0,
                SetSpec.DeleteRect.width, SetSpec.DeleteRect.height);
        }

        /// <summary>Chạy khối lọc trang bị trượt ra, thu lại mỗi khung hình.</summary>
        sealed class SettingsWindowTick : MonoBehaviour
        {
            public Action Tick;

            void Update() => Tick?.Invoke();
        }

        /// <summary>Bề rộng chữ (đơn vị stage) đo ở tỉ lệ 1 như <c>NpcDialog.Wrap</c>: không lệch theo <c>Canvas.scaleFactor</c> lúc dựng.
        /// Giữ tỉ lệ 1 (không dùng <see cref="UiKit.TextWidth"/> đo ở tỉ lệ 4) vì các mốc thanh trượt đã khớp gốc theo số đo này.</summary>
        static float ScaleFreeWidth(Text t)
        {
            TextGenerationSettings set = t.GetGenerationSettings(Vector2.zero);
            set.scaleFactor = 1;
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(t.text, set) / HudStageSpec.Scale;
        }

        // Khi dọc thanh trượt ngắn hơn 20: e.sqgr dọc (Frida P-settings.tw.log) nút + ở 238 (ngang 258), rãnh 198, "100 %" ở 270, mốc phải 356.
        static readonly Color LabelInk = UiColor.Of(HudColorSpec.SettingsInk);

        float _sliderNarrow;

        void Marks(RectTransform c, float y, string min, string max, float maxW)
        {
            Color ink = UiColor.Of(HudColorSpec.SliderMark);
            UiKit.Txt(c, "Min " + min, min, TextStyle.Body(SetSpec.Mark.Size, ink, TextAnchor.UpperLeft), SetSpec.Mark.MinX, y, SetSpec.Mark.MinW, SetSpec.Mark.H);
            UiKit.Txt(c, "Max " + max, max, TextStyle.Body(SetSpec.Mark.Size, ink, TextAnchor.UpperRight), SetSpec.Mark.MaxRight - _sliderNarrow - maxW - SetSpec.Mark.MaxPad, y,
                maxW + SetSpec.Mark.MaxPad, SetSpec.Mark.H);
        }

        static void Section(RectTransform f, string text, float cy) =>
            UiKit.Txt(f, text, text, TextStyle.Heading(SetSpec.SectionHeadSize, LabelInk, TextAnchor.MiddleLeft), SetSpec.SectionHeadX, cy - SetSpec.SectionHeadH / 2,
                SetSpec.SectionHeadW, SetSpec.SectionHeadH);

        static void RowLabel(RectTransform f, string text, float cy) =>
            UiKit.Txt(f, text, text, TextStyle.Heading(SetSpec.SectionHeadSize, LabelInk, TextAnchor.MiddleLeft), SetSpec.RowLabelX, cy - SetSpec.SectionHeadH / 2,
                SetSpec.RowLabelW, SetSpec.SectionHeadH);

        static void Segments(RectTransform f, string name, string[] options, int selected, Rect r, Action<int> pick) =>
            Segments(f, name, options, selected, r.x, r.y, r.width, r.height, pick);

        /// <summary>Hàng nút chọn một trong nhiều (nền rãnh, ô sáng dưới lựa chọn); cũng dùng cho tab của hộp Cài đặt trận.</summary>
        internal static void Segments(RectTransform f, string name, string[] options, int selected, float x, float y, float w, float h, Action<int> pick)
        {
            const float inset = SetSpec.Segment.Inset, onInset = SetSpec.Segment.OnInset;
            Color picked = UiColor.Of(HudColorSpec.SegmentSelected), idle = UiColor.Of(HudColorSpec.SegmentIdle);
            Image track = UiKit.Nine(f, name, SetSpec.Segment.Track, SetSpec.Segment.TrackSlice, x, y, w, h);
            float cell = (w - 2 * inset) / options.Length;
            Image on = UiKit.Nine(track.transform, "On", SetSpec.Segment.On, SetSpec.Segment.OnSlice, inset + cell * selected, onInset, cell, h - 2 * onInset);
            var labels = new Text[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                labels[i] = UiKit.Txt(track.transform, options[i], options[i], TextStyle.Heading(SetSpec.Segment.FontSize, i == selected ? picked : idle, TextAnchor.MiddleCenter), inset + cell * i, 0, cell, h);
                Image hit = UiKit.Hit(track.transform, options[i] + " Tap", inset + cell * i, 0, cell, h);
                UiKit.Click(hit, () =>
                {
                    UiKit.Put(on.rectTransform, inset + cell * k, onInset, cell, h - 2 * onInset);
                    for (int j = 0; j < labels.Length; j++) labels[j].color = j == k ? picked : idle;
                    pick(k);
                });
            }
        }

        void SliderRow(RectTransform f, string name, Vector2 at, int min, int max, int value, Action<int> set) =>
            SliderRow(f, name, at.x, at.y, min, max, value, set);

        void SliderRow(RectTransform f, string name, float x, float y, int min, int max, int value, Action<int> set)
        {
            const float button = SetSpec.Slider.ButtonSize, knobSize = SetSpec.Slider.KnobSize, inset = SetSpec.Slider.FillInset;
            Image minus = UiKit.Img(f, name + " Minus", SetSpec.Slider.Minus, x, y + SetSpec.Slider.ButtonDy, button, button);
            Image plus = UiKit.Img(f, name + " Plus", HudCommonSpec.IconPlus, x + SetSpec.Slider.PlusDx - _sliderNarrow, y + SetSpec.Slider.ButtonDy, button, button);
            float tx = x + SetSpec.Slider.TroughDx, tw = SetSpec.Slider.TroughW - _sliderNarrow;
            UiKit.Img(f, name + " Trough", SetSpec.Slider.Trough, tx, y + SetSpec.Slider.TroughDy, tw, SetSpec.Slider.TroughH);
            Image fill = UiKit.Img(f, name + " Fill", SetSpec.Slider.Fill, tx + inset, y + SetSpec.Slider.FillDy, tw - 2 * inset, SetSpec.Slider.FillH);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Image knob = UiKit.Img(f, name + " Knob", SetSpec.Slider.Knob, 0, y + SetSpec.Slider.KnobDy, knobSize, knobSize);
            Text text = UiKit.Txt(f, name + " Value", "", TextStyle.Body(SetSpec.Slider.ValueSize, LabelInk, TextAnchor.UpperRight), x + SetSpec.Slider.ValueDx - _sliderNarrow,
                y + SetSpec.Slider.ValueDy, SetSpec.Slider.ValueW, SetSpec.Slider.ValueH);
            int v = value;
            void Show()
            {
                float t = Mathf.InverseLerp(min, max, v);
                fill.fillAmount = t;
                // Núm chạy gọn trong rãnh (như Cài đặt trận): ở mức tối đa không đè lên nút "+".
                UiKit.Put(knob.rectTransform, tx + (tw - knobSize) * t, y + SetSpec.Slider.KnobDy, knobSize, knobSize);
                text.text = v + " %";
            }
            UiKit.Click(minus, () => { v = Mathf.Max(min, v - SetSpec.Slider.Step); set?.Invoke(v); Show(); });
            UiKit.Click(plus, () => { v = Mathf.Min(max, v + SetSpec.Slider.Step); set?.Invoke(v); Show(); });
            Show();
        }
    }
}
