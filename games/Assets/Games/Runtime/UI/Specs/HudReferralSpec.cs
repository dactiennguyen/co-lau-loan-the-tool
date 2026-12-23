namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#tab-giới-thiệu: tab riêng của bản làm lại, ghép từ máng, nhãn, ô nhập, dòng của tab Giftcode.
    public static class HudReferralSpec
    {
        public const float PadX = 24, PlateW = 210;
        public const float NoteSize = 14, CodeSize = 24, NameSize = 20, RowSize = 16;
        /// <summary>Máng của mình: mã, lời thưởng, rồi người giới thiệu hay ô nhập mã.</summary>
        public const float MineY = 14, CodeY = 54, BoxH = 48, GainY = 112, NoteH = 40, InviterY = 172, EnterY = 214, BonusY = 246, OnceY = 272, ConfirmY = 304;
        public const float CopyW = 100, CopyPad = 7, ButtonH = 34, ConfirmW = 140;
        /// <summary>Mã 6 chữ; ô nhận dài hơn để dán mã lẫn dấu cách không mất chữ cuối.</summary>
        public const int CodeLength = 6, InputMax = 16;
        /// <summary>Khi dọc: máng của mình ở trên, máng bạn bè dưới, cao hết trang.</summary>
        public const float MineH = 372, Gap = 12, ListMinH = 260;
        public const float TotalY = 52, RowsY = 78, RowsX = 12, RowH = 44, RowStep = 48;
        /// <summary>Bề ngang tên và cấp trong một dòng; Kim canh phải.</summary>
        public const float NameShare = 0.5f, LevelShare = 0.2f;
    }
}
