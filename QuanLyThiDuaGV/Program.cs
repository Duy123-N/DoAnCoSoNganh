// Khai báo thư viện hệ thống, WinForms và thư mục chứa các màn hình (Forms)
using System;
using System.Windows.Forms;
using QLThiDuaGiaoVien.Forms;

namespace QLThiDuaGiaoVien
{
    /// <summary>
    /// Lớp Program: Chứa hàm Main làm điểm khởi đầu khi chạy ứng dụng Windows Forms.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Điểm khởi đầu chính của ứng dụng.
        /// </summary>
        [STAThread] // Bắt buộc cho WinForms để hỗ trợ giao diện đồ họa, Clipboard và hộp thoại hệ thống (COM STA)
        static void Main()
        {
            // Khởi tạo cấu hình hiển thị chuẩn (High DPI, font chữ mặc định, Visual Styles)
            ApplicationConfiguration.Initialize();
            // Khởi chạy ứng dụng từ màn hình Đăng nhập (FormLogin)
            Application.Run(new FormLogin());
        }
    }
}
