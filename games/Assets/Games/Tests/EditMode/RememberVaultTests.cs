using NUnit.Framework;

namespace Games.Tests
{
    public class RememberVaultTests
    {
        [Test]
        public void Sealed_password_opens_on_the_same_device_only()
        {
            string s = RememberVault.Seal("mật khẩu 123", "device-a");
            Assert.That(s, Does.Not.Contain("123"));
            Assert.That(RememberVault.Open(s, "device-a"), Is.EqualTo("mật khẩu 123"));
            Assert.That(RememberVault.Open(s, "device-b"), Is.Not.EqualTo("mật khẩu 123"));
        }

        [Test]
        public void Each_seal_uses_a_new_iv()
        {
            Assert.That(RememberVault.Seal("secret1", "d"), Is.Not.EqualTo(RememberVault.Seal("secret1", "d")));
        }

        [Test]
        public void Empty_or_broken_text_opens_to_empty()
        {
            Assert.That(RememberVault.Seal("", "d"), Is.EqualTo(""));
            Assert.That(RememberVault.Open("", "d"), Is.EqualTo(""));
            Assert.That(RememberVault.Open("not base64!", "d"), Is.EqualTo(""));
            Assert.That(RememberVault.Open("AAAA", "d"), Is.EqualTo(""));
        }
    }
}
