using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using QLThiDuaGiaoVien.Data;

namespace QLThiDuaGiaoVien.Forms
{
    /// <summary>
    /// Màn hình Quản lý Giáo viên: Xem danh sách, tìm kiếm/lọc theo tổ, thêm/sửa/xóa hồ sơ giáo viên.
    /// </summary>
    public class FormGiaoVien : Form
    {
        // Controls nhập liệu thông tin giáo viên
        private TextBox txtMaGV = null!;
        private TextBox txtHoTen = null!;
        private ComboBox cboGioiTinh = null!;
        private TextBox txtNgaySinh = null!;
        private TextBox txtSoDienThoai = null!;
        private TextBox txtEmail = null!;
        private ComboBox cboToChuyenMon = null!;
        private ComboBox cboChucVu = null!;

        // Controls tìm kiếm, lọc theo tổ & bảng hiển thị
        private TextBox txtTimKiem = null!;
        private ComboBox cboLocTo = null!;
        private Label lblTongSo = null!;
        private DataGridView dgvGiaoVien = null!;

        /// <summary>
        /// Hàm dựng FormGiaoVien: khởi tạo giao diện, nạp ComboBox Tổ chuyên môn và tải danh sách giáo viên.
        /// </summary>
        public FormGiaoVien()
        {
            InitializeComponent();
            LoadComboBoxToChuyenMon();
            LoadData();
        }

        /// <summary>
        /// Khởi tạo giao diện gồm Header, vùng nhập liệu hồ sơ giáo viên, thanh lọc và DataGridView.
        /// </summary>
        private void InitializeComponent()
        {
            this.Text = "Quản Lý Giáo Viên Cấp 1";
            this.Size = new Size(1100, 680);
            this.Font = new Font("Segoe UI", 9.5F);
            this.BackColor = Color.FromArgb(244, 250, 251);

            // 1. Tiêu đề xanh ngọc lam hiện đại
            Panel panelTop = UIHelper.CreateHeader("🌸 👩‍🏫 DANH SÁCH & HỒ SƠ THẦY CÔ GIÁO TIỂU HỌC 🌿 🌼", Color.FromArgb(14, 116, 144));

            // 2. Khu vực nhập liệu
            GroupBox gbInput = new GroupBox
            {
                Text = "🌿 📋 Thông Tin Hồ Sơ Thầy Cô Giáo Cấp 1",
                Dock = DockStyle.Top,
                Height = 175,
                Padding = new Padding(15),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 94, 117)
            };

            // Dòng 1
            Label lblMaGV = new Label { Text = "Mã GV (*):", Location = new Point(20, 30), Size = new Size(80, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtMaGV = new TextBox { Location = new Point(105, 27), Size = new Size(130, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblHoTen = new Label { Text = "Họ và tên (*):", Location = new Point(260, 30), Size = new Size(95, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtHoTen = new TextBox { Location = new Point(360, 27), Size = new Size(220, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblGioiTinh = new Label { Text = "Giới tính:", Location = new Point(610, 30), Size = new Size(70, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            cboGioiTinh = new ComboBox { Location = new Point(685, 27), Size = new Size(110, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };
            cboGioiTinh.Items.AddRange(new object[] { "Nữ", "Nam" });
            cboGioiTinh.SelectedIndex = 0;

            Label lblNgaySinh = new Label { Text = "Ngày sinh (*):", Location = new Point(815, 30), Size = new Size(95, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtNgaySinh = new TextBox { Location = new Point(910, 27), Size = new Size(150, 25), PlaceholderText = "dd/MM/yyyy", Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            // Dòng 2
            Label lblSDT = new Label { Text = "Số ĐT:", Location = new Point(20, 75), Size = new Size(80, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtSoDienThoai = new TextBox { Location = new Point(105, 72), Size = new Size(130, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblEmail = new Label { Text = "Email:", Location = new Point(260, 75), Size = new Size(95, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtEmail = new TextBox { Location = new Point(360, 72), Size = new Size(220, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblTo = new Label { Text = "Tổ CM:", Location = new Point(610, 75), Size = new Size(70, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            cboToChuyenMon = new ComboBox { Location = new Point(685, 72), Size = new Size(160, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblChucVu = new Label { Text = "Chức vụ:", Location = new Point(865, 75), Size = new Size(70, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            cboChucVu = new ComboBox { Location = new Point(935, 72), Size = new Size(125, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };
            cboChucVu.Items.AddRange(new object[] { "Giáo viên chủ nhiệm", "Giáo viên bộ môn", "Tổ trưởng chuyên môn", "Phó Hiệu trưởng", "Hiệu trưởng" });
            cboChucVu.SelectedIndex = 0;

            // Nút thao tác Thêm - Sửa - Xóa - Làm mới hài hòa sắc ngọc lam
            Button btnThem = UIHelper.CreateButton("🌱 ➕ Thêm Giáo Viên", Color.FromArgb(13, 148, 136), new Point(20, 120), new Size(155, 38), BtnThem_Click);
            Button btnSua = UIHelper.CreateButton("🌻 ✏️ Sửa Thông Tin", Color.FromArgb(217, 119, 6), new Point(185, 120), new Size(145, 38), BtnSua_Click);
            Button btnXoa = UIHelper.CreateButton("🍂 🗑️ Xóa Hồ Sơ", Color.FromArgb(220, 38, 38), new Point(340, 120), new Size(120, 38), BtnXoa_Click);
            Button btnLamMoi = UIHelper.CreateButton("💧 🔄 Làm Mới Form", Color.FromArgb(2, 132, 199), new Point(470, 120), new Size(145, 38), (s, e) => ResetFields());

            gbInput.Controls.AddRange(new Control[] {
                lblMaGV, txtMaGV, lblHoTen, txtHoTen, lblGioiTinh, cboGioiTinh, lblNgaySinh, txtNgaySinh,
                lblSDT, txtSoDienThoai, lblEmail, txtEmail, lblTo, cboToChuyenMon, lblChucVu, cboChucVu,
                btnThem, btnSua, btnXoa, btnLamMoi
            });

            // 3. Thanh tìm kiếm & lọc
            Panel panelFilter = new Panel { Dock = DockStyle.Top, Height = 55, Padding = new Padding(15, 10, 15, 10), BackColor = Color.FromArgb(234, 245, 247) };
            Label lblTim = new Label { Text = "Tìm kiếm:", Location = new Point(15, 16), Size = new Size(70, 25) };
            txtTimKiem = new TextBox { Location = new Point(90, 13), Size = new Size(220, 25), PlaceholderText = "Nhập Mã GV hoặc Họ tên..." };
            Button btnTimKiem = UIHelper.CreateButton("🔍 Tìm", Color.FromArgb(21, 94, 117), new Point(320, 11), new Size(80, 30), (s, e) => ApplyFilter());

            Label lblLoc = new Label { Text = "Lọc theo tổ:", Location = new Point(430, 16), Size = new Size(85, 25) };
            cboLocTo = new ComboBox { Location = new Point(520, 13), Size = new Size(180, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            cboLocTo.SelectedIndexChanged += (s, e) => ApplyFilter();

            lblTongSo = new Label { Location = new Point(720, 16), Size = new Size(300, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Color.FromArgb(14, 116, 144) };

            panelFilter.Controls.AddRange(new Control[] { lblTim, txtTimKiem, btnTimKiem, lblLoc, cboLocTo, lblTongSo });

            // 4. Bảng danh sách DataGridView
            dgvGiaoVien = UIHelper.CreateDataGridView(Color.FromArgb(8, 145, 178));
            dgvGiaoVien.CellClick += DgvGiaoVien_CellClick;

            this.Controls.Add(dgvGiaoVien);
            this.Controls.Add(panelFilter);
            this.Controls.Add(gbInput);
            this.Controls.Add(panelTop);
        }

        /// <summary>
        /// Tải danh sách Tổ chuyên môn từ CSDL đổ vào ComboBox nhập liệu và ComboBox lọc trên thanh công cụ.
        /// </summary>
        private void LoadComboBoxToChuyenMon()
        {
            try
            {
                DataTable dt = DatabaseHelper.ExecuteQuery("SELECT MaTo, TenTo FROM ToChuyenMon ORDER BY MaTo");

                // ComboBox chọn tổ khi nhập
                cboToChuyenMon.DataSource = dt.Copy();
                cboToChuyenMon.DisplayMember = "TenTo";
                cboToChuyenMon.ValueMember = "MaTo";

                // ComboBox lọc tổ trên toolbar
                DataTable dtFilter = dt.Copy();
                DataRow emptyRow = dtFilter.NewRow();
                emptyRow["MaTo"] = "";
                emptyRow["TenTo"] = "-- Tất cả các tổ --";
                dtFilter.Rows.InsertAt(emptyRow, 0);

                cboLocTo.DataSource = dtFilter;
                cboLocTo.DisplayMember = "TenTo";
                cboLocTo.ValueMember = "MaTo";
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi tải tổ chuyên môn: " + ex.Message);
            }
        }

        /// <summary>
        /// Áp dụng từ khóa tìm kiếm và mã tổ đang chọn để lọc danh sách giáo viên.
        /// </summary>
        private void ApplyFilter()
        {
            string keyword = txtTimKiem.Text.Trim();
            string maTo = cboLocTo.SelectedValue?.ToString() ?? "";
            LoadData(keyword, maTo);
        }

        /// <summary>
        /// Truy vấn bảng GiaoVien (LEFT JOIN ToChuyenMon) theo bộ lọc và hiển thị lên DataGridView.
        /// </summary>
        private void LoadData(string keyword = "", string maTo = "")
        {
            try
            {
                string sql = @"SELECT ROW_NUMBER() OVER (ORDER BY gv.MaGV) AS [STT],
                                      gv.MaGV AS [Mã GV], 
                                      gv.HoTen AS [Họ và Tên], 
                                      gv.GioiTinh AS [Giới Tính], 
                                      CONVERT(VARCHAR(10), gv.NgaySinh, 103) AS [Ngày Sinh],
                                      DATEDIFF(YEAR, gv.NgaySinh, GETDATE()) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, gv.NgaySinh, GETDATE()), gv.NgaySinh) > GETDATE() THEN 1 ELSE 0 END AS [Tuổi], 
                                      gv.SoDienThoai AS [Số ĐT], 
                                      gv.Email AS [Email], 
                                      tcm.TenTo AS [Tổ Chuyên Môn], 
                                      gv.ChucVu AS [Chức Vụ],
                                      gv.MaTo
                               FROM GiaoVien gv
                               LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                               WHERE (@Keyword IS NULL OR @Keyword = '' OR gv.MaGV LIKE @Keyword OR gv.HoTen LIKE @Keyword)
                                 AND (@MaTo IS NULL OR @MaTo = '' OR gv.MaTo = @MaTo)
                               ORDER BY gv.MaGV";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql,
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(keyword) ? "" : $"%{keyword}%"),
                    DatabaseHelper.Param("@MaTo", maTo));

                dgvGiaoVien.DataSource = dt;

                if (dgvGiaoVien.Columns.Contains("MaTo") && dgvGiaoVien.Columns["MaTo"] != null)
                {
                    dgvGiaoVien.Columns["MaTo"]!.Visible = false;
                }

                lblTongSo.Text = $"🌸 👩‍🏫 Tổng số: {dt.Rows.Count} Thầy Cô mẫu mực trong vườn trường 🌿";
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi tải danh sách giáo viên: " + ex.Message);
            }
        }

        /// <summary>
        /// Đổ thông tin giáo viên của dòng được chọn lên form nhập liệu và khóa ô Mã GV (không cho đổi khóa chính khi sửa).
        /// </summary>
        private void DgvGiaoVien_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dgvGiaoVien.Rows.Count)
            {
                var row = dgvGiaoVien.Rows[e.RowIndex];
                txtMaGV.Text = row.Cells["Mã GV"].Value?.ToString();
                txtHoTen.Text = row.Cells["Họ và Tên"].Value?.ToString();
                cboGioiTinh.Text = row.Cells["Giới Tính"].Value?.ToString() ?? "Nữ";
                txtNgaySinh.Text = row.Cells["Ngày Sinh"].Value?.ToString() ?? "";
                txtSoDienThoai.Text = row.Cells["Số ĐT"].Value?.ToString();
                txtEmail.Text = row.Cells["Email"].Value?.ToString();

                if (row.Cells["MaTo"].Value != DBNull.Value && row.Cells["MaTo"].Value != null)
                {
                    cboToChuyenMon.SelectedValue = row.Cells["MaTo"].Value?.ToString() ?? "";
                }

                cboChucVu.Text = row.Cells["Chức Vụ"].Value?.ToString() ?? "Giáo viên chủ nhiệm";
                txtMaGV.ReadOnly = true; // Khóa mã GV khi xem/sửa
            }
        }

        /// <summary>
        /// Xử lý nút Thêm Giáo Viên: kiểm tra dữ liệu rỗng, định dạng ngày sinh, trùng mã và INSERT vào bảng GiaoVien.
        /// </summary>
        private void BtnThem_Click(object? sender, EventArgs e)
        {
            try
            {
                string maGV = txtMaGV.Text.Trim();
                string hoTen = txtHoTen.Text.Trim();

                // 1. Kiểm tra rỗng
                if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(hoTen))
                {
                    UIHelper.MsgWarn("Vui lòng nhập đầy đủ Mã giáo viên và Họ tên!");
                    return;
                }

                // Kiểm tra ngày sinh (cho phép nhập trực tiếp dạng dd/MM/yyyy hoặc yyyy-MM-dd)
                if (string.IsNullOrEmpty(txtNgaySinh.Text.Trim()))
                {
                    UIHelper.MsgWarn("Vui lòng nhập Ngày sinh của giáo viên (Ví dụ: 15/08/1990)!");
                    txtNgaySinh.Focus();
                    return;
                }

                if (!DateTime.TryParseExact(txtNgaySinh.Text.Trim(),
                    new[] { "dd/MM/yyyy", "d/M/yyyy", "d/MM/yyyy", "dd/M/yyyy", "yyyy-MM-dd" },
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out DateTime ngaySinh))
                {
                    UIHelper.MsgWarn("Ngày sinh không đúng định dạng!\nVui lòng nhập dạng ngày/tháng/năm (Ví dụ: 15/08/1990).");
                    txtNgaySinh.Focus();
                    return;
                }

                // Ràng buộc độ tuổi: đủ 22 tuổi trở lên; dưới tuổi nghỉ hưu (Nam: 60 tuổi 6 tháng, Nữ: 57 tuổi)
                string? ageErr = ValidateTeacherAge(ngaySinh, cboGioiTinh.Text, "thêm mới");
                if (ageErr != null)
                {
                    UIHelper.MsgWarn(ageErr);
                    txtNgaySinh.Focus();
                    return;
                }

                // 2. Kiểm tra trùng mã
                object? count = DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM GiaoVien WHERE MaGV = @MaGV", DatabaseHelper.Param("@MaGV", maGV));
                if (count != null && Convert.ToInt32(count) > 0)
                {
                    UIHelper.MsgWarn("Mã giáo viên này đã tồn tại!");
                    return;
                }

                // 3. Thực thi INSERT trực tiếp vào CSDL
                string sql = @"INSERT INTO GiaoVien (MaGV, HoTen, GioiTinh, NgaySinh, SoDienThoai, Email, MaTo, ChucVu)
                               VALUES (@MaGV, @HoTen, @GioiTinh, @NgaySinh, @SoDienThoai, @Email, @MaTo, @ChucVu)";

                int res = DatabaseHelper.ExecuteNonQuery(sql,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@HoTen", hoTen),
                    DatabaseHelper.Param("@GioiTinh", cboGioiTinh.Text),
                    DatabaseHelper.Param("@NgaySinh", ngaySinh.Date),
                    DatabaseHelper.Param("@SoDienThoai", txtSoDienThoai.Text.Trim()),
                    DatabaseHelper.Param("@Email", txtEmail.Text.Trim()),
                    DatabaseHelper.Param("@MaTo", cboToChuyenMon.SelectedValue),
                    DatabaseHelper.Param("@ChucVu", cboChucVu.Text));

                if (res > 0)
                {
                    UIHelper.MsgSuccess("Thêm giáo viên mới vào CSDL thành công!");
                    LoadData();
                    ResetFields();
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi thêm giáo viên: " + ex.Message);
            }
        }

        /// <summary>
        /// Xử lý nút Sửa Thông Tin: kiểm tra hợp lệ và cập nhật hồ sơ giáo viên theo MaGV.
        /// </summary>
        private void BtnSua_Click(object? sender, EventArgs e)
        {
            try
            {
                string maGV = txtMaGV.Text.Trim();
                string hoTen = txtHoTen.Text.Trim();

                if (string.IsNullOrEmpty(maGV))
                {
                    UIHelper.MsgWarn("Vui lòng chọn giáo viên cần sửa từ bảng!");
                    return;
                }
                if (string.IsNullOrEmpty(hoTen))
                {
                    UIHelper.MsgWarn("Họ tên giáo viên không được để trống!");
                    return;
                }

                // Kiểm tra ngày sinh hợp lệ khi sửa
                if (string.IsNullOrEmpty(txtNgaySinh.Text.Trim()))
                {
                    UIHelper.MsgWarn("Vui lòng nhập Ngày sinh của giáo viên (Ví dụ: 15/08/1990)!");
                    txtNgaySinh.Focus();
                    return;
                }

                if (!DateTime.TryParseExact(txtNgaySinh.Text.Trim(),
                    new[] { "dd/MM/yyyy", "d/M/yyyy", "d/MM/yyyy", "dd/M/yyyy", "yyyy-MM-dd" },
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out DateTime ngaySinh))
                {
                    UIHelper.MsgWarn("Ngày sinh không đúng định dạng!\nVui lòng nhập dạng ngày/tháng/năm (Ví dụ: 15/08/1990).");
                    txtNgaySinh.Focus();
                    return;
                }

                // Kiểm tra tuổi nếu có thay đổi ngày sinh hoặc giới tính
                DataTable dtOld = DatabaseHelper.ExecuteQuery(
                    "SELECT NgaySinh, GioiTinh FROM GiaoVien WHERE MaGV = @MaGV",
                    DatabaseHelper.Param("@MaGV", maGV));
                bool changed = dtOld.Rows.Count == 0
                    || !(dtOld.Rows[0]["NgaySinh"] is DateTime oldDate && oldDate.Date == ngaySinh.Date)
                    || !string.Equals(dtOld.Rows[0]["GioiTinh"].ToString()?.Trim(), cboGioiTinh.Text.Trim(), StringComparison.OrdinalIgnoreCase);
                if (changed)
                {
                    string? ageErr = ValidateTeacherAge(ngaySinh, cboGioiTinh.Text, "cập nhật");
                    if (ageErr != null)
                    {
                        UIHelper.MsgWarn(ageErr);
                        txtNgaySinh.Focus();
                        return;
                    }
                }

                string sql = @"UPDATE GiaoVien 
                               SET HoTen = @HoTen, GioiTinh = @GioiTinh, NgaySinh = @NgaySinh, 
                                   SoDienThoai = @SoDienThoai, Email = @Email, MaTo = @MaTo, ChucVu = @ChucVu
                               WHERE MaGV = @MaGV";

                int res = DatabaseHelper.ExecuteNonQuery(sql,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@HoTen", hoTen),
                    DatabaseHelper.Param("@GioiTinh", cboGioiTinh.Text),
                    DatabaseHelper.Param("@NgaySinh", ngaySinh.Date),
                    DatabaseHelper.Param("@SoDienThoai", txtSoDienThoai.Text.Trim()),
                    DatabaseHelper.Param("@Email", txtEmail.Text.Trim()),
                    DatabaseHelper.Param("@MaTo", cboToChuyenMon.SelectedValue),
                    DatabaseHelper.Param("@ChucVu", cboChucVu.Text));

                if (res > 0)
                {
                    UIHelper.MsgSuccess("Cập nhật thông tin giáo viên trong CSDL thành công!");
                    LoadData();
                    ResetFields();
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi cập nhật giáo viên: " + ex.Message);
            }
        }

        /// <summary>
        /// Xử lý nút Xóa Hồ Sơ: xác nhận trước khi xóa giáo viên (các khen thưởng liên quan tự động xóa do ON DELETE CASCADE).
        /// </summary>
        private void BtnXoa_Click(object? sender, EventArgs e)
        {
            try
            {
                string maGV = txtMaGV.Text.Trim();
                if (string.IsNullOrEmpty(maGV))
                {
                    UIHelper.MsgWarn("Vui lòng chọn giáo viên cần xóa từ bảng!");
                    return;
                }

                if (UIHelper.Confirm($"Bạn có chắc muốn xóa giáo viên [{maGV} - {txtHoTen.Text}] không?\n(Lưu ý: Các dữ liệu khen thưởng liên quan cũng sẽ tự động bị xóa)"))
                {
                    string sql = "DELETE FROM GiaoVien WHERE MaGV = @MaGV";
                    int res = DatabaseHelper.ExecuteNonQuery(sql, DatabaseHelper.Param("@MaGV", maGV));

                    if (res > 0)
                    {
                        UIHelper.MsgSuccess("Đã xóa giáo viên khỏi CSDL thành công!");
                        LoadData();
                        ResetFields();
                    }
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi xóa giáo viên: " + ex.Message);
            }
        }

        /// <summary>
        /// Xóa trắng các ô nhập liệu và mở khóa lại ô Mã GV để thêm giáo viên mới.
        /// </summary>
        /// <summary>
        /// Kiểm tra độ tuổi giáo viên: tối thiểu 22 tuổi; dưới tuổi nghỉ hưu (Nam: 60 tuổi 6 tháng, Nữ: 57 tuổi).
        /// </summary>
        public static string? ValidateTeacherAge(DateTime ngaySinh, string gioiTinh, string actionVerb)
        {
            DateTime today = DateTime.Today;
            int totalMonths = (today.Year - ngaySinh.Year) * 12 + (today.Month - ngaySinh.Month);
            if (today.Day < ngaySinh.Day) totalMonths--;
            int years = totalMonths < 0 ? 0 : totalMonths / 12;
            int months = totalMonths < 0 ? 0 : totalMonths % 12;

            if (years < 22)
            {
                return $"Không thể {actionVerb}: Giáo viên phải đủ 22 tuổi trở lên!\n(Ngày sinh {ngaySinh:dd/MM/yyyy} hiện mới {years} tuổi)";
            }

            bool isMale = string.Equals(gioiTinh.Trim(), "Nam", StringComparison.OrdinalIgnoreCase);
            DateTime threshold = isMale ? today.AddYears(-60).AddMonths(-6) : today.AddYears(-57);
            if (ngaySinh.Date <= threshold.Date)
            {
                string limitText = isMale ? "60 tuổi 6 tháng" : "57 tuổi";
                string genderText = isMale ? "nam" : "nữ";
                return $"Không thể {actionVerb}: Giáo viên {genderText} đã đến/vượt tuổi nghỉ hưu ({limitText})!\n(Ngày sinh {ngaySinh:dd/MM/yyyy} hiện {years} tuổi {months} tháng)";
            }

            return null;
        }

        private void ResetFields()
        {
            txtMaGV.ReadOnly = false;
            txtMaGV.Clear();
            txtHoTen.Clear();
            cboGioiTinh.SelectedIndex = 0;
            txtNgaySinh.Clear();
            txtSoDienThoai.Clear();
            txtEmail.Clear();
            if (cboToChuyenMon.Items.Count > 0) cboToChuyenMon.SelectedIndex = 0;
            if (cboChucVu.Items.Count > 0) cboChucVu.SelectedIndex = 0;
            txtMaGV.Focus();
        }
    }
}
