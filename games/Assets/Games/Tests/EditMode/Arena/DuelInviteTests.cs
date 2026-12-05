using System;
using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.Common;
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

            public bool Invite(string name, DuelFlags flags)
            {
                Calls.Add($"invite {name} {flags.Watch} {flags.NoSkills}");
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
                hud.DuelInvited(new DuelInvitation { Id = 10, Name = "An", Level = 121, Seconds = 20 });
                incoming = Find(canvas.transform, "Duel Incoming");
                Find(incoming, "Đồng ý").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual("answer 10 True", duel.Calls[duel.Calls.Count - 1]);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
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
