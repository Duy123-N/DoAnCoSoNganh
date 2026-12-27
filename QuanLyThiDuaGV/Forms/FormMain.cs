using System;
using System.Drawing;
using System.Windows.Forms;
using QLThiDuaGiaoVien.Data;

namespace QLThiDuaGiaoVien.Forms
{
    /// <summary>
    /// Màn hình chính (Dashboard): Chứa menu bên trái, thanh tiêu đề, thanh trạng thái và vùng hiển thị các Form chức năng con.
    /// </summary>
    public class FormMain : Form
    {
        // Các khung giao diện chính (Sidebar trái, Header trên, Content ở giữa, StatusBar dưới cùng)
        private Panel panelSidebar = null!;
        private Panel panelHeader = null!;
        private Panel panelContent = null!;
        private StatusStrip statusStrip = null!;
        private ToolStripStatusLabel statusUser = null!;
        private ToolStripStatusLabel statusDb = null!;
        private ToolStripStatusLabel statusClock = null!;

        // Các nút điều hướng trên Sidebar
        private Button btnMenuGiaoVien = null!;
        private Button btnMenuToChuyenMon = null!;
        private Button btnMenuDanhHieu = null!;
        private Button btnMenuKhenThuong = null!;
        private Button btnMenuThongKe = null!;
        private Button btnMenuDangXuat = null!;

        // Lưu tham chiếu Form con đang mở và nút menu đang được chọn để tô sáng / giải phóng đúng cách
        private Form? currentChildForm = null;
        private Button? currentActiveButton = null;

        /// <summary>
        /// Hàm dựng FormMain: Khởi tạo giao diện và mở sẵn màn hình Bảng Vàng Khen Thưởng.
        /// </summary>
        public FormMain()
        {
            InitializeComponent();
            // Mở màn hình Khen Thưởng mặc định hoặc Giáo viên
            OpenChildForm(new FormKhenThuong(), btnMenuKhenThuong);
        }

        /// <summary>
        /// Thiết kế bố cục Sidebar, Header, StatusStrip và Content Panel cho cửa sổ chính.
        /// </summary>
        private void InitializeComponent()
        {
            this.Text = "Hệ Thống Quản Lý Thi Đua Khen Thưởng Giáo Viên Tiểu Học";
            this.Size = new Size(1300, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(1100, 700);
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            this.BackColor = Color.FromArgb(244, 250, 251);
            this.Shown += (s, e) => { this.Activate(); this.BringToFront(); };

            // ================== SIDEBAR (MENU TRÁI XANH NGỌC LAM HIỆN ĐẠI) ==================
            panelSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 250,
                BackColor = Color.FromArgb(21, 94, 117) // Màu xanh ngọc lam hiện đại
            };

            // Tiêu đề trường học trên Sidebar
            Panel panelLogo = new Panel
            {
                Dock = DockStyle.Top,
                Height = 115,
                BackColor = Color.FromArgb(14, 74, 92)
            };

            Label lblLogoTitle = new Label
            {
                Text = "🏫 🌿 TRƯỜNG TIỂU HỌC 🌸",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(253, 224, 71), // Vàng huy chương
                Dock = DockStyle.Top,
                Height = 40,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblLogoSub = new Label
            {
                Text = "🌻 VƯỜN ƯƠM TRI THỨC & THI ĐUA 🌼",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(186, 230, 253), // Xanh trời nhạt
                Dock = DockStyle.Top,
                Height = 25,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblLogoMotto = new Label
            {
                Text = "🌱 Hoa thơm quả ngọt - Thầy tận tâm trò chăm ngoan 🌷",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(207, 250, 254),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Panel ribbonLogo = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 4,
                BackColor = Color.FromArgb(245, 158, 11)
            };

            panelLogo.Controls.Add(lblLogoMotto);
            panelLogo.Controls.Add(lblLogoSub);
            panelLogo.Controls.Add(lblLogoTitle);
            panelLogo.Controls.Add(ribbonLogo);

            // Tạo các nút Menu thân thiện tràn ngập hoa cỏ
            btnMenuKhenThuong = CreateMenuButton("🏆 🌟  Bảng Vàng Khen Thưởng", 120);
            btnMenuGiaoVien = CreateMenuButton("👩‍🏫 🌸  Hồ Sơ Thầy Cô Giáo", 177);
            btnMenuToChuyenMon = CreateMenuButton("🏫 🌿  Khối & Tổ Chuyên Môn", 234);
            btnMenuDanhHieu = CreateMenuButton("🎖️ 🌻  Danh Hiệu Thi Đua", 291);
            btnMenuThongKe = CreateMenuButton("📊 🍀  Báo Cáo & Vườn Thi Đua", 348);

            btnMenuDangXuat = new Button
            {
                Text = "🚪 🍃  Đăng Xuất Khỏi Hệ Thống",
                Dock = DockStyle.Bottom,
                Height = 52,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(190, 18, 60), // Đỏ thẫm hài hòa
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(22, 0, 0, 0)
            };
            btnMenuDangXuat.FlatAppearance.BorderSize = 0;
            btnMenuDangXuat.Click += BtnMenuDangXuat_Click;

            // Gắn sự kiện click
            btnMenuKhenThuong.Click += (s, e) => OpenChildForm(new FormKhenThuong(), btnMenuKhenThuong);
            btnMenuGiaoVien.Click += (s, e) => OpenChildForm(new FormGiaoVien(), btnMenuGiaoVien);
            btnMenuToChuyenMon.Click += (s, e) => OpenChildForm(new FormToChuyenMon(), btnMenuToChuyenMon);
            btnMenuDanhHieu.Click += (s, e) => OpenChildForm(new FormDanhHieu(), btnMenuDanhHieu);
            btnMenuThongKe.Click += (s, e) => OpenChildForm(new FormThongKe(), btnMenuThongKe);

            panelSidebar.Controls.Add(btnMenuThongKe);
            panelSidebar.Controls.Add(btnMenuDanhHieu);
            panelSidebar.Controls.Add(btnMenuToChuyenMon);
            panelSidebar.Controls.Add(btnMenuGiaoVien);
            panelSidebar.Controls.Add(btnMenuKhenThuong);
            panelSidebar.Controls.Add(panelLogo);
            panelSidebar.Controls.Add(btnMenuDangXuat);

            // ================== HEADER TRÊN CÙNG ==================
            panelHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.White
            };

            Panel headerBorderBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 2,
                BackColor = Color.FromArgb(213, 231, 235)
            };

            Panel pnlHeaderTitles = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 10, 0, 0) };

            Label lblHeaderTitle = new Label
            {
                Text = "🌿 🏫 TRƯỜNG TIỂU HỌC — HỆ THỐNG THI ĐUA KHEN THƯỞNG CÁN BỘ & GIÁO VIÊN 🌸",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 94, 117),
                Dock = DockStyle.Top,
                Height = 28
            };

            Label lblHeaderSlogan = new Label
            {
                Text = "🌷 \"Mỗi ngày đến trường là một ngày vui\" — Hoa thơm dâng Thầy Cô, điểm mười tặng Cha Mẹ 🌻 🍀",
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                ForeColor = Color.FromArgb(14, 116, 144), // Xanh ngọc lam dịu mắt
                Dock = DockStyle.Top,
                Height = 22
            };

            pnlHeaderTitles.Controls.Add(lblHeaderSlogan);
            pnlHeaderTitles.Controls.Add(lblHeaderTitle);

            // Khung thẻ người dùng góc phải
            Panel pnlUserCard = new Panel
            {
                Dock = DockStyle.Right,
                Width = 400,
                Padding = new Padding(10, 14, 20, 10)
            };

            Label lblUserInfo = new Label
            {
                Text = $"🌸 Thầy/Cô: {Session.HoTen}  |  Vai trò: {Session.Quyen}  🌿 🟢",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(8, 145, 178),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };

            pnlUserCard.Controls.Add(lblUserInfo);

            panelHeader.Controls.Add(pnlHeaderTitles);
            panelHeader.Controls.Add(pnlUserCard);
            panelHeader.Controls.Add(headerBorderBottom);

            // ================== STATUS BAR ==================
            statusStrip = new StatusStrip
            {
                BackColor = Color.FromArgb(242, 249, 250),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };

            statusUser = new ToolStripStatusLabel($"🏫 Trường Tiểu Học  |  👤 Người dùng: {Session.HoTen} ({Session.Quyen}) | ")
            {
                ForeColor = Color.FromArgb(21, 94, 117)
            };

            statusDb = new ToolStripStatusLabel("🟢 CSDL: SQL Server (LocalDB) - Đang kết nối ổn định | ")
            {
                ForeColor = Color.FromArgb(13, 148, 136),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            statusClock = new ToolStripStatusLabel(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"))
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(91, 122, 132)
            };

            statusStrip.Items.AddRange(new ToolStripItem[] { statusUser, statusDb, statusClock });

            // Đồng hồ cập nhật thời gian
            System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1000 };
            timer.Tick += (s, e) => statusClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            timer.Start();

            // ================== CONTENT PANEL ==================
            panelContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 250, 251)
            };

            this.Controls.Add(panelContent);
            this.Controls.Add(panelHeader);
            this.Controls.Add(panelSidebar);
            this.Controls.Add(statusStrip);
        }

        /// <summary>
        /// Tạo nút menu chuẩn cho thanh Sidebar kèm hiệu ứng đổi màu khi di chuột (hover).
        /// </summary>
        private Button CreateMenuButton(string text, int topY)
        {
            Button btn = new Button
            {
                Text = text,
                Location = new Point(0, topY),
                Size = new Size(250, 52),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(236, 254, 255),
                BackColor = Color.FromArgb(21, 94, 117),
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(22, 0, 0, 0)
            };
            btn.FlatAppearance.BorderSize = 0;

            // Đổi màu nền nhẹ khi rê chuột vào (chỉ áp dụng nếu không phải nút đang active)
            btn.MouseEnter += (s, e) =>
            {
                if (btn != currentActiveButton)
                    btn.BackColor = Color.FromArgb(25, 109, 135);
            };

            btn.MouseLeave += (s, e) =>
            {
                if (btn != currentActiveButton)
                    btn.BackColor = Color.FromArgb(21, 94, 117);
            };

            return btn;
        }

        /// <summary>
        /// Đánh dấu (tô sáng màu xanh ngọc lam sáng) nút menu đang được chọn và trả lại màu mặc định cho nút trước đó.
        /// </summary>
        private void HighlightButton(Button btn)
        {
            if (currentActiveButton != null)
            {
                currentActiveButton.BackColor = Color.FromArgb(21, 94, 117);
                currentActiveButton.ForeColor = Color.FromArgb(236, 254, 255);
                currentActiveButton.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            }

            currentActiveButton = btn;
            currentActiveButton.BackColor = Color.FromArgb(8, 145, 178); // Xanh cyan sáng nổi bật
            currentActiveButton.ForeColor = Color.White;
            currentActiveButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        }

        /// <summary>
        /// Nạp Form con vào panelContent mà không mở nhiều cửa sổ rời rạc
        /// </summary>
        private void OpenChildForm(Form childForm, Button menuButton)
        {
            // Đóng và giải phóng Form con cũ trước khi nhúng Form con mới để tránh rò rỉ bộ nhớ
            if (currentChildForm != null)
            {
                currentChildForm.Close();
                currentChildForm.Dispose();
            }

            HighlightButton(menuButton);

            // Chuyển childForm thành control con (TopLevel = false) để nhúng vừa khít vào panelContent
            currentChildForm = childForm;
            childForm.TopLevel = false;
            childForm.FormBorderStyle = FormBorderStyle.None;
            childForm.Dock = DockStyle.Fill;

            panelContent.Controls.Clear();
            panelContent.Controls.Add(childForm);
            panelContent.Tag = childForm;

            childForm.BringToFront();
            childForm.Show();
        }

        /// <summary>
        /// Xử lý nút Đăng xuất: xác nhận người dùng, xóa Session và quay lại FormLogin.
        /// </summary>
        private void BtnMenuDangXuat_Click(object? sender, EventArgs e)
        {
            if (UIHelper.Confirm("Bạn có muốn đăng xuất khỏi hệ thống không?"))
            {
                Session.Clear();
                this.Hide();
                FormLogin login = new FormLogin();
                login.Show();
            }
        }
    }
}
