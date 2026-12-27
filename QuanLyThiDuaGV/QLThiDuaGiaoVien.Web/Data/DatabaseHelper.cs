using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace QLThiDuaGiaoVien.Web.Data;

/// <summary>
/// Quản lý kết nối SQL Server và thực thi truy vấn ADO.NET thuần,
/// dùng chung CSDL QLThiDuaGiaoVien với ứng dụng Windows Forms.
/// </summary>
public static class DatabaseHelper
{
    // Đối tượng khóa luồng để tránh xung đột ghi file QLThiDuaGiaoVien.sql khi nhiều request web chạy đồng thời
    private static readonly object _syncLock = new();
    private static string _connectionString = string.Empty;
    private static string _contentRootPath = string.Empty;

    // Chuỗi kết nối mặc định tới SQL Server LocalDB (giống bản WinForms)
    public const string DefaultConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=QLThiDuaGiaoVien;Integrated Security=True;TrustServerCertificate=True;";

    /// <summary>
    /// Nhận cấu hình chuỗi kết nối từ appsettings.json và đường dẫn thư mục gốc của ứng dụng web.
    /// </summary>
    public static void Configure(IConfiguration configuration, string contentRootPath)
    {
        _contentRootPath = contentRootPath;
        string? configured = configuration.GetConnectionString("QLThiDuaConnection");
        _connectionString = string.IsNullOrWhiteSpace(configured)
            ? DefaultConnectionString
            : configured.Trim();
    }

    // Trả về chuỗi kết nối đang dùng (ưu tiên appsettings.json, nếu trống thì dùng mặc định)
    public static string ConnectionString =>
        string.IsNullOrEmpty(_connectionString) ? DefaultConnectionString : _connectionString;

    /// <summary>
    /// Tạo và mở kết nối SqlConnection tới SQL Server.
    /// </summary>
    public static SqlConnection GetConnection()
    {
        SqlConnection conn = new(ConnectionString);
        if (conn.State == ConnectionState.Closed)
        {
            conn.Open();
        }
        return conn;
    }

    /// <summary>
    /// Tạo tham số SqlParameter an toàn (tự chuyển null thành DBNull.Value).
    /// </summary>
    public static SqlParameter Param(string name, object? value) =>
        new(name, value ?? DBNull.Value);

    /// <summary>
    /// Thực thi câu lệnh SELECT và trả về kết quả dạng DataTable.
    /// </summary>
    public static DataTable ExecuteQuery(string query, params SqlParameter[] parameters)
    {
        DataTable dt = new();
        using SqlConnection conn = GetConnection();
        using SqlCommand cmd = new(query, conn);
        if (parameters is { Length: > 0 })
        {
            cmd.Parameters.AddRange(parameters);
        }
        using SqlDataAdapter adapter = new(cmd);
        adapter.Fill(dt);
        return dt;
    }

    /// <summary>
    /// Thực thi INSERT/UPDATE/DELETE, trả về số dòng bị tác động và đồng bộ ra file .sql.
    /// </summary>
    public static int ExecuteNonQuery(string query, params SqlParameter[] parameters)
    {
        using SqlConnection conn = GetConnection();
        using SqlCommand cmd = new(query, conn);
        if (parameters is { Length: > 0 })
        {
            cmd.Parameters.AddRange(parameters);
        }
        int result = cmd.ExecuteNonQuery();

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

    /// <summary>
    /// Thực thi truy vấn trả về 1 giá trị đơn lẻ (COUNT, SUM, OBJECT_ID...).
    /// </summary>
    public static object? ExecuteScalar(string query, params SqlParameter[] parameters)
    {
        using SqlConnection conn = GetConnection();
        using SqlCommand cmd = new(query, conn);
        if (parameters is { Length: > 0 })
        {
            cmd.Parameters.AddRange(parameters);
        }
        return cmd.ExecuteScalar();
    }

    /// <summary>
    /// Kiểm tra kết nối CSDL; nếu database hoặc các bảng chưa tồn tại thì tự động khởi tạo từ database/QLThiDuaGiaoVien.sql.
    /// Không ghi đè nếu CSDL và dữ liệu đã tồn tại.
    /// </summary>
    public static (bool Ok, string Message, string ServerInfo) EnsureDatabaseInitialized()
    {
        SqlConnectionStringBuilder csb;
        try
        {
            csb = new SqlConnectionStringBuilder(ConnectionString);
        }
        catch (Exception ex)
        {
            return (false, $"Chuỗi kết nối không hợp lệ: {ex.Message}", string.Empty);
        }

        string targetDb = string.IsNullOrWhiteSpace(csb.InitialCatalog) ? "QLThiDuaGiaoVien" : csb.InitialCatalog;
        string serverInfo = $"{csb.DataSource} / {targetDb}";

        try
        {
            using SqlConnection conn = GetConnection();
            using SqlCommand checkCmd = new("SELECT OBJECT_ID(N'dbo.NguoiDung', N'U')", conn);
            object? tableId = checkCmd.ExecuteScalar();
            if (tableId != null && tableId != DBNull.Value)
            {
                EnsureExtendedSchema(conn);
                return (true, "Đã kết nối cơ sở dữ liệu thành công.", serverInfo);
            }
        }
        catch (SqlException ex) when (ex.Number == 4060)
        {
            // Database chưa tồn tại trên SQL Server -> tiếp tục tạo từ file script bên dưới
        }
        catch (Exception ex)
        {
            return (false, $"Không kết nối được SQL Server ({serverInfo}): {ex.Message}", serverInfo);
        }

        // Thử kết nối vào master để kiểm tra/khởi tạo database từ script gốc
        try
        {
            var masterCsb = new SqlConnectionStringBuilder(ConnectionString)
            {
                InitialCatalog = "master"
            };
            using SqlConnection masterConn = new(masterCsb.ConnectionString);
            masterConn.Open();

            using (SqlCommand dbCheck = new("SELECT DB_ID(@db)", masterConn))
            {
                dbCheck.Parameters.AddWithValue("@db", targetDb);
                object? dbId = dbCheck.ExecuteScalar();
                if (dbId != null && dbId != DBNull.Value)
                {
                    using SqlCommand tblCheck = new($"SELECT OBJECT_ID(N'[{targetDb.Replace("]", "]]")}].dbo.NguoiDung', N'U')", masterConn);
                    object? tblId = tblCheck.ExecuteScalar();
                    if (tblId != null && tblId != DBNull.Value)
                    {
                        return (true, "Đã kết nối cơ sở dữ liệu thành công.", serverInfo);
                    }
                }
            }

            string? sqlPath = ResolveSqlScriptPath();
            if (sqlPath == null)
            {
                return (false, "Không tìm thấy file kịch bản database/QLThiDuaGiaoVien.sql để tự động khởi tạo CSDL.", serverInfo);
            }

            string script = File.ReadAllText(sqlPath, Encoding.UTF8).Replace("\r\n", "\n");
            string[] batches = Regex.Split(script, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            foreach (string batch in batches)
            {
                string trimmed = batch.Trim();
                if (string.IsNullOrWhiteSpace(trimmed)) continue;
                using SqlCommand batchCmd = new(trimmed, masterConn);
                batchCmd.ExecuteNonQuery();
            }

            return (true, "Đã tự động khởi tạo và kết nối cơ sở dữ liệu QLThiDuaGiaoVien.", serverInfo);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi khởi tạo/kết nối SQL Server ({serverInfo}): {ex.Message}", serverInfo);
        }
    }

    /// <summary>
    /// Tìm đường dẫn tới file script database/QLThiDuaGiaoVien.sql từ thư mục project hoặc thư mục chạy.
    /// </summary>
    private static string? ResolveSqlScriptPath()
    {
        var candidates = new List<string>();
        if (!string.IsNullOrEmpty(_contentRootPath))
        {
            candidates.Add(Path.GetFullPath(Path.Combine(_contentRootPath, "..", "database", "QLThiDuaGiaoVien.sql")));
            candidates.Add(Path.GetFullPath(Path.Combine(_contentRootPath, "..", "Database", "QLThiDuaGiaoVien.sql")));
        }

        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        candidates.Add(Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "database", "QLThiDuaGiaoVien.sql")));
        candidates.Add(@"d:\csn\QuanLyThiDuaGV\database\QLThiDuaGiaoVien.sql");

        return candidates.FirstOrDefault(File.Exists);
    }

    // Nhân đôi dấu nháy đơn (') để chuỗi xuất ra câu lệnh INSERT SQL không bị lỗi cú pháp
    private static string EscapeSql(object? value) =>
        (value == null || value == DBNull.Value) ? string.Empty : (value.ToString() ?? string.Empty).Replace("'", "''");

    /// <summary>
    /// Tự động đồng bộ dữ liệu mới nhất từ CSDL ra file database/QLThiDuaGiaoVien.sql
    /// (giữ đồng bộ với ứng dụng WinForms).
    /// </summary>
    public static void SyncToFileSql()
    {
        lock (_syncLock)
        {
            try
            {
                string? sqlPath = ResolveSqlScriptPath();
                if (sqlPath == null) return;

                string originalContent = File.ReadAllText(sqlPath, Encoding.UTF8);
                const string accountMarker = "-- Dữ liệu tài khoản";
                const string fallbackMarker = "-- Dữ liệu Tổ chuyên môn";
                int markerIdx = originalContent.IndexOf(accountMarker, StringComparison.Ordinal);
                bool syncUsers = markerIdx > 0;
                if (!syncUsers)
                {
                    markerIdx = originalContent.IndexOf(fallbackMarker, StringComparison.Ordinal);
                }
                string headerPart = markerIdx > 0 ? originalContent[..markerIdx].TrimEnd() : string.Empty;
                if (string.IsNullOrEmpty(headerPart)) return;

                var sb = new StringBuilder();
                sb.AppendLine(headerPart);
                sb.AppendLine();

                if (syncUsers)
                {
                    sb.AppendLine("-- Dữ liệu tài khoản");
                    DataTable dtUsers = ExecuteQuery("SELECT TaiKhoan, MatKhau, HoTen, Quyen FROM NguoiDung ORDER BY TaiKhoan");
                    if (dtUsers.Rows.Count > 0)
                    {
                        sb.AppendLine("INSERT INTO NguoiDung (TaiKhoan, MatKhau, HoTen, Quyen) VALUES");
                        for (int i = 0; i < dtUsers.Rows.Count; i++)
                        {
                            var r = dtUsers.Rows[i];
                            string line = $"('{EscapeSql(r["TaiKhoan"])}', N'{EscapeSql(r["MatKhau"])}', N'{EscapeSql(r["HoTen"])}', N'{EscapeSql(r["Quyen"])}')" +
                                          (i == dtUsers.Rows.Count - 1 ? ";" : ",");
                            sb.AppendLine(line);
                        }
                        sb.AppendLine("GO");
                        sb.AppendLine();
                    }
                }

                sb.AppendLine("-- Dữ liệu Tổ chuyên môn");
                DataTable dtTo = ExecuteQuery("SELECT MaTo, TenTo, GhiChu FROM ToChuyenMon ORDER BY MaTo");
                if (dtTo.Rows.Count > 0)
                {
                    sb.AppendLine("INSERT INTO ToChuyenMon (MaTo, TenTo, GhiChu) VALUES");
                    for (int i = 0; i < dtTo.Rows.Count; i++)
                    {
                        var r = dtTo.Rows[i];
                        string line = $"('{EscapeSql(r["MaTo"])}', N'{EscapeSql(r["TenTo"])}', N'{EscapeSql(r["GhiChu"])}')" +
                                      (i == dtTo.Rows.Count - 1 ? ";" : ",");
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
                        string ns = r["NgaySinh"] is DateTime d ? d.ToString("yyyy-MM-dd") : string.Empty;
                        string maToVal = r["MaTo"] == DBNull.Value || string.IsNullOrWhiteSpace(r["MaTo"].ToString())
                            ? "NULL"
                            : $"'{EscapeSql(r["MaTo"])}'";
                        string line = $"('{EscapeSql(r["MaGV"])}', N'{EscapeSql(r["HoTen"])}', N'{EscapeSql(r["GioiTinh"])}', '{ns}', '{EscapeSql(r["SoDienThoai"])}', '{EscapeSql(r["Email"])}', {maToVal}, N'{EscapeSql(r["ChucVu"])}')" +
                                      (i == dtGV.Rows.Count - 1 ? ";" : ",");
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
                        string line = $"('{EscapeSql(r["MaDanhHieu"])}', N'{EscapeSql(r["TenDanhHieu"])}', N'{EscapeSql(r["CapKhenThuong"])}', N'{EscapeSql(r["TieuChuan"])}')" +
                                      (i == dtDH.Rows.Count - 1 ? ";" : ",");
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
                        string sqd = r["SoQuyetDinh"] != DBNull.Value && !string.IsNullOrEmpty(r["SoQuyetDinh"].ToString())
                            ? $"N'{EscapeSql(r["SoQuyetDinh"])}'"
                            : "NULL";
                        string tien = r["TienThuong"] != DBNull.Value ? Convert.ToDecimal(r["TienThuong"]).ToString(System.Globalization.CultureInfo.InvariantCulture) : "0";
                        string line = $"('{EscapeSql(r["MaGV"])}', '{EscapeSql(r["NamHoc"])}', N'{EscapeSql(r["HocKy"])}', '{EscapeSql(r["MaDanhHieu"])}', N'{EscapeSql(r["HinhThucKhen"])}', {sqd}, {nqd}, {tien}, N'{EscapeSql(r["ThanhTich"])}')" +
                                      (i == dtKT.Rows.Count - 1 ? ";" : ",");
                        sb.AppendLine(line);
                    }
                    sb.AppendLine("GO");
                    sb.AppendLine();
                }

                AppendTableSql(sb, "Bộ tiêu chí minh chứng", "TieuChiMinhChung",
                    "MaTieuChi, TenTieuChi, NhomTieuChi, DiemChuan, DiemToiDa, MoTaThangDiem, YeuCauMinhChung",
                    "MaTieuChi");
                AppendTableSql(sb, "Đăng ký thi đua", "DangKyThiDua",
                    "MaGV, NamHoc, HocKy, MaDanhHieu, MucXepLoai, NgayDangKy, TrangThai, GhiChu",
                    "MaDK");
                AppendTableSql(sb, "Minh chứng", "MinhChung",
                    "MaGV, MaTieuChi, NamHoc, TenMinhChung, SoChungNhan, NgayCap, CoQuanCap, DiemQuyDoi, TenFile, DuongDanFile, LoaiFile, TrangThaiDuyet, GhiChu",
                    "MaMC");
                AppendTableSql(sb, "Hướng dẫn học sinh giải phong trào", "HuongDanHocSinh",
                    "MaGV, MaTieuChi, NamHoc, TenGiaiPhongTrao, CapToChuc, TenHocSinh, Lop, ThanhTichDatDuoc, NgayDatGiai, DiemQuyDoi, TenFileScan, MinhChungScan, GhiChu",
                    "MaHD");
                AppendTableSql(sb, "Đánh giá viên chức cuối năm", "DanhGiaVienChuc",
                    "MaGV, NamHoc, TongDiem, XepLoaiChinhThuc, NhanXet, NgayDanhGia, NguoiDanhGia",
                    "MaDG");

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

                File.WriteAllText(sqlPath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Bỏ qua nếu có xung đột file để không ảnh hưởng luồng chính
            }
        }
    }

    private static void AppendTableSql(StringBuilder sb, string label, string tableName, string columns, string orderBy)
    {
        DataTable dt = ExecuteQuery($"SELECT {columns} FROM {tableName} ORDER BY {orderBy}");
        if (dt.Rows.Count == 0) return;

        sb.AppendLine($"-- Dữ liệu {label}");
        sb.AppendLine($"INSERT INTO {tableName} ({columns}) VALUES");
        for (int i = 0; i < dt.Rows.Count; i++)
        {
            var r = dt.Rows[i];
            var vals = new List<string>(dt.Columns.Count);
            foreach (DataColumn col in dt.Columns)
            {
                object v = r[col];
                if (v == DBNull.Value || v == null) vals.Add("NULL");
                else if (v is DateTime d) vals.Add($"'{d:yyyy-MM-dd}'");
                else if (v is bool b) vals.Add(b ? "1" : "0");
                else if (v is decimal or int or long or double or float) vals.Add(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) ?? "0");
                else vals.Add($"N'{EscapeSql(v)}'");
            }
            sb.AppendLine($"({string.Join(", ", vals)}){(i == dt.Rows.Count - 1 ? ";" : ",")}");
        }
        sb.AppendLine("GO");
        sb.AppendLine();
    }

    private static void EnsureExtendedSchema(SqlConnection conn)
    {
        string? sqlPath = ResolveSqlScriptPath();
        if (sqlPath == null) return;
        string script = File.ReadAllText(sqlPath, Encoding.UTF8);
        string[] tableChecks =
        [
            "TieuChiMinhChung",
            "DangKyThiDua",
            "MinhChung",
            "HuongDanHocSinh",
            "DanhGiaVienChuc",
            "PhieuDanhGiaNhiemVu",
            "PhieuDanhGiaChiTiet"
        ];
        foreach (string tbl in tableChecks)
        {
            using SqlCommand check = new($"SELECT OBJECT_ID(N'dbo.{tbl}', N'U')", conn);
            object? id = check.ExecuteScalar();
            if (id != null && id != DBNull.Value) continue;

            string marker = $"CREATE TABLE {tbl}";
            int start = script.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (start < 0) continue;
            int end = script.IndexOf("\nGO", start, StringComparison.OrdinalIgnoreCase);
            if (end < 0) end = script.Length;
            string createSql = script[start..end].Trim();
            using SqlCommand createCmd = new(createSql, conn);
            createCmd.ExecuteNonQuery();
        }
    }
}
