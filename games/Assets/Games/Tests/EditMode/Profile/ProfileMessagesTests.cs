using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Profile;
using Games.Core.Shop;
using Games.Core.Text;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Gói Đổi tên, Ngoại hình (C2S 340, S2C 340/341), luật kiểm trên máy và <see cref="RemoteProfile"/>.</summary>
    public class ProfileMessagesTests
    {
        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string HexOf(byte[] b) => BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();

        // Cùng giá trị mẫu với vector của server: rename "TenMoi01", look (2, 1, 3, 5), ProfileInfo (1, Kim, 100, 1, Kim, 50), ProfileDone (1, "TenMoi01", [0,2,1,3,5,1]).
        internal const string Ask = "00", Rename = "01000854656e4d6f693031", Look = "0202010305";
        internal const string Info = "01" + "02" + "00000064" + "01" + "02" + "00000032", Done = "01000854656e4d6f693031" + "000201030501";

        [Test]
        public void Commands_have_the_fixed_layout()
        {
            Assert.AreEqual(Ask, HexOf(ProfileMessages.Ask()));
            Assert.AreEqual(Rename, HexOf(ProfileMessages.Rename("TenMoi01")));
            Assert.AreEqual(Look, HexOf(ProfileMessages.Look(2, 1, 3, 5)));
            Assert.AreEqual(Look, HexOf(ProfileMessages.Look(new Appearance { gender = 1, face = 2, hair = 1, skin = 3, hairTint = 5, element = 2 })),
                "giới tính và hệ không lên gói");
        }

        [Test]
        public void Replies_decode()
        {
            ProfileInfo i = ProfileMessages.Info(Hex(Info));
            Assert.AreEqual((true, ShopCurrency.Kim, 100u, true, ShopCurrency.Kim, 50u),
                (i.RenameOn, i.RenameCurrency, i.RenamePrice, i.LookOn, i.LookCurrency, i.LookPrice));
            Assert.AreEqual((100u, 50u, 0u), (i.Price(ProfileAction.Rename), i.Price(ProfileAction.Look), i.Price(ProfileAction.Info)));
            i = ProfileMessages.Info(Hex("00" + "01" + "00000064" + "01" + "00" + "000003e8"));
            Assert.AreEqual((false, ShopCurrency.XuLock, ShopCurrency.Xu, 1000u), (i.On(ProfileAction.Rename), i.Currency(ProfileAction.Rename),
                i.Currency(ProfileAction.Look), i.Price(ProfileAction.Look)));

            ProfileDone d = ProfileMessages.Done(Hex(Done));
            Assert.AreEqual((ProfileAction.Rename, "TenMoi01"), (d.Action, d.Name));
            CollectionAssert.AreEqual(new byte[] { 0, 2, 1, 3, 5, 1 }, d.Appearance);
            Appearance a = d.ToAppearance();
            Assert.AreEqual((0, 2, 1, 3, 5, 1), (a.gender, a.face, a.hair, a.skin, a.hairTint, a.element));
            Assert.AreEqual("TenMoi01", ProfileMessages.Done(Hex(Done + "ff")).Name, "byte thêm của server mới hơn bỏ qua");
        }

        [Test]
        public void Names_are_checked_like_at_character_creation_and_must_change()
        {
            Assert.AreEqual(ProfileError.None, ProfileRules.CheckName("TenMoi01", "TenCu"));
            Assert.AreEqual(ProfileError.None, ProfileRules.CheckName(" TenMoi01 ", "TenCu"), "dấu cách hai đầu bỏ");
            Assert.AreEqual(ProfileError.NameEmpty, ProfileRules.CheckName("", "TenCu"));
            Assert.AreEqual(ProfileError.NameLength, ProfileRules.CheckName("Abcd", "TenCu"));
            Assert.AreEqual(ProfileError.NameLength, ProfileRules.CheckName(new string('a', AccountSpec.CharacterMax + 1), "TenCu"));
            Assert.AreEqual(ProfileError.None, ProfileRules.CheckName(new string('a', AccountSpec.CharacterMax), "TenCu"));
            Assert.AreEqual(ProfileError.NameChars, ProfileRules.CheckName("Tên Mới", "TenCu"));
            Assert.AreEqual(ProfileError.NameChars, ProfileRules.CheckName("Ten_Moi", "TenCu"));
            Assert.AreEqual(ProfileError.SameName, ProfileRules.CheckName("TenCu1", "TenCu1"));
            Assert.AreEqual(ProfileError.None, ProfileRules.CheckName("tencu1", "TenCu1"), "đổi hoa/thường vẫn là đổi tên");
            foreach (ProfileError e in Enum.GetValues(typeof(ProfileError)))
                Assert.AreEqual(e == ProfileError.None, ProfileErrorText.Of(e).Length == 0, e.ToString());
        }

        [Test]
        public void Paying_needs_the_feature_on_and_enough_of_the_chosen_currency()
        {
            var info = new ProfileInfo { RenameOn = true, RenamePrice = 100, LookOn = false, LookPrice = 50 };
            var rich = new ProfileWallet(0, 0, 1000);
            Assert.AreEqual(ProfileError.Off, ProfileRules.CheckPay(null, ProfileAction.Rename, rich), "chưa có giá");
            Assert.AreEqual(ProfileError.None, ProfileRules.CheckPay(info, ProfileAction.Rename, new ProfileWallet(0, 0, 100)));
            Assert.AreEqual(ProfileError.NotEnoughKim, ProfileRules.CheckPay(info, ProfileAction.Rename, new ProfileWallet(5000, 5000, 99)));
            Assert.AreEqual(ProfileError.Off, ProfileRules.CheckPay(info, ProfileAction.Look, rich));
        }

        [Test]
        public void A_xu_or_xu_lock_price_uses_that_balance_and_name()
        {
            var info = new ProfileInfo
                { RenameOn = true, RenameCurrency = ShopCurrency.XuLock, RenamePrice = 20_000, LookOn = true, LookCurrency = ShopCurrency.Xu, LookPrice = 50_000 };
            Assert.AreEqual(ProfileError.None, ProfileRules.CheckPay(info, ProfileAction.Rename, new ProfileWallet(0, 20_000, 0)));
            Assert.AreEqual(ProfileError.NotEnoughXuLock, ProfileRules.CheckPay(info, ProfileAction.Rename, new ProfileWallet(99_999, 19_999, 99_999)));
            Assert.AreEqual(ProfileError.None, ProfileRules.CheckPay(info, ProfileAction.Look, new ProfileWallet(50_000, 0, 0)));
            Assert.AreEqual(ProfileError.NotEnoughXu, ProfileRules.CheckPay(info, ProfileAction.Look, new ProfileWallet(49_999, 99_999, 99_999)));
            Assert.AreEqual(L.T("common.currency.xu_locked"), ProfileRules.CurrencyName(info.Currency(ProfileAction.Rename)));
            Assert.AreEqual(L.T("common.currency.xu"), ProfileRules.CurrencyName(info.Currency(ProfileAction.Look)));
            Assert.AreEqual(L.T("common.currency.kim"), ProfileRules.CurrencyName(ShopCurrency.Kim));
            Assert.AreEqual(19_999, new ProfileWallet(1, 19_999, 3).Of(ShopCurrency.XuLock));
        }

        [Test]
        public void Remote_profile_asks_waits_and_treats_a_late_notice_as_a_refusal()
        {
            var router = new PacketRouter();
            var sent = new List<string>();
            double now = 0;
            var p = new RemoteProfile(router, (op, body) => { sent.Add(op + " " + HexOf(body)); return true; }, () => now);
            int infos = 0;
            ProfileDone done = null;
            p.InfoChanged += () => infos++;
            p.Done += d => done = d;

            Assert.IsFalse(p.Asking);
            Assert.IsTrue(p.Ask());
            Assert.IsNull(p.Info);
            Assert.IsTrue(p.Asking);
            router.Dispatch(new Frame(Opcodes.S2C.ProfileInfo, Hex(Info)));
            Assert.AreEqual((1, 100u), (infos, p.Info.RenamePrice));
            Assert.IsFalse(p.Asking);
            Assert.IsTrue(p.Ask());
            Assert.IsNull(p.Info, "mỗi lần mở cửa sổ hỏi lại giá");

            Assert.IsTrue(p.Rename("TenMoi01"));
            Assert.IsTrue(p.Waiting);
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Tên đã có người dùng").ToArray()));
            now = ProfileSpec.RejectWait / 2;
            Assert.IsTrue(p.Waiting, "Notice có thể là của việc khác: chờ thêm");
            now = ProfileSpec.RejectWait + 0.01;
            Assert.IsFalse(p.Waiting, "ProfileDone không về: Notice là lời từ chối");

            Assert.IsTrue(p.Look(new Appearance { face = 2, hair = 1, skin = 3, hairTint = 5 }));
            Assert.IsTrue(p.Waiting);
            router.Dispatch(new Frame(Opcodes.S2C.ProfileDone, Hex(Done)));
            Assert.IsFalse(p.Waiting);
            Assert.AreEqual("TenMoi01", done.Name);
            CollectionAssert.AreEqual(new[]
            {
                $"{Opcodes.C2S.Profile} {Ask}", $"{Opcodes.C2S.Profile} {Ask}", $"{Opcodes.C2S.Profile} {Rename}", $"{Opcodes.C2S.Profile} {Look}",
            }, sent);

            // Hết giờ chờ mà server im lặng: thôi chờ, bấm lại được.
            Assert.IsTrue(p.Rename("TenMoi01"));
            Assert.IsTrue(p.Waiting);
            p.Cancel();
            Assert.IsFalse(p.Waiting);

            // Mất kết nối lúc đang hỏi giá: không còn "đang hỏi", cửa sổ được báo để vẽ lại.
            Assert.IsTrue(p.Ask());
            infos = 0;
            p.Reset();
            Assert.IsNull(p.Info);
            Assert.AreEqual((false, 1), (p.Asking, infos));
            Assert.AreEqual((340, 340, 341), (Opcodes.C2S.Profile, Opcodes.S2C.ProfileInfo, Opcodes.S2C.ProfileDone));
        }
    }
}
