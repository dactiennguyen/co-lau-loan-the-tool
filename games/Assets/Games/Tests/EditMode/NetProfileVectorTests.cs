using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Profile;
using Games.Core.Shop;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Đổi tên, Ngoại hình (C2S 340, S2C 340/341).</summary>
    public partial class NetVectorTests
    {
        static readonly string[] ProfileCovered =
            { "c2s Profile(info)", "c2s Profile(rename)", "c2s Profile(look)", "s2c ProfileInfo", "s2c ProfileDone" };

        [Test]
        public void Profile_packets()
        {
            Same(V("c2s Profile(info)", Opcodes.C2S.Profile).Bytes, ProfileMessages.Ask(), "ask");
            Same(V("c2s Profile(rename)", Opcodes.C2S.Profile).Bytes, ProfileMessages.Rename("TenMoi01"), "rename");
            Same(V("c2s Profile(look)", Opcodes.C2S.Profile).Bytes, ProfileMessages.Look(new Appearance { face = 2, hair = 1, skin = 3, hairTint = 5 }), "look");

            ProfileInfo i = ProfileMessages.Info(V("s2c ProfileInfo", Opcodes.S2C.ProfileInfo).Bytes);
            Assert.AreEqual((true, ShopCurrency.Kim, 100u, true, ShopCurrency.Kim, 50u),
                (i.RenameOn, i.RenameCurrency, i.RenamePrice, i.LookOn, i.LookCurrency, i.LookPrice));
            ProfileDone d = ProfileMessages.Done(V("s2c ProfileDone", Opcodes.S2C.ProfileDone).Bytes);
            Assert.AreEqual((ProfileAction.Rename, "TenMoi01"), (d.Action, d.Name));
            CollectionAssert.AreEqual(new byte[] { 0, 2, 1, 3, 5, 1 }, d.Appearance);
        }
    }
}
