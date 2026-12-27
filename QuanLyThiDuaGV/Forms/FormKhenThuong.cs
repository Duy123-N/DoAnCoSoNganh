using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using QLThiDuaGiaoVien.Data;

namespace QLThiDuaGiaoVien.Forms
{
    /// <summary>
    /// Màn hình Quản lý Thi đua & Khen thưởng giáo viên:
    /// Hỗ trợ nạp danh mục, tìm kiếm/lọc theo năm học, thêm/sửa/xóa khen thưởng và thêm nhanh giáo viên mới.
    /// </summary>
    public class FormKhenThuong : Form
    {
        // Các control nhập liệu cốt lõi (đã tinh giản, lược bớt các phần rườm rà)
        private TextBox txtMaKT = null!;
        private ComboBox cboGiaoVien = null!;
        private ComboBox cboDanhHieu = null!;
        private ComboBox cboNamHoc = null!;
        private ComboBox cboHocKy = null!;
        private NumericUpDown nudTienThuong = null!;
        private TextBox txtThanhTich = null!;

        // Bộ lọc & Tìm kiếm nhanh gọn
        private ComboBox cboLocNamHoc = null!;
        private TextBox txtTimKiem = null!;
        private Label lblThongKeNhanh = null!;

        // Bảng lưới hiển thị danh sách hồ sơ khen thưởng
        private DataGridView dgvKhenThuong = null!;

        /// <summary>
        /// Hàm dựng FormKhenThuong: khởi tạo giao diện, đổ dữ liệu ComboBox và tải bảng khen thưởng.
        /// </summary>
        public FormKhenThuong()
        {
            InitializeComponent();
            LoadComboBoxes();
            LoadData();
        }

        /// <summary>
        /// Khởi tạo giao diện gồm Header, GroupBox nhập liệu, thanh lọc/tìm kiếm và DataGridView.
        /// </summary>
        private void InitializeComponent()
        {
            this.Text = "Quản Lý Thi Đua & Khen Thưởng Giáo Viên";
            this.Size = new Size(1150, 720);
            this.Font = new Font("Segoe UI", 9.5F);
            this.BackColor = Color.FromArgb(244, 250, 251);

            // 1. Tiêu đề bảng vàng hoa cỏ rực rỡ
            Panel panelTop = UIHelper.CreateHeader("🌻 🏆 BẢNG VÀNG THI ĐUA & BÔNG HOA ĐIỂM 10 THẦY CÔ 🌸 🎖️", Color.FromArgb(180, 83, 9));

            // 2. Khu vực nhập liệu (Đã rút gọn tối ưu thành 2 dòng rõ ràng, trực quan)
            GroupBox gbInput = new GroupBox
            {
                Text = "🌼 🌟 Vườn Hoa Thành Tích & Hồ Sơ Khen Thưởng Thi Đua",
                Dock = DockStyle.Top,
                Height = 160,
                Padding = new Padding(15),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 83, 9)
            };

            // Dòng 1: Mã KT (tự động tăng), Giáo viên, Nút thêm nhanh GV, Năm học, Học kỳ
            Label lblMa = new Label { Text = "Mã KT:", Location = new Point(15, 28), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtMaKT = new TextBox
            {
                Location = new Point(68, 25),
                Size = new Size(62, 25),
                ReadOnly = true,
                BackColor = Color.FromArgb(234, 245, 247),
                PlaceholderText = "Tự động",
                TextAlign = HorizontalAlignment.Center,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
            };

            Label lblGV = new Label { Text = "Giáo viên (*):", Location = new Point(140, 28), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            cboGiaoVien = new ComboBox { Location = new Point(235, 25), Size = new Size(220, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };
            Button btnThemNhanhGV = UIHelper.CreateButton("🌸 ➕ Thêm GV", Color.FromArgb(13, 148, 136), new Point(465, 23), new Size(110, 28), (s, e) => MoHopThoaiThemNhanhGV());

            Label lblNam = new Label { Text = "Năm học:", Location = new Point(585, 28), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            cboNamHoc = new ComboBox { Location = new Point(655, 25), Size = new Size(110, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };
            cboNamHoc.Items.AddRange(new object[] { "2021-2022", "2022-2023", "2023-2024", "2024-2025", "2025-2026", "2026-2027" });
            cboNamHoc.SelectedIndex = 3;

            Label lblHK = new Label { Text = "Kỳ xét:", Location = new Point(780, 28), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            cboHocKy = new ComboBox { Location = new Point(835, 25), Size = new Size(110, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };
            cboHocKy.Items.AddRange(new object[] { "Cả năm", "Học kỳ 1", "Học kỳ 2" });
            cboHocKy.SelectedIndex = 0;

            // Dòng 2: Danh hiệu, Tiền thưởng, Thành tích / Ghi chú
            Label lblDH = new Label { Text = "Danh hiệu (*):", Location = new Point(15, 68), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            cboDanhHieu = new ComboBox { Location = new Point(115, 65), Size = new Size(230, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblTien = new Label { Text = "Tiền thưởng (đ):", Location = new Point(360, 68), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            nudTienThuong = new NumericUpDown
            {
                Location = new Point(475, 65),
                Size = new Size(130, 25),
                Maximum = 100000000,
                Increment = 100000,
                ThousandsSeparator = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
            };

            Label lblThanhTich = new Label { Text = "Thành tích / Ghi chú:", Location = new Point(620, 68), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtThanhTich = new TextBox { Location = new Point(765, 65), Size = new Size(335, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            // Dòng 3: Nút Thêm - Sửa - Xóa - Làm mới hài hòa sắc ngọc lam & vàng đồng
            Button btnThem = UIHelper.CreateButton("🌱 ➕ Thêm Khen Thưởng", Color.FromArgb(13, 148, 136), new Point(20, 108), new Size(195, 38), BtnThem_Click);
            Button btnSua = UIHelper.CreateButton("🌻 ✏️ Sửa Thông Tin", Color.FromArgb(217, 119, 6), new Point(225, 108), new Size(150, 38), BtnSua_Click);
            Button btnXoa = UIHelper.CreateButton("🍂 🗑️ Xóa Hồ Sơ", Color.FromArgb(220, 38, 38), new Point(385, 108), new Size(115, 38), BtnXoa_Click);
            Button btnLamMoi = UIHelper.CreateButton("💧 🔄 Làm Mới Form", Color.FromArgb(2, 132, 199), new Point(510, 108), new Size(140, 38), (s, e) => ResetFields());

            gbInput.Controls.AddRange(new Control[] {
                lblMa, txtMaKT, lblGV, cboGiaoVien, btnThemNhanhGV, lblNam, cboNamHoc, lblHK, cboHocKy,
                lblDH, cboDanhHieu, lblTien, nudTienThuong, lblThanhTich, txtThanhTich,
                btnThem, btnSua, btnXoa, btnLamMoi
            });

            // 3. Thanh tìm kiếm & lọc nhanh (Đã lược bớt các combobox rườm rà)
            Panel panelFilter = new Panel { Dock = DockStyle.Top, Height = 55, Padding = new Padding(15, 10, 15, 10), BackColor = Color.FromArgb(234, 245, 247) };

            Label lblLocNam = new Label { Text = "Lọc năm học:", Location = new Point(15, 16), Size = new Size(85, 22) };
            cboLocNamHoc = new ComboBox { Location = new Point(105, 13), Size = new Size(120, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            cboLocNamHoc.Items.AddRange(new object[] { "-- Tất cả --", "2023-2024", "2024-2025", "2025-2026", "2026-2027" });
            cboLocNamHoc.SelectedIndex = 0;
            cboLocNamHoc.SelectedIndexChanged += (s, e) => ApplyFilter();

            Label lblTim = new Label { Text = "Tìm kiếm:", Location = new Point(245, 16), Size = new Size(65, 22) };
            txtTimKiem = new TextBox { Location = new Point(315, 13), Size = new Size(200, 25), PlaceholderText = "Tên GV hoặc Thành tích..." };
            Button btnTimKiem = UIHelper.CreateButton("🔍 Tìm", Color.FromArgb(21, 94, 117), new Point(525, 11), new Size(75, 30), (s, e) => ApplyFilter());
            Button btnTatCa = UIHelper.CreateButton("Hiển thị tất cả", Color.FromArgb(100, 116, 139), new Point(610, 11), new Size(110, 30), (s, e) =>
            {
                cboLocNamHoc.SelectedIndex = 0;
                txtTimKiem.Clear();
                LoadData();
            });

            lblThongKeNhanh = new Label
            {
                Location = new Point(740, 16),
                Size = new Size(380, 22),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 83, 9),
                TextAlign = ContentAlignment.MiddleRight
            };

            panelFilter.Controls.AddRange(new Control[] { lblLocNam, cboLocNamHoc, lblTim, txtTimKiem, btnTimKiem, btnTatCa, lblThongKeNhanh });

            // 4. Bảng DataGridView hiển thị danh sách
            dgvKhenThuong = UIHelper.CreateDataGridView(Color.FromArgb(217, 119, 6));
            dgvKhenThuong.CellClick += DgvKhenThuong_CellClick;

            this.Controls.Add(dgvKhenThuong);
            this.Controls.Add(panelFilter);
            this.Controls.Add(gbInput);
            this.Controls.Add(panelTop);
        }

        /// <summary>
        /// Nạp dữ liệu vào 2 ComboBox: danh sách Giáo viên (kèm Tổ chuyên môn) và danh sách Danh hiệu thi đua.
        /// </summary>
        private void LoadComboBoxes()
        {
            try
            {
                // Danh sách giáo viên kèm tên tổ
                string queryGV = @"SELECT gv.MaGV, gv.HoTen + ' (' + ISNULL(tcm.TenTo, N'Chưa xếp tổ') + ')' AS ThongTinGV 
                                   FROM GiaoVien gv 
                                   LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo 
                                   ORDER BY gv.HoTen";
                DataTable dtGV = DatabaseHelper.ExecuteQuery(queryGV);
                cboGiaoVien.DataSource = dtGV;
                cboGiaoVien.DisplayMember = "ThongTinGV";
                cboGiaoVien.ValueMember = "MaGV";

                // Danh mục danh hiệu thi đua
                DataTable dtDH = DatabaseHelper.ExecuteQuery("SELECT MaDanhHieu, TenDanhHieu FROM DanhHieuThiDua ORDER BY MaDanhHieu");
                cboDanhHieu.DataSource = dtDH;
                cboDanhHieu.DisplayMember = "TenDanhHieu";
                cboDanhHieu.ValueMember = "MaDanhHieu";
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi tải danh mục: " + ex.Message);
            }
        }

        /// <summary>
        /// Đọc giá trị bộ lọc năm học + từ khóa tìm kiếm và gọi LoadData để làm mới bảng.
        /// </summary>
        private void ApplyFilter()
        {
            string namHoc = (cboLocNamHoc != null && cboLocNamHoc.SelectedIndex > 0) ? cboLocNamHoc.SelectedItem?.ToString() ?? "" : "";
            string keyword = txtTimKiem != null ? txtTimKiem.Text.Trim() : "";
            LoadData(keyword, namHoc);
        }

        /// <summary>
        /// Truy vấn danh sách khen thưởng từ SQL Server (JOIN GiaoVien, ToChuyenMon, DanhHieuThiDua) và hiển thị lên DataGridView.
        /// </summary>
        private void LoadData(string keyword = "", string namHoc = "")
        {
            try
            {
                string sql = @"SELECT ROW_NUMBER() OVER (ORDER BY kt.MaKT DESC) AS [STT],
                                      kt.MaKT AS [Mã KT],
                                      gv.HoTen AS [Họ và Tên GV],
                                      tcm.TenTo AS [Tổ Chuyên Môn],
                                      dh.TenDanhHieu AS [Danh Hiệu Thi Đua],
                                      kt.NamHoc AS [Năm Học],
                                      kt.HocKy AS [Kỳ Xét],
                                      kt.TienThuong AS [Tiền Thưởng (VNĐ)],
                                      kt.ThanhTich AS [Thành Tích / Ghi Chú],
                                      kt.MaGV,
                                      kt.MaDanhHieu
                               FROM KhenThuong kt
                               JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                               LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                               JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                               WHERE (@Keyword IS NULL OR @Keyword = '' OR gv.HoTen LIKE @Keyword OR kt.ThanhTich LIKE @Keyword OR dh.TenDanhHieu LIKE @Keyword)
                                 AND (@NamHoc IS NULL OR @NamHoc = '' OR kt.NamHoc = @NamHoc)
                               ORDER BY kt.MaKT DESC";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql,
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(keyword) ? "" : $"%{keyword}%"),
                    DatabaseHelper.Param("@NamHoc", namHoc));

                dgvKhenThuong.DataSource = dt;

                // Định dạng hiển thị tiền và ẩn cột mã kỹ thuật
                if (dgvKhenThuong.Columns.Contains("Tiền Thưởng (VNĐ)") && dgvKhenThuong.Columns["Tiền Thưởng (VNĐ)"] != null)
                {
                    dgvKhenThuong.Columns["Tiền Thưởng (VNĐ)"]!.DefaultCellStyle.Format = "#,##0 VNĐ";
                }
                if (dgvKhenThuong.Columns.Contains("MaGV") && dgvKhenThuong.Columns["MaGV"] != null) dgvKhenThuong.Columns["MaGV"]!.Visible = false;
                if (dgvKhenThuong.Columns.Contains("MaDanhHieu") && dgvKhenThuong.Columns["MaDanhHieu"] != null) dgvKhenThuong.Columns["MaDanhHieu"]!.Visible = false;

                // Thống kê nhanh tổng tiền & số lượng
                decimal tongTien = 0;
                foreach (DataRow row in dt.Rows)
                {
                    if (row["Tiền Thưởng (VNĐ)"] != DBNull.Value)
                    {
                        tongTien += Convert.ToDecimal(row["Tiền Thưởng (VNĐ)"]);
                    }
                }
                if (lblThongKeNhanh != null)
                {
                    lblThongKeNhanh.Text = $"🌸 {dt.Rows.Count} Bông hoa thi đua | 💰 Tổng thưởng: {tongTien:N0} đ 🌻";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("LOAD_DATA_ERROR: " + ex.ToString());
                UIHelper.MsgError("Lỗi tải danh sách khen thưởng: " + ex.Message);
            }
        }

        /// <summary>
        /// Khi nhấn chọn 1 dòng trên bảng, đổ ngược dữ liệu của dòng đó lên các ô nhập liệu để xem/sửa/xóa.
        /// </summary>
        private void DgvKhenThuong_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dgvKhenThuong.Rows.Count)
            {
                var row = dgvKhenThuong.Rows[e.RowIndex];
                txtMaKT.Text = row.Cells["Mã KT"].Value?.ToString();

                if (row.Cells["MaGV"].Value != null && row.Cells["MaGV"].Value != DBNull.Value)
                {
                    cboGiaoVien.SelectedValue = row.Cells["MaGV"].Value?.ToString() ?? "";
                }

                if (row.Cells["MaDanhHieu"].Value != null && row.Cells["MaDanhHieu"].Value != DBNull.Value)
                {
                    cboDanhHieu.SelectedValue = row.Cells["MaDanhHieu"].Value?.ToString() ?? "";
                }

                cboNamHoc.Text = row.Cells["Năm Học"].Value?.ToString() ?? "";
                cboHocKy.Text = row.Cells["Kỳ Xét"].Value?.ToString() ?? "Cả năm";

                if (row.Cells["Tiền Thưởng (VNĐ)"].Value != DBNull.Value && decimal.TryParse(row.Cells["Tiền Thưởng (VNĐ)"].Value?.ToString(), out decimal tt))
                {
                    nudTienThuong.Value = tt;
                }
                else
                {
                    nudTienThuong.Value = 0;
                }

                txtThanhTich.Text = row.Cells["Thành Tích / Ghi Chú"].Value?.ToString();
            }
        }

        /// <summary>
        /// Xử lý nút Thêm Khen Thưởng: kiểm tra chọn giáo viên/danh hiệu và thực thi câu lệnh INSERT vào bảng KhenThuong.
        /// </summary>
        private void BtnThem_Click(object? sender, EventArgs e)
        {
            try
            {
                // 1. Kiểm tra chọn dữ liệu
                if (cboGiaoVien.SelectedValue == null)
                {
                    UIHelper.MsgWarn("Vui lòng chọn giáo viên được khen thưởng!");
                    return;
                }
                if (cboDanhHieu.SelectedValue == null)
                {
                    UIHelper.MsgWarn("Vui lòng chọn danh hiệu thi đua!");
                    return;
                }

                string maGV = cboGiaoVien.SelectedValue.ToString() ?? "";
                string maDH = cboDanhHieu.SelectedValue.ToString() ?? "";
                DateTime ngayQD = DateTime.Today;

                // Yêu cầu 8: Một giáo viên chỉ đạt thành tích đó 1 lần trong tháng
                object? dup = DatabaseHelper.ExecuteScalar(
                    @"SELECT COUNT(*) FROM KhenThuong
                      WHERE MaGV = @MaGV AND MaDanhHieu = @MaDanhHieu
                        AND NgayQuyetDinh IS NOT NULL
                        AND YEAR(NgayQuyetDinh) = @Nam AND MONTH(NgayQuyetDinh) = @Thang",
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@MaDanhHieu", maDH),
                    DatabaseHelper.Param("@Nam", ngayQD.Year),
                    DatabaseHelper.Param("@Thang", ngayQD.Month));
                if (dup != null && Convert.ToInt32(dup) > 0)
                {
                    UIHelper.MsgWarn($"Giáo viên [{maGV}] đã đạt danh hiệu [{maDH}] trong tháng {ngayQD.Month:00}/{ngayQD.Year}.\nMỗi giáo viên chỉ đạt thành tích đó 1 lần trong tháng!");
                    return;
                }

                // Ràng buộc bậc danh hiệu từ thấp lên cao (LDT -> CSTDCB -> Bằng khen tỉnh 3 năm liên tiếp)
                string? ladderErr = ValidateAwardProgression(maGV, maDH, cboNamHoc.Text, null);
                if (ladderErr != null)
                {
                    UIHelper.MsgWarn(ladderErr);
                    return;
                }

                // 2. Thực thi INSERT (gán NgayQuyetDinh = hôm nay để kiểm soát trùng theo tháng)
                string sql = @"INSERT INTO KhenThuong (MaGV, NamHoc, HocKy, MaDanhHieu, HinhThucKhen, NgayQuyetDinh, TienThuong, ThanhTich)
                               VALUES (@MaGV, @NamHoc, @HocKy, @MaDanhHieu, @HinhThucKhen, @NgayQuyetDinh, @TienThuong, @ThanhTich)";

                int res = DatabaseHelper.ExecuteNonQuery(sql,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", cboNamHoc.Text),
                    DatabaseHelper.Param("@HocKy", cboHocKy.Text),
                    DatabaseHelper.Param("@MaDanhHieu", maDH),
                    DatabaseHelper.Param("@HinhThucKhen", "Khen thưởng"),
                    DatabaseHelper.Param("@NgayQuyetDinh", ngayQD),
                    DatabaseHelper.Param("@TienThuong", nudTienThuong.Value),
                    DatabaseHelper.Param("@ThanhTich", txtThanhTich.Text.Trim()));

                if (res > 0)
                {
                    UIHelper.MsgSuccess("Thêm hồ sơ khen thưởng vào CSDL thành công!");
                    LoadData();
                    ResetFields();
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi thêm khen thưởng: " + ex.Message);
            }
        }

        /// <summary>
        /// Xử lý nút Sửa Thông Tin: cập nhật bản ghi KhenThuong đang chọn theo MaKT.
        /// </summary>
        private void BtnSua_Click(object? sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtMaKT.Text.Trim()))
                {
                    UIHelper.MsgWarn("Vui lòng chọn hồ sơ khen thưởng từ bảng cần sửa!");
                    return;
                }

                int maKT = int.Parse(txtMaKT.Text.Trim());
                string maGV = cboGiaoVien.SelectedValue?.ToString() ?? "";
                string maDH = cboDanhHieu.SelectedValue?.ToString() ?? "";
                string namHoc = cboNamHoc.Text;

                DataTable dtOld = DatabaseHelper.ExecuteQuery(
                    "SELECT MaGV, MaDanhHieu, NamHoc FROM KhenThuong WHERE MaKT = @MaKT",
                    DatabaseHelper.Param("@MaKT", maKT));
                bool keyChanged = dtOld.Rows.Count == 0
                    || !string.Equals(dtOld.Rows[0]["MaGV"].ToString()?.Trim(), maGV, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(dtOld.Rows[0]["MaDanhHieu"].ToString()?.Trim(), maDH, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(dtOld.Rows[0]["NamHoc"].ToString()?.Trim(), namHoc, StringComparison.OrdinalIgnoreCase);
                if (keyChanged)
                {
                    string? ladderErr = ValidateAwardProgression(maGV, maDH, namHoc, maKT);
                    if (ladderErr != null)
                    {
                        UIHelper.MsgWarn(ladderErr);
                        return;
                    }
                }

                string sql = @"UPDATE KhenThuong 
                               SET MaGV = @MaGV, 
                                   NamHoc = @NamHoc, 
                                   HocKy = @HocKy, 
                                   MaDanhHieu = @MaDanhHieu, 
                                   TienThuong = @TienThuong, 
                                   ThanhTich = @ThanhTich
                               WHERE MaKT = @MaKT";

                int res = DatabaseHelper.ExecuteNonQuery(sql,
                    DatabaseHelper.Param("@MaKT", maKT),
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", cboHocKy.Text),
                    DatabaseHelper.Param("@MaDanhHieu", maDH),
                    DatabaseHelper.Param("@TienThuong", nudTienThuong.Value),
                    DatabaseHelper.Param("@ThanhTich", txtThanhTich.Text.Trim()));

                if (res > 0)
                {
                    UIHelper.MsgSuccess("Cập nhật thông tin khen thưởng trong CSDL thành công!");
                    LoadData();
                    ResetFields();
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi cập nhật khen thưởng: " + ex.Message);
            }
        }

        /// <summary>
        /// Xử lý nút Xóa Hồ Sơ: hỏi xác nhận trước khi DELETE bản ghi theo MaKT.
        /// </summary>
        private void BtnXoa_Click(object? sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtMaKT.Text.Trim()))
                {
                    UIHelper.MsgWarn("Vui lòng chọn hồ sơ khen thưởng từ bảng cần xóa!");
                    return;
                }

                if (UIHelper.Confirm($"Bạn có chắc muốn xóa hồ sơ khen thưởng [Mã #{txtMaKT.Text}] không?"))
                {
                    string sql = "DELETE FROM KhenThuong WHERE MaKT = @MaKT";
                    int res = DatabaseHelper.ExecuteNonQuery(sql, DatabaseHelper.Param("@MaKT", int.Parse(txtMaKT.Text.Trim())));

                    if (res > 0)
                    {
                        UIHelper.MsgSuccess("Xóa hồ sơ khen thưởng khỏi CSDL thành công!");
                        LoadData();
                        ResetFields();
                    }
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi xóa khen thưởng: " + ex.Message);
            }
        }

        /// <summary>
        /// Đặt lại toàn bộ ô nhập liệu về trạng thái mặc định để sẵn sàng nhập hồ sơ mới.
        /// </summary>
        private static bool TryParseSchoolYearStart(string? namHoc, out int startYear)
        {
            startYear = 0;
            if (string.IsNullOrWhiteSpace(namHoc)) return false;
            string[] parts = namHoc.Trim().Split('-', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 2
                && int.TryParse(parts[0].Trim(), out startYear)
                && int.TryParse(parts[1].Trim(), out int endYear)
                && endYear == startYear + 1;
        }

        private static int CountConsecutiveEndingAt(System.Collections.Generic.HashSet<int> years, int endYear)
        {
            int streak = 0;
            int cur = endYear;
            while (years.Contains(cur)) { streak++; cur--; }
            return streak;
        }

        private static string? ValidateAwardProgression(string maGV, string maDanhHieu, string namHoc, int? excludeMaKT)
        {
            string maUpper = maDanhHieu.Trim().ToUpperInvariant();
            DataTable dtDh = DatabaseHelper.ExecuteQuery(
                "SELECT TenDanhHieu, CapKhenThuong FROM DanhHieuThiDua WHERE MaDanhHieu = @Ma",
                DatabaseHelper.Param("@Ma", maDanhHieu));
            if (dtDh.Rows.Count == 0) return $"Danh hiệu [{maDanhHieu}] không tồn tại!";

            string tenDH = dtDh.Rows[0]["TenDanhHieu"].ToString() ?? maDanhHieu;
            string cap = dtDh.Rows[0]["CapKhenThuong"].ToString() ?? "";

            if (maUpper == "LDT" || maUpper == "GVDG_TR") return null;

            if (maUpper == "CSTDCB")
            {
                object? hasLdt = DatabaseHelper.ExecuteScalar(
                    @"SELECT COUNT(*) FROM KhenThuong
                      WHERE MaGV = @MaGV AND MaDanhHieu = 'LDT' AND NamHoc = @NamHoc
                        AND (@Ex IS NULL OR MaKT <> @Ex)",
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@Ex", excludeMaKT));
                if (hasLdt == null || Convert.ToInt32(hasLdt) == 0)
                    return $"Chưa đủ điều kiện xét [{tenDH}]: Giáo viên [{maGV}] phải đạt [Lao động tiên tiến (LDT)] trong năm học {namHoc} trước!";
                return null;
            }

            if (maUpper == "BK_TINH" || cap.Contains("Tỉnh", StringComparison.OrdinalIgnoreCase))
            {
                if (!TryParseSchoolYearStart(namHoc, out int targetYear))
                    return $"Năm học [{namHoc}] không đúng định dạng YYYY-ZZZZ!";

                DataTable dtHist = DatabaseHelper.ExecuteQuery(
                    @"SELECT DISTINCT NamHoc, UPPER(LTRIM(RTRIM(MaDanhHieu))) AS MaDH
                      FROM KhenThuong
                      WHERE MaGV = @MaGV AND UPPER(LTRIM(RTRIM(MaDanhHieu))) IN ('LDT', 'CSTDCB')
                        AND (@Ex IS NULL OR MaKT <> @Ex)",
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@Ex", excludeMaKT));

                var ldtYears = new System.Collections.Generic.HashSet<int>();
                var cstdYears = new System.Collections.Generic.HashSet<int>();
                foreach (DataRow r in dtHist.Rows)
                {
                    if (!TryParseSchoolYearStart(r["NamHoc"].ToString(), out int sy)) continue;
                    string code = r["MaDH"].ToString() ?? "";
                    if (code == "LDT") ldtYears.Add(sy);
                    if (code == "CSTDCB") cstdYears.Add(sy);
                }

                var bothYears = new System.Collections.Generic.HashSet<int>(ldtYears);
                bothYears.IntersectWith(cstdYears);
                int best = Math.Max(CountConsecutiveEndingAt(bothYears, targetYear), CountConsecutiveEndingAt(bothYears, targetYear - 1));
                if (best < 3)
                    return $"Chưa đủ điều kiện xét [{tenDH}]: Cần đạt đồng thời [Lao động tiên tiến (LDT)] và [Chiến sĩ thi đua cơ sở (CSTDCB)] từ 3 năm học liên tiếp trở lên (hiện đạt {best}/3 năm)!";
                return null;
            }

            if (cap.Contains("Bộ", StringComparison.OrdinalIgnoreCase))
            {
                object? hasTinh = DatabaseHelper.ExecuteScalar(
                    @"SELECT COUNT(*) FROM KhenThuong kt JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                      WHERE kt.MaGV = @MaGV AND (UPPER(LTRIM(RTRIM(kt.MaDanhHieu))) = 'BK_TINH' OR dh.CapKhenThuong LIKE N'%Tỉnh%')
                        AND (@Ex IS NULL OR kt.MaKT <> @Ex)",
                    DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@Ex", excludeMaKT));
                if (hasTinh == null || Convert.ToInt32(hasTinh) == 0)
                    return $"Chưa đủ điều kiện xét [{tenDH}]: Phải đạt Bằng khen tỉnh (Cấp Tỉnh) trước!";
                return null;
            }

            if (!cap.Contains("Trường", StringComparison.OrdinalIgnoreCase))
            {
                object? hasSchool = DatabaseHelper.ExecuteScalar(
                    @"SELECT COUNT(*) FROM KhenThuong kt JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                      WHERE kt.MaGV = @MaGV AND dh.CapKhenThuong LIKE N'%Trường%'
                        AND (@Ex IS NULL OR kt.MaKT <> @Ex)",
                    DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@Ex", excludeMaKT));
                if (hasSchool == null || Convert.ToInt32(hasSchool) == 0)
                    return $"Chưa đủ điều kiện xét [{tenDH}]: Phải đạt ít nhất 1 danh hiệu Cấp Trường trước khi lên {cap}!";
            }

            return null;
        }

        private void ResetFields()
        {
            txtMaKT.Clear();
            if (cboGiaoVien.Items.Count > 0) cboGiaoVien.SelectedIndex = 0;
            cboNamHoc.SelectedIndex = 1;
            cboHocKy.SelectedIndex = 0;
            if (cboDanhHieu.Items.Count > 0) cboDanhHieu.SelectedIndex = 0;
            nudTienThuong.Value = 0;
            txtThanhTich.Clear();
            cboGiaoVien.Focus();
        }

        /// <summary>
        /// Mở hộp thoại thêm nhanh giáo viên mới ngay tại màn hình Khen thưởng
        /// </summary>
        private void MoHopThoaiThemNhanhGV()
        {
            using (Form dialog = new Form())
            {
                dialog.Text = "Thêm Nhanh Giáo Viên Mới";
                dialog.Size = new Size(470, 420);
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.Font = new Font("Segoe UI", 9.5F);
                dialog.BackColor = Color.FromArgb(244, 250, 251);

                // Header
                Panel pnlHeader = UIHelper.CreateHeader("THÊM NHANH GIÁO VIÊN VÀO HỆ THỐNG", Color.FromArgb(14, 116, 144));

                // Form controls
                Label lblMa = new Label { Text = "Mã GV (*):", Location = new Point(25, 70), Size = new Size(100, 22) };
                TextBox txtMa = new TextBox { Location = new Point(135, 67), Size = new Size(280, 25) };

                Label lblTen = new Label { Text = "Họ và tên (*):", Location = new Point(25, 105), Size = new Size(100, 22) };
                TextBox txtTen = new TextBox { Location = new Point(135, 102), Size = new Size(280, 25) };

                Label lblPhai = new Label { Text = "Giới tính:", Location = new Point(25, 140), Size = new Size(100, 22) };
                ComboBox cboPhai = new ComboBox { Location = new Point(135, 137), Size = new Size(120, 25), DropDownStyle = ComboBoxStyle.DropDownList };
                cboPhai.Items.AddRange(new object[] { "Nữ", "Nam" });
                cboPhai.SelectedIndex = 0;

                Label lblNgay = new Label { Text = "Ngày sinh (*):", Location = new Point(25, 175), Size = new Size(100, 22) };
                TextBox txtNgay = new TextBox { Location = new Point(135, 172), Size = new Size(280, 25), PlaceholderText = "dd/MM/yyyy (VD: 15/08/1990)" };

                Label lblToCM = new Label { Text = "Tổ CM (*):", Location = new Point(25, 210), Size = new Size(100, 22) };
                ComboBox cboToCM = new ComboBox { Location = new Point(135, 207), Size = new Size(280, 25), DropDownStyle = ComboBoxStyle.DropDownList };
                DataTable dtTo = DatabaseHelper.ExecuteQuery("SELECT MaTo, TenTo FROM ToChuyenMon ORDER BY MaTo");
                cboToCM.DataSource = dtTo;
                cboToCM.DisplayMember = "TenTo";
                cboToCM.ValueMember = "MaTo";

                Label lblCV = new Label { Text = "Chức vụ:", Location = new Point(25, 245), Size = new Size(100, 22) };
                ComboBox cboCV = new ComboBox { Location = new Point(135, 242), Size = new Size(280, 25), DropDownStyle = ComboBoxStyle.DropDownList };
                cboCV.Items.AddRange(new object[] { "Giáo viên chủ nhiệm", "Giáo viên bộ môn", "Tổ trưởng chuyên môn", "Phó Hiệu trưởng" });
                cboCV.SelectedIndex = 0;

                Button btnLuu = UIHelper.CreateButton("💾 Lưu Giáo Viên", Color.FromArgb(13, 148, 136), new Point(135, 295), new Size(140, 38), null!);
                Button btnHuy = UIHelper.CreateButton("❌ Hủy Bỏ", Color.FromArgb(100, 116, 139), new Point(290, 295), new Size(125, 38), (s, e) => dialog.Close());

                btnLuu.Click += (s, e) =>
                {
                    string ma = txtMa.Text.Trim();
                    string ten = txtTen.Text.Trim();
                    string ngayStr = txtNgay.Text.Trim();

                    // 1. Kiểm tra rỗng
                    if (string.IsNullOrEmpty(ma) || string.IsNullOrEmpty(ten))
                    {
                        UIHelper.MsgWarn("Vui lòng nhập đầy đủ Mã GV và Họ tên!");
                        return;
                    }

                    // 2. Kiểm tra ngày sinh
                    if (string.IsNullOrEmpty(ngayStr) || !DateTime.TryParseExact(ngayStr,
                        new[] { "dd/MM/yyyy", "d/M/yyyy", "d/MM/yyyy", "dd/M/yyyy", "yyyy-MM-dd" },
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None,
                        out DateTime ns))
                    {
                        UIHelper.MsgWarn("Vui lòng nhập Ngày sinh đúng định dạng dd/MM/yyyy (Ví dụ: 15/08/1990)!");
                        txtNgay.Focus();
                        return;
                    }

                    // Ràng buộc độ tuổi: đủ 22 tuổi trở lên; dưới tuổi nghỉ hưu (Nam: 60 tuổi 6 tháng, Nữ: 57 tuổi)
                    string? ageErr = FormGiaoVien.ValidateTeacherAge(ns, cboPhai.Text, "thêm mới");
                    if (ageErr != null)
                    {
                        UIHelper.MsgWarn(ageErr);
                        txtNgay.Focus();
                        return;
                    }

                    // 3. Kiểm tra trùng mã GV
                    object? count = DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM GiaoVien WHERE MaGV = @MaGV", DatabaseHelper.Param("@MaGV", ma));
                    if (count != null && Convert.ToInt32(count) > 0)
                    {
                        UIHelper.MsgWarn("Mã giáo viên này đã tồn tại!");
                        return;
                    }

                    // 4. Thêm giáo viên vào CSDL
                    string insertSql = @"INSERT INTO GiaoVien (MaGV, HoTen, GioiTinh, NgaySinh, MaTo, ChucVu)
                                         VALUES (@MaGV, @HoTen, @GioiTinh, @NgaySinh, @MaTo, @ChucVu)";
                    int res = DatabaseHelper.ExecuteNonQuery(insertSql,
                        DatabaseHelper.Param("@MaGV", ma),
                        DatabaseHelper.Param("@HoTen", ten),
                        DatabaseHelper.Param("@GioiTinh", cboPhai.Text),
                        DatabaseHelper.Param("@NgaySinh", ns.Date),
                        DatabaseHelper.Param("@MaTo", cboToCM.SelectedValue),
                        DatabaseHelper.Param("@ChucVu", cboCV.Text));

                    if (res > 0)
                    {
                        UIHelper.MsgSuccess($"Đã thêm thành công giáo viên [{ten}] vào hệ thống!");
                        LoadComboBoxes();              // Cập nhật lại danh sách GV trong ComboBox
                        cboGiaoVien.SelectedValue = ma; // Tự động chọn giáo viên vừa thêm
                        dialog.Close();
                    }
                };

                dialog.Controls.AddRange(new Control[] {
                    pnlHeader, lblMa, txtMa, lblTen, txtTen, lblPhai, cboPhai,
                    lblNgay, txtNgay, lblToCM, cboToCM, lblCV, cboCV, btnLuu, btnHuy
                });
                dialog.AcceptButton = btnLuu;
                dialog.CancelButton = btnHuy;
                dialog.ShowDialog(this);
            }
        }
    }
}
