using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using QLThiDuaGiaoVien.Data;

namespace QLThiDuaGiaoVien.Forms
{
    /// <summary>
    /// Màn hình Quản lý Khối & Tổ chuyên môn: Thêm, sửa, xóa, tìm kiếm tổ và thống kê số lượng giáo viên thuộc mỗi tổ.
    /// </summary>
    public class FormToChuyenMon : Form
    {
        // Các ô nhập liệu và bảng hiển thị danh mục tổ chuyên môn
        private TextBox txtMaTo = null!;
        private TextBox txtTenTo = null!;
        private TextBox txtGhiChu = null!;
        private TextBox txtTimKiem = null!;
        private Label lblTongSo = null!;
        private DataGridView dgvToChuyenMon = null!;

        /// <summary>
        /// Hàm dựng FormToChuyenMon: khởi tạo giao diện và tải danh sách tổ từ CSDL.
        /// </summary>
        public FormToChuyenMon()
        {
            InitializeComponent();
            LoadData();
        }

        /// <summary>
        /// Thiết kế giao diện nhập liệu, thanh tìm kiếm và lưới hiển thị Tổ chuyên môn.
        /// </summary>
        private void InitializeComponent()
        {
            this.Text = "Quản Lý Tổ Chuyên Môn";
            this.Size = new Size(950, 600);
            this.Font = new Font("Segoe UI", 9.5F);
            this.BackColor = Color.FromArgb(244, 250, 251);

            // 1. Tiêu đề
            Panel panelTop = UIHelper.CreateHeader("🏫 DANH MỤC KHỐI & TỔ CHUYÊN MÔN TIỂU HỌC 🌸", Color.FromArgb(15, 118, 110));

            // 2. Khu vực nhập liệu
            GroupBox gbInput = new GroupBox
            {
                Text = "🏫 Thông Tin Khối & Tổ Chuyên Môn (Khối 1 - 5, Văn Thể Mỹ)",
                Dock = DockStyle.Top,
                Height = 150,
                Padding = new Padding(15),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 94, 117)
            };

            Label lblMaTo = new Label { Text = "Mã Tổ (*):", Location = new Point(25, 32), Size = new Size(80, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtMaTo = new TextBox { Location = new Point(110, 29), Size = new Size(130, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblTenTo = new Label { Text = "Tên Tổ (*):", Location = new Point(270, 32), Size = new Size(80, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtTenTo = new TextBox { Location = new Point(360, 29), Size = new Size(260, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            Label lblGhiChu = new Label { Text = "Ghi chú:", Location = new Point(25, 75), Size = new Size(80, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular), ForeColor = Color.FromArgb(22, 50, 60) };
            txtGhiChu = new TextBox { Location = new Point(110, 72), Size = new Size(510, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };

            // Các nút thao tác Thêm - Sửa - Xóa - Làm mới
            Button btnThem = UIHelper.CreateButton("➕ Thêm Tổ", Color.FromArgb(13, 148, 136), new Point(650, 25), new Size(120, 35), BtnThem_Click);
            Button btnSua = UIHelper.CreateButton("✏️ Sửa Tổ", Color.FromArgb(217, 119, 6), new Point(785, 25), new Size(120, 35), BtnSua_Click);
            Button btnXoa = UIHelper.CreateButton("🗑️ Xóa Tổ", Color.FromArgb(220, 38, 38), new Point(650, 70), new Size(120, 35), BtnXoa_Click);
            Button btnLamMoi = UIHelper.CreateButton("🔄 Làm Mới", Color.FromArgb(2, 132, 199), new Point(785, 70), new Size(120, 35), (s, e) => ResetFields());

            gbInput.Controls.AddRange(new Control[] { lblMaTo, txtMaTo, lblTenTo, txtTenTo, lblGhiChu, txtGhiChu, btnThem, btnSua, btnXoa, btnLamMoi });

            // 3. Thanh tìm kiếm
            Panel panelFilter = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(15, 10, 15, 10), BackColor = Color.FromArgb(234, 245, 247) };
            Label lblTim = new Label { Text = "Tìm kiếm tổ:", Location = new Point(15, 14), Size = new Size(90, 25) };
            txtTimKiem = new TextBox { Location = new Point(115, 11), Size = new Size(240, 25), PlaceholderText = "Nhập Mã hoặc Tên tổ..." };
            Button btnTimKiem = UIHelper.CreateButton("🔍 Tìm", Color.FromArgb(21, 94, 117), new Point(370, 9), new Size(80, 30), (s, e) => LoadData(txtTimKiem.Text.Trim()));
            lblTongSo = new Label { Location = new Point(480, 14), Size = new Size(300, 25), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 118, 110) };

            panelFilter.Controls.AddRange(new Control[] { lblTim, txtTimKiem, btnTimKiem, lblTongSo });

            // 4. Bảng danh sách
            dgvToChuyenMon = UIHelper.CreateDataGridView(Color.FromArgb(13, 148, 136));
            dgvToChuyenMon.CellClick += DgvToChuyenMon_CellClick;

            this.Controls.Add(dgvToChuyenMon);
            this.Controls.Add(panelFilter);
            this.Controls.Add(gbInput);
            this.Controls.Add(panelTop);
        }

        // ================== THAO TÁC CSDL (ADO.NET) ==================

        /// <summary>
        /// Truy vấn danh sách Tổ chuyên môn (kèm COUNT số giáo viên trong mỗi tổ) và hiển thị lên bảng.
        /// </summary>
        private void LoadData(string keyword = "")
        {
            try
            {
                string sql = @"SELECT ROW_NUMBER() OVER (ORDER BY t.MaTo) AS [STT],
                                      t.MaTo AS [Mã Tổ], 
                                      t.TenTo AS [Tên Tổ Chuyên Môn], 
                                      t.GhiChu AS [Ghi Chú / Phụ Trách],
                                      COUNT(g.MaGV) AS [Số Lượng Giáo Viên]
                               FROM ToChuyenMon t
                               LEFT JOIN GiaoVien g ON t.MaTo = g.MaTo
                               WHERE (@Keyword IS NULL OR @Keyword = '' OR t.MaTo LIKE @Keyword OR t.TenTo LIKE @Keyword)
                               GROUP BY t.MaTo, t.TenTo, t.GhiChu 
                               ORDER BY t.MaTo";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(keyword) ? "" : $"%{keyword}%"));
                dgvToChuyenMon.DataSource = dt;
                lblTongSo.Text = $"Tổng số tổ chuyên môn: {dt.Rows.Count}";
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi tải tổ chuyên môn: " + ex.Message);
            }
        }

        /// <summary>
        /// Đưa thông tin tổ vừa click trên lưới lên ô nhập liệu và khóa ô Mã Tổ.
        /// </summary>
        private void DgvToChuyenMon_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dgvToChuyenMon.Rows.Count)
            {
                var row = dgvToChuyenMon.Rows[e.RowIndex];
                txtMaTo.Text = row.Cells["Mã Tổ"].Value?.ToString();
                txtTenTo.Text = row.Cells["Tên Tổ Chuyên Môn"].Value?.ToString();
                txtGhiChu.Text = row.Cells["Ghi Chú / Phụ Trách"].Value?.ToString();
                txtMaTo.ReadOnly = true; // Khóa mã khi xem/sửa
            }
        }

        /// <summary>
        /// Xử lý nút Thêm Tổ: kiểm tra rỗng, kiểm tra trùng Mã Tổ và chèn vào bảng ToChuyenMon.
        /// </summary>
        private void BtnThem_Click(object? sender, EventArgs e)
        {
            string maTo = txtMaTo.Text.Trim();
            string tenTo = txtTenTo.Text.Trim();

            // 1. Kiểm tra rỗng
            if (string.IsNullOrEmpty(maTo) || string.IsNullOrEmpty(tenTo))
            {
                UIHelper.MsgWarn("Vui lòng nhập đầy đủ Mã tổ và Tên tổ chuyên môn!");
                return;
            }

            // 2. Kiểm tra trùng mã
            object? count = DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM ToChuyenMon WHERE MaTo = @MaTo", DatabaseHelper.Param("@MaTo", maTo));
            if (count != null && Convert.ToInt32(count) > 0)
            {
                UIHelper.MsgWarn("Mã tổ này đã tồn tại!");
                return;
            }

            // 3. Thực thi INSERT
            string sql = "INSERT INTO ToChuyenMon (MaTo, TenTo, GhiChu) VALUES (@MaTo, @TenTo, @GhiChu)";
            int res = DatabaseHelper.ExecuteNonQuery(sql,
                DatabaseHelper.Param("@MaTo", maTo),
                DatabaseHelper.Param("@TenTo", tenTo),
                DatabaseHelper.Param("@GhiChu", txtGhiChu.Text.Trim()));

            if (res > 0)
            {
                UIHelper.MsgSuccess("Thêm tổ chuyên môn thành công!");
                LoadData();
                ResetFields();
            }
        }

        /// <summary>
        /// Xử lý nút Sửa Tổ: cập nhật Tên Tổ và Ghi Chú theo Mã Tổ đang chọn.
        /// </summary>
        private void BtnSua_Click(object? sender, EventArgs e)
        {
            string maTo = txtMaTo.Text.Trim();
            string tenTo = txtTenTo.Text.Trim();

            if (string.IsNullOrEmpty(maTo))
            {
                UIHelper.MsgWarn("Vui lòng chọn tổ chuyên môn cần sửa từ bảng!");
                return;
            }
            if (string.IsNullOrEmpty(tenTo))
            {
                UIHelper.MsgWarn("Tên tổ chuyên môn không được để trống!");
                return;
            }

            string sql = "UPDATE ToChuyenMon SET TenTo = @TenTo, GhiChu = @GhiChu WHERE MaTo = @MaTo";
            int res = DatabaseHelper.ExecuteNonQuery(sql,
                DatabaseHelper.Param("@MaTo", maTo),
                DatabaseHelper.Param("@TenTo", tenTo),
                DatabaseHelper.Param("@GhiChu", txtGhiChu.Text.Trim()));

            if (res > 0)
            {
                UIHelper.MsgSuccess("Cập nhật tổ chuyên môn thành công!");
                LoadData();
                ResetFields();
            }
        }

        /// <summary>
        /// Xử lý nút Xóa Tổ: xác nhận và xóa tổ chuyên môn (giáo viên thuộc tổ sẽ chuyển MaTo thành NULL nhờ ON DELETE SET NULL).
        /// </summary>
        private void BtnXoa_Click(object? sender, EventArgs e)
        {
            string maTo = txtMaTo.Text.Trim();
            if (string.IsNullOrEmpty(maTo))
            {
                UIHelper.MsgWarn("Vui lòng chọn tổ chuyên môn cần xóa từ bảng!");
                return;
            }

            if (UIHelper.Confirm($"Bạn có chắc muốn xóa tổ [{maTo} - {txtTenTo.Text}] không?"))
            {
                string sql = "DELETE FROM ToChuyenMon WHERE MaTo = @MaTo";
                int res = DatabaseHelper.ExecuteNonQuery(sql, DatabaseHelper.Param("@MaTo", maTo));

                if (res > 0)
                {
                    UIHelper.MsgSuccess("Xóa tổ chuyên môn thành công!");
                    LoadData();
                    ResetFields();
                }
            }
        }

        /// <summary>
        /// Làm mới ô nhập liệu và mở khóa ô Mã Tổ để nhập bản ghi mới.
        /// </summary>
        private void ResetFields()
        {
            txtMaTo.ReadOnly = false;
            txtMaTo.Clear();
            txtTenTo.Clear();
            txtGhiChu.Clear();
            txtMaTo.Focus();
        }
    }
}
