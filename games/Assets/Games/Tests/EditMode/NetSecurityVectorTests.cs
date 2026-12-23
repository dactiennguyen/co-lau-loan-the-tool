using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Games.Core.Net;
using Games.Core.Security;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Bảo mật (opcode 265; game-server/docs/rules/security.md#gói) và <see cref="RemoteSecurity"/>.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] SecurityCovered =
        {
            "c2s Security", "c2s Security(password)", "c2s Security(send code)", "c2s Security(code)", "s2c Security", "s2c Security(wrong password)",
        };

        static Frame SecurityFrame(string name) => new Frame(Opcodes.S2C.Security, V(name, Opcodes.S2C.Security).Bytes);

        [Test]
        public void Security_packets()
        {
            foreach ((string name, SecurityOp op, string[] texts) in new[]
            {
                ("c2s Security", SecurityOp.None, new string[0]), ("c2s Security(send code)", SecurityOp.SendCode, new string[0]),
                ("c2s Security(password)", SecurityOp.Password, new[] { "matkhau1", "matkhau2", "matkhau2" }),
                ("c2s Security(code)", SecurityOp.Code, new[] { "012345" }),
            })
                Same(V(name, Opcodes.C2S.Security).Bytes, SecurityMessages.Do(op, texts), name);

            SecurityInfo i = SecurityMessages.Info(SecurityFrame("s2c Security").Payload);
            Assert.AreEqual((SecurityOp.None, true, "", "ng•••@gmail.com", false, true), (i.Op, i.Ok, i.Text, i.Email, i.Verified, i.VerifyOpen));
            Assert.AreEqual((6, true, 42), (i.Digits, i.HasCode, i.Wait));
            i = SecurityMessages.Info(SecurityFrame("s2c Security(wrong password)").Payload);
            Assert.AreEqual((SecurityOp.Password, false, "Mật khẩu hiện tại không đúng", true, false), (i.Op, i.Ok, i.Text, i.Verified, i.VerifyOpen));
        }

        [Test]
        public void Security_commands_need_a_state_first_and_never_throw()
        {
            var router = new PacketRouter();
            var lost = new List<string>();
            int asked = 0;
            Func<Task<Frame>> answer = () => Task.FromResult(SecurityFrame("s2c Security(wrong password)"));
            var security = new RemoteSecurity(router, _ => { asked++; return answer(); }, lost.Add);
            SecurityInfo Do() => security.Do(SecurityOp.Password, "a", "b", "b").GetAwaiter().GetResult();

            SecurityInfo i = Do();
            Assert.AreEqual((SecurityOp.None, false, 0), (i.Op, i.Ok, asked), "server cũ ngắt kết nối khi gặp gói lạ");
            router.Dispatch(SecurityFrame("s2c Security"));
            Assert.AreEqual("ng•••@gmail.com", security.Info.Email);
            Assert.AreEqual((SecurityOp.Password, 1), (Do().Op, asked));

            answer = () => Task.FromException<Frame>(new IOException("đứt"));
            Assert.AreEqual((SecurityOp.None, "đứt", 0), (Do().Op, Do().Text, lost.Count));
            answer = () => Task.FromException<Frame>(new TimeoutException("quá giờ"));
            Assert.AreEqual("quá giờ", Do().Text);
            CollectionAssert.AreEqual(new[] { "quá giờ" }, lost, "không biết server đã đổi chưa: nối lại");
            security.Reset();
            Assert.IsNull(security.Info);
        }
    }
}
