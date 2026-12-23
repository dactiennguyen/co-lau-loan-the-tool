namespace Games.Core.Profile
{
    // Đổi tên, Ngoại hình (game gốc 1.2.1 com.g.r.sqm, com.g.r.sqa); trả bằng loại tiền quản trị chọn (Xu, Xu khóa, Kim), không có lựa chọn Thẻ của game gốc.
    public static class ProfileSpec
    {
        /// <summary>Giây chờ thêm sau Notice đầu tiên trong lúc chờ ProfileDone: quá hạn thì coi Notice là lời từ chối (như
        /// <c>CraftSpec.RejectWait</c>).</summary>
        public const float RejectWait = 0.75f;
    }
}
