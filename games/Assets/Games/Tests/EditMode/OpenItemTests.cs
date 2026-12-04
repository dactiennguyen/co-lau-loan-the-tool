using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Open;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Nút Mở ở chế độ Online (bước 6): bảng phí của server vào <see cref="HudState.OpenFees"/> theo mã và loại tiền của
    /// client, OpenItem gửi đúng ô, hộp chờ <see cref="UiTimedWait"/> như <c>com.g.e.sqjk(sqjp)</c> (captures/evidence-open-0212).
    /// </summary>
    public class OpenItemTests
    {
        sealed class Rig
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly List<(int op, byte[] payload)> Sent = new List<(int, byte[])>();
            public readonly RemoteOpen Open;
            public readonly RemoteWorldSource Source;

            public Rig(bool opener = true)
            {
                bool Send(int op, byte[] p)
                {
                    Sent.Add((op, p));
                    return true;
                }
                Open = new RemoteOpen(Router, Send);
                Source = new RemoteWorldSource(new RemoteCharacter(Router, Send), null) { Opener = opener ? Open : null };
            }

            public void Push(int op, byte[] payload) => Router.Dispatch(new Frame(op, payload));
        }

        [Test]
        public void Server_fees_become_client_fees()
        {
            var rig = new Rig();
            var s = new HudState();
            s.OpenFees[3] = new HudState.OpenFee { Fee = 1, Currency = 1 }; // bảng của nguồn giả
            rig.Source.Fill(s, null);
            Assert.IsEmpty(s.OpenFees, "Online không dùng bảng giả");
            Assert.AreEqual(1, rig.Sent.Count);
            Assert.AreEqual(Opcodes.C2S.OpenFees, rig.Sent[0].op);
            rig.Source.Fill(s, null);
            Assert.AreEqual(1, rig.Sent.Count, "hỏi một lần mỗi phiên");

            rig.Push(Opcodes.S2C.OpenFees, OpenMessages.OpenFees(new[]
            {
                new OpenFeeRow { Item = 10003, Fee = 500, Currency = OpenFeeRow.XuLock },
                new OpenFeeRow { Item = 5, Fee = 5000, Currency = OpenFeeRow.Xu },
                new OpenFeeRow { Item = 642, Fee = 10, Currency = OpenFeeRow.Luong },
            }));
            Assert.AreEqual(3, s.OpenFees.Count, "bảng tới sau Fill vẫn vào HudState");
            Assert.AreEqual((500, ItemActionSpec.OpenFee.CurrencyXuLock), (s.OpenFees[3].Fee, s.OpenFees[3].Currency), "10003 của server = Trứng Gà 3");
            Assert.AreEqual((5000, ItemActionSpec.OpenFee.CurrencyXu), (s.OpenFees[5].Fee, s.OpenFees[5].Currency));
            Assert.AreEqual(ItemActionSpec.OpenFee.Free, Games.Core.Items.ItemSlotRules.OpenCheck(s.OpenFees[642].Fee, s.OpenFees[642].Currency, 0, 0),
                "Lượng: game gốc không có, không hỏi (server tự kiểm)");

            var fresh = new HudState();
            rig.Source.Apply(fresh, null);
            Assert.AreEqual(3, fresh.OpenFees.Count, "Apply đổ bảng đã có");
        }

        [Test]
        public void Open_sends_the_slot_and_waits_for_the_server()
        {
            var rig = new Rig();
            var s = new HudState();
            Assert.AreEqual("", rig.Source.Open(s, 12));
            Assert.AreEqual(Opcodes.C2S.OpenItem, rig.Sent[0].op);
            CollectionAssert.AreEqual(new byte[] { 12 }, rig.Sent[0].payload);
            Assert.IsTrue(rig.Source.OpenWaiting);
            rig.Push(Opcodes.S2C.OpenResult, OpenMessages.OpenResult(new OpenResultRow { Item = 10003, Gift = 10002, Quantity = 1, Fee = 500, Currency = 1 }));
            Assert.IsFalse(rig.Source.OpenWaiting);

            var none = new Rig(false);
            Assert.AreEqual(RemoteWorldSource.NotConnected, none.Source.Open(s, 0));
            Assert.IsFalse(none.Source.OpenWaiting);
            Assert.IsEmpty(none.Sent);
        }

        [Test]
        public void Timed_wait_follows_sqjk_sqjp()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                bool answered = false;
                int timeouts = 0;
                UiTimedWait w = UiTimedWait.Show(root.transform, () => answered, () => timeouts++);
                Assert.AreSame(w, UiTimedWait.Current);
                Assert.IsNotNull(w.GetComponent<UiModal>(), "Dialog modal");
                Assert.AreEqual(TimedWaitSpec.Text, w.Label.text);
                Assert.AreEqual(new Vector2(294, 115) * HudStageSpec.Scale, w.Box.sizeDelta, "pack(): 10 + 6 + 268 + 10, 10 + 6 + 89 + 10");
                Assert.AreEqual(new Vector2(127, -20) * HudStageSpec.Scale, w.Spinner.anchoredPosition, "vòng quay (16 + 111, 16 + 4)");
                Assert.AreEqual(new Vector2(20, -81) * HudStageSpec.Scale, w.Label.rectTransform.anchoredPosition, "chữ (16 + 4, 16 + 53 + 12)");
                Assert.AreEqual(new Vector2(260, 20) * HudStageSpec.Scale, w.Label.rectTransform.sizeDelta);

                w.Tick(9.9f);
                Assert.AreEqual(0, timeouts);
                Assert.IsNotNull(UiTimedWait.Current);
                w.Tick(0.1f);
                Assert.AreEqual(1, timeouts, "h ≥ 10 s: ẩn hộp rồi chạy Runnable");
                Assert.IsNull(UiTimedWait.Current);
                w.Tick(5);
                Assert.AreEqual(1, timeouts, "một lần");

                UiTimedWait again = UiTimedWait.Show(root.transform, () => answered, () => timeouts++);
                again.Tick(3);
                answered = true;
                again.Tick(0.02f);
                Assert.IsNull(UiTimedWait.Current, "server trả lời: tắt");
                Assert.AreEqual(1, timeouts, "không toast");

                UiTimedWait first = UiTimedWait.Show(root.transform, () => false, null);
                UiTimedWait second = UiTimedWait.Show(root.transform, () => false, null);
                Assert.IsTrue(first == null, "một hộp một lúc");
                Assert.AreSame(second, UiTimedWait.Current);
            }
            finally
            {
                UiTimedWait.Hide();
                Object.DestroyImmediate(root);
            }
        }
    }
}
