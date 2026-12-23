using System;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Shop;

namespace Games.Core.Profile
{
    /// <summary>Việc của gói Profile (C2S 340), giữ đúng số trên gói.</summary>
    public enum ProfileAction : byte
    {
        /// <summary>Hỏi giá và bật/tắt.</summary>
        Info = 0,
        Rename = 1,
        Look = 2,
    }

    /// <summary>Giá và bật/tắt của Đổi tên, Ngoại hình (ProfileInfo, S2C 340); loại tiền do quản trị chọn (Xu, Xu khóa, Kim).</summary>
    public sealed class ProfileInfo
    {
        public bool RenameOn;
        public ShopCurrency RenameCurrency = ShopCurrency.Kim;
        public uint RenamePrice;
        public bool LookOn;
        public ShopCurrency LookCurrency = ShopCurrency.Kim;
        public uint LookPrice;

        public bool On(ProfileAction action) => action == ProfileAction.Rename ? RenameOn : action == ProfileAction.Look && LookOn;

        public uint Price(ProfileAction action) => action == ProfileAction.Rename ? RenamePrice : action == ProfileAction.Look ? LookPrice : 0;

        public ShopCurrency Currency(ProfileAction action) => action == ProfileAction.Look ? LookCurrency : RenameCurrency;
    }

    /// <summary>Đổi xong (ProfileDone, S2C 341): việc vừa làm, tên và ngoại hình mới của nhân vật.</summary>
    public sealed class ProfileDone
    {
        public ProfileAction Action;
        public string Name = "";
        /// <summary>Như <see cref="CharacterBlock.Appearance"/>: giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ.</summary>
        public byte[] Appearance = new byte[CharacterBlock.Choices];

        public Appearance ToAppearance()
        {
            byte[] a = Appearance;
            return new Appearance { gender = a[0], face = a[1], hair = a[2], skin = a[3], hairTint = a[4], element = a[5] };
        }
    }

    /// <summary>Gói Đổi tên, Ngoại hình (opcode 340, 341; game gốc 1.2.1: menu Nhân vật › Đổi tên <c>com.g.r.sqm</c>, Ngoại hình
    /// <c>com.g.r.sqa</c>). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class ProfileMessages
    {
        /// <summary>Profile việc 0: hỏi giá.</summary>
        public static byte[] Ask() => new PacketWriter().U8((byte)ProfileAction.Info).ToArray();

        /// <summary>Profile việc 1: <c>str tên mới</c>.</summary>
        public static byte[] Rename(string name) => new PacketWriter().U8((byte)ProfileAction.Rename).Str(name ?? "").ToArray();

        /// <summary>Profile việc 2: <c>u8 khuôn mặt, u8 kiểu tóc, u8 màu da, u8 màu tóc</c> (giới tính và hệ không đổi được).</summary>
        public static byte[] Look(int face, int hair, int skin, int hairColor) =>
            new PacketWriter().U8((byte)ProfileAction.Look).U8(Byte(face)).U8(Byte(hair)).U8(Byte(skin)).U8(Byte(hairColor)).ToArray();

        public static byte[] Look(Appearance a) => Look(a.face, a.hair, a.skin, a.hairTint);

        static int Byte(int v) => Math.Max(0, Math.Min(byte.MaxValue, v));

        /// <summary>ProfileInfo: <c>u8 đổi tên bật, u8 loại tiền, u32 giá, u8 ngoại hình bật, u8 loại tiền, u32 giá</c>; loại tiền như gói Shop
        /// (0 Xu, 1 Xu khóa, 2 Kim). Byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static ProfileInfo Info(byte[] payload)
        {
            var r = new PacketReader(payload);
            return new ProfileInfo
            {
                RenameOn = r.U8() != 0, RenameCurrency = (ShopCurrency)r.U8(), RenamePrice = r.U32(),
                LookOn = r.U8() != 0, LookCurrency = (ShopCurrency)r.U8(), LookPrice = r.U32(),
            };
        }

        /// <summary>ProfileDone: <c>u8 việc, str tên, u8×6 ngoại hình</c>. Byte thêm phía sau bỏ qua.</summary>
        public static ProfileDone Done(byte[] payload)
        {
            var r = new PacketReader(payload);
            return new ProfileDone { Action = (ProfileAction)r.U8(), Name = r.Str(), Appearance = r.Raw(CharacterBlock.Choices) };
        }
    }
}
