using System;
using System.Configuration;
using System.Data;
using Microsoft.Data.SqlClient;

namespace QLThiDuaGiaoVien.Data
{
    /// <summary>
    /// Lớp DatabaseHelper: Quản lý kết nối và thực thi các thao tác CSDL bằng ADO.NET thuần.
    /// Viết ngắn gọn, rõ ràng, an toàn (chống SQL Injection), dễ hiểu khi bảo vệ đồ án.
    /// </summary>
    public static class DatabaseHelper
    {
        // Biến lưu tạm chuỗi kết nối sau khi đã đọc từ App.config để tái sử dụng nhiều lần
        private static string _connectionString = string.Empty;

        /// <summary>
        /// Chuỗi kết nối CSDL, ưu tiên đọc từ file App.config
        /// </summary>
        public static string ConnectionString
        {
            get
            {
                if (string.IsNullOrEmpty(_connectionString))
                {
                    try
                    {
                        // Đọc chuỗi kết nối có tên "QLThiDuaConnection" trong thẻ <connectionStrings> của App.config
                        var setting = ConfigurationManager.ConnectionStrings["QLThiDuaConnection"];
                        if (setting != null && !string.IsNullOrEmpty(setting.ConnectionString))
                        {
                            _connectionString = setting.ConnectionString;
                        }
                    }
                    catch { }

                    // Chuỗi kết nối dự phòng tới SQL Server LocalDB nếu không đọc được từ App.config
                    if (string.IsNullOrEmpty(_connectionString))
                    {
                        _connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=QLThiDuaGiaoVien;Integrated Security=True;TrustServerCertificate=True;";
                    }
                }
                return _connectionString;
            }
            set => _connectionString = value;
        }

        /// <summary>
        /// Tạo và mở kết nối SqlConnection tới SQL Server
        /// </summary>
        public static SqlConnection GetConnection()
        {
            SqlConnection conn = new SqlConnection(ConnectionString);
            // Chỉ gọi Open() khi kết nối đang ở trạng thái đóng
            if (conn.State == ConnectionState.Closed)
            {
                conn.Open();
            }
            return conn;
        }

        /// <summary>
        /// Tạo nhanh tham số SqlParameter, tự động gán DBNull nếu giá trị null (giúp tránh lỗi SQL và chống SQL Injection)
        /// </summary>
        public static SqlParameter Param(string name, object? value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        /// <summary>
        /// Thực thi truy vấn SELECT và trả về DataTable (SqlDataAdapter + DataTable)
        /// </summary>
        public static DataTable ExecuteQuery(string query, params SqlParameter[] parameters)
        {
            DataTable dt = new DataTable();
            // Khối using đảm bảo tự động đóng và giải phóng SqlConnection/SqlCommand/SqlDataAdapter sau khi dùng xong
            using (SqlConnection conn = GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }

                // SqlDataAdapter tự động đọc kết quả truy vấn và đổ vào bảng bộ nhớ DataTable
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dt);
                }
            }
            return dt;
        }

        /// <summary>
        /// Thực thi câu lệnh INSERT, UPDATE, DELETE (trả về số dòng bị ảnh hưởng)
        /// </summary>
        public static int ExecuteNonQuery(string query, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                int result = cmd.ExecuteNonQuery();

                // Tự động đồng bộ dữ liệu mới nhất ra file script QLThiDuaGiaoVien.sql khi có thay đổi dữ liệu
                if (result > 0)
                {
                    string q = query.TrimStart().ToUpperInvariant();
                    if (q.StartsWith("INSERT") || q.StartsWith("UPDATE") || q.StartsWith("DELETE"))
                    {
                        SyncToFileSql();
                    }
                }

                return result;
            }
        }

        /// <summary>
        /// Tự động cập nhật toàn bộ dữ liệu mới nhất từ CSDL ra file kịch bản QLThiDuaGiaoVien.sql
        /// </summary>
        public static void SyncToFileSql()
        {
            try
            {
                // Tìm đường dẫn tới file script SQL từ thư mục chạy (.exe) hoặc đường dẫn dự phòng
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string sqlPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, @"..\..\..\Database\QLThiDuaGiaoVien.sql"));
                if (!System.IO.File.Exists(sqlPath))
                {
                    sqlPath = @"d:\csn\QuanLyThiDuaGV\Database\QLThiDuaGiaoVien.sql";
                }
                if (!System.IO.File.Exists(sqlPath)) return;

                // Giữ nguyên phần đầu (tạo DB, tạo bảng, tài khoản mặc định) tính đến trước phần chèn Tổ chuyên môn
                string originalContent = System.IO.File.ReadAllText(sqlPath, System.Text.Encoding.UTF8);
                string marker = "-- Dữ liệu Tổ chuyên môn";
                int markerIdx = originalContent.IndexOf(marker);
                string headerPart = markerIdx > 0 ? originalContent.Substring(0, markerIdx).TrimEnd() : "";

                if (string.IsNullOrEmpty(headerPart)) return;

                // Dùng StringBuilder để ghép lại nội dung script SQL gồm phần đầu + dữ liệu mới từ các bảng
                var sb = new System.Text.StringBuilder();
                sb.AppendLine(headerPart);
                sb.AppendLine();

                // 1. Xuất dữ liệu bảng ToChuyenMon
                sb.AppendLine("-- Dữ liệu Tổ chuyên môn");
                DataTable dtTo = ExecuteQuery("SELECT MaTo, TenTo, GhiChu FROM ToChuyenMon ORDER BY MaTo");
                if (dtTo.Rows.Count > 0)
                {
                    sb.AppendLine("INSERT INTO ToChuyenMon (MaTo, TenTo, GhiChu) VALUES");
                    for (int i = 0; i < dtTo.Rows.Count; i++)
                    {
                        var r = dtTo.Rows[i];
                        string line = $"('{r["MaTo"]}', N'{r["TenTo"]}', N'{r["GhiChu"]}')" + (i == dtTo.Rows.Count - 1 ? ";" : ",");
                        sb.AppendLine(line);
                    }
                    sb.AppendLine("GO");
                    sb.AppendLine();
                }

                sb.AppendLine("-- Dữ liệu Giáo viên");
                DataTable dtGV = ExecuteQuery("SELECT MaGV, HoTen, GioiTinh, NgaySinh, SoDienThoai, Email, MaTo, ChucVu FROM GiaoVien ORDER BY MaGV");
                if (dtGV.Rows.Count > 0)
                {
                    sb.AppendLine("INSERT INTO GiaoVien (MaGV, HoTen, GioiTinh, NgaySinh, SoDienThoai, Email, MaTo, ChucVu) VALUES");
                    for (int i = 0; i < dtGV.Rows.Count; i++)
                    {
                        var r = dtGV.Rows[i];
                        string ns = r["NgaySinh"] is DateTime d ? d.ToString("yyyy-MM-dd") : "";
                        string line = $"('{r["MaGV"]}', N'{r["HoTen"]}', N'{r["GioiTinh"]}', '{ns}', '{r["SoDienThoai"]}', '{r["Email"]}', '{r["MaTo"]}', N'{r["ChucVu"]}')" + (i == dtGV.Rows.Count - 1 ? ";" : ",");
                        sb.AppendLine(line);
                    }
                    sb.AppendLine("GO");
                    sb.AppendLine();
                }

                sb.AppendLine("-- Dữ liệu Danh hiệu thi đua");
                DataTable dtDH = ExecuteQuery("SELECT MaDanhHieu, TenDanhHieu, CapKhenThuong, TieuChuan FROM DanhHieuThiDua ORDER BY MaDanhHieu");
                if (dtDH.Rows.Count > 0)
                {
                    sb.AppendLine("INSERT INTO DanhHieuThiDua (MaDanhHieu, TenDanhHieu, CapKhenThuong, TieuChuan) VALUES");
                    for (int i = 0; i < dtDH.Rows.Count; i++)
                    {
                        var r = dtDH.Rows[i];
                        string line = $"('{r["MaDanhHieu"]}', N'{r["TenDanhHieu"]}', N'{r["CapKhenThuong"]}', N'{r["TieuChuan"]}')" + (i == dtDH.Rows.Count - 1 ? ";" : ",");
                        sb.AppendLine(line);
                    }
                    sb.AppendLine("GO");
                    sb.AppendLine();
                }

                sb.AppendLine("-- Dữ liệu Khen thưởng");
                DataTable dtKT = ExecuteQuery("SELECT MaGV, NamHoc, HocKy, MaDanhHieu, HinhThucKhen, SoQuyetDinh, NgayQuyetDinh, TienThuong, ThanhTich FROM KhenThuong ORDER BY MaKT");
                if (dtKT.Rows.Count > 0)
                {
                    sb.AppendLine("INSERT INTO KhenThuong (MaGV, NamHoc, HocKy, MaDanhHieu, HinhThucKhen, SoQuyetDinh, NgayQuyetDinh, TienThuong, ThanhTich) VALUES");
                    for (int i = 0; i < dtKT.Rows.Count; i++)
                    {
                        var r = dtKT.Rows[i];
                        string nqd = r["NgayQuyetDinh"] != DBNull.Value && r["NgayQuyetDinh"] is DateTime d ? $"'{d:yyyy-MM-dd}'" : "NULL";
                        string sqd = r["SoQuyetDinh"] != DBNull.Value && !string.IsNullOrEmpty(r["SoQuyetDinh"].ToString()) ? $"N'{r["SoQuyetDinh"]}'" : "NULL";
                        string line = $"('{r["MaGV"]}', '{r["NamHoc"]}', N'{r["HocKy"]}', '{r["MaDanhHieu"]}', N'{r["HinhThucKhen"]}', {sqd}, {nqd}, {r["TienThuong"]}, N'{r["ThanhTich"]}')" + (i == dtKT.Rows.Count - 1 ? ";" : ",");
                        sb.AppendLine(line);
                    }
                    sb.AppendLine("GO");
                    sb.AppendLine();
                }

                AppendTableSql(sb, "Bộ tiêu chí minh chứng", "TieuChiMinhChung",
                    "MaTieuChi, TenTieuChi, NhomTieuChi, DiemChuan, DiemToiDa, MoTaThangDiem, YeuCauMinhChung", "MaTieuChi");
                AppendTableSql(sb, "Đăng ký thi đua", "DangKyThiDua",
                    "MaGV, NamHoc, HocKy, MaDanhHieu, MucXepLoai, NgayDangKy, TrangThai, GhiChu", "MaDK");
                AppendTableSql(sb, "Minh chứng", "MinhChung",
                    "MaGV, MaTieuChi, NamHoc, TenMinhChung, SoChungNhan, NgayCap, CoQuanCap, DiemQuyDoi, TenFile, DuongDanFile, LoaiFile, TrangThaiDuyet, GhiChu", "MaMC");
                AppendTableSql(sb, "Hướng dẫn học sinh giải phong trào", "HuongDanHocSinh",
                    "MaGV, MaTieuChi, NamHoc, TenGiaiPhongTrao, CapToChuc, TenHocSinh, Lop, ThanhTichDatDuoc, NgayDatGiai, DiemQuyDoi, TenFileScan, MinhChungScan, GhiChu", "MaHD");
                AppendTableSql(sb, "Đánh giá viên chức cuối năm", "DanhGiaVienChuc",
                    "MaGV, NamHoc, TongDiem, XepLoaiChinhThuc, NhanXet, NgayDanhGia, NguoiDanhGia", "MaDG");

                sb.AppendLine("-- KIỂM TRA LẠI DỮ LIỆU VỪA TẠO");
                sb.AppendLine("SELECT 'NguoiDung' AS Bang, COUNT(*) AS SoLuong FROM NguoiDung");
                sb.AppendLine("UNION ALL SELECT 'ToChuyenMon', COUNT(*) FROM ToChuyenMon");
                sb.AppendLine("UNION ALL SELECT 'GiaoVien', COUNT(*) FROM GiaoVien");
                sb.AppendLine("UNION ALL SELECT 'DanhHieuThiDua', COUNT(*) FROM DanhHieuThiDua");
                sb.AppendLine("UNION ALL SELECT 'KhenThuong', COUNT(*) FROM KhenThuong");
                sb.AppendLine("UNION ALL SELECT 'TieuChiMinhChung', COUNT(*) FROM TieuChiMinhChung");
                sb.AppendLine("UNION ALL SELECT 'DangKyThiDua', COUNT(*) FROM DangKyThiDua");
                sb.AppendLine("UNION ALL SELECT 'MinhChung', COUNT(*) FROM MinhChung");
                sb.AppendLine("UNION ALL SELECT 'HuongDanHocSinh', COUNT(*) FROM HuongDanHocSinh");
                sb.AppendLine("UNION ALL SELECT 'DanhGiaVienChuc', COUNT(*) FROM DanhGiaVienChuc;");
                sb.AppendLine("GO");

                System.IO.File.WriteAllText(sqlPath, sb.ToString(), System.Text.Encoding.UTF8);
            }
            catch
            {
                // Bỏ qua nếu có xung đột file để không ảnh hưởng luồng chính
            }
        }

        private static void AppendTableSql(System.Text.StringBuilder sb, string label, string tableName, string columns, string orderBy)
        {
            DataTable dt = ExecuteQuery($"SELECT {columns} FROM {tableName} ORDER BY {orderBy}");
            if (dt.Rows.Count == 0) return;
            sb.AppendLine($"-- Dữ liệu {label}");
            sb.AppendLine($"INSERT INTO {tableName} ({columns}) VALUES");
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                var r = dt.Rows[i];
                var vals = new System.Collections.Generic.List<string>(dt.Columns.Count);
                foreach (DataColumn col in dt.Columns)
                {
                    object v = r[col];
                    if (v == DBNull.Value || v == null) vals.Add("NULL");
                    else if (v is DateTime d) vals.Add($"'{d:yyyy-MM-dd}'");
                    else if (v is bool b) vals.Add(b ? "1" : "0");
                    else if (v is decimal or int or long or double or float) vals.Add(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) ?? "0");
                    else vals.Add($"N'{(v.ToString() ?? "").Replace("'", "''")}'");
                }
                sb.AppendLine($"({string.Join(", ", vals)}){(i == dt.Rows.Count - 1 ? ";" : ",")}");
            }
            sb.AppendLine("GO");
            sb.AppendLine();
        }

        /// <summary>
        /// Thực thi truy vấn trả về giá trị đơn lẻ (COUNT, SUM, MAX, MIN...)
        /// </summary>
        public static object? ExecuteScalar(string query, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                return cmd.ExecuteScalar();
            }
        }
    }
}
