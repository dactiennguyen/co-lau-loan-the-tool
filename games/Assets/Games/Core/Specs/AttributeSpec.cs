namespace Games.Core.Specs
{
    // docs/app/hud-windows.md#cộng-điểm-tiềm-năng-comgesqa
    public static class AttributeSpec
    {
        public static readonly string[] Names = { "Cường Lực", "Nội Lực", "Thân Pháp", "Thể Lực" };
        public static readonly int[] MainByElementHalf = { 0, 2, 1, 0 };
        public const int ElementDivisor = 2;
        public const int None = -1;

        public const string Title = "Cộng điểm: ", PointsLine = "Điểm tiềm năng: ", StatLine = "Chỉ số: ", NowLine = "Hiện tại: ";
        public const string AddOne = "Cộng +1", AddMany = "Cộng nhiều", AddManyAsk = "Cộng ";
        public const string NoPoints = "Hết điểm tiềm năng!";
        public const string BadAmount = "Số lượng không chính xác!", BadInput = "Thông tin không chính xác!";
        public const int AddOneAmount = 1;
        public const int AddManyMaxLength = 100;

        public const string Strength = "Cường lực = Tấn công", Inner = "Nội lực = Tấn công", Vitality = "Thể lực = HP";
        public const string AgilityGuard = "Thân pháp = Phòng thủ, chính xác, né tránh, chí mạng";
        public const string AgilityAttack = "Thân pháp = Tấn công, phòng thủ, chính xác, né tránh, chí mạng";
        public const string NoStrength = "Không cần tăng cường lực", NoInner = "Không cần tăng nội lực";
    }
}
