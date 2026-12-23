using Games.Core.Auth;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Ghi nhớ máy (giao thức 19, game-server/docs/rules/remember.md): byte của C2S LoginToken, RememberDevice, ForgetDevice và S2C
    /// LoginToken khớp vector của server.</summary>
    public partial class NetVectorTests
    {
        const string LoginTokenText = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";
        const string LoginTokenDevice = "0123456789abcdef0123456789abcdef";

        static readonly string[] LoginTokenCovered =
        {
            "c2s LoginToken", "c2s RememberDevice", "c2s ForgetDevice", "s2c LoginToken", "s2c LoginToken(none)",
        };

        [Test]
        public void Login_token_packets()
        {
            Assert.AreEqual((330, 331, 332, 330),
                (Opcodes.C2S.LoginToken, Opcodes.C2S.RememberDevice, Opcodes.C2S.ForgetDevice, Opcodes.S2C.LoginToken));
            Same(V("c2s LoginToken", Opcodes.C2S.LoginToken).Bytes, LoginTokenMessages.Login(User, LoginTokenText), "LoginToken");
            Same(V("c2s RememberDevice", Opcodes.C2S.RememberDevice).Bytes, LoginTokenMessages.Remember(LoginTokenDevice), "RememberDevice");
            Same(V("c2s ForgetDevice", Opcodes.C2S.ForgetDevice).Bytes, LoginTokenMessages.Forget(User, LoginTokenText), "ForgetDevice");

            byte[] token = V("s2c LoginToken", Opcodes.S2C.LoginToken).Bytes;
            Assert.AreEqual(LoginTokenText, LoginTokenMessages.Token(token));
            Same(token, LoginTokenMessages.Token(LoginTokenText), "LoginToken mã hoá lại");
            byte[] none = V("s2c LoginToken(none)", Opcodes.S2C.LoginToken).Bytes;
            Assert.AreEqual("", LoginTokenMessages.Token(none), "rỗng: máy không còn mã");
            Same(none, LoginTokenMessages.Token(""), "LoginToken rỗng mã hoá lại");
        }
    }
}
