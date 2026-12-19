using System;
using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.Common;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    /// <summary>
    /// Hai hộp Khiêu chiến trên một HUD thật (game-server/docs/rules/arena.md): kiểm trước khi gửi như client gốc, hộp gửi có hai ô
    /// (Cho xem bật, Không dùng kỹ năng tắt), Gửi đi qua <see cref="IDuelService"/>; hộp lời mời tới có chữ của <c>sqf</c>, đếm ngược 20 giây
    /// rồi tự từ chối, Đồng ý trả lời đúng mã lời mời.
    /// </summary>
    public class DuelInviteTests
    {
        sealed class FakeDuel : IDuelService
        {
            public readonly List<string> Calls = new List<string>();
#pragma warning disable 67
            public event Action<DuelInvitation> Invited;
            public event Action<string> Refused;
#pragma warning restore 67

            public DuelPrizeRules PrizeRules { get; set; } = DuelPrizeRules.Hidden;

            public bool Invite(string name, DuelFlags flags, DuelPrize? prize = null)
            {
                Calls.Add($"invite {name} {flags.Watch} {flags.NoSkills}" + (prize is DuelPrize p ? $" {p.Currency} {p.Stake}" : ""));
                return true;
            }

            public bool Answer(ulong id, bool accept)
            {
                Calls.Add($"answer {id} {accept}");
                return true;
            }
        }

        [Test]
        public void Invite_and_incoming_dialogs_follow_the_original()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            // Hộp đóng bằng Object.Destroy (lúc chơi); EditMode báo "Destroy may not be called from edit mode".
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                hud.Show(new CharacterRecord { name = "Tôi", level = 20 }, null);
                var duel = new FakeDuel();
                hud.DuelService = duel;

                hud.DuelInvite("Tôi", 20);
                Assert.IsNull(Find(canvas.transform, "Duel Invite"), "không mời chính mình");
                hud.DuelInvite("Bình", 9);
                Assert.IsNull(Find(canvas.transform, "Duel Invite"), "người kia dưới cấp 10");

                hud.DuelInvite("Bình", 30);
                Transform send = Find(canvas.transform, "Duel Invite");
                Assert.IsNotNull(send);
                Assert.AreEqual("Mời Bình (cấp 30) đấu", Find(send, "Ask").GetComponent<Text>().text);
                Assert.AreEqual("Khiêu chiến", Find(send, "Title").GetComponent<Text>().text);
                Assert.IsNotNull(Find(send, "Mark Cho xem"));
                Assert.IsNull(Find(send, "Check Có phần thưởng"), "server chưa bật phần thưởng");
                // Màn dọc stage thật khác khung thiết kế: nút phải neo giữa như khung, không thì lệch khỏi hộp (mock 05/12).
                var frameAnchor = ((RectTransform)Find(send, "Frame")).anchorMin;
                foreach (string b in new[] { HudDuelSpec.Send.Ok, HudDuelSpec.Send.Cancel })
                    Assert.AreEqual(frameAnchor, ((RectTransform)Find(send, b)).anchorMin, b);
                Find(send, "Check Không dùng kỹ năng").GetComponent<Button>().onClick.Invoke();
                Find(send, "Gửi").GetComponent<Button>().onClick.Invoke();
                CollectionAssert.AreEqual(new[] { "invite Bình True True" }, duel.Calls);

                hud.DuelInvited(new DuelInvitation
                {
                    Id = 9, From = 1001, Name = "An", Level = 121, Wins = 3, Losses = 2, Flags = new DuelFlags(true, false), Seconds = 20,
                });
                Transform incoming = Find(canvas.transform, "Duel Incoming");
                Assert.IsNotNull(incoming);
                Assert.AreEqual("An (cấp 121) mời bạn đấu", Find(incoming, "Text").GetComponent<Text>().text);
                Assert.AreEqual("Thắng 3, Thua 2", Find(incoming, "Record").GetComponent<Text>().text);
                Assert.IsNotNull(Find(incoming, "Mark Cho xem"));
                Assert.IsNull(Find(incoming, "Mark Không dùng kỹ năng"));
                Text count = Find(incoming, "Countdown").GetComponent<Text>();
                Assert.AreEqual("tự đóng sau 20 giây", count.text);
                DuelCountdown clock = incoming.GetComponent<DuelCountdown>();
                clock.Step(1.2f);
                Assert.AreEqual("tự đóng sau 19 giây", count.text);
                clock.Step(19f);
                Assert.AreEqual("answer 9 False", duel.Calls[duel.Calls.Count - 1], "hết 20 giây: tự từ chối");
                clock.Step(5f);
                Assert.AreEqual(2, duel.Calls.Count, "chỉ từ chối một lần");

                Object.DestroyImmediate(incoming.gameObject);
                hud.DuelInvited(new DuelInvitation { Id = 10, Name = "An", Level = 121, Flags = new DuelFlags(true, true), Seconds = 20 });
                incoming = Find(canvas.transform, "Duel Incoming");
                Assert.IsNotNull(Find(incoming, "Mark Không dùng kỹ năng"), "người mời bật Không dùng kỹ năng");
                Find(incoming, "Đồng ý").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual("answer 10 True", duel.Calls[duel.Calls.Count - 1]);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>
        /// Phần thưởng (game-server/docs/rules/arena.md#phần-thưởng-khiêu-chiến): ô tắt sẵn; bật thì Xu chọn trước với mức thấp nhất, dòng dưới
        /// nói người thắng nhận bao nhiêu; số ngoài khoảng hay không đủ tiền thì không gửi; "?" nói rõ phí; lời mời tới ghi đủ số góp, nhận, phí.
        /// </summary>
        [Test]
        public void Prize_prefers_xu_and_explains_the_fee()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                hud.Show(new CharacterRecord { name = "Tôi", level = 20 }, null);
                hud.State.Money.Xu = 50_000;
                hud.State.Money.Luong = 20;
                var duel = new FakeDuel
                {
                    PrizeRules = new DuelPrizeRules { Xu = true, Ken = true, FeePercent = 10, XuMin = 1_000, XuMax = 100_000, KenMin = 10, KenMax = 500, PerDay = 10 },
                };
                hud.DuelService = duel;
                Transform Send() => hud.DuelDialogs.SendDialog.transform;
                void Press(string name) => Find(Send(), name).GetComponent<Button>().onClick.Invoke();
                string Note() => Find(Send(), "PrizeNote").GetComponent<Text>().text;
                InputField Stake() => Find(Send(), "Stake").GetComponent<InputField>();

                hud.DuelInvite("Bình", 30);
                Assert.IsNull(Find(Send(), "Stake"), "mặc định không có phần thưởng");
                Press("Check Có phần thưởng");
                Assert.AreEqual("1000", Stake().text);
                Assert.AreEqual("Đóng góp 1.000 Xu, phần thưởng 1.800 Xu (phí 10%)", Note());
                Assert.Less(Find(Send(), "Xu").GetSiblingIndex(), Find(Send(), "Ken").GetSiblingIndex(), "Xu trước");
                // Như mọi phần của hộp: neo giữa, không thì lệch khỏi hộp ở màn dọc.
                Vector2 anchor = ((RectTransform)Find(Send(), "Frame")).anchorMin;
                foreach (string part in new[] { "Stake", "Xu", "Ken", "?", "PrizeNote" }) Assert.AreEqual(anchor, ((RectTransform)Find(Send(), part)).anchorMin, part);

                Stake().text = "999";
                Assert.AreEqual("Mỗi bên góp từ 1.000 tới 100.000 Xu", Note());
                Press("Gửi");
                Stake().text = "60000";
                Press("Gửi");
                Assert.IsEmpty(duel.Calls, "ngoài khoảng, không đủ Xu: không gửi");
                Stake().text = "10000";
                Press("?");
                string help = Find(hud.DuelDialogs.HelpDialog.transform, "Text").GetComponent<Text>().text;
                StringAssert.Contains("trừ phí 10%", help);
                StringAssert.Contains("mỗi bên góp 10.000 Xu thì người thắng nhận 18.000 Xu", help);
                StringAssert.Contains("rớt mạng là thua", help);
                StringAssert.Contains("tối đa 10 trận", help);
                Press("Check Không dùng kỹ năng");
                Press("Ken");
                Assert.AreEqual("10", Stake().text, "đổi tiền: về mức thấp nhất của tiền đó");
                Stake().text = "20";
                Assert.AreEqual("Đóng góp 20 Ken, phần thưởng 36 Ken (phí 10%)", Note());
                Press("Gửi");
                CollectionAssert.AreEqual(new[] { "invite Bình True True 2 20" }, duel.Calls, "giữ hai ô đã chọn qua lần dựng lại");

                // Bật rồi tắt: gửi lời mời thường. Quản trị tắt phần thưởng lúc hộp đang mở: không gửi.
                hud.DuelInvite("Bình", 30);
                Press("Check Có phần thưởng");
                Press("Check Có phần thưởng");
                Press("Gửi");
                Assert.AreEqual("invite Bình True False", duel.Calls[1]);
                hud.DuelInvite("Bình", 30);
                Press("Check Có phần thưởng");
                duel.PrizeRules = DuelPrizeRules.Hidden;
                Press("Gửi");
                Assert.AreEqual(2, duel.Calls.Count);

                hud.DuelInvited(new DuelInvitation
                {
                    Id = 9, Name = "An", Level = 121, Seconds = 20, Prize = new DuelPrize { Currency = 0, Stake = 10_000, Payout = 18_000, FeePercent = 10 },
                });
                Transform incoming = hud.DuelDialogs.IncomingDialog.transform;
                string Line(string part) => Find(incoming, part).GetComponent<Text>().text;
                Assert.AreEqual("Mỗi bên đóng góp 10.000 Xu", Line("Prize Stake Label") + " " + Line("Prize Stake"));
                Assert.AreEqual("Phần thưởng 18.000 Xu", Line("Prize Payout Label") + " " + Line("Prize Payout"));
                Assert.AreEqual("Phần thưởng đã trừ phí 10%. Thua hoặc rớt mạng là mất phần đã góp.", Line("Prize Terms"));
                // Mức cao nhất cấu hình được: chữ tự thu cho vừa ô.
                const ulong most = 1_000_000_000;
                void Fits(Transform dialog, params string[] parts)
                {
                    foreach (string part in parts)
                    {
                        Text t = Find(dialog, part).GetComponent<Text>();
                        Assert.LessOrEqual(UiKit.TextWidth(t), t.rectTransform.rect.width / HudStageSpec.Scale + 0.01f, t.text);
                        Assert.Greater(t.fontSize, 12, t.text);
                    }
                }
                hud.DuelInvited(new DuelInvitation { Id = 11, Name = "An", Level = 121, Seconds = 20, Prize = new DuelPrize { Stake = most, Payout = most * 2 } });
                Fits(hud.DuelDialogs.IncomingDialog.transform, "Prize Stake Label", "Prize Stake", "Prize Payout Label", "Prize Payout");
                duel.PrizeRules = new DuelPrizeRules { Xu = true, FeePercent = 10, XuMin = 1, XuMax = most };
                hud.DuelInvite("Bình", 30);
                Press("Check Có phần thưởng");
                int normal = Find(Send(), "PrizeNote").GetComponent<Text>().fontSize;
                Stake().text = most.ToString();
                Assert.AreEqual("Đóng góp 1.000.000.000 Xu, phần thưởng 1.800.000.000 Xu (phí 10%)", Note());
                Fits(Send(), "PrizeNote");
                Stake().text = "10";
                Assert.AreEqual(normal, Find(Send(), "PrizeNote").GetComponent<Text>().fontSize, "số ngắn lại: về cỡ thường");

                hud.DuelInvited(new DuelInvitation { Id = 10, Name = "An", Level = 121, Seconds = 20 });
                Assert.IsNull(Find(hud.DuelDialogs.IncomingDialog.transform, "Prize Card"), "lời mời thường không có thẻ phần thưởng");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>Hộp dựng lúc canvas chưa nhận cỡ màn (tỉ lệ 0,37) vẫn đếm đủ dòng như ở tỉ lệ trên máy.</summary>
        [Test]
        public void Text_height_ignores_the_canvas_scale()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            try
            {
                Text text = UiKit.Txt(canvas.transform, "Text", "Phần thưởng: mỗi bên góp 10.000 Xu. Thắng nhận 18.000 Xu (phí 10%), thua mất phần đã góp.",
                    TextStyle.Heading(16, Color.black, TextAnchor.UpperLeft).Wrapped(), 0, 0, 326, 16);
                float At(float scale)
                {
                    canvas.GetComponent<Canvas>().scaleFactor = scale;
                    return UiKit.TextHeight(text);
                }
                float phone = At(2);
                Assert.Greater(phone, 16 * 1.5f, "hơn một dòng");
                Assert.AreEqual(phone, At(0.37f));
                text.text = "";
                Assert.AreEqual(0, UiKit.TextHeight(text));
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }
    }
}
