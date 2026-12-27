using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using QLThiDuaGiaoVien.Data;

namespace QLThiDuaGiaoVien.Forms
{
    /// <summary>
    /// Màn hình Quản lý Danh hiệu thi đua: Quản lý danh mục danh hiệu, cấp khen thưởng và tiêu chuẩn đạt được.
    /// </summary>
    public class FormDanhHieu : Form
    {
        // Các ô nhập liệu và bảng hiển thị danh hiệu thi đua
        private TextBox txtMaDanhHieu = null!;
        private TextBox txtTenDanhHieu = null!;
        private ComboBox cboCapKhenThuong = null!;
        private TextBox txtTieuChuan = null!;
        private TextBox txtTimKiem = null!;
        private Label lblTongSo = null!;
        private DataGridView dgvDanhHieu = null!;
        private GroupBox gbGiaoVienDat = null!;
        private DataGridView dgvGiaoVienDat = null!;

        /// <summary>
        /// Hàm dựng FormDanhHieu: khởi tạo giao diện và tải danh sách danh hiệu từ CSDL.
        /// </summary>
        public FormDanhHieu()
        {
            InitializeComponent();
            LoadData();
        }

        /// <summary>
        /// Thiết kế giao diện gồm vùng nhập thông tin danh hiệu, thanh tìm kiếm và DataGridView.
        /// </summary>
        private void InitializeComponent()
        {
            this.Text = "Quản Lý Danh Hiệu Thi Đua";
            this.Size = new Size(1000, 620);
            this.Font = new Font("Segoe UI", 9.5F);
            this.BackColor = Color.FromArgb(244, 250, 251);

            // 1. Tiêu đề
            Panel panelTop = UIHelper.CreateHeader("🎖️ DANH MỤC TIÊU CHÍ & DANH HIỆU THI ĐUA GIÁO VIÊN 🌸", Color.FromArgb(29, 78, 216));

            // 2. Khu vực nhập liệu
            GroupBox gbInput = new GroupBox
            {
                Text = "🎖️ Thông Tin Danh Hiệu Thi Đua & Cấp Khen Thưởng",
                Dock = DockStyle.Top,
                Height = 160,
                Padding = new Padding(15),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 94, 117)
            };

            Label lblMa = new Label { Text = "Mã DH (*):", Location = new Point(25, 30), Size = new Size(80, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtMaDanhHieu = new TextBox { Location = new Point(110, 27), Size = new Size(130, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblTen = new Label { Text = "Tên danh hiệu (*):", Location = new Point(260, 30), Size = new Size(125, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtTenDanhHieu = new TextBox { Location = new Point(390, 27), Size = new Size(250, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblCap = new Label { Text = "Cấp khen thưởng:", Location = new Point(660, 30), Size = new Size(125, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            cboCapKhenThuong = new ComboBox { Location = new Point(790, 27), Size = new Size(170, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };
            cboCapKhenThuong.Items.AddRange(new object[] { "Cấp Trường", "Cấp Xã/Phường", "Cấp Sở GD&ĐT", "Cấp Tỉnh", "Cấp Bộ GD&ĐT" });
            cboCapKhenThuong.SelectedIndex = 0;

            Label lblTieuChuan = new Label { Text = "Tiêu chuẩn:", Location = new Point(25, 75), Size = new Size(80, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtTieuChuan = new TextBox { Location = new Point(110, 72), Size = new Size(850, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            // Các nút Thêm - Sửa - Xóa - Làm mới
            Button btnThem = UIHelper.CreateButton("➕ Thêm Danh Hiệu", Color.FromArgb(13, 148, 136), new Point(110, 115), new Size(145, 35), BtnThem_Click);
            Button btnSua = UIHelper.CreateButton("✏️ Sửa Danh Hiệu", Color.FromArgb(217, 119, 6), new Point(270, 115), new Size(140, 35), BtnSua_Click);
            Button btnXoa = UIHelper.CreateButton("🗑️ Xóa", Color.FromArgb(220, 38, 38), new Point(425, 115), new Size(95, 35), BtnXoa_Click);
            Button btnLamMoi = UIHelper.CreateButton("🔄 Làm Mới", Color.FromArgb(2, 132, 199), new Point(535, 115), new Size(115, 35), (s, e) => ResetFields());

            gbInput.Controls.AddRange(new Control[] {
                lblMa, txtMaDanhHieu, lblTen, txtTenDanhHieu, lblCap, cboCapKhenThuong, lblTieuChuan, txtTieuChuan,
                btnThem, btnSua, btnXoa, btnLamMoi
            });

            // 3. Thanh tìm kiếm
            Panel panelFilter = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(15, 10, 15, 10), BackColor = Color.FromArgb(234, 245, 247) };
            Label lblTim = new Label { Text = "Tìm danh hiệu:", Location = new Point(15, 14), Size = new Size(100, 25) };
            txtTimKiem = new TextBox { Location = new Point(125, 11), Size = new Size(250, 25), PlaceholderText = "Nhập Mã hoặc Tên danh hiệu..." };
            Button btnTimKiem = UIHelper.CreateButton("🔍 Tìm", Color.FromArgb(21, 94, 117), new Point(390, 9), new Size(80, 30), (s, e) => LoadData(txtTimKiem.Text.Trim()));
            lblTongSo = new Label { Location = new Point(500, 14), Size = new Size(300, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Color.FromArgb(29, 78, 216) };

            panelFilter.Controls.AddRange(new Control[] { lblTim, txtTimKiem, btnTimKiem, lblTongSo });

            // 4. Bảng danh sách
            dgvDanhHieu = UIHelper.CreateDataGridView(Color.FromArgb(37, 99, 235));
            dgvDanhHieu.CellClick += DgvDanhHieu_CellClick;

            // 5. Bảng danh sách & thông tin giáo viên đạt danh hiệu khi click chọn 1 dòng
            gbGiaoVienDat = new GroupBox
            {
                Text = "👩‍🏫 Danh Sách & Thông Tin Giáo Viên Đạt Danh Hiệu (Click một dòng danh hiệu ở trên để xem)",
                Dock = DockStyle.Bottom,
                Height = 220,
                Padding = new Padding(8),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 118, 110)
            };
            dgvGiaoVienDat = UIHelper.CreateDataGridView(Color.FromArgb(13, 148, 136));
            gbGiaoVienDat.Controls.Add(dgvGiaoVienDat);

            this.Controls.Add(dgvDanhHieu);
            this.Controls.Add(gbGiaoVienDat);
            this.Controls.Add(panelFilter);
            this.Controls.Add(gbInput);
            this.Controls.Add(panelTop);
        }

        // ================== THAO TÁC CSDL (ADO.NET) ==================

        /// <summary>
        /// Truy vấn danh sách Danh hiệu thi đua (kèm số lượt khen thưởng đã đạt) theo từ khóa tìm kiếm.
        /// </summary>
        private void LoadData(string keyword = "")
        {
            try
            {
                string sql = @"SELECT ROW_NUMBER() OVER (ORDER BY dh.MaDanhHieu) AS [STT],
                                      dh.MaDanhHieu AS [Mã Danh Hiệu], 
                                      dh.TenDanhHieu AS [Tên Danh Hiệu Thi Đua], 
                                      dh.CapKhenThuong AS [Cấp Khen Thưởng], 
                                      dh.TieuChuan AS [Tiêu Chuẩn Đạt Được],
                                      COUNT(kt.MaKT) AS [Lượt Khen Thưởng]
                               FROM DanhHieuThiDua dh
                               LEFT JOIN KhenThuong kt ON dh.MaDanhHieu = kt.MaDanhHieu
                               WHERE (@Keyword IS NULL OR @Keyword = '' OR dh.MaDanhHieu LIKE @Keyword OR dh.TenDanhHieu LIKE @Keyword OR dh.CapKhenThuong LIKE @Keyword)
                               GROUP BY dh.MaDanhHieu, dh.TenDanhHieu, dh.CapKhenThuong, dh.TieuChuan 
                               ORDER BY dh.MaDanhHieu";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(keyword) ? "" : $"%{keyword}%"));
                dgvDanhHieu.DataSource = dt;
                lblTongSo.Text = $"Tổng số danh hiệu: {dt.Rows.Count}";
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi tải danh hiệu: " + ex.Message);
            }
        }

        /// <summary>
        /// Nạp thông tin danh hiệu của dòng được click lên các ô nhập liệu và khóa ô Mã Danh Hiệu.
        /// </summary>
        private void DgvDanhHieu_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dgvDanhHieu.Rows.Count)
            {
                var row = dgvDanhHieu.Rows[e.RowIndex];
                string ma = row.Cells["Mã Danh Hiệu"].Value?.ToString() ?? "";
                string ten = row.Cells["Tên Danh Hiệu Thi Đua"].Value?.ToString() ?? "";
                txtMaDanhHieu.Text = ma;
                txtTenDanhHieu.Text = ten;
                cboCapKhenThuong.Text = row.Cells["Cấp Khen Thưởng"].Value?.ToString();
                txtTieuChuan.Text = row.Cells["Tiêu Chuẩn Đạt Được"].Value?.ToString();
                txtMaDanhHieu.ReadOnly = true; // Khóa mã khi xem/sửa
                LoadGiaoVienDatDanhHieu(ma, ten);
            }
        }

        /// <summary>
        /// Hiển thị danh sách và thông tin chi tiết các giáo viên đạt danh hiệu thi đua đang chọn.
        /// </summary>
        private void LoadGiaoVienDatDanhHieu(string maDanhHieu, string tenDanhHieu)
        {
            if (string.IsNullOrWhiteSpace(maDanhHieu)) return;
            try
            {
                string sql = @"SELECT ROW_NUMBER() OVER (ORDER BY kt.NamHoc DESC, ISNULL(kt.NgayQuyetDinh, '1900-01-01') DESC, gv.HoTen) AS [STT],
                                      gv.MaGV AS [Mã GV],
                                      gv.HoTen AS [Họ và Tên Giáo Viên],
                                      gv.GioiTinh AS [Giới Tính],
                                      CONVERT(VARCHAR(10), gv.NgaySinh, 103) AS [Ngày Sinh],
                                      DATEDIFF(YEAR, gv.NgaySinh, GETDATE()) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, gv.NgaySinh, GETDATE()), gv.NgaySinh) > GETDATE() THEN 1 ELSE 0 END AS [Tuổi],
                                      ISNULL(gv.SoDienThoai, '') AS [Số Điện Thoại],
                                      ISNULL(gv.Email, '') AS [Email],
                                      ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS [Tổ Chuyên Môn],
                                      gv.ChucVu AS [Chức Vụ],
                                      kt.NamHoc AS [Năm Học],
                                      kt.HocKy AS [Kỳ Xét],
                                      kt.HinhThucKhen AS [Hình Thức],
                                      ISNULL(kt.SoQuyetDinh, N'') AS [Số QĐ],
                                      CASE WHEN kt.NgayQuyetDinh IS NOT NULL THEN CONVERT(VARCHAR(10), kt.NgayQuyetDinh, 103) ELSE '' END AS [Ngày QĐ],
                                      ISNULL(kt.TienThuong, 0) AS [Tiền Thưởng (VNĐ)],
                                      ISNULL(kt.ThanhTich, N'') AS [Thành Tích / Ghi Chú]
                               FROM KhenThuong kt
                               JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                               LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                               WHERE kt.MaDanhHieu = @MaDanhHieu
                               ORDER BY kt.NamHoc DESC, ISNULL(kt.NgayQuyetDinh, '1900-01-01') DESC, gv.HoTen";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@MaDanhHieu", maDanhHieu));
                dgvGiaoVienDat.DataSource = dt;
                gbGiaoVienDat.Text = $"👩‍🏫 Giáo Viên Đạt Danh Hiệu [{tenDanhHieu} ({maDanhHieu})] — {dt.Rows.Count} lượt";

                if (dgvGiaoVienDat.Columns.Contains("Tiền Thưởng (VNĐ)") && dgvGiaoVienDat.Columns["Tiền Thưởng (VNĐ)"] != null)
                {
                    dgvGiaoVienDat.Columns["Tiền Thưởng (VNĐ)"]!.DefaultCellStyle.Format = "#,##0 VNĐ";
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi tải danh sách giáo viên đạt danh hiệu: " + ex.Message);
            }
        }

        /// <summary>
        /// Xử lý nút Thêm Danh Hiệu: kiểm tra rỗng, trùng mã và thêm mới vào bảng DanhHieuThiDua.
        /// </summary>
        private void BtnThem_Click(object? sender, EventArgs e)
        {
            string ma = txtMaDanhHieu.Text.Trim();
            string ten = txtTenDanhHieu.Text.Trim();

            // 1. Kiểm tra rỗng
            if (string.IsNullOrEmpty(ma) || string.IsNullOrEmpty(ten))
            {
                UIHelper.MsgWarn("Vui lòng nhập đầy đủ Mã và Tên danh hiệu thi đua!");
                return;
            }

            // 2. Kiểm tra trùng mã
            object? count = DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM DanhHieuThiDua WHERE MaDanhHieu = @Ma", DatabaseHelper.Param("@Ma", ma));
            if (count != null && Convert.ToInt32(count) > 0)
            {
                UIHelper.MsgWarn("Mã danh hiệu này đã tồn tại!");
                return;
            }

            // 3. Thực thi INSERT
            string sql = "INSERT INTO DanhHieuThiDua (MaDanhHieu, TenDanhHieu, CapKhenThuong, TieuChuan) VALUES (@Ma, @Ten, @Cap, @TieuChuan)";
            int res = DatabaseHelper.ExecuteNonQuery(sql,
                DatabaseHelper.Param("@Ma", ma),
                DatabaseHelper.Param("@Ten", ten),
                DatabaseHelper.Param("@Cap", cboCapKhenThuong.Text),
                DatabaseHelper.Param("@TieuChuan", txtTieuChuan.Text.Trim()));

            if (res > 0)
            {
                UIHelper.MsgSuccess("Thêm danh hiệu thi đua thành công!");
                LoadData();
                ResetFields();
            }
        }

        /// <summary>
        /// Xử lý nút Sửa Danh Hiệu: cập nhật tên, cấp khen thưởng và tiêu chuẩn theo MaDanhHieu.
        /// </summary>
        private void BtnSua_Click(object? sender, EventArgs e)
        {
            string ma = txtMaDanhHieu.Text.Trim();
            string ten = txtTenDanhHieu.Text.Trim();

            if (string.IsNullOrEmpty(ma))
            {
                UIHelper.MsgWarn("Vui lòng chọn danh hiệu cần sửa từ bảng!");
                return;
            }
            if (string.IsNullOrEmpty(ten))
            {
                UIHelper.MsgWarn("Tên danh hiệu không được để trống!");
                return;
            }

            string sql = "UPDATE DanhHieuThiDua SET TenDanhHieu = @Ten, CapKhenThuong = @Cap, TieuChuan = @TieuChuan WHERE MaDanhHieu = @Ma";
            int res = DatabaseHelper.ExecuteNonQuery(sql,
                DatabaseHelper.Param("@Ma", ma),
                DatabaseHelper.Param("@Ten", ten),
                DatabaseHelper.Param("@Cap", cboCapKhenThuong.Text),
                DatabaseHelper.Param("@TieuChuan", txtTieuChuan.Text.Trim()));

            if (res > 0)
            {
                UIHelper.MsgSuccess("Cập nhật danh hiệu thành công!");
                LoadData();
                ResetFields();
            }
        }

        /// <summary>
        /// Xử lý nút Xóa Danh Hiệu: xác nhận trước khi xóa (khen thưởng liên quan tự động xóa do ON DELETE CASCADE).
        /// </summary>
        private void BtnXoa_Click(object? sender, EventArgs e)
        {
            string ma = txtMaDanhHieu.Text.Trim();
            if (string.IsNullOrEmpty(ma))
            {
                UIHelper.MsgWarn("Vui lòng chọn danh hiệu cần xóa từ bảng!");
                return;
            }

            if (UIHelper.Confirm($"Bạn có chắc muốn xóa danh hiệu [{ma} - {txtTenDanhHieu.Text}] không?\n(Lưu ý: Các bản ghi khen thưởng liên quan cũng sẽ bị xóa)"))
            {
                string sql = "DELETE FROM DanhHieuThiDua WHERE MaDanhHieu = @Ma";
                int res = DatabaseHelper.ExecuteNonQuery(sql, DatabaseHelper.Param("@Ma", ma));

                if (res > 0)
                {
                    UIHelper.MsgSuccess("Xóa danh hiệu thành công!");
                    LoadData();
                    ResetFields();
                }
            }
        }

        /// <summary>
        /// Xóa trắng form nhập liệu và mở khóa ô Mã Danh Hiệu.
        /// </summary>
        private void ResetFields()
        {
            txtMaDanhHieu.ReadOnly = false;
            txtMaDanhHieu.Clear();
            txtTenDanhHieu.Clear();
            cboCapKhenThuong.SelectedIndex = 0;
            txtTieuChuan.Clear();
            txtMaDanhHieu.Focus();
        }
    }
}
