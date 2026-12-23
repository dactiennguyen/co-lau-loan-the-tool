using Games.Core.Auth;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của xác minh Gmail (S2C 263, 264, C2S 263, 264; game-server/docs/rules/verify.md#giao-thức).</summary>
    public partial class NetVectorTests
    {
        static readonly string[] EmailVerifyCovered = { "s2c EmailVerify", "c2s EmailVerifySend", "c2s EmailVerifyCode", "s2c EmailVerifyResult" };

        [Test]
        public void Email_verify_packets()
        {
            EmailVerifyAsk ask = EmailVerifyAsk.Read(V("s2c EmailVerify", Opcodes.S2C.EmailVerify).Bytes);
            Assert.AreEqual((true, "ng•••@gmail.com", 6, true, 42), (ask.Required, ask.Email, ask.Digits, ask.HasCode, ask.Wait));
            Assert.AreEqual(0, V("c2s EmailVerifySend", Opcodes.C2S.EmailVerifySend).Bytes.Length);
            CollectionAssert.AreEqual(V("c2s EmailVerifyCode", Opcodes.C2S.EmailVerifyCode).Bytes, EmailVerifyMessages.Code("012345"));
            EmailVerifyAnswer a = EmailVerifyAnswer.Read(V("s2c EmailVerifyResult", Opcodes.S2C.EmailVerifyResult).Bytes);
            Assert.AreEqual((EmailVerifyAnswer.Code, false, "Mã không đúng", 17), (a.Step, a.Ok, a.Text, a.Wait));
        }
    }
}
