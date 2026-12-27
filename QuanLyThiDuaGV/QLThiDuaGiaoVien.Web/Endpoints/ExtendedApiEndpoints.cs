using System.Data;
using System.Globalization;
using QLThiDuaGiaoVien.Web.Data;
using QLThiDuaGiaoVien.Web.Models;

namespace QLThiDuaGiaoVien.Web.Endpoints;

public static class ExtendedApiEndpoints
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png", ".webp"
    };
    private const long MaxUploadBytes = 10 * 1024 * 1024;

    public static void MapExtendedApiEndpoints(this WebApplication app)
    {
        string uploadRoot = Path.Combine(app.Environment.ContentRootPath, "App_Data", "uploads");
        Directory.CreateDirectory(uploadRoot);

        // ================== PHỤC VỤ FILE SCAN MINH CHỨNG (CÓ XÁC THỰC) ==================
        app.MapGet("/api/files/{storedName}", (HttpContext ctx, string storedName) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            string safeName = Path.GetFileName(storedName);
            if (string.IsNullOrWhiteSpace(safeName) || safeName != storedName)
            {
                return Results.BadRequest(new { message = "Tên file không hợp lệ." });
            }
            string fullPath = Path.Combine(uploadRoot, safeName);
            if (!File.Exists(fullPath))
            {
                return Results.NotFound(new { message = "Không tìm thấy file minh chứng." });
            }
            string ext = Path.GetExtension(fullPath).ToLowerInvariant();
            string contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };
            return Results.File(fullPath, contentType, enableRangeProcessing: true);
        });

        // ================== YÊU CẦU 5: BỘ TIÊU CHÍ & THANG ĐIỂM ==================
        app.MapGet("/api/tieuchi", (HttpContext ctx, string? keyword) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                string kw = (keyword ?? string.Empty).Trim();
                const string sql = """
                    SELECT MaTieuChi, TenTieuChi, NhomTieuChi, DiemChuan, DiemToiDa,
                           ISNULL(MoTaThangDiem, N'') AS MoTaThangDiem,
                           ISNULL(YeuCauMinhChung, N'') AS YeuCauMinhChung
                    FROM TieuChiMinhChung
                    WHERE (@Keyword = '' OR MaTieuChi LIKE @Keyword OR TenTieuChi LIKE @Keyword OR NhomTieuChi LIKE @Keyword)
                    ORDER BY NhomTieuChi, MaTieuChi
                    """;
                DataTable dt = DatabaseHelper.ExecuteQuery(sql,
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(kw) ? "" : $"%{kw}%"));
                var items = dt.Rows.Cast<DataRow>().Select(r => new
                {
                    maTieuChi = r["MaTieuChi"].ToString() ?? "",
                    tenTieuChi = r["TenTieuChi"].ToString() ?? "",
                    nhomTieuChi = r["NhomTieuChi"].ToString() ?? "",
                    diemChuan = Convert.ToDecimal(r["DiemChuan"]),
                    diemToiDa = Convert.ToDecimal(r["DiemToiDa"]),
                    moTaThangDiem = r["MoTaThangDiem"].ToString() ?? "",
                    yeuCauMinhChung = r["YeuCauMinhChung"].ToString() ?? ""
                }).ToList();
                return Results.Ok(new { items, totalCount = items.Count });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi tải bộ tiêu chí"); }
        });

        app.MapPost("/api/tieuchi", (HttpContext ctx, TieuChiRequest req) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            string ma = (req.MaTieuChi ?? "").Trim();
            string ten = (req.TenTieuChi ?? "").Trim();
            string nhom = string.IsNullOrWhiteSpace(req.NhomTieuChi) ? "Giảng dạy & Chuyên môn" : req.NhomTieuChi.Trim();
            if (string.IsNullOrEmpty(ma) || string.IsNullOrEmpty(ten))
                return Results.BadRequest(new { message = "Vui lòng nhập Mã tiêu chí và Tên tiêu chí!" });
            if (req.DiemChuan < 0 || req.DiemToiDa <= 0 || req.DiemChuan > req.DiemToiDa)
                return Results.BadRequest(new { message = "Thang điểm không hợp lệ (0 <= Điểm chuẩn <= Điểm tối đa)." });
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    """
                    INSERT INTO TieuChiMinhChung (MaTieuChi, TenTieuChi, NhomTieuChi, DiemChuan, DiemToiDa, MoTaThangDiem, YeuCauMinhChung)
                    VALUES (@Ma, @Ten, @Nhom, @DC, @DM, @MoTa, @YeuCau)
                    """,
                    DatabaseHelper.Param("@Ma", ma),
                    DatabaseHelper.Param("@Ten", ten),
                    DatabaseHelper.Param("@Nhom", nhom),
                    DatabaseHelper.Param("@DC", req.DiemChuan),
                    DatabaseHelper.Param("@DM", req.DiemToiDa),
                    DatabaseHelper.Param("@MoTa", (req.MoTaThangDiem ?? "").Trim()),
                    DatabaseHelper.Param("@YeuCau", (req.YeuCauMinhChung ?? "").Trim()));
                return res > 0 ? Results.Ok(new { message = "Đã thêm tiêu chí minh chứng!" }) : Results.BadRequest(new { message = "Không thể thêm tiêu chí." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi thêm tiêu chí"); }
        });

        app.MapPut("/api/tieuchi/{ma}", (HttpContext ctx, string ma, TieuChiRequest req) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            string target = Uri.UnescapeDataString(ma).Trim();
            string ten = (req.TenTieuChi ?? "").Trim();
            if (string.IsNullOrEmpty(ten))
                return Results.BadRequest(new { message = "Tên tiêu chí không được để trống!" });
            if (req.DiemChuan < 0 || req.DiemToiDa <= 0 || req.DiemChuan > req.DiemToiDa)
                return Results.BadRequest(new { message = "Thang điểm không hợp lệ (0 <= Điểm chuẩn <= Điểm tối đa)." });
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    """
                    UPDATE TieuChiMinhChung
                    SET TenTieuChi = @Ten, NhomTieuChi = @Nhom, DiemChuan = @DC,
                        DiemToiDa = @DM, MoTaThangDiem = @MoTa, YeuCauMinhChung = @YeuCau
                    WHERE MaTieuChi = @Ma
                    """,
                    DatabaseHelper.Param("@Ma", target),
                    DatabaseHelper.Param("@Ten", ten),
                    DatabaseHelper.Param("@Nhom", string.IsNullOrWhiteSpace(req.NhomTieuChi) ? "Giảng dạy & Chuyên môn" : req.NhomTieuChi.Trim()),
                    DatabaseHelper.Param("@DC", req.DiemChuan),
                    DatabaseHelper.Param("@DM", req.DiemToiDa),
                    DatabaseHelper.Param("@MoTa", (req.MoTaThangDiem ?? "").Trim()),
                    DatabaseHelper.Param("@YeuCau", (req.YeuCauMinhChung ?? "").Trim()));
                return res > 0 ? Results.Ok(new { message = "Đã cập nhật tiêu chí!" }) : Results.NotFound(new { message = "Không tìm thấy tiêu chí." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi cập nhật tiêu chí"); }
        });

        app.MapDelete("/api/tieuchi/{ma}", (HttpContext ctx, string ma) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM TieuChiMinhChung WHERE MaTieuChi = @Ma",
                    DatabaseHelper.Param("@Ma", Uri.UnescapeDataString(ma).Trim()));
                return res > 0 ? Results.Ok(new { message = "Đã xóa tiêu chí!" }) : Results.NotFound(new { message = "Không tìm thấy tiêu chí." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xóa tiêu chí"); }
        });

        // ================== YÊU CẦU 3: ĐĂNG KÝ THI ĐUA GIÁO VIÊN ==================
        app.MapGet("/api/dangky", (HttpContext ctx, string? namHoc, string? mucXepLoai, string? keyword) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                string kw = (keyword ?? "").Trim();
                const string sql = """
                    SELECT dk.MaDK, dk.MaGV, gv.HoTen, ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo,
                           gv.ChucVu, dk.NamHoc, dk.HocKy, ISNULL(dk.MaDanhHieu, '') AS MaDanhHieu,
                           ISNULL(dh.TenDanhHieu, N'Chưa chọn danh hiệu') AS TenDanhHieu,
                           dk.MucXepLoai, dk.NgayDangKy, dk.TrangThai, ISNULL(dk.GhiChu, N'') AS GhiChu
                    FROM DangKyThiDua dk
                    JOIN GiaoVien gv ON dk.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    LEFT JOIN DanhHieuThiDua dh ON dk.MaDanhHieu = dh.MaDanhHieu
                    WHERE (@NamHoc = '' OR dk.NamHoc = @NamHoc)
                      AND (@Muc = '' OR dk.MucXepLoai = @Muc)
                      AND (@Keyword = '' OR gv.HoTen LIKE @Keyword OR gv.MaGV LIKE @Keyword OR dh.TenDanhHieu LIKE @Keyword)
                    ORDER BY dk.NamHoc DESC, dk.MaDK DESC
                    """;
                DataTable dt = DatabaseHelper.ExecuteQuery(sql,
                    DatabaseHelper.Param("@NamHoc", (namHoc ?? "").Trim()),
                    DatabaseHelper.Param("@Muc", (mucXepLoai ?? "").Trim()),
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(kw) ? "" : $"%{kw}%"));
                var items = dt.Rows.Cast<DataRow>().Select(r => new
                {
                    maDK = Convert.ToInt32(r["MaDK"]),
                    maGV = r["MaGV"].ToString() ?? "",
                    hoTenGV = r["HoTen"].ToString() ?? "",
                    tenTo = r["TenTo"].ToString() ?? "",
                    chucVu = r["ChucVu"].ToString() ?? "",
                    namHoc = r["NamHoc"].ToString() ?? "",
                    hocKy = r["HocKy"].ToString() ?? "",
                    maDanhHieu = r["MaDanhHieu"].ToString() ?? "",
                    tenDanhHieu = r["TenDanhHieu"].ToString() ?? "",
                    mucXepLoai = r["MucXepLoai"].ToString() ?? "",
                    ngayDangKy = r["NgayDangKy"] is DateTime d ? d.ToString("yyyy-MM-dd") : "",
                    ngayDangKyDisplay = r["NgayDangKy"] is DateTime d2 ? d2.ToString("dd/MM/yyyy") : "",
                    trangThai = r["TrangThai"].ToString() ?? "",
                    ghiChu = r["GhiChu"].ToString() ?? ""
                }).ToList();
                return Results.Ok(new { items, totalCount = items.Count });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi tải danh sách đăng ký thi đua"); }
        });

        app.MapGet("/api/dangky/export", (HttpContext ctx, string? namHoc) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                string nh = (namHoc ?? "").Trim();
                const string sql = """
                    SELECT ROW_NUMBER() OVER (ORDER BY dk.NamHoc DESC, ISNULL(tcm.TenTo, N'ZZZ'), gv.HoTen) AS [STT],
                           dk.MaGV AS [Mã GV], gv.HoTen AS [Họ và Tên GV],
                           ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS [Tổ Chuyên Môn], gv.ChucVu AS [Chức Vụ],
                           dk.NamHoc AS [Năm Học], dk.HocKy AS [Kỳ Đăng Ký],
                           ISNULL(dh.TenDanhHieu, N'') AS [Danh Hiệu Đăng Ký],
                           dk.MucXepLoai AS [Mục Tiêu Xếp Loại],
                           dk.NgayDangKy AS [Ngày Đăng Ký], dk.TrangThai AS [Trạng Thái],
                           ISNULL(dk.GhiChu, N'') AS [Ghi Chú]
                    FROM DangKyThiDua dk
                    JOIN GiaoVien gv ON dk.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    LEFT JOIN DanhHieuThiDua dh ON dk.MaDanhHieu = dh.MaDanhHieu
                    WHERE (@NamHoc = '' OR dk.NamHoc = @NamHoc)
                    ORDER BY dk.NamHoc DESC, ISNULL(tcm.TenTo, N'ZZZ'), gv.HoTen
                    """;
                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@NamHoc", nh));
                byte[] xlsx = ExcelExporter.BuildWorkbook(
                    new ExcelSheetData("DangKyThiDua", $"DANH SÁCH GIÁO VIÊN ĐĂNG KÝ THI ĐUA {(string.IsNullOrEmpty(nh) ? "" : $"- NĂM HỌC {nh}")}", dt));
                return Results.File(xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"DangKyThiDua_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xuất Excel đăng ký thi đua"); }
        });

        app.MapPost("/api/dangky", (HttpContext ctx, DangKyThiDuaRequest req) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            string maGV = (req.MaGV ?? "").Trim();
            string namHoc = (req.NamHoc ?? "").Trim();
            string hocKy = string.IsNullOrWhiteSpace(req.HocKy) ? "Cả năm" : req.HocKy.Trim();
            string muc = string.IsNullOrWhiteSpace(req.MucXepLoai) ? "Khá" : req.MucXepLoai.Trim();
            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(namHoc))
                return Results.BadRequest(new { message = "Vui lòng chọn Giáo viên và Năm học!" });
            DateTime ngayDK = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(req.NgayDangKy) && !ApiEndpoints.TryParseDate(req.NgayDangKy, out ngayDK))
                return Results.BadRequest(new { message = "Ngày đăng ký không hợp lệ!" });
            string? dateErr = ValidateRegistrationDate(namHoc, ngayDK);
            if (dateErr != null)
                return Results.BadRequest(new { message = dateErr });
            try
            {
                string maDH = (req.MaDanhHieu ?? "").Trim();

                // Cho phép đăng ký nhiều danh hiệu KHÁC NHAU trong cùng 1 học kỳ/năm học; chỉ chặn trùng CÙNG danh hiệu
                object? dup = DatabaseHelper.ExecuteScalar(
                    """
                    SELECT COUNT(*) FROM DangKyThiDua
                    WHERE MaGV = @MaGV AND NamHoc = @NamHoc AND HocKy = @HocKy
                      AND ISNULL(MaDanhHieu, '') = @MaDH
                    """,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", hocKy),
                    DatabaseHelper.Param("@MaDH", maDH));
                if (dup != null && Convert.ToInt32(dup) > 0)
                    return Results.Conflict(new
                    {
                        message = string.IsNullOrEmpty(maDH)
                            ? $"Giáo viên [{maGV}] đã có phiếu đăng ký chưa chọn danh hiệu cho {hocKy} năm học {namHoc}!"
                            : $"Giáo viên [{maGV}] đã đăng ký danh hiệu [{maDH}] cho {hocKy} năm học {namHoc} rồi (không được trùng danh hiệu)!"
                    });

                // Riêng Bằng khen tỉnh (Cấp Tỉnh): bắt buộc đạt đủ LDT & CSTDCB 3 năm liên tiếp trở lên mới được ghi vô
                string? provErr = CheckProvincial3YearsForRegistration(maGV, maDH, namHoc);
                if (provErr != null)
                    return Results.BadRequest(new { message = provErr });

                int res = DatabaseHelper.ExecuteNonQuery(
                    """
                    INSERT INTO DangKyThiDua (MaGV, NamHoc, HocKy, MaDanhHieu, MucXepLoai, NgayDangKy, TrangThai, GhiChu)
                    VALUES (@MaGV, @NamHoc, @HocKy, @MaDH, @Muc, @NgayDK, @TrangThai, @GhiChu)
                    """,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", hocKy),
                    DatabaseHelper.Param("@MaDH", string.IsNullOrEmpty(maDH) ? DBNull.Value : maDH),
                    DatabaseHelper.Param("@Muc", muc),
                    DatabaseHelper.Param("@NgayDK", ngayDK.Date),
                    DatabaseHelper.Param("@TrangThai", string.IsNullOrWhiteSpace(req.TrangThai) ? "Đã đăng ký" : req.TrangThai.Trim()),
                    DatabaseHelper.Param("@GhiChu", (req.GhiChu ?? "").Trim()));
                return res > 0 ? Results.Ok(new { message = "Đã ghi nhận đăng ký thi đua!" }) : Results.BadRequest(new { message = "Không thể lưu đăng ký." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi thêm đăng ký thi đua"); }
        });

        app.MapPut("/api/dangky/{maDK:int}", (HttpContext ctx, int maDK, DangKyThiDuaRequest req) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            string namHoc = (req.NamHoc ?? "").Trim();
            DateTime ngayDK = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(req.NgayDangKy) && !ApiEndpoints.TryParseDate(req.NgayDangKy, out ngayDK))
                return Results.BadRequest(new { message = "Ngày đăng ký không hợp lệ!" });
            string? dateErr = ValidateRegistrationDate(namHoc, ngayDK);
            if (dateErr != null)
                return Results.BadRequest(new { message = dateErr });
            try
            {
                string maGVPut = (req.MaGV ?? "").Trim();
                string hocKyPut = string.IsNullOrWhiteSpace(req.HocKy) ? "Cả năm" : req.HocKy.Trim();
                string maDHPut = (req.MaDanhHieu ?? "").Trim();

                object? dup = DatabaseHelper.ExecuteScalar(
                    """
                    SELECT COUNT(*) FROM DangKyThiDua
                    WHERE MaGV = @MaGV AND NamHoc = @NamHoc AND HocKy = @HocKy
                      AND ISNULL(MaDanhHieu, '') = @MaDH AND MaDK <> @MaDK
                    """,
                    DatabaseHelper.Param("@MaGV", maGVPut),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", hocKyPut),
                    DatabaseHelper.Param("@MaDH", maDHPut),
                    DatabaseHelper.Param("@MaDK", maDK));
                if (dup != null && Convert.ToInt32(dup) > 0)
                    return Results.Conflict(new { message = $"Giáo viên [{maGVPut}] đã đăng ký danh hiệu [{maDHPut}] cho {hocKyPut} năm học {namHoc} rồi (không được trùng danh hiệu)!" });

                string? provErr = CheckProvincial3YearsForRegistration(maGVPut, maDHPut, namHoc);
                if (provErr != null)
                    return Results.BadRequest(new { message = provErr });

                int res = DatabaseHelper.ExecuteNonQuery(
                    """
                    UPDATE DangKyThiDua
                    SET MaGV = @MaGV, NamHoc = @NamHoc, HocKy = @HocKy, MaDanhHieu = @MaDH,
                        MucXepLoai = @Muc, NgayDangKy = @NgayDK, TrangThai = @TrangThai, GhiChu = @GhiChu
                    WHERE MaDK = @MaDK
                    """,
                    DatabaseHelper.Param("@MaDK", maDK),
                    DatabaseHelper.Param("@MaGV", maGVPut),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", hocKyPut),
                    DatabaseHelper.Param("@MaDH", string.IsNullOrEmpty(maDHPut) ? DBNull.Value : maDHPut),
                    DatabaseHelper.Param("@Muc", string.IsNullOrWhiteSpace(req.MucXepLoai) ? "Khá" : req.MucXepLoai.Trim()),
                    DatabaseHelper.Param("@NgayDK", ngayDK.Date),
                    DatabaseHelper.Param("@TrangThai", string.IsNullOrWhiteSpace(req.TrangThai) ? "Đã đăng ký" : req.TrangThai.Trim()),
                    DatabaseHelper.Param("@GhiChu", (req.GhiChu ?? "").Trim()));
                return res > 0 ? Results.Ok(new { message = "Đã cập nhật đăng ký thi đua!" }) : Results.NotFound(new { message = "Không tìm thấy đăng ký." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi cập nhật đăng ký thi đua"); }
        });

        app.MapDelete("/api/dangky/{maDK:int}", (HttpContext ctx, int maDK) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            try
            {
                DataTable dt = DatabaseHelper.ExecuteQuery(
                    "SELECT MaGV, NamHoc, HocKy, ISNULL(MaDanhHieu, '') AS MaDanhHieu FROM DangKyThiDua WHERE MaDK = @MaDK",
                    DatabaseHelper.Param("@MaDK", maDK));
                if (dt.Rows.Count == 0) return Results.NotFound(new { message = "Không tìm thấy đăng ký." });

                string maGV = dt.Rows[0]["MaGV"].ToString() ?? "";
                string namHoc = dt.Rows[0]["NamHoc"].ToString() ?? "";
                string hocKy = dt.Rows[0]["HocKy"].ToString() ?? "";
                string maDH = dt.Rows[0]["MaDanhHieu"].ToString() ?? "";

                DatabaseHelper.ExecuteNonQuery("DELETE FROM DangKyThiDua WHERE MaDK = @MaDK", DatabaseHelper.Param("@MaDK", maDK));

                int removedKt;
                if (!string.IsNullOrEmpty(maDH))
                {
                    // Chỉ xóa khen thưởng đúng danh hiệu + học kỳ vừa hủy đăng ký
                    removedKt = DatabaseHelper.ExecuteNonQuery(
                        "DELETE FROM KhenThuong WHERE MaGV = @MaGV AND NamHoc = @NamHoc AND HocKy = @HocKy AND MaDanhHieu = @MaDH",
                        DatabaseHelper.Param("@MaGV", maGV),
                        DatabaseHelper.Param("@NamHoc", namHoc),
                        DatabaseHelper.Param("@HocKy", hocKy),
                        DatabaseHelper.Param("@MaDH", maDH));
                }
                else
                {
                    object? remainObj = DatabaseHelper.ExecuteScalar(
                        "SELECT COUNT(*) FROM DangKyThiDua WHERE MaGV = @MaGV AND NamHoc = @NamHoc",
                        DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@NamHoc", namHoc));
                    int remain = remainObj != null && remainObj != DBNull.Value ? Convert.ToInt32(remainObj) : 0;
                    removedKt = (remain == 0 || string.Equals(hocKy, "Cả năm", StringComparison.OrdinalIgnoreCase))
                        ? DatabaseHelper.ExecuteNonQuery(
                            "DELETE FROM KhenThuong WHERE MaGV = @MaGV AND NamHoc = @NamHoc",
                            DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@NamHoc", namHoc))
                        : DatabaseHelper.ExecuteNonQuery(
                            "DELETE FROM KhenThuong WHERE MaGV = @MaGV AND NamHoc = @NamHoc AND HocKy = @HocKy",
                            DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@NamHoc", namHoc), DatabaseHelper.Param("@HocKy", hocKy));
                }

                // Đồng bộ xóa dây chuyền các bằng Cấp Cơ sở / Cấp Tỉnh không còn đủ điều kiện
                var (deletedCoSo, deletedTinh) = ApiEndpoints.CleanupDependentAwards(maGV);
                int totalRemoved = removedKt + deletedCoSo + deletedTinh;

                string msg = totalRemoved > 0
                    ? $"Đã xóa đăng ký thi đua năm học {namHoc} và đồng bộ gỡ {totalRemoved} lượt khen thưởng liên quan của giáo viên [{maGV}]!"
                    : "Đã xóa đăng ký thi đua!";
                return Results.Ok(new { message = msg, removedKhenThuong = totalRemoved, deletedCoSo, deletedTinh });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xóa đăng ký thi đua"); }
        });

        // ================== YÊU CẦU 4: MINH CHỨNG & SCAN CHỨNG NHẬN ==================
        app.MapGet("/api/minhchung", (HttpContext ctx, string? maGV, string? namHoc, string? trangThai) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                const string sql = """
                    SELECT mc.MaMC, mc.MaGV, gv.HoTen, ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo,
                           ISNULL(mc.MaTieuChi, '') AS MaTieuChi, ISNULL(tc.TenTieuChi, N'Khác') AS TenTieuChi,
                           mc.NamHoc, mc.TenMinhChung, ISNULL(mc.SoChungNhan, N'') AS SoChungNhan,
                           mc.NgayCap, ISNULL(mc.CoQuanCap, N'') AS CoQuanCap, mc.DiemQuyDoi,
                           ISNULL(mc.TenFile, N'') AS TenFile, ISNULL(mc.DuongDanFile, N'') AS DuongDanFile,
                           ISNULL(mc.LoaiFile, '') AS LoaiFile, mc.TrangThaiDuyet, ISNULL(mc.GhiChu, N'') AS GhiChu
                    FROM MinhChung mc
                    JOIN GiaoVien gv ON mc.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    LEFT JOIN TieuChiMinhChung tc ON mc.MaTieuChi = tc.MaTieuChi
                    WHERE (@MaGV = '' OR mc.MaGV = @MaGV)
                      AND (@NamHoc = '' OR mc.NamHoc = @NamHoc)
                      AND (@TrangThai = '' OR mc.TrangThaiDuyet = @TrangThai)
                    ORDER BY mc.NgayCap DESC, mc.MaMC DESC
                    """;
                DataTable dt = DatabaseHelper.ExecuteQuery(sql,
                    DatabaseHelper.Param("@MaGV", (maGV ?? "").Trim()),
                    DatabaseHelper.Param("@NamHoc", (namHoc ?? "").Trim()),
                    DatabaseHelper.Param("@TrangThai", (trangThai ?? "").Trim()));
                decimal tongDiem = 0;
                var items = dt.Rows.Cast<DataRow>().Select(r =>
                {
                    decimal diem = Convert.ToDecimal(r["DiemQuyDoi"]);
                    tongDiem += diem;
                    return new
                    {
                        maMC = Convert.ToInt32(r["MaMC"]),
                        maGV = r["MaGV"].ToString() ?? "",
                        hoTenGV = r["HoTen"].ToString() ?? "",
                        tenTo = r["TenTo"].ToString() ?? "",
                        maTieuChi = r["MaTieuChi"].ToString() ?? "",
                        tenTieuChi = r["TenTieuChi"].ToString() ?? "",
                        namHoc = r["NamHoc"].ToString() ?? "",
                        tenMinhChung = r["TenMinhChung"].ToString() ?? "",
                        soChungNhan = r["SoChungNhan"].ToString() ?? "",
                        ngayCap = r["NgayCap"] is DateTime d ? d.ToString("yyyy-MM-dd") : "",
                        ngayCapDisplay = r["NgayCap"] is DateTime d2 ? d2.ToString("dd/MM/yyyy") : "",
                        coQuanCap = r["CoQuanCap"].ToString() ?? "",
                        diemQuyDoi = diem,
                        tenFile = r["TenFile"].ToString() ?? "",
                        duongDanFile = r["DuongDanFile"].ToString() ?? "",
                        fileUrl = string.IsNullOrEmpty(r["DuongDanFile"].ToString()) ? "" : $"/api/files/{Uri.EscapeDataString(r["DuongDanFile"].ToString()!)}",
                        loaiFile = r["LoaiFile"].ToString() ?? "",
                        trangThaiDuyet = r["TrangThaiDuyet"].ToString() ?? "",
                        ghiChu = r["GhiChu"].ToString() ?? ""
                    };
                }).ToList();
                return Results.Ok(new { items, totalCount = items.Count, totalDiem = tongDiem });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi tải danh mục minh chứng"); }
        });

        app.MapPost("/api/minhchung", async (HttpContext ctx) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            var form = await ctx.Request.ReadFormAsync();
            string maGV = form["maGV"].ToString().Trim();
            string maTC = form["maTieuChi"].ToString().Trim();
            string namHoc = form["namHoc"].ToString().Trim();
            string tenMC = form["tenMinhChung"].ToString().Trim();
            string soCN = form["soChungNhan"].ToString().Trim();
            string coQuan = form["coQuanCap"].ToString().Trim();
            string trangThai = string.IsNullOrWhiteSpace(form["trangThaiDuyet"].ToString()) ? "Đã duyệt" : form["trangThaiDuyet"].ToString().Trim();
            string ghiChu = form["ghiChu"].ToString().Trim();
            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(namHoc) || string.IsNullOrEmpty(tenMC))
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ Giáo viên, Năm học và Tên minh chứng!" });
            if (!ApiEndpoints.TryParseDate(form["ngayCap"].ToString(), out DateTime ngayCap))
                return Results.BadRequest(new { message = "Ngày cấp chứng nhận không hợp lệ!" });
            string? mcRangeErr = ApiEndpoints.ValidateDateInSchoolYear(namHoc, ngayCap, "Ngày cấp chứng nhận");
            if (mcRangeErr != null)
                return Results.BadRequest(new { message = mcRangeErr });
            decimal.TryParse(form["diemQuyDoi"].ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal diem);
            if (diem < 0) return Results.BadRequest(new { message = "Điểm quy đổi không được âm!" });

            // Ràng buộc 8: nếu chọn tiêu chí, không trùng cùng GV + tiêu chí trong cùng tháng
            if (!string.IsNullOrEmpty(maTC))
            {
                object? dup = DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM MinhChung WHERE MaGV = @MaGV AND MaTieuChi = @TC AND YEAR(NgayCap) = @Nam AND MONTH(NgayCap) = @Thang",
                    DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@TC", maTC),
                    DatabaseHelper.Param("@Nam", ngayCap.Year), DatabaseHelper.Param("@Thang", ngayCap.Month));
                if (dup != null && Convert.ToInt32(dup) > 0)
                    return Results.Conflict(new { message = $"Ràng buộc tháng: Giáo viên [{maGV}] đã có minh chứng tiêu chí [{maTC}] trong tháng {ngayCap.Month:00}/{ngayCap.Year}!" });
            }

            var (ok, fileErr, origName, storedName, mime) = await SaveUploadedFileAsync(form.Files.GetFile("file"), uploadRoot);
            if (!ok) return Results.BadRequest(new { message = fileErr });

            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    """
                    INSERT INTO MinhChung (MaGV, MaTieuChi, NamHoc, TenMinhChung, SoChungNhan, NgayCap, CoQuanCap, DiemQuyDoi, TenFile, DuongDanFile, LoaiFile, TrangThaiDuyet, GhiChu)
                    VALUES (@MaGV, @TC, @NamHoc, @Ten, @So, @NgayCap, @CQ, @Diem, @TenFile, @Path, @Mime, @TT, @GC)
                    """,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@TC", string.IsNullOrEmpty(maTC) ? DBNull.Value : maTC),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@Ten", tenMC),
                    DatabaseHelper.Param("@So", soCN),
                    DatabaseHelper.Param("@NgayCap", ngayCap.Date),
                    DatabaseHelper.Param("@CQ", coQuan),
                    DatabaseHelper.Param("@Diem", diem),
                    DatabaseHelper.Param("@TenFile", string.IsNullOrEmpty(origName) ? DBNull.Value : origName),
                    DatabaseHelper.Param("@Path", string.IsNullOrEmpty(storedName) ? DBNull.Value : storedName),
                    DatabaseHelper.Param("@Mime", string.IsNullOrEmpty(mime) ? DBNull.Value : mime),
                    DatabaseHelper.Param("@TT", trangThai),
                    DatabaseHelper.Param("@GC", ghiChu));
                return res > 0 ? Results.Ok(new { message = "Đã lưu minh chứng & file scan chứng nhận!" }) : Results.BadRequest(new { message = "Không thể lưu minh chứng." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi lưu minh chứng"); }
        });

        app.MapPut("/api/minhchung/{maMC:int}", async (HttpContext ctx, int maMC) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            var form = await ctx.Request.ReadFormAsync();
            string maGV = form["maGV"].ToString().Trim();
            string maTC = form["maTieuChi"].ToString().Trim();
            string namHoc = form["namHoc"].ToString().Trim();
            string tenMC = form["tenMinhChung"].ToString().Trim();
            string soCN = form["soChungNhan"].ToString().Trim();
            string coQuan = form["coQuanCap"].ToString().Trim();
            string trangThai = string.IsNullOrWhiteSpace(form["trangThaiDuyet"].ToString()) ? "Đã duyệt" : form["trangThaiDuyet"].ToString().Trim();
            string ghiChu = form["ghiChu"].ToString().Trim();
            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(namHoc) || string.IsNullOrEmpty(tenMC))
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ Giáo viên, Năm học và Tên minh chứng!" });
            if (!ApiEndpoints.TryParseDate(form["ngayCap"].ToString(), out DateTime ngayCap))
                return Results.BadRequest(new { message = "Ngày cấp chứng nhận không hợp lệ!" });
            string? mcRangeErr = ApiEndpoints.ValidateDateInSchoolYear(namHoc, ngayCap, "Ngày cấp chứng nhận");
            if (mcRangeErr != null)
                return Results.BadRequest(new { message = mcRangeErr });
            decimal.TryParse(form["diemQuyDoi"].ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal diem);

            if (!string.IsNullOrEmpty(maTC))
            {
                object? dup = DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM MinhChung WHERE MaGV = @MaGV AND MaTieuChi = @TC AND MaMC <> @MaMC AND YEAR(NgayCap) = @Nam AND MONTH(NgayCap) = @Thang",
                    DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@TC", maTC), DatabaseHelper.Param("@MaMC", maMC),
                    DatabaseHelper.Param("@Nam", ngayCap.Year), DatabaseHelper.Param("@Thang", ngayCap.Month));
                if (dup != null && Convert.ToInt32(dup) > 0)
                    return Results.Conflict(new { message = $"Ràng buộc tháng: Giáo viên [{maGV}] đã có minh chứng tiêu chí [{maTC}] trong tháng {ngayCap.Month:00}/{ngayCap.Year}!" });
            }

            var uploaded = form.Files.GetFile("file");
            string origName = "", storedName = "", mime = "";
            if (uploaded != null && uploaded.Length > 0)
            {
                var saved = await SaveUploadedFileAsync(uploaded, uploadRoot);
                if (!saved.Ok) return Results.BadRequest(new { message = saved.Error });
                origName = saved.OriginalName;
                storedName = saved.StoredName;
                mime = saved.MimeType;
            }

            try
            {
                int res = !string.IsNullOrEmpty(storedName)
                    ? DatabaseHelper.ExecuteNonQuery(
                        """
                        UPDATE MinhChung
                        SET MaGV=@MaGV, MaTieuChi=@TC, NamHoc=@NamHoc, TenMinhChung=@Ten, SoChungNhan=@So,
                            NgayCap=@NgayCap, CoQuanCap=@CQ, DiemQuyDoi=@Diem,
                            TenFile=@TenFile, DuongDanFile=@Path, LoaiFile=@Mime,
                            TrangThaiDuyet=@TT, GhiChu=@GC
                        WHERE MaMC=@MaMC
                        """,
                        DatabaseHelper.Param("@MaMC", maMC), DatabaseHelper.Param("@MaGV", maGV),
                        DatabaseHelper.Param("@TC", string.IsNullOrEmpty(maTC) ? DBNull.Value : maTC),
                        DatabaseHelper.Param("@NamHoc", namHoc), DatabaseHelper.Param("@Ten", tenMC),
                        DatabaseHelper.Param("@So", soCN), DatabaseHelper.Param("@NgayCap", ngayCap.Date),
                        DatabaseHelper.Param("@CQ", coQuan), DatabaseHelper.Param("@Diem", diem),
                        DatabaseHelper.Param("@TenFile", origName), DatabaseHelper.Param("@Path", storedName),
                        DatabaseHelper.Param("@Mime", mime), DatabaseHelper.Param("@TT", trangThai),
                        DatabaseHelper.Param("@GC", ghiChu))
                    : DatabaseHelper.ExecuteNonQuery(
                        """
                        UPDATE MinhChung
                        SET MaGV=@MaGV, MaTieuChi=@TC, NamHoc=@NamHoc, TenMinhChung=@Ten, SoChungNhan=@So,
                            NgayCap=@NgayCap, CoQuanCap=@CQ, DiemQuyDoi=@Diem, TrangThaiDuyet=@TT, GhiChu=@GC
                        WHERE MaMC=@MaMC
                        """,
                        DatabaseHelper.Param("@MaMC", maMC), DatabaseHelper.Param("@MaGV", maGV),
                        DatabaseHelper.Param("@TC", string.IsNullOrEmpty(maTC) ? DBNull.Value : maTC),
                        DatabaseHelper.Param("@NamHoc", namHoc), DatabaseHelper.Param("@Ten", tenMC),
                        DatabaseHelper.Param("@So", soCN), DatabaseHelper.Param("@NgayCap", ngayCap.Date),
                        DatabaseHelper.Param("@CQ", coQuan), DatabaseHelper.Param("@Diem", diem),
                        DatabaseHelper.Param("@TT", trangThai), DatabaseHelper.Param("@GC", ghiChu));
                return res > 0 ? Results.Ok(new { message = "Đã cập nhật minh chứng!" }) : Results.NotFound(new { message = "Không tìm thấy minh chứng." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi cập nhật minh chứng"); }
        });

        app.MapDelete("/api/minhchung/{maMC:int}", (HttpContext ctx, int maMC) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            try
            {
                object? oldFile = DatabaseHelper.ExecuteScalar("SELECT DuongDanFile FROM MinhChung WHERE MaMC = @MaMC", DatabaseHelper.Param("@MaMC", maMC));
                int res = DatabaseHelper.ExecuteNonQuery("DELETE FROM MinhChung WHERE MaMC = @MaMC", DatabaseHelper.Param("@MaMC", maMC));
                if (res > 0 && oldFile is string sf && !string.IsNullOrWhiteSpace(sf))
                {
                    string path = Path.Combine(uploadRoot, Path.GetFileName(sf));
                    if (File.Exists(path)) File.Delete(path);
                }
                return res > 0 ? Results.Ok(new { message = "Đã xóa minh chứng!" }) : Results.NotFound(new { message = "Không tìm thấy minh chứng." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xóa minh chứng"); }
        });

        // ================== YÊU CẦU 6: HƯỚNG DẪN HỌC SINH GIẢI PHONG TRÀO ==================
        app.MapGet("/api/huongdanhocsinh", (HttpContext ctx, string? namHoc, string? maGV, string? keyword) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                string kw = (keyword ?? "").Trim();
                const string sql = """
                    SELECT hd.MaHD, hd.MaGV, gv.HoTen, ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo,
                           ISNULL(hd.MaTieuChi, '') AS MaTieuChi, hd.NamHoc, hd.TenGiaiPhongTrao,
                           hd.CapToChuc, hd.TenHocSinh, ISNULL(hd.Lop, N'') AS Lop,
                           hd.ThanhTichDatDuoc, hd.NgayDatGiai, hd.DiemQuyDoi,
                           ISNULL(hd.TenFileScan, N'') AS TenFileScan, ISNULL(hd.MinhChungScan, N'') AS MinhChungScan,
                           ISNULL(hd.GhiChu, N'') AS GhiChu
                    FROM HuongDanHocSinh hd
                    JOIN GiaoVien gv ON hd.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE (@NamHoc = '' OR hd.NamHoc = @NamHoc)
                      AND (@MaGV = '' OR hd.MaGV = @MaGV)
                      AND (@Keyword = '' OR gv.HoTen LIKE @Keyword OR hd.TenGiaiPhongTrao LIKE @Keyword OR hd.TenHocSinh LIKE @Keyword)
                    ORDER BY hd.NamHoc DESC, hd.MaHD DESC
                    """;
                DataTable dt = DatabaseHelper.ExecuteQuery(sql,
                    DatabaseHelper.Param("@NamHoc", (namHoc ?? "").Trim()),
                    DatabaseHelper.Param("@MaGV", (maGV ?? "").Trim()),
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(kw) ? "" : $"%{kw}%"));
                var items = dt.Rows.Cast<DataRow>().Select(r => new
                {
                    maHD = Convert.ToInt32(r["MaHD"]),
                    maGV = r["MaGV"].ToString() ?? "",
                    hoTenGV = r["HoTen"].ToString() ?? "",
                    tenTo = r["TenTo"].ToString() ?? "",
                    maTieuChi = r["MaTieuChi"].ToString() ?? "",
                    namHoc = r["NamHoc"].ToString() ?? "",
                    tenGiaiPhongTrao = r["TenGiaiPhongTrao"].ToString() ?? "",
                    capToChuc = r["CapToChuc"].ToString() ?? "",
                    tenHocSinh = r["TenHocSinh"].ToString() ?? "",
                    lop = r["Lop"].ToString() ?? "",
                    thanhTichDatDuoc = r["ThanhTichDatDuoc"].ToString() ?? "",
                    ngayDatGiai = r["NgayDatGiai"] is DateTime d ? d.ToString("yyyy-MM-dd") : "",
                    ngayDatGiaiDisplay = r["NgayDatGiai"] is DateTime d2 ? d2.ToString("dd/MM/yyyy") : "",
                    diemQuyDoi = Convert.ToDecimal(r["DiemQuyDoi"]),
                    tenFileScan = r["TenFileScan"].ToString() ?? "",
                    fileUrl = string.IsNullOrEmpty(r["MinhChungScan"].ToString()) ? "" : $"/api/files/{Uri.EscapeDataString(r["MinhChungScan"].ToString()!)}",
                    ghiChu = r["GhiChu"].ToString() ?? ""
                }).ToList();
                return Results.Ok(new { items, totalCount = items.Count });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi tải danh sách hướng dẫn học sinh"); }
        });

        app.MapGet("/api/huongdanhocsinh/export", (HttpContext ctx, string? namHoc) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                string nh = (namHoc ?? "").Trim();
                const string sql = """
                    SELECT ROW_NUMBER() OVER (ORDER BY hd.NamHoc DESC, gv.HoTen) AS [STT],
                           hd.MaGV AS [Mã GV], gv.HoTen AS [Giáo Viên Hướng Dẫn],
                           ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS [Tổ Chuyên Môn],
                           hd.NamHoc AS [Năm Học], hd.TenGiaiPhongTrao AS [Tên Giải Phong Trào],
                           hd.CapToChuc AS [Cấp Tổ Chức], hd.TenHocSinh AS [Học Sinh / Đội],
                           ISNULL(hd.Lop, N'') AS [Lớp], hd.ThanhTichDatDuoc AS [Giải Đạt Được],
                           hd.NgayDatGiai AS [Ngày Đạt Giải], hd.DiemQuyDoi AS [Điểm Quy Đổi],
                           ISNULL(hd.GhiChu, N'') AS [Ghi Chú]
                    FROM HuongDanHocSinh hd
                    JOIN GiaoVien gv ON hd.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE (@NamHoc = '' OR hd.NamHoc = @NamHoc)
                    """;
                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@NamHoc", nh));
                byte[] xlsx = ExcelExporter.BuildWorkbook(
                    new ExcelSheetData("HuongDanHocSinh", $"GIÁO VIÊN HƯỚNG DẪN HỌC SINH GIẢI PHONG TRÀO {(string.IsNullOrEmpty(nh) ? "" : $"- {nh}")}", dt));
                return Results.File(xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"HuongDanHocSinh_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xuất Excel hướng dẫn học sinh"); }
        });

        app.MapPost("/api/huongdanhocsinh", async (HttpContext ctx) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            var form = await ctx.Request.ReadFormAsync();
            string maGV = form["maGV"].ToString().Trim();
            string maTC = form["maTieuChi"].ToString().Trim();
            string namHoc = form["namHoc"].ToString().Trim();
            string tenGiai = form["tenGiaiPhongTrao"].ToString().Trim();
            string cap = string.IsNullOrWhiteSpace(form["capToChuc"].ToString()) ? "Cấp Trường" : form["capToChuc"].ToString().Trim();
            string tenHS = form["tenHocSinh"].ToString().Trim();
            string lop = form["lop"].ToString().Trim();
            string thanhTich = form["thanhTichDatDuoc"].ToString().Trim();
            string ghiChu = form["ghiChu"].ToString().Trim();
            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(namHoc) || string.IsNullOrEmpty(tenGiai) || string.IsNullOrEmpty(tenHS) || string.IsNullOrEmpty(thanhTich))
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ Giáo viên, Năm học, Tên giải, Học sinh và Giải đạt được!" });
            object ngayVal = DBNull.Value;
            if (!string.IsNullOrWhiteSpace(form["ngayDatGiai"].ToString()))
            {
                if (!ApiEndpoints.TryParseDate(form["ngayDatGiai"].ToString(), out DateTime nd))
                    return Results.BadRequest(new { message = "Ngày đạt giải không hợp lệ!" });
                string? hdRangeErr = ApiEndpoints.ValidateDateInSchoolYear(namHoc, nd, "Ngày đạt giải");
                if (hdRangeErr != null)
                    return Results.BadRequest(new { message = hdRangeErr });
                ngayVal = nd.Date;
            }
            decimal.TryParse(form["diemQuyDoi"].ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal diem);
            var (ok, fileErr, origName, storedName, _) = await SaveUploadedFileAsync(form.Files.GetFile("file"), uploadRoot);
            if (!ok) return Results.BadRequest(new { message = fileErr });
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    """
                    INSERT INTO HuongDanHocSinh (MaGV, MaTieuChi, NamHoc, TenGiaiPhongTrao, CapToChuc, TenHocSinh, Lop, ThanhTichDatDuoc, NgayDatGiai, DiemQuyDoi, TenFileScan, MinhChungScan, GhiChu)
                    VALUES (@MaGV, @TC, @NamHoc, @TenGiai, @Cap, @TenHS, @Lop, @TT, @Ngay, @Diem, @TenFile, @Path, @GC)
                    """,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@TC", string.IsNullOrEmpty(maTC) ? DBNull.Value : maTC),
                    DatabaseHelper.Param("@NamHoc", namHoc), DatabaseHelper.Param("@TenGiai", tenGiai),
                    DatabaseHelper.Param("@Cap", cap), DatabaseHelper.Param("@TenHS", tenHS),
                    DatabaseHelper.Param("@Lop", lop), DatabaseHelper.Param("@TT", thanhTich),
                    DatabaseHelper.Param("@Ngay", ngayVal), DatabaseHelper.Param("@Diem", diem),
                    DatabaseHelper.Param("@TenFile", string.IsNullOrEmpty(origName) ? DBNull.Value : origName),
                    DatabaseHelper.Param("@Path", string.IsNullOrEmpty(storedName) ? DBNull.Value : storedName),
                    DatabaseHelper.Param("@GC", ghiChu));
                return res > 0 ? Results.Ok(new { message = "Đã thêm thành tích hướng dẫn học sinh!" }) : Results.BadRequest(new { message = "Không thể lưu dữ liệu." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi thêm hướng dẫn học sinh"); }
        });

        app.MapPut("/api/huongdanhocsinh/{maHD:int}", async (HttpContext ctx, int maHD) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            var form = await ctx.Request.ReadFormAsync();
            string maGV = form["maGV"].ToString().Trim();
            string maTC = form["maTieuChi"].ToString().Trim();
            string namHoc = form["namHoc"].ToString().Trim();
            string tenGiai = form["tenGiaiPhongTrao"].ToString().Trim();
            string cap = string.IsNullOrWhiteSpace(form["capToChuc"].ToString()) ? "Cấp Trường" : form["capToChuc"].ToString().Trim();
            string tenHS = form["tenHocSinh"].ToString().Trim();
            string lop = form["lop"].ToString().Trim();
            string thanhTich = form["thanhTichDatDuoc"].ToString().Trim();
            string ghiChu = form["ghiChu"].ToString().Trim();
            object ngayVal = DBNull.Value;
            if (!string.IsNullOrWhiteSpace(form["ngayDatGiai"].ToString()))
            {
                if (!ApiEndpoints.TryParseDate(form["ngayDatGiai"].ToString(), out DateTime nd))
                    return Results.BadRequest(new { message = "Ngày đạt giải không hợp lệ!" });
                string? hdRangeErr = ApiEndpoints.ValidateDateInSchoolYear(namHoc, nd, "Ngày đạt giải");
                if (hdRangeErr != null)
                    return Results.BadRequest(new { message = hdRangeErr });
                ngayVal = nd.Date;
            }
            decimal.TryParse(form["diemQuyDoi"].ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal diem);
            var uploaded = form.Files.GetFile("file");
            string origName = "", storedName = "";
            if (uploaded != null && uploaded.Length > 0)
            {
                var saved = await SaveUploadedFileAsync(uploaded, uploadRoot);
                if (!saved.Ok) return Results.BadRequest(new { message = saved.Error });
                origName = saved.OriginalName;
                storedName = saved.StoredName;
            }
            try
            {
                int res = !string.IsNullOrEmpty(storedName)
                    ? DatabaseHelper.ExecuteNonQuery(
                        """
                        UPDATE HuongDanHocSinh
                        SET MaGV=@MaGV, MaTieuChi=@TC, NamHoc=@NamHoc, TenGiaiPhongTrao=@TenGiai, CapToChuc=@Cap,
                            TenHocSinh=@TenHS, Lop=@Lop, ThanhTichDatDuoc=@TT, NgayDatGiai=@Ngay, DiemQuyDoi=@Diem,
                            TenFileScan=@TenFile, MinhChungScan=@Path, GhiChu=@GC
                        WHERE MaHD=@MaHD
                        """,
                        DatabaseHelper.Param("@MaHD", maHD), DatabaseHelper.Param("@MaGV", maGV),
                        DatabaseHelper.Param("@TC", string.IsNullOrEmpty(maTC) ? DBNull.Value : maTC),
                        DatabaseHelper.Param("@NamHoc", namHoc), DatabaseHelper.Param("@TenGiai", tenGiai),
                        DatabaseHelper.Param("@Cap", cap), DatabaseHelper.Param("@TenHS", tenHS),
                        DatabaseHelper.Param("@Lop", lop), DatabaseHelper.Param("@TT", thanhTich),
                        DatabaseHelper.Param("@Ngay", ngayVal), DatabaseHelper.Param("@Diem", diem),
                        DatabaseHelper.Param("@TenFile", origName), DatabaseHelper.Param("@Path", storedName),
                        DatabaseHelper.Param("@GC", ghiChu))
                    : DatabaseHelper.ExecuteNonQuery(
                        """
                        UPDATE HuongDanHocSinh
                        SET MaGV=@MaGV, MaTieuChi=@TC, NamHoc=@NamHoc, TenGiaiPhongTrao=@TenGiai, CapToChuc=@Cap,
                            TenHocSinh=@TenHS, Lop=@Lop, ThanhTichDatDuoc=@TT, NgayDatGiai=@Ngay, DiemQuyDoi=@Diem, GhiChu=@GC
                        WHERE MaHD=@MaHD
                        """,
                        DatabaseHelper.Param("@MaHD", maHD), DatabaseHelper.Param("@MaGV", maGV),
                        DatabaseHelper.Param("@TC", string.IsNullOrEmpty(maTC) ? DBNull.Value : maTC),
                        DatabaseHelper.Param("@NamHoc", namHoc), DatabaseHelper.Param("@TenGiai", tenGiai),
                        DatabaseHelper.Param("@Cap", cap), DatabaseHelper.Param("@TenHS", tenHS),
                        DatabaseHelper.Param("@Lop", lop), DatabaseHelper.Param("@TT", thanhTich),
                        DatabaseHelper.Param("@Ngay", ngayVal), DatabaseHelper.Param("@Diem", diem),
                        DatabaseHelper.Param("@GC", ghiChu));
                return res > 0 ? Results.Ok(new { message = "Đã cập nhật thành tích hướng dẫn học sinh!" }) : Results.NotFound(new { message = "Không tìm thấy bản ghi." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi cập nhật hướng dẫn học sinh"); }
        });

        app.MapDelete("/api/huongdanhocsinh/{maHD:int}", (HttpContext ctx, int maHD) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery("DELETE FROM HuongDanHocSinh WHERE MaHD = @MaHD", DatabaseHelper.Param("@MaHD", maHD));
                return res > 0 ? Results.Ok(new { message = "Đã xóa bản ghi hướng dẫn học sinh!" }) : Results.NotFound(new { message = "Không tìm thấy bản ghi." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xóa hướng dẫn học sinh"); }
        });

        // ================== YÊU CẦU 4: THÀNH TÍCH CÁ NHÂN & ĐÁNH GIÁ VIÊN CHỨC CUỐI NĂM ==================
        app.MapGet("/api/thanhtichcanhan/{maGV}", (HttpContext ctx, string maGV, string? namHoc) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            string target = Uri.UnescapeDataString(maGV).Trim();
            string nh = (namHoc ?? "").Trim();
            try
            {
                DataTable dtGV = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT gv.MaGV, gv.HoTen, gv.GioiTinh, gv.NgaySinh, ISNULL(gv.SoDienThoai,'') AS SoDienThoai,
                           ISNULL(gv.Email,'') AS Email, ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo, gv.ChucVu, gv.NamCongTac
                    FROM GiaoVien gv LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE gv.MaGV = @MaGV
                    """, DatabaseHelper.Param("@MaGV", target));
                if (dtGV.Rows.Count == 0) return Results.NotFound(new { message = "Không tìm thấy giáo viên." });
                var g = dtGV.Rows[0];
                DateTime ns = g["NgaySinh"] is DateTime d ? d : DateTime.MinValue;
                int? namCongTac = g["NamCongTac"] != DBNull.Value ? Convert.ToInt32(g["NamCongTac"]) : null;
                int? soNamCongTac = namCongTac.HasValue && namCongTac.Value <= DateTime.Today.Year
                    ? DateTime.Today.Year - namCongTac.Value
                    : null;

                DataTable dtKT = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT kt.MaKT, dh.TenDanhHieu, dh.CapKhenThuong, kt.NamHoc, kt.HocKy,
                           ISNULL(kt.SoQuyetDinh,'') AS SoQuyetDinh, kt.NgayQuyetDinh, ISNULL(kt.TienThuong,0) AS TienThuong,
                           ISNULL(kt.ThanhTich,'') AS ThanhTich
                    FROM KhenThuong kt JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                    WHERE kt.MaGV = @MaGV
                      AND (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                      AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                    ORDER BY kt.NamHoc DESC, kt.NgayQuyetDinh DESC
                    """, DatabaseHelper.Param("@MaGV", target), DatabaseHelper.Param("@NamHoc", nh));

                DataTable dtMC = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT mc.MaMC, mc.TenMinhChung, ISNULL(tc.TenTieuChi, N'Khác') AS TenTieuChi,
                           mc.NamHoc, mc.NgayCap, mc.DiemQuyDoi, mc.TrangThaiDuyet,
                           ISNULL(mc.TenFile,'') AS TenFile, ISNULL(mc.DuongDanFile,'') AS DuongDanFile
                    FROM MinhChung mc LEFT JOIN TieuChiMinhChung tc ON mc.MaTieuChi = tc.MaTieuChi
                    WHERE mc.MaGV = @MaGV AND (@NamHoc = '' OR mc.NamHoc = @NamHoc)
                    ORDER BY mc.NgayCap DESC
                    """, DatabaseHelper.Param("@MaGV", target), DatabaseHelper.Param("@NamHoc", nh));

                DataTable dtHD = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT MaHD, NamHoc, TenGiaiPhongTrao, CapToChuc, TenHocSinh, ISNULL(Lop,'') AS Lop,
                           ThanhTichDatDuoc, DiemQuyDoi
                    FROM HuongDanHocSinh
                    WHERE MaGV = @MaGV AND (@NamHoc = '' OR NamHoc = @NamHoc)
                    ORDER BY NamHoc DESC, MaHD DESC
                    """, DatabaseHelper.Param("@MaGV", target), DatabaseHelper.Param("@NamHoc", nh));

                decimal diemMC = dtMC.Rows.Cast<DataRow>()
                    .Where(r => r["TrangThaiDuyet"].ToString() == "Đã duyệt")
                    .Sum(r => Convert.ToDecimal(r["DiemQuyDoi"]));
                decimal diemHD = dtHD.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["DiemQuyDoi"]));
                decimal diemKT = dtKT.Rows.Count * 10m;
                decimal tongDiem = diemMC + diemHD + diemKT;

                return Results.Ok(new
                {
                    giaoVien = new
                    {
                        maGV = g["MaGV"].ToString(),
                        hoTen = g["HoTen"].ToString(),
                        gioiTinh = g["GioiTinh"].ToString(),
                        ngaySinh = ns != DateTime.MinValue ? ns.ToString("dd/MM/yyyy") : "",
                        tuoi = ns != DateTime.MinValue ? ApiEndpoints.CalculateAge(ns, DateTime.Today) : 0,
                        soDienThoai = g["SoDienThoai"].ToString(),
                        email = g["Email"].ToString(),
                        tenTo = g["TenTo"].ToString(),
                        chucVu = g["ChucVu"].ToString(),
                        namCongTac,
                        soNamCongTac
                    },
                    tongHop = new
                    {
                        soKhenThuong = dtKT.Rows.Count,
                        tongTienThuong = dtKT.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["TienThuong"])),
                        soMinhChung = dtMC.Rows.Count,
                        soHuongDanHS = dtHD.Rows.Count,
                        diemKhenThuong = diemKT,
                        diemMinhChung = diemMC,
                        diemHuongDanHS = diemHD,
                        tongDiem,
                        deXuatXepLoai = SuggestRating(tongDiem)
                    },
                    khenThuong = dtKT.Rows.Cast<DataRow>().Select(r => new
                    {
                        tenDanhHieu = r["TenDanhHieu"].ToString(),
                        capKhenThuong = r["CapKhenThuong"].ToString(),
                        namHoc = r["NamHoc"].ToString(),
                        hocKy = r["HocKy"].ToString(),
                        soQuyetDinh = r["SoQuyetDinh"].ToString(),
                        ngayQuyetDinh = r["NgayQuyetDinh"] is DateTime d2 ? d2.ToString("dd/MM/yyyy") : "",
                        tienThuong = Convert.ToDecimal(r["TienThuong"]),
                        thanhTich = r["ThanhTich"].ToString()
                    }),
                    minhChung = dtMC.Rows.Cast<DataRow>().Select(r => new
                    {
                        tenMinhChung = r["TenMinhChung"].ToString(),
                        tenTieuChi = r["TenTieuChi"].ToString(),
                        namHoc = r["NamHoc"].ToString(),
                        ngayCap = r["NgayCap"] is DateTime d2 ? d2.ToString("dd/MM/yyyy") : "",
                        diemQuyDoi = Convert.ToDecimal(r["DiemQuyDoi"]),
                        trangThaiDuyet = r["TrangThaiDuyet"].ToString(),
                        tenFile = r["TenFile"].ToString(),
                        fileUrl = string.IsNullOrEmpty(r["DuongDanFile"].ToString()) ? "" : $"/api/files/{Uri.EscapeDataString(r["DuongDanFile"].ToString()!)}"
                    }),
                    huongDanHS = dtHD.Rows.Cast<DataRow>().Select(r => new
                    {
                        namHoc = r["NamHoc"].ToString(),
                        tenGiaiPhongTrao = r["TenGiaiPhongTrao"].ToString(),
                        capToChuc = r["CapToChuc"].ToString(),
                        tenHocSinh = r["TenHocSinh"].ToString(),
                        lop = r["Lop"].ToString(),
                        thanhTichDatDuoc = r["ThanhTichDatDuoc"].ToString(),
                        diemQuyDoi = Convert.ToDecimal(r["DiemQuyDoi"])
                    })
                });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi tải hồ sơ thành tích cá nhân"); }
        });

        // GET /api/thanhtichcanhan/{maGV}/export-excel: Xuất Excel chi tiết giấy khen thưởng & thành tích cho từng cá nhân
        app.MapGet("/api/thanhtichcanhan/{maGV}/export-excel", (HttpContext ctx, string maGV, string? namHoc) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            string target = Uri.UnescapeDataString(maGV).Trim();
            string nh = (namHoc ?? "").Trim();
            try
            {
                DataTable dtGV = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT gv.MaGV, gv.HoTen, gv.GioiTinh, gv.NgaySinh, ISNULL(gv.SoDienThoai,'') AS SoDienThoai,
                           ISNULL(gv.Email,'') AS Email, ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo, gv.ChucVu, gv.NamCongTac
                    FROM GiaoVien gv LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE gv.MaGV = @MaGV
                    """, DatabaseHelper.Param("@MaGV", target));
                if (dtGV.Rows.Count == 0) return Results.NotFound(new { message = "Không tìm thấy giáo viên." });
                var g = dtGV.Rows[0];
                string hoTen = g["HoTen"].ToString() ?? target;
                DateTime ns = g["NgaySinh"] is DateTime d ? d : DateTime.MinValue;
                int tuoi = ns != DateTime.MinValue ? ApiEndpoints.CalculateAge(ns, DateTime.Today) : 0;
                int? namCongTac = g["NamCongTac"] != DBNull.Value ? Convert.ToInt32(g["NamCongTac"]) : null;
                int? soNamCongTac = namCongTac.HasValue && namCongTac.Value <= DateTime.Today.Year
                    ? DateTime.Today.Year - namCongTac.Value
                    : null;

                DataTable dtKT = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT ROW_NUMBER() OVER (ORDER BY kt.NamHoc DESC, ISNULL(kt.NgayQuyetDinh,'1900-01-01') DESC) AS [STT],
                           dh.TenDanhHieu AS [Danh Hiệu / Giấy Khen],
                           dh.CapKhenThuong AS [Cấp Khen Thưởng],
                           kt.NamHoc AS [Năm Học],
                           kt.HocKy AS [Kỳ Xét],
                           kt.HinhThucKhen AS [Hình Thức],
                           ISNULL(kt.SoQuyetDinh, N'') AS [Số Quyết Định],
                           kt.NgayQuyetDinh AS [Ngày Quyết Định],
                           ISNULL(kt.TienThuong, 0) AS [Tiền Thưởng (VNĐ)],
                           ISNULL(kt.ThanhTich, N'') AS [Thành Tích / Ghi Chú]
                    FROM KhenThuong kt JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                    WHERE kt.MaGV = @MaGV
                      AND (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                      AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                    ORDER BY kt.NamHoc DESC, ISNULL(kt.NgayQuyetDinh,'1900-01-01') DESC
                    """, DatabaseHelper.Param("@MaGV", target), DatabaseHelper.Param("@NamHoc", nh));

                DataTable dtMC = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT ROW_NUMBER() OVER (ORDER BY mc.NgayCap DESC, mc.MaMC DESC) AS [STT],
                           mc.TenMinhChung AS [Tên Minh Chứng / Chứng Nhận],
                           ISNULL(tc.TenTieuChi, N'Khác') AS [Tiêu Chí],
                           mc.NamHoc AS [Năm Học],
                           mc.NgayCap AS [Ngày Cấp],
                           mc.DiemQuyDoi AS [Điểm Quy Đổi],
                           mc.TrangThaiDuyet AS [Trạng Thái Duyệt],
                           ISNULL(mc.TenFile, N'') AS [Tên File Scan]
                    FROM MinhChung mc LEFT JOIN TieuChiMinhChung tc ON mc.MaTieuChi = tc.MaTieuChi
                    WHERE mc.MaGV = @MaGV AND (@NamHoc = '' OR mc.NamHoc = @NamHoc)
                    ORDER BY mc.NgayCap DESC, mc.MaMC DESC
                    """, DatabaseHelper.Param("@MaGV", target), DatabaseHelper.Param("@NamHoc", nh));

                DataTable dtHD = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT ROW_NUMBER() OVER (ORDER BY NamHoc DESC, MaHD DESC) AS [STT],
                           NamHoc AS [Năm Học],
                           TenGiaiPhongTrao AS [Tên Giải Phong Trào],
                           CapToChuc AS [Cấp Tổ Chức],
                           TenHocSinh AS [Học Sinh / Đội],
                           ISNULL(Lop, N'') AS [Lớp],
                           ThanhTichDatDuoc AS [Giải Đạt Được],
                           DiemQuyDoi AS [Điểm Quy Đổi]
                    FROM HuongDanHocSinh
                    WHERE MaGV = @MaGV AND (@NamHoc = '' OR NamHoc = @NamHoc)
                    ORDER BY NamHoc DESC, MaHD DESC
                    """, DatabaseHelper.Param("@MaGV", target), DatabaseHelper.Param("@NamHoc", nh));

                decimal diemMC = dtMC.Rows.Cast<DataRow>()
                    .Where(r => r["Trạng Thái Duyệt"].ToString() == "Đã duyệt")
                    .Sum(r => Convert.ToDecimal(r["Điểm Quy Đổi"]));
                decimal diemHD = dtHD.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["Điểm Quy Đổi"]));
                decimal diemKT = dtKT.Rows.Count * 10m;
                decimal tongDiem = diemMC + diemHD + diemKT;
                decimal tongTien = dtKT.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["Tiền Thưởng (VNĐ)"]));

                var dtSummary = new DataTable();
                dtSummary.Columns.Add("Chỉ Tiêu", typeof(string));
                dtSummary.Columns.Add("Nội Dung", typeof(string));
                dtSummary.Rows.Add("Mã giáo viên", target);
                dtSummary.Rows.Add("Họ và tên", hoTen);
                dtSummary.Rows.Add("Giới tính", g["GioiTinh"].ToString() ?? "");
                dtSummary.Rows.Add("Ngày sinh", ns != DateTime.MinValue ? ns.ToString("dd/MM/yyyy") : "");
                dtSummary.Rows.Add("Tuổi hiện tại", $"{tuoi} tuổi");
                dtSummary.Rows.Add("Số điện thoại", g["SoDienThoai"].ToString() ?? "");
                dtSummary.Rows.Add("Email", g["Email"].ToString() ?? "");
                dtSummary.Rows.Add("Tổ chuyên môn", g["TenTo"].ToString() ?? "");
                dtSummary.Rows.Add("Chức vụ", g["ChucVu"].ToString() ?? "");
                dtSummary.Rows.Add("Năm bắt đầu công tác", namCongTac.HasValue ? namCongTac.Value.ToString() : "Chưa cập nhật");
                dtSummary.Rows.Add("Số năm công tác", soNamCongTac.HasValue ? $"{soNamCongTac.Value} năm" : "Chưa cập nhật");
                dtSummary.Rows.Add("Phạm vi báo cáo", string.IsNullOrEmpty(nh) ? "Tất cả các năm học" : $"Năm học {nh}");
                dtSummary.Rows.Add("Số lượt giấy khen / quyết định", dtKT.Rows.Count.ToString());
                dtSummary.Rows.Add("Tổng tiền thưởng (VNĐ)", tongTien.ToString("#,##0"));
                dtSummary.Rows.Add("Điểm khen thưởng (x10đ/lượt)", diemKT.ToString("0.00"));
                dtSummary.Rows.Add("Điểm minh chứng (đã duyệt)", diemMC.ToString("0.00"));
                dtSummary.Rows.Add("Điểm hướng dẫn học sinh", diemHD.ToString("0.00"));
                dtSummary.Rows.Add("Tổng điểm thành tích", tongDiem.ToString("0.00"));
                dtSummary.Rows.Add("Đề xuất xếp loại", SuggestRating(tongDiem));

                string titleSuffix = string.IsNullOrEmpty(nh) ? "TẤT CẢ NĂM HỌC" : $"NĂM HỌC {nh}";
                byte[] xlsxBytes = ExcelExporter.BuildWorkbook(
                    new ExcelSheetData("ThongTin_TongHop", $"HỒ SƠ KHEN THƯỞNG CÁ NHÂN: {hoTen.ToUpperInvariant()} ({target}) - {titleSuffix}", dtSummary),
                    new ExcelSheetData("GiayKhen_QuyetDinh", $"CHI TIẾT GIẤY KHEN & QUYẾT ĐỊNH - {hoTen.ToUpperInvariant()} ({titleSuffix})", dtKT),
                    new ExcelSheetData("MinhChung_Scan", $"DANH MỤC MINH CHỨNG & CHỨNG NHẬN - {hoTen.ToUpperInvariant()} ({titleSuffix})", dtMC),
                    new ExcelSheetData("HuongDanHocSinh", $"THÀNH TÍCH HƯỚNG DẪN HỌC SINH - {hoTen.ToUpperInvariant()} ({titleSuffix})", dtHD)
                );

                string safeCode = new string(target.Where(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_').ToArray());
                return Results.File(xlsxBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"GiayKhen_CaNhan_{safeCode}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xuất Excel giấy khen cá nhân"); }
        });

        app.MapGet("/api/danhgiavienchuc", (HttpContext ctx, string? namHoc) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                string nh = string.IsNullOrWhiteSpace(namHoc) ? "2024-2025" : namHoc.Trim();
                DataTable dt = QueryDanhGiaVienChuc(nh);
                var items = dt.Rows.Cast<DataRow>().Select(r => new
                {
                    maGV = r["Mã GV"].ToString() ?? "",
                    hoTen = r["Họ và Tên"].ToString() ?? "",
                    tenTo = r["Tổ Chuyên Môn"].ToString() ?? "",
                    chucVu = r["Chức Vụ"].ToString() ?? "",
                    dangKyXepLoai = r["Đăng Ký Thi Đua"].ToString() ?? "",
                    soKhenThuong = Convert.ToInt32(r["Số Lượt KT"]),
                    soMinhChung = Convert.ToInt32(r["Số MC Đã Duyệt"]),
                    soHuongDanHS = Convert.ToInt32(r["Số Giải HD HS"]),
                    diemKhenThuong = Convert.ToDecimal(r["Điểm KT"]),
                    diemMinhChung = Convert.ToDecimal(r["Điểm MC"]),
                    diemHuongDanHS = Convert.ToDecimal(r["Điểm HD HS"]),
                    tongDiem = Convert.ToDecimal(r["Tổng Điểm"]),
                    deXuatXepLoai = r["Đề Xuất Xếp Loại"].ToString() ?? "",
                    xepLoaiChinhThuc = r["Xếp Loại Chính Thức"].ToString() ?? "",
                    nhanXet = r["Nhận Xét"].ToString() ?? "",
                    nguoiDanhGia = r["Người Đánh Giá"].ToString() ?? ""
                }).ToList();
                return Results.Ok(new { namHoc = nh, items });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi tải báo cáo đánh giá viên chức"); }
        });

        app.MapPost("/api/danhgiavienchuc", (HttpContext ctx, DanhGiaVienChucRequest req) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out var user) is { } err) return err;
            string maGV = (req.MaGV ?? "").Trim();
            string nh = (req.NamHoc ?? "").Trim();
            string xepLoai = (req.XepLoaiChinhThuc ?? "").Trim();
            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(nh) || string.IsNullOrEmpty(xepLoai))
                return Results.BadRequest(new { message = "Vui lòng chọn Giáo viên, Năm học và Xếp loại chính thức!" });
            DateTime ngayDG = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(req.NgayDanhGia) && !ApiEndpoints.TryParseDate(req.NgayDanhGia, out ngayDG))
                return Results.BadRequest(new { message = "Ngày đánh giá không hợp lệ!" });
            try
            {
                const string sql = """
                    MERGE DanhGiaVienChuc AS t
                    USING (SELECT @MaGV AS MaGV, @NamHoc AS NamHoc) AS s
                    ON (t.MaGV = s.MaGV AND t.NamHoc = s.NamHoc)
                    WHEN MATCHED THEN
                        UPDATE SET TongDiem = @Diem, XepLoaiChinhThuc = @XL, NhanXet = @NX,
                                   NgayDanhGia = @Ngay, NguoiDanhGia = @Nguoi
                    WHEN NOT MATCHED THEN
                        INSERT (MaGV, NamHoc, TongDiem, XepLoaiChinhThuc, NhanXet, NgayDanhGia, NguoiDanhGia)
                        VALUES (@MaGV, @NamHoc, @Diem, @XL, @NX, @Ngay, @Nguoi);
                    """;
                DatabaseHelper.ExecuteNonQuery(sql,
                    DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@NamHoc", nh),
                    DatabaseHelper.Param("@Diem", req.TongDiem), DatabaseHelper.Param("@XL", xepLoai),
                    DatabaseHelper.Param("@NX", (req.NhanXet ?? "").Trim()),
                    DatabaseHelper.Param("@Ngay", ngayDG.Date),
                    DatabaseHelper.Param("@Nguoi", user?.HoTen ?? "Admin"));
                return Results.Ok(new { message = $"Đã lưu đánh giá viên chức [{maGV}] năm học {nh}!" });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi lưu đánh giá viên chức"); }
        });

        app.MapGet("/api/danhgiavienchuc/export", (HttpContext ctx, string? namHoc) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                string nh = string.IsNullOrWhiteSpace(namHoc) ? "2024-2025" : namHoc.Trim();
                DataTable dt = QueryDanhGiaVienChuc(nh);
                byte[] xlsx = ExcelExporter.BuildWorkbook(
                    new ExcelSheetData("DanhGiaVienChuc", $"BÁO CÁO ĐÁNH GIÁ XẾP LOẠI VIÊN CHỨC CUỐI NĂM - NĂM HỌC {nh}", dt));
                return Results.File(xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"DanhGiaVienChuc_{nh}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xuất Excel đánh giá viên chức"); }
        });
    }

    private static DataTable QueryDanhGiaVienChuc(string namHoc)
    {
        const string sql = """
            SELECT gv.MaGV AS [Mã GV],
                   gv.HoTen AS [Họ và Tên],
                   ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS [Tổ Chuyên Môn],
                   gv.ChucVu AS [Chức Vụ],
                   ISNULL((SELECT TOP 1 dk.MucXepLoai FROM DangKyThiDua dk WHERE dk.MaGV = gv.MaGV AND dk.NamHoc = @NamHoc ORDER BY dk.MaDK DESC), N'Chưa đăng ký') AS [Đăng Ký Thi Đua],
                   ISNULL((SELECT COUNT(*) FROM KhenThuong kt WHERE kt.MaGV = gv.MaGV AND kt.NamHoc = @NamHoc), 0) AS [Số Lượt KT],
                   ISNULL((SELECT COUNT(*) FROM MinhChung mc WHERE mc.MaGV = gv.MaGV AND mc.NamHoc = @NamHoc AND mc.TrangThaiDuyet = N'Đã duyệt'), 0) AS [Số MC Đã Duyệt],
                   ISNULL((SELECT COUNT(*) FROM HuongDanHocSinh hd WHERE hd.MaGV = gv.MaGV AND hd.NamHoc = @NamHoc), 0) AS [Số Giải HD HS],
                   CAST(ISNULL((SELECT COUNT(*) FROM KhenThuong kt WHERE kt.MaGV = gv.MaGV AND kt.NamHoc = @NamHoc), 0) * 10 AS DECIMAL(8,2)) AS [Điểm KT],
                   CAST(ISNULL((SELECT SUM(mc.DiemQuyDoi) FROM MinhChung mc WHERE mc.MaGV = gv.MaGV AND mc.NamHoc = @NamHoc AND mc.TrangThaiDuyet = N'Đã duyệt'), 0) AS DECIMAL(8,2)) AS [Điểm MC],
                   CAST(ISNULL((SELECT SUM(hd.DiemQuyDoi) FROM HuongDanHocSinh hd WHERE hd.MaGV = gv.MaGV AND hd.NamHoc = @NamHoc), 0) AS DECIMAL(8,2)) AS [Điểm HD HS],
                   CAST(
                       ISNULL((SELECT COUNT(*) FROM KhenThuong kt WHERE kt.MaGV = gv.MaGV AND kt.NamHoc = @NamHoc), 0) * 10 +
                       ISNULL((SELECT SUM(mc.DiemQuyDoi) FROM MinhChung mc WHERE mc.MaGV = gv.MaGV AND mc.NamHoc = @NamHoc AND mc.TrangThaiDuyet = N'Đã duyệt'), 0) +
                       ISNULL((SELECT SUM(hd.DiemQuyDoi) FROM HuongDanHocSinh hd WHERE hd.MaGV = gv.MaGV AND hd.NamHoc = @NamHoc), 0)
                   AS DECIMAL(8,2)) AS [Tổng Điểm],
                   ISNULL(dg.XepLoaiChinhThuc, N'') AS [Xếp Loại Chính Thức],
                   ISNULL(dg.NhanXet, N'') AS [Nhận Xét],
                   ISNULL(dg.NguoiDanhGia, N'') AS [Người Đánh Giá]
            FROM GiaoVien gv
            LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
            LEFT JOIN DanhGiaVienChuc dg ON gv.MaGV = dg.MaGV AND dg.NamHoc = @NamHoc
            ORDER BY [Tổng Điểm] DESC, gv.HoTen
            """;
        DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@NamHoc", namHoc));
        dt.Columns.Add("Đề Xuất Xếp Loại", typeof(string)).SetOrdinal(12);
        foreach (DataRow r in dt.Rows)
        {
            r["Đề Xuất Xếp Loại"] = SuggestRating(Convert.ToDecimal(r["Tổng Điểm"]));
        }
        return dt;
    }

    private static string? ValidateRegistrationDate(string namHoc, DateTime ngayDK)
        => ApiEndpoints.ValidateDateInSchoolYear(namHoc, ngayDK, "Ngày đăng ký");

    private static string? CheckProvincial3YearsForRegistration(string maGV, string maDanhHieu, string namHoc)
    {
        if (string.IsNullOrWhiteSpace(maDanhHieu)) return null;
        string maUpper = maDanhHieu.Trim().ToUpperInvariant();
        DataTable dtDh = DatabaseHelper.ExecuteQuery(
            "SELECT TenDanhHieu, CapKhenThuong FROM DanhHieuThiDua WHERE MaDanhHieu = @Ma",
            DatabaseHelper.Param("@Ma", maDanhHieu.Trim()));
        if (dtDh.Rows.Count == 0) return null;
        string tenDH = dtDh.Rows[0]["TenDanhHieu"].ToString() ?? maDanhHieu;
        string cap = dtDh.Rows[0]["CapKhenThuong"].ToString() ?? "";

        // Cấp Cơ sở: phải đạt tối thiểu 1 bằng khen Cấp Trường hợp lệ trong CÙNG năm học
        if (cap.Contains("Cơ sở", StringComparison.OrdinalIgnoreCase))
        {
            object? schoolCountObj = DatabaseHelper.ExecuteScalar(
                """
                SELECT COUNT(*)
                FROM KhenThuong kt
                JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                WHERE kt.MaGV = @MaGV
                  AND kt.NamHoc = @NamHoc
                  AND dh.CapKhenThuong LIKE N'%Trường%'
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                """,
                DatabaseHelper.Param("@MaGV", maGV),
                DatabaseHelper.Param("@NamHoc", namHoc));
            int schoolCount = schoolCountObj != null ? Convert.ToInt32(schoolCountObj) : 0;
            if (schoolCount < 1)
                return $"Chưa đủ điều kiện đăng ký [{tenDH}] năm học {namHoc}: Giáo viên [{maGV}] phải đạt tối thiểu 1 bằng khen [Cấp Trường] trong CÙNG năm học {namHoc} trước khi đăng ký [Cấp Cơ sở]!";
            return null;
        }

        if (maUpper != "BK_TINH" && !cap.Contains("Tỉnh", StringComparison.OrdinalIgnoreCase)) return null;

        if (!ApiEndpoints.TryParseSchoolYearStart(namHoc, out int targetYear))
            return $"Năm học [{namHoc}] không đúng định dạng YYYY-ZZZZ!";

        object? nctObj = DatabaseHelper.ExecuteScalar(
            "SELECT NamCongTac FROM GiaoVien WHERE MaGV = @MaGV",
            DatabaseHelper.Param("@MaGV", maGV));
        int soNamCongTac = (nctObj != null && nctObj != DBNull.Value) ? Math.Max(0, DateTime.Today.Year - Convert.ToInt32(nctObj)) : -1;
        if (soNamCongTac < 3)
            return soNamCongTac < 0
                ? $"Chưa đủ điều kiện đăng ký [{tenDH}]: Giáo viên [{maGV}] chưa có [Năm bắt đầu công tác] trong Hồ Sơ Giáo Viên (yêu cầu >= 3 năm công tác)!"
                : $"Chưa đủ điều kiện đăng ký [{tenDH}]: Giáo viên [{maGV}] mới có {soNamCongTac}/3 năm công tác (yêu cầu >= 3 năm công tác)!";

        DataTable dtHist = DatabaseHelper.ExecuteQuery(
            """
            SELECT DISTINCT kt.NamHoc, UPPER(LTRIM(RTRIM(kt.MaDanhHieu))) AS MaDH, dh.TenDanhHieu
            FROM KhenThuong kt
            JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
            WHERE kt.MaGV = @MaGV
              AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
            """,
            DatabaseHelper.Param("@MaGV", maGV));

        var gvdgYears = new HashSet<int>();
        var ldtYears = new HashSet<int>();
        var cstdYears = new HashSet<int>();
        foreach (DataRow r in dtHist.Rows)
        {
            if (!ApiEndpoints.TryParseSchoolYearStart(r["NamHoc"].ToString(), out int sy)) continue;
            string code = r["MaDH"].ToString() ?? "";
            string ten = r["TenDanhHieu"].ToString() ?? "";
            if (code == "GVDG_TR" || ten.Contains("dạy giỏi cấp trường", StringComparison.OrdinalIgnoreCase)) gvdgYears.Add(sy);
            if (code is "LDT" or "LD" || ten.Contains("Lao động tiên tiến", StringComparison.OrdinalIgnoreCase)) ldtYears.Add(sy);
            if (code == "CSTDCB" || ten.Contains("Chiến sĩ thi đua cơ sở", StringComparison.OrdinalIgnoreCase)) cstdYears.Add(sy);
        }

        var allThreeYears = new HashSet<int>(gvdgYears);
        allThreeYears.IntersectWith(ldtYears);
        allThreeYears.IntersectWith(cstdYears);

        int Streak(HashSet<int> set, int end)
        {
            int s = 0, cur = end;
            while (set.Contains(cur)) { s++; cur--; }
            return s;
        }
        int best = Math.Max(Streak(allThreeYears, targetYear), Streak(allThreeYears, targetYear - 1));
        if (best < 3)
            return $"Chưa đủ điều kiện đăng ký [{tenDH}]: Giáo viên [{maGV}] phải đạt đủ cả 3 danh hiệu [GVDG_TR + LDT + CSTDCB] liên tiếp 3 năm học! (Hiện đạt {best}/3 năm liên tiếp tính đến {namHoc})";
        return null;
    }

    private static string SuggestRating(decimal totalPoints)
    {
        if (totalPoints >= 40) return "Hoàn thành xuất sắc nhiệm vụ";
        if (totalPoints >= 20) return "Hoàn thành tốt nhiệm vụ";
        if (totalPoints >= 10) return "Hoàn thành nhiệm vụ";
        return "Chưa hoàn thành nhiệm vụ";
    }

    private static async Task<(bool Ok, string Error, string OriginalName, string StoredName, string MimeType)> SaveUploadedFileAsync(
        IFormFile? file, string uploadRoot)
    {
        if (file == null || file.Length == 0) return (true, "", "", "", "");
        if (file.Length > MaxUploadBytes) return (false, "File scan vượt quá dung lượng tối đa 10 MB.", "", "", "");
        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return (false, "Chỉ chấp nhận file scan định dạng PDF, JPG, JPEG, PNG hoặc WEBP.", "", "", "");

        string stored = $"{Guid.NewGuid():N}{ext}";
        string dest = Path.Combine(uploadRoot, stored);
        await using var stream = new FileStream(dest, FileMode.Create);
        await file.CopyToAsync(stream);
        string mime = ext switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };
        return (true, "", Path.GetFileName(file.FileName), stored, mime);
    }
}
