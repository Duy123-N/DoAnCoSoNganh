namespace QLThiDuaGiaoVien.Data
{
    /// <summary>
    /// Lưu thông tin phiên đăng nhập của người dùng hiện tại trong suốt thời gian chạy ứng dụng
    /// </summary>
    public static class Session
    {
        // Tên tài khoản đăng nhập (lấy từ cột TaiKhoan trong bảng NguoiDung)
        public static string TaiKhoan { get; set; } = string.Empty;
        // Họ và tên hiển thị trên thanh tiêu đề và thanh trạng thái
        public static string HoTen { get; set; } = string.Empty;
        // Quyền hạn người dùng (ví dụ: Admin hoặc Giáo viên)
        public static string Quyen { get; set; } = string.Empty;

        // Thuộc tính kiểm tra nhanh tài khoản hiện tại có phải quyền Admin hay không (không phân biệt hoa/thường)
        public static bool IsAdmin => string.Equals(Quyen, "Admin", System.StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Xóa toàn bộ thông tin phiên đăng nhập khi người dùng đăng xuất
        /// </summary>
        public static void Clear()
        {
            TaiKhoan = string.Empty;
            HoTen = string.Empty;
            Quyen = string.Empty;
        }
    }
}
