namespace Games.Core.Net
{
    /// <summary>
    /// Vì sao kết nối đóng. Chỉ <see cref="Transport"/> được tự nối lại (games/README.md#kết-nối-lại): server đã nói lý do
    /// (<see cref="Server"/>) thì nối lại sẽ đánh nhau với máy kia hay bị từ chối lần nữa.
    /// </summary>
    public enum CloseCause
    {
        /// <summary>Chưa đóng.</summary>
        None,

        /// <summary>Đứt mạng: server đóng không kèm câu báo (hết giờ chờ của server), socket lỗi, gửi lỗi, gói giữ kết nối hay
        /// gói thử không được trả lời, hết giờ khi nối.</summary>
        Transport,

        /// <summary>Server đóng kèm câu báo: gói Error (khoá tài khoản, sai phiên bản, server đầy, gửi quá nhanh) hay Kicked
        /// (vào game ở nơi khác, quản trị viên đẩy ra).</summary>
        Server,

        /// <summary>Gói từ server sai khung: nối lại cũng gặp lại.</summary>
        Protocol,

        /// <summary>Client tự đóng (đăng xuất, đổi chế độ, thoát game).</summary>
        Client,
    }
}
