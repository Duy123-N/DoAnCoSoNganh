using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using QLThiDuaGiaoVien.Data;

namespace QLThiDuaGiaoVien.Forms
{
    /// <summary>
    /// Màn hình Báo cáo & Thống kê thi đua: Hiển thị các thẻ KPI tổng quan, 3 bảng thống kê chi tiết và xuất báo cáo CSV.
    /// </summary>
    public class FormThongKe : Form
    {
        // Nhãn hiển thị số liệu trên 4 thẻ KPI tổng quan
        private Label lblValTongGV = null!;
        private Label lblValTongTo = null!;
        private Label lblValTongKhenThuong = null!;
        private Label lblValTongTienThuong = null!;

        // TabControl chứa 3 bảng thống kê: theo Danh hiệu, theo Tổ chuyên môn, theo Giáo viên
        private TabControl tabThongKe = null!;
        private DataGridView dgvTheoDanhHieu = null!;
        private DataGridView dgvTheoToChuyenMon = null!;
        private DataGridView dgvTopGiaoVien = null!;

        // Bộ lọc năm học
        private ComboBox cboNamHoc = null!;

        /// <summary>
        /// Hàm dựng FormThongKe: khởi tạo giao diện và tải toàn bộ số liệu thống kê.
        /// </summary>
        public FormThongKe()
        {
            InitializeComponent();
            RefreshAllStats();
        }

        /// <summary>
        /// Thiết kế giao diện gồm Header, 4 thẻ KPI, thanh lọc/xuất Excel và TabControl 3 tab thống kê.
        /// </summary>
        private void InitializeComponent()
        {
            this.Text = "Báo Cáo & Thống Kê Thi Đua Khen Thưởng";
            this.Size = new Size(1150, 720);
            this.Font = new Font("Segoe UI", 9.5F);
            this.BackColor = Color.FromArgb(244, 250, 251);

            // 1. Tiêu đề báo cáo màu xanh ngọc lam đậm
            Panel panelTop = UIHelper.CreateHeader("🍀 📊 BÁO CÁO TỔNG HỢP & VƯỜN HOA THI ĐUA TIỂU HỌC 🌸 🌼", Color.FromArgb(21, 94, 117));

            // 2. Thẻ KPI tổng quan hài hòa
            Panel panelKPIs = new Panel { Dock = DockStyle.Top, Height = 105, Padding = new Padding(15, 10, 15, 10), BackColor = Color.FromArgb(234, 245, 247) };
            panelKPIs.Controls.Add(CreateKPICard("👩‍🏫 🌸 THẦY CÔ TRONG TRƯỜNG", out lblValTongGV, Color.FromArgb(8, 145, 178), 15));
            panelKPIs.Controls.Add(CreateKPICard("🏫 🌿 KHỐI & TỔ CHUYÊN MÔN", out lblValTongTo, Color.FromArgb(13, 148, 136), 290));
            panelKPIs.Controls.Add(CreateKPICard("🏆 🌻 HOA KHEN THƯỞNG", out lblValTongKhenThuong, Color.FromArgb(217, 119, 6), 565));
            panelKPIs.Controls.Add(CreateKPICard("💰 🍀 TỔNG TIỀN THƯỞNG", out lblValTongTienThuong, Color.FromArgb(190, 18, 60), 840));

            // 3. Thanh lọc năm học & nút xuất Excel
            Panel panelFilter = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(15, 10, 15, 10), BackColor = Color.White };

            Label lblNam = new Label { Text = "Năm học:", Location = new Point(15, 15), Size = new Size(70, 22), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Color.FromArgb(21, 94, 117) };
            cboNamHoc = new ComboBox { Location = new Point(90, 12), Size = new Size(140, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            cboNamHoc.Items.AddRange(new object[] { "-- Tất cả các năm --", "2023-2024", "2024-2025", "2025-2026", "2026-2027" });
            cboNamHoc.SelectedIndex = 0;
            cboNamHoc.SelectedIndexChanged += (s, e) => RefreshAllStats();

            Button btnLamMoi = UIHelper.CreateButton("🌱 🔄 Cập Nhật Thống Kê", Color.FromArgb(2, 132, 199), new Point(250, 10), new Size(185, 32), (s, e) => RefreshAllStats());
            Button btnXuatExcel = UIHelper.CreateButton("👁️ 📥 Xem Trước & Xuất Excel", Color.FromArgb(13, 148, 136), new Point(450, 10), new Size(240, 32), BtnXuatExcel_Click);

            panelFilter.Controls.AddRange(new Control[] { lblNam, cboNamHoc, btnLamMoi, btnXuatExcel });

            // 4. Tab thống kê chi tiết
            tabThongKe = new TabControl { Dock = DockStyle.Fill, Padding = new Point(15, 8), Font = new Font("Segoe UI", 10F) };

            TabPage tab1 = new TabPage("🎖️ 🌻 Vườn Hoa Danh Hiệu");
            dgvTheoDanhHieu = UIHelper.CreateDataGridView(Color.FromArgb(29, 78, 216));
            tab1.Controls.Add(dgvTheoDanhHieu);

            TabPage tab2 = new TabPage("🏫 🌿 Thống Kê Khối & Tổ Chuyên Môn");
            dgvTheoToChuyenMon = UIHelper.CreateDataGridView(Color.FromArgb(13, 148, 136));
            tab2.Controls.Add(dgvTheoToChuyenMon);

            TabPage tab3 = new TabPage("⭐ 🌸 Bảng Vàng Thành Tích Thầy Cô");
            dgvTopGiaoVien = UIHelper.CreateDataGridView(Color.FromArgb(217, 119, 6));
            tab3.Controls.Add(dgvTopGiaoVien);

            tabThongKe.TabPages.AddRange(new TabPage[] { tab1, tab2, tab3 });

            this.Controls.Add(tabThongKe);
            this.Controls.Add(panelFilter);
            this.Controls.Add(panelKPIs);
            this.Controls.Add(panelTop);
        }

        /// <summary>
        /// Tạo 1 thẻ KPI thống kê có thanh màu trang trí bên trái và nhãn giá trị nổi bật.
        /// </summary>
        private Panel CreateKPICard(string title, out Label valLabel, Color barColor, int leftX)
        {
            Panel card = new Panel { Location = new Point(leftX, 10), Size = new Size(260, 80), BackColor = Color.White };
            Panel bar = new Panel { Dock = DockStyle.Left, Width = 6, BackColor = barColor };

            Label lblTitle = new Label { Text = title, Location = new Point(15, 10), Size = new Size(235, 20), Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(71, 85, 105) };
            valLabel = new Label { Text = "0", Location = new Point(15, 32), Size = new Size(235, 38), Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = barColor };

            card.Controls.AddRange(new Control[] { valLabel, lblTitle, bar });
            return card;
        }

        /// <summary>
        /// Làm mới đồng bộ tất cả thẻ KPI và 3 bảng thống kê theo năm học đang chọn.
        /// </summary>
        private void RefreshAllStats()
        {
            LoadKPIs();
            LoadThongKeTheoDanhHieu();
            LoadThongKeTheoTo();
            LoadTopGiaoVien();
        }

        /// <summary>
        /// Truy vấn số liệu tổng hợp (tổng GV, tổng tổ, tổng lượt khen thưởng, tổng tiền thưởng) bằng ExecuteScalar.
        /// </summary>
        private void LoadKPIs()
        {
            try
            {
                object? gv = DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM GiaoVien");
                lblValTongGV.Text = $"{gv ?? 0} Giáo viên";

                object? to = DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM ToChuyenMon");
                lblValTongTo.Text = $"{to ?? 0} Tổ";

                object? kt = DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM KhenThuong");
                lblValTongKhenThuong.Text = $"{kt ?? 0} Lượt";

                object? tt = DatabaseHelper.ExecuteScalar("SELECT SUM(TienThuong) FROM KhenThuong");
                decimal tongTien = tt != DBNull.Value && tt != null ? Convert.ToDecimal(tt) : 0;
                lblValTongTienThuong.Text = $"{tongTien:N0} đ";
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi tải thông tin tổng hợp: " + ex.Message);
            }
        }

        /// <summary>
        /// Thống kê số lượng đạt được và tổng tiền thưởng nhóm theo từng Danh hiệu thi đua.
        /// </summary>
        private void LoadThongKeTheoDanhHieu()
        {
            try
            {
                string namHoc = cboNamHoc.SelectedIndex > 0 ? cboNamHoc.SelectedItem?.ToString() ?? "" : "";
                string sql = @"SELECT dh.MaDanhHieu AS [Mã Danh Hiệu],
                                      dh.TenDanhHieu AS [Tên Danh Hiệu Thi Đua],
                                      dh.CapKhenThuong AS [Cấp Khen Thưởng],
                                      COUNT(kt.MaKT) AS [Số Lượng Đạt Được],
                                      ISNULL(SUM(kt.TienThuong), 0) AS [Tổng Tiền Thưởng (VNĐ)]
                               FROM DanhHieuThiDua dh
                               LEFT JOIN KhenThuong kt ON dh.MaDanhHieu = kt.MaDanhHieu AND (@NamHoc IS NULL OR @NamHoc = '' OR kt.NamHoc = @NamHoc)
                               GROUP BY dh.MaDanhHieu, dh.TenDanhHieu, dh.CapKhenThuong 
                               ORDER BY [Số Lượng Đạt Được] DESC";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@NamHoc", namHoc));
                dgvTheoDanhHieu.DataSource = dt;

                if (dgvTheoDanhHieu.Columns.Contains("Tổng Tiền Thưởng (VNĐ)") && dgvTheoDanhHieu.Columns["Tổng Tiền Thưởng (VNĐ)"] != null)
                {
                    dgvTheoDanhHieu.Columns["Tổng Tiền Thưởng (VNĐ)"]!.DefaultCellStyle.Format = "#,##0 VNĐ";
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi thống kê danh hiệu: " + ex.Message);
            }
        }

        /// <summary>
        /// Thống kê số giáo viên, lượt khen thưởng và tổng tiền thưởng nhóm theo từng Tổ chuyên môn.
        /// </summary>
        private void LoadThongKeTheoTo()
        {
            try
            {
                string namHoc = cboNamHoc.SelectedIndex > 0 ? cboNamHoc.SelectedItem?.ToString() ?? "" : "";
                string sql = @"SELECT tcm.MaTo AS [Mã Tổ],
                                      tcm.TenTo AS [Tổ Chuyên Môn],
                                      COUNT(DISTINCT gv.MaGV) AS [Tổng Số GV],
                                      COUNT(kt.MaKT) AS [Số Lượt Khen Thưởng],
                                      ISNULL(SUM(kt.TienThuong), 0) AS [Tổng Tiền Thưởng (VNĐ)]
                               FROM ToChuyenMon tcm
                               LEFT JOIN GiaoVien gv ON tcm.MaTo = gv.MaTo
                               LEFT JOIN KhenThuong kt ON gv.MaGV = kt.MaGV AND (@NamHoc IS NULL OR @NamHoc = '' OR kt.NamHoc = @NamHoc)
                               GROUP BY tcm.MaTo, tcm.TenTo 
                               ORDER BY [Số Lượt Khen Thưởng] DESC";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@NamHoc", namHoc));
                dgvTheoToChuyenMon.DataSource = dt;

                if (dgvTheoToChuyenMon.Columns.Contains("Tổng Tiền Thưởng (VNĐ)") && dgvTheoToChuyenMon.Columns["Tổng Tiền Thưởng (VNĐ)"] != null)
                {
                    dgvTheoToChuyenMon.Columns["Tổng Tiền Thưởng (VNĐ)"]!.DefaultCellStyle.Format = "#,##0 VNĐ";
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi thống kê tổ: " + ex.Message);
            }
        }

        /// <summary>
        /// Xếp hạng các giáo viên có thành tích cao nhất theo số danh hiệu và tổng tiền thưởng.
        /// </summary>
        private void LoadTopGiaoVien()
        {
            try
            {
                string namHoc = cboNamHoc.SelectedIndex > 0 ? cboNamHoc.SelectedItem?.ToString() ?? "" : "";
                string sql = @"SELECT gv.MaGV AS [Mã GV],
                                      gv.HoTen AS [Họ và Tên],
                                      tcm.TenTo AS [Tổ Chuyên Môn],
                                      gv.ChucVu AS [Chức Vụ],
                                      COUNT(kt.MaKT) AS [Số Danh Hiệu Đạt Được],
                                      ISNULL(SUM(kt.TienThuong), 0) AS [Tổng Tiền Nhận Được (VNĐ)]
                               FROM GiaoVien gv
                               LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                               JOIN KhenThuong kt ON gv.MaGV = kt.MaGV
                               WHERE (@NamHoc IS NULL OR @NamHoc = '' OR kt.NamHoc = @NamHoc)
                               GROUP BY gv.MaGV, gv.HoTen, tcm.TenTo, gv.ChucVu 
                               ORDER BY [Số Danh Hiệu Đạt Được] DESC, [Tổng Tiền Nhận Được (VNĐ)] DESC";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@NamHoc", namHoc));
                dgvTopGiaoVien.DataSource = dt;

                if (dgvTopGiaoVien.Columns.Contains("Tổng Tiền Nhận Được (VNĐ)") && dgvTopGiaoVien.Columns["Tổng Tiền Nhận Được (VNĐ)"] != null)
                {
                    dgvTopGiaoVien.Columns["Tổng Tiền Nhận Được (VNĐ)"]!.DefaultCellStyle.Format = "#,##0 VNĐ";
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi thống kê top giáo viên: " + ex.Message);
            }
        }

        /// <summary>
        /// Xuất dữ liệu của tab thống kê đang mở ra file CSV chuẩn UTF-8 (mở trực tiếp được bằng Excel).
        /// </summary>
        private void BtnXuatExcel_Click(object? sender, EventArgs e)
        {
            try
            {
                string namHoc = cboNamHoc.SelectedIndex > 0 ? cboNamHoc.SelectedItem?.ToString() ?? "" : "";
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
                                      dh.TenDanhHieu AS [Danh Hiệu Thi Đua],
                                      dh.CapKhenThuong AS [Cấp Khen Thưởng],
                                      kt.NamHoc AS [Năm Học],
                                      kt.HocKy AS [Kỳ Xét],
                                      kt.HinhThucKhen AS [Hình Thức Khen],
                                      ISNULL(kt.SoQuyetDinh, N'') AS [Số Quyết Định],
                                      CASE WHEN kt.NgayQuyetDinh IS NOT NULL THEN CONVERT(VARCHAR(10), kt.NgayQuyetDinh, 103) ELSE '' END AS [Ngày Quyết Định],
                                      ISNULL(kt.TienThuong, 0) AS [Tiền Thưởng (VNĐ)],
                                      ISNULL(kt.ThanhTich, N'') AS [Thành Tích / Ghi Chú]
                               FROM KhenThuong kt
                               JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                               LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                               JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                               WHERE (@NamHoc IS NULL OR @NamHoc = '' OR kt.NamHoc = @NamHoc)
                               ORDER BY kt.NamHoc DESC, ISNULL(kt.NgayQuyetDinh, '1900-01-01') DESC, gv.HoTen";

                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@NamHoc", namHoc));
                if (dt.Rows.Count == 0)
                {
                    UIHelper.MsgWarn("Không có dữ liệu khen thưởng giáo viên để xem trước và xuất!");
                    return;
                }

                // Hiển thị cửa sổ xem trước danh sách giáo viên được khen thưởng trước khi xuất file
                using Form previewDlg = new Form
                {
                    Text = "Xem Trước Danh Sách Giáo Viên Được Khen Thưởng Trước Khi Xuất Excel",
                    Size = new Size(1120, 620),
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = Color.FromArgb(244, 250, 251)
                };

                Panel pnlTop = UIHelper.CreateHeader("👁️ XEM TRƯỚC DANH SÁCH GIÁO VIÊN ĐƯỢC KHEN THƯỞNG", Color.FromArgb(13, 148, 136));
                Label lblSummary = new Label
                {
                    Dock = DockStyle.Top,
                    Height = 36,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(15, 0, 15, 0),
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(21, 94, 117),
                    BackColor = Color.FromArgb(240, 253, 250),
                    Text = $"📅 Năm học: {(string.IsNullOrEmpty(namHoc) ? "Tất cả các năm" : namHoc)}  |  🏆 Tổng số lượt khen thưởng: {dt.Rows.Count}"
                };

                DataGridView dgvPreview = UIHelper.CreateDataGridView(Color.FromArgb(14, 116, 144));
                dgvPreview.DataSource = dt;
                dgvPreview.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

                Panel pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.White, Padding = new Padding(15, 10, 15, 10) };
                bool confirmed = false;
                Button btnConfirm = UIHelper.CreateButton("✅ Xác Nhận Xuất Excel (.csv)", Color.FromArgb(13, 148, 136), new Point(730, 10), new Size(230, 34), (s, ev) =>
                {
                    confirmed = true;
                    previewDlg.Close();
                });
                Button btnCancel = UIHelper.CreateButton("❌ Hủy Bỏ", Color.FromArgb(100, 116, 139), new Point(975, 10), new Size(110, 34), (s, ev) => previewDlg.Close());
                pnlBottom.Controls.AddRange(new Control[] { btnConfirm, btnCancel });

                previewDlg.Controls.Add(dgvPreview);
                previewDlg.Controls.Add(pnlBottom);
                previewDlg.Controls.Add(lblSummary);
                previewDlg.Controls.Add(pnlTop);
                previewDlg.ShowDialog(this);

                if (!confirmed) return;

                SaveFileDialog sfd = new SaveFileDialog
                {
                    Filter = "File Excel CSV (*.csv)|*.csv",
                    FileName = $"BaoCao_ChiTietGV_KhenThuong_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        sb.Append("\"" + dt.Columns[i].ColumnName + "\"");
                        if (i < dt.Columns.Count - 1) sb.Append(",");
                    }
                    sb.AppendLine();

                    foreach (DataRow row in dt.Rows)
                    {
                        for (int i = 0; i < dt.Columns.Count; i++)
                        {
                            string cellVal = row[i] == DBNull.Value ? "" : row[i].ToString() ?? "";
                            sb.Append("\"" + cellVal.Replace("\"", "\"\"") + "\"");
                            if (i < dt.Columns.Count - 1) sb.Append(",");
                        }
                        sb.AppendLine();
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                    UIHelper.MsgSuccess("Xuất báo cáo chi tiết giáo viên khen thưởng thành công!\nĐường dẫn: " + sfd.FileName);
                }
            }
            catch (Exception ex)
            {
                UIHelper.MsgError("Lỗi xuất file: " + ex.Message);
            }
        }
    }
}
