using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using QLThiDuaGiaoVien.Data;

namespace QLThiDuaGiaoVien.Forms
{
    /// <summary>
    /// Màn hình Đăng nhập: Kiểm tra tài khoản/mật khẩu từ bảng NguoiDung trước khi mở FormMain.
    /// </summary>
    public class FormLogin : Form
    {
        // Các ô nhập liệu và nhãn thông báo trên giao diện đăng nhập
        private TextBox txtTaiKhoan = null!;
        private TextBox txtMatKhau = null!;
        private CheckBox chkHienMatKhau = null!;
        private Label lblThongBao = null!;

        /// <summary>
        /// Hàm dựng: Khởi tạo toàn bộ thành phần giao diện màn hình đăng nhập.
        /// </summary>
        public FormLogin()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Thiết kế giao diện (Header trường học, ô nhập tài khoản/mật khẩu, nút Đăng nhập & Thoát).
        /// </summary>
        private void InitializeComponent()
        {
            this.Text = "Đăng Nhập - Quản Lý Thi Đua Khen Thưởng Giáo Viên";
            this.Size = new Size(500, 480);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(244, 250, 251);
            this.Font = new Font("Segoe UI", 10F);

            // 1. Header trường học màu xanh ngọc lam sáng sủa
            Panel panelHeader = new Panel { Dock = DockStyle.Top, Height = 115, BackColor = Color.FromArgb(21, 94, 117) };

            Label lblSchool = new Label
            {
                Text = "🌸 🏫 TRƯỜNG TIỂU HỌC THÂN YÊU 🌿",
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(253, 224, 71), // Vàng huy chương nổi bật
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 38
            };

            Label lblTitle = new Label
            {
                Text = "🌻 CỔNG THI ĐUA KHEN THƯỞNG THẦY CÔ & TRÒ NHỎ 🌼",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 28
            };

            Label lblMotto = new Label
            {
                Text = "🌷 \"Trường học thân thiện — Học sinh tích cực — Thầy cô tận tâm\" 🍃",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(186, 230, 253), // Xanh trời nhạt dịu mắt
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };

            Panel ribbonLogin = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 3,
                BackColor = Color.FromArgb(245, 158, 11)
            };

            panelHeader.Controls.Add(lblMotto);
            panelHeader.Controls.Add(lblTitle);
            panelHeader.Controls.Add(lblSchool);
            panelHeader.Controls.Add(ribbonLogin);

            // 2. Body
            Panel panelBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(40, 20, 40, 20) };

            Label lblUser = new Label { Text = "👤 Tên đăng nhập:", Location = new Point(45, 18), Size = new Size(180, 25), Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = Color.FromArgb(21, 94, 117) };
            txtTaiKhoan = new TextBox { Location = new Point(45, 45), Size = new Size(390, 30), Text = "admin" };

            Label lblPass = new Label { Text = "🔑 Mật khẩu bảo mật:", Location = new Point(45, 88), Size = new Size(180, 25), Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = Color.FromArgb(21, 94, 117) };
            txtMatKhau = new TextBox { Location = new Point(45, 115), Size = new Size(390, 30), PasswordChar = '●', Text = "admin123" };

            chkHienMatKhau = new CheckBox { Text = "Hiển thị mật khẩu", Location = new Point(45, 153), Size = new Size(200, 25), Cursor = Cursors.Hand };
            chkHienMatKhau.CheckedChanged += (s, e) => txtMatKhau.PasswordChar = chkHienMatKhau.Checked ? '\0' : '●';

            lblThongBao = new Label { Location = new Point(45, 182), Size = new Size(390, 24), ForeColor = Color.FromArgb(190, 18, 60), Font = new Font("Segoe UI", 9F, FontStyle.Italic) };

            Button btnDangNhap = UIHelper.CreateButton("🔐 ĐĂNG NHẬP", Color.FromArgb(13, 148, 136), new Point(45, 212), new Size(185, 44), BtnDangNhap_Click);
            Button btnThoat = UIHelper.CreateButton("❌ THOÁT", Color.FromArgb(100, 116, 139), new Point(250, 212), new Size(185, 44), (s, e) => Application.Exit());

            Label lblHint = new Label
            {
                Text = "Tài khoản mẫu: admin / admin123 | giaovien / 123456",
                Location = new Point(45, 275),
                Size = new Size(390, 25),
                ForeColor = Color.FromArgb(91, 122, 132),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleCenter
            };

            panelBody.Controls.AddRange(new Control[] { lblUser, txtTaiKhoan, lblPass, txtMatKhau, chkHienMatKhau, lblThongBao, btnDangNhap, btnThoat, lblHint });

            this.Controls.Add(panelBody);
            this.Controls.Add(panelHeader);
            // Gắn nút Đăng nhập làm nút mặc định khi nhấn phím Enter
            this.AcceptButton = btnDangNhap;
            // Đưa cửa sổ lên trên cùng và kích hoạt focus ngay khi hiển thị
            this.Shown += (s, e) => { this.Activate(); this.BringToFront(); };
        }

        /// <summary>
        /// Xử lý sự kiện nhấn nút Đăng nhập: kiểm tra rỗng, truy vấn CSDL và lưu Session.
        /// </summary>
        private void BtnDangNhap_Click(object? sender, EventArgs e)
        {
            string taiKhoan = txtTaiKhoan.Text.Trim();
            string matKhau = txtMatKhau.Text.Trim();

            // Kiểm tra người dùng đã nhập đủ tên đăng nhập và mật khẩu chưa
            if (string.IsNullOrEmpty(taiKhoan) || string.IsNullOrEmpty(matKhau))
            {
                lblThongBao.Text = "Vui lòng nhập đầy đủ tài khoản và mật khẩu!";
                return;
            }

            try
            {
                // Truy vấn có tham số (@TaiKhoan, @MatKhau) để chống tấn công SQL Injection
                string sql = "SELECT TaiKhoan, MatKhau, HoTen, Quyen FROM NguoiDung WHERE TaiKhoan = @TaiKhoan AND MatKhau = @MatKhau";
                DataTable dt = DatabaseHelper.ExecuteQuery(sql,
                    DatabaseHelper.Param("@TaiKhoan", taiKhoan),
                    DatabaseHelper.Param("@MatKhau", matKhau));

                if (dt.Rows.Count > 0)
                {
                    // Lưu thông tin tài khoản đăng nhập thành công vào lớp Session dùng chung
                    DataRow row = dt.Rows[0];
                    Session.TaiKhoan = row["TaiKhoan"].ToString() ?? "";
                    Session.HoTen = row["HoTen"].ToString() ?? "";
                    Session.Quyen = row["Quyen"].ToString() ?? "";

                    UIHelper.MsgSuccess($"Đăng nhập thành công!\nXin chào: {Session.HoTen} ({Session.Quyen})");

                    // Ẩn FormLogin và mở giao diện chính FormMain; khi đóng FormMain sẽ đóng luôn ứng dụng
                    this.Hide();
                    FormMain formMain = new FormMain();
                    formMain.FormClosed += (s, args) => this.Close();
                    formMain.Show();
                }
                else
                {
                    // Sai tài khoản hoặc mật khẩu -> báo lỗi và xóa ô mật khẩu để nhập lại
                    lblThongBao.Text = "Tài khoản hoặc mật khẩu không chính xác!";
                    txtMatKhau.Clear();
                    txtMatKhau.Focus();
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi kết nối cơ sở dữ liệu: " + ex.Message);
            }
        }
    }
}
