using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;
using QLThiDuaGiaoVien.Web.Data;
using QLThiDuaGiaoVien.Web.Models;

namespace QLThiDuaGiaoVien.Web.Endpoints;

/// <summary>
/// Định nghĩa toàn bộ các REST API của ứng dụng Web kết nối với SQL Server (Minimal APIs).
/// </summary>
public static class ApiEndpoints
{
    // Danh sách định dạng ngày tháng hợp lệ khi nhận dữ liệu từ trình duyệt hoặc người dùng nhập tay
    private static readonly string[] SupportedDateFormats =
    [
        "yyyy-MM-dd",
        "dd/MM/yyyy",
        "d/M/yyyy",
        "d/MM/yyyy",
        "dd/M/yyyy"
    ];

    /// <summary>
    /// Đăng ký tất cả các route API vào pipeline của ứng dụng ASP.NET Core.
    /// </summary>
    public static void MapApiEndpoints(this WebApplication app)
    {
        // ================== KIỂM TRA SỨC KHỎE & KẾT NỐI CSDL ==================
        // GET /api/health: Kiểm tra tình trạng kết nối SQL Server để hiển thị trên giao diện
        app.MapGet("/api/health", () =>
        {
            var status = DatabaseHelper.EnsureDatabaseInitialized();
            return Results.Ok(new
            {
                ok = status.Ok,
                message = status.Message,
                database = status.ServerInfo
            });
        });

        // ================== XÁC THỰC / PHIÊN ĐĂNG NHẬP ==================
        // POST /api/auth/login: Kiểm tra tài khoản/mật khẩu từ bảng NguoiDung và lưu vào Session
        app.MapPost("/api/auth/login", (HttpContext ctx, LoginRequest req) =>
        {
            string taiKhoan = (req.TaiKhoan ?? string.Empty).Trim();
            string matKhau = (req.MatKhau ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(taiKhoan) || string.IsNullOrEmpty(matKhau))
            {
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ tài khoản và mật khẩu!" });
            }

            try
            {
                const string sql = """
                    SELECT TaiKhoan, HoTen, Quyen
                    FROM NguoiDung
                    WHERE TaiKhoan = @TaiKhoan AND MatKhau = @MatKhau
                    """;

                DataTable dt = DatabaseHelper.ExecuteQuery(
                    sql,
                    DatabaseHelper.Param("@TaiKhoan", taiKhoan),
                    DatabaseHelper.Param("@MatKhau", matKhau));

                if (dt.Rows.Count == 0)
                {
                    return Results.Json(
                        new { message = "Tài khoản hoặc mật khẩu không chính xác!" },
                        statusCode: StatusCodes.Status401Unauthorized);
                }

                DataRow row = dt.Rows[0];
                string tk = row["TaiKhoan"].ToString() ?? "";
                string hoTen = row["HoTen"].ToString() ?? "";
                string quyen = NormalizeRole(row["Quyen"].ToString());

                ctx.Session.SetString("TaiKhoan", tk);
                ctx.Session.SetString("HoTen", hoTen);
                ctx.Session.SetString("Quyen", quyen);

                return Results.Ok(new UserSessionDto(tk, hoTen, quyen));
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi kết nối cơ sở dữ liệu");
            }
        });

        // POST /api/auth/logout: Xóa Session khi người dùng đăng xuất
        app.MapPost("/api/auth/logout", (HttpContext ctx) =>
        {
            ctx.Session.Clear();
            return Results.Ok(new { message = "Đã đăng xuất." });
        });

        // GET /api/auth/me: Trả về thông tin tài khoản đang đăng nhập trong Session
        app.MapGet("/api/auth/me", (HttpContext ctx) =>
        {
            if (!TryGetUser(ctx, out UserSessionDto? user))
            {
                return Results.Unauthorized();
            }
            return Results.Ok(user);
        });

        // PUT /api/auth/profile: Cho phép người dùng đang đăng nhập (Admin hoặc Giáo viên) tự đổi tên hiển thị
        app.MapPut("/api/auth/profile", (HttpContext ctx, UpdateProfileRequest req) =>
        {
            if (!TryGetUser(ctx, out UserSessionDto? user) || user == null)
            {
                return Results.Unauthorized();
            }

            string hoTen = (req.HoTen ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(hoTen))
            {
                return Results.BadRequest(new { message = "Họ và tên hiển thị không được để trống!" });
            }
            if (hoTen.Length > 100)
            {
                return Results.BadRequest(new { message = "Họ và tên tối đa 100 ký tự!" });
            }

            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    "UPDATE NguoiDung SET HoTen = @HoTen WHERE TaiKhoan = @TaiKhoan",
                    DatabaseHelper.Param("@HoTen", hoTen),
                    DatabaseHelper.Param("@TaiKhoan", user.TaiKhoan));

                if (res <= 0)
                {
                    return Results.NotFound(new { message = "Không tìm thấy tài khoản hiện tại trong CSDL." });
                }

                ctx.Session.SetString("HoTen", hoTen);
                var updated = new UserSessionDto(user.TaiKhoan, hoTen, user.Quyen);
                return Results.Ok(new { message = "Cập nhật tên hiển thị thành công!", user = updated });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi cập nhật tên hiển thị");
            }
        });

        // PUT /api/auth/password: Cho phép tài khoản đang đăng nhập tự đổi mật khẩu (xác minh mật khẩu cũ trước)
        app.MapPut("/api/auth/password", (HttpContext ctx, ChangePasswordRequest req) =>
        {
            if (!TryGetUser(ctx, out UserSessionDto? user) || user == null)
            {
                return Results.Unauthorized();
            }

            string oldPass = (req.MatKhauCu ?? string.Empty).Trim();
            string newPass = (req.MatKhauMoi ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(oldPass) || string.IsNullOrEmpty(newPass))
            {
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ mật khẩu hiện tại và mật khẩu mới!" });
            }
            if (newPass.Length < 3 || newPass.Length > 50)
            {
                return Results.BadRequest(new { message = "Mật khẩu mới phải từ 3 đến 50 ký tự!" });
            }

            try
            {
                object? matched = DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM NguoiDung WHERE TaiKhoan = @TaiKhoan AND MatKhau = @MatKhauCu",
                    DatabaseHelper.Param("@TaiKhoan", user.TaiKhoan),
                    DatabaseHelper.Param("@MatKhauCu", oldPass));

                if (matched == null || Convert.ToInt32(matched) == 0)
                {
                    return Results.BadRequest(new { message = "Mật khẩu hiện tại không chính xác!" });
                }

                int res = DatabaseHelper.ExecuteNonQuery(
                    "UPDATE NguoiDung SET MatKhau = @MatKhauMoi WHERE TaiKhoan = @TaiKhoan",
                    DatabaseHelper.Param("@MatKhauMoi", newPass),
                    DatabaseHelper.Param("@TaiKhoan", user.TaiKhoan));

                return res > 0
                    ? Results.Ok(new { message = "Đổi mật khẩu thành công!" })
                    : Results.NotFound(new { message = "Không tìm thấy tài khoản cần đổi mật khẩu." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi đổi mật khẩu");
            }
        });

        // ================== QUẢN LÝ TÀI KHOẢN (CHỈ ADMIN) ==================
        // GET /api/users: Admin xem danh sách tài khoản đăng nhập (không trả về mật khẩu)
        app.MapGet("/api/users", (HttpContext ctx) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            try
            {
                const string sql = """
                    SELECT TaiKhoan, HoTen, Quyen
                    FROM NguoiDung
                    ORDER BY CASE WHEN LOWER(Quyen) = 'admin' THEN 0 ELSE 1 END, TaiKhoan
                    """;

                DataTable dt = DatabaseHelper.ExecuteQuery(sql);
                var items = new List<object>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    items.Add(new
                    {
                        taiKhoan = r["TaiKhoan"].ToString() ?? "",
                        hoTen = r["HoTen"].ToString() ?? "",
                        quyen = NormalizeRole(r["Quyen"].ToString())
                    });
                }

                return Results.Ok(new { items, totalCount = items.Count });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi tải danh sách tài khoản");
            }
        });

        // POST /api/users: Admin tạo thêm tài khoản đăng nhập cho giáo viên hoặc quản trị viên
        app.MapPost("/api/users", (HttpContext ctx, CreateUserRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string taiKhoan = (req.TaiKhoan ?? string.Empty).Trim();
            string matKhau = (req.MatKhau ?? string.Empty).Trim();
            string hoTen = (req.HoTen ?? string.Empty).Trim();
            string quyen = NormalizeRole(req.Quyen);

            if (string.IsNullOrEmpty(taiKhoan) || string.IsNullOrEmpty(matKhau) || string.IsNullOrEmpty(hoTen))
            {
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ Tên đăng nhập, Mật khẩu và Họ tên!" });
            }
            if (taiKhoan.Length > 50 || hoTen.Length > 100)
            {
                return Results.BadRequest(new { message = "Tên đăng nhập tối đa 50 ký tự, Họ tên tối đa 100 ký tự!" });
            }
            if (matKhau.Length < 3 || matKhau.Length > 50)
            {
                return Results.BadRequest(new { message = "Mật khẩu phải từ 3 đến 50 ký tự!" });
            }

            try
            {
                object? exists = DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM NguoiDung WHERE TaiKhoan = @TaiKhoan",
                    DatabaseHelper.Param("@TaiKhoan", taiKhoan));
                if (exists != null && Convert.ToInt32(exists) > 0)
                {
                    return Results.Conflict(new { message = "Tên đăng nhập này đã tồn tại!" });
                }

                int res = DatabaseHelper.ExecuteNonQuery(
                    "INSERT INTO NguoiDung (TaiKhoan, MatKhau, HoTen, Quyen) VALUES (@TaiKhoan, @MatKhau, @HoTen, @Quyen)",
                    DatabaseHelper.Param("@TaiKhoan", taiKhoan),
                    DatabaseHelper.Param("@MatKhau", matKhau),
                    DatabaseHelper.Param("@HoTen", hoTen),
                    DatabaseHelper.Param("@Quyen", quyen));

                return res > 0
                    ? Results.Ok(new { message = $"Đã tạo tài khoản [{taiKhoan}] ({quyen}) thành công!" })
                    : Results.BadRequest(new { message = "Không thể tạo tài khoản." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi tạo tài khoản");
            }
        });

        // PUT /api/users/{taiKhoan}: Admin đổi họ tên, quyền hoặc đặt lại mật khẩu cho tài khoản
        app.MapPut("/api/users/{taiKhoan}", (HttpContext ctx, string taiKhoan, AdminUpdateUserRequest req) =>
        {
            if (RequireAdmin(ctx, out UserSessionDto? currentUser) is { } authErr) return authErr;

            string targetTk = Uri.UnescapeDataString(taiKhoan).Trim();
            string hoTen = (req.HoTen ?? string.Empty).Trim();
            string quyen = NormalizeRole(req.Quyen);
            string newPass = (req.MatKhauMoi ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(targetTk) || string.IsNullOrEmpty(hoTen))
            {
                return Results.BadRequest(new { message = "Tên đăng nhập và Họ tên không được để trống!" });
            }
            if (hoTen.Length > 100)
            {
                return Results.BadRequest(new { message = "Họ tên tối đa 100 ký tự!" });
            }
            if (!string.IsNullOrEmpty(newPass) && (newPass.Length < 3 || newPass.Length > 50))
            {
                return Results.BadRequest(new { message = "Mật khẩu mới phải từ 3 đến 50 ký tự!" });
            }

            bool isSelf = currentUser != null && string.Equals(targetTk, currentUser.TaiKhoan, StringComparison.OrdinalIgnoreCase);
            if (isSelf && !string.Equals(quyen, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return Results.BadRequest(new { message = "Không thể tự hạ quyền Admin của tài khoản đang đăng nhập!" });
            }

            try
            {
                int res;
                if (!string.IsNullOrEmpty(newPass))
                {
                    res = DatabaseHelper.ExecuteNonQuery(
                        "UPDATE NguoiDung SET HoTen = @HoTen, Quyen = @Quyen, MatKhau = @MatKhau WHERE TaiKhoan = @TaiKhoan",
                        DatabaseHelper.Param("@TaiKhoan", targetTk),
                        DatabaseHelper.Param("@HoTen", hoTen),
                        DatabaseHelper.Param("@Quyen", quyen),
                        DatabaseHelper.Param("@MatKhau", newPass));
                }
                else
                {
                    res = DatabaseHelper.ExecuteNonQuery(
                        "UPDATE NguoiDung SET HoTen = @HoTen, Quyen = @Quyen WHERE TaiKhoan = @TaiKhoan",
                        DatabaseHelper.Param("@TaiKhoan", targetTk),
                        DatabaseHelper.Param("@HoTen", hoTen),
                        DatabaseHelper.Param("@Quyen", quyen));
                }

                if (res <= 0)
                {
                    return Results.NotFound(new { message = $"Không tìm thấy tài khoản [{targetTk}]." });
                }

                if (isSelf)
                {
                    ctx.Session.SetString("HoTen", hoTen);
                }

                return Results.Ok(new
                {
                    message = $"Cập nhật tài khoản [{targetTk}] thành công!",
                    isCurrentUser = isSelf,
                    user = isSelf ? new UserSessionDto(currentUser!.TaiKhoan, hoTen, quyen) : null
                });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi cập nhật tài khoản");
            }
        });

        // DELETE /api/users/{taiKhoan}: Admin xóa tài khoản người dùng (không cho xóa chính mình)
        app.MapDelete("/api/users/{taiKhoan}", (HttpContext ctx, string taiKhoan) =>
        {
            if (RequireAdmin(ctx, out UserSessionDto? currentUser) is { } authErr) return authErr;

            string targetTk = Uri.UnescapeDataString(taiKhoan).Trim();
            if (currentUser != null && string.Equals(targetTk, currentUser.TaiKhoan, StringComparison.OrdinalIgnoreCase))
            {
                return Results.BadRequest(new { message = "Không thể xóa chính tài khoản đang đăng nhập!" });
            }

            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM NguoiDung WHERE TaiKhoan = @TaiKhoan",
                    DatabaseHelper.Param("@TaiKhoan", targetTk));

                return res > 0
                    ? Results.Ok(new { message = $"Đã xóa tài khoản [{targetTk}]!" })
                    : Results.NotFound(new { message = $"Không tìm thấy tài khoản [{targetTk}]." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi xóa tài khoản");
            }
        });

        // ================== BẢNG VÀNG KHEN THƯỞNG ==================
        // GET /api/khenthuong: Lấy danh sách khen thưởng theo từ khóa và năm học kèm tổng tiền
        app.MapGet("/api/khenthuong", (HttpContext ctx, string? keyword, string? namHoc) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();

            try
            {
                string kw = (keyword ?? string.Empty).Trim();
                string nh = (namHoc ?? string.Empty).Trim();

                const string sql = """
                    SELECT kt.MaKT,
                           kt.MaGV,
                           gv.HoTen,
                           ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo,
                           kt.MaDanhHieu,
                           dh.TenDanhHieu,
                           kt.NamHoc,
                           kt.HocKy,
                           kt.HinhThucKhen,
                           kt.SoQuyetDinh,
                           kt.NgayQuyetDinh,
                           ISNULL(kt.TienThuong, 0) AS TienThuong,
                           ISNULL(kt.ThanhTich, N'') AS ThanhTich
                    FROM KhenThuong kt
                    JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                    WHERE (@Keyword = '' OR gv.HoTen LIKE @Keyword OR kt.ThanhTich LIKE @Keyword OR dh.TenDanhHieu LIKE @Keyword)
                      AND (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                      AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                    ORDER BY kt.MaKT DESC
                    """;

                DataTable dt = DatabaseHelper.ExecuteQuery(
                    sql,
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(kw) ? "" : $"%{kw}%"),
                    DatabaseHelper.Param("@NamHoc", nh));

                decimal tongTien = 0;
                var items = new List<object>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    decimal tien = r["TienThuong"] != DBNull.Value ? Convert.ToDecimal(r["TienThuong"]) : 0;
                    tongTien += tien;
                    string ngayQD = r["NgayQuyetDinh"] != DBNull.Value && r["NgayQuyetDinh"] is DateTime d
                        ? d.ToString("yyyy-MM-dd")
                        : "";

                    items.Add(new
                    {
                        maKT = Convert.ToInt32(r["MaKT"]),
                        maGV = r["MaGV"].ToString() ?? "",
                        hoTenGV = r["HoTen"].ToString() ?? "",
                        tenTo = r["TenTo"].ToString() ?? "",
                        maDanhHieu = r["MaDanhHieu"].ToString() ?? "",
                        tenDanhHieu = r["TenDanhHieu"].ToString() ?? "",
                        namHoc = r["NamHoc"].ToString() ?? "",
                        hocKy = r["HocKy"].ToString() ?? "",
                        hinhThucKhen = r["HinhThucKhen"].ToString() ?? "Khen thưởng",
                        soQuyetDinh = r["SoQuyetDinh"] == DBNull.Value ? "" : r["SoQuyetDinh"].ToString() ?? "",
                        ngayQuyetDinh = ngayQD,
                        tienThuong = tien,
                        thanhTich = r["ThanhTich"].ToString() ?? ""
                    });
                }

                return Results.Ok(new
                {
                    items,
                    totalCount = items.Count,
                    totalTienThuong = tongTien
                });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi tải danh sách khen thưởng");
            }
        });

        // GET /api/khenthuong/kiemtra-dieukien: Kiểm tra trực tiếp điều kiện lên cấp danh hiệu cho GV
        app.MapGet("/api/khenthuong/kiemtra-dieukien", (HttpContext ctx, string? maGV, string? maDanhHieu, string? namHoc, string? hocKy, int? excludeMaKT) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();
            string gv = (maGV ?? "").Trim();
            string dh = (maDanhHieu ?? "").Trim();
            string nh = (namHoc ?? "").Trim();
            string hk = string.IsNullOrWhiteSpace(hocKy) ? "Cả năm" : hocKy.Trim();
            if (string.IsNullOrEmpty(gv) || string.IsNullOrEmpty(dh) || string.IsNullOrEmpty(nh))
            {
                return Results.Ok(new { eligible = false, bac = "", message = "Vui lòng chọn Giáo viên, Danh hiệu, Năm học và Kỳ xét." });
            }
            try
            {
                var check = ValidateAwardProgression(gv, dh, nh, hk, excludeMaKT);
                return Results.Ok(new { eligible = check.Eligible, bac = check.TierLabel, message = check.Message });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi kiểm tra điều kiện danh hiệu");
            }
        });

        // POST /api/khenthuong: Thêm mới 1 hồ sơ khen thưởng vào CSDL (chỉ Admin)
        app.MapPost("/api/khenthuong", (HttpContext ctx, KhenThuongRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string maGV = (req.MaGV ?? string.Empty).Trim();
            string maDH = (req.MaDanhHieu ?? string.Empty).Trim();
            string namHoc = (req.NamHoc ?? string.Empty).Trim();
            string hocKy = (req.HocKy ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(maDH) || string.IsNullOrEmpty(namHoc) || string.IsNullOrEmpty(hocKy))
            {
                return Results.BadRequest(new { message = "Vui lòng chọn đầy đủ Giáo viên, Danh hiệu, Năm học và Kỳ xét!" });
            }
            if (req.TienThuong < 0)
            {
                return Results.BadRequest(new { message = "Tiền thưởng không được âm!" });
            }
            if (string.IsNullOrWhiteSpace(req.NgayQuyetDinh) || !TryParseDate(req.NgayQuyetDinh, out DateTime parsedQD))
            {
                return Results.BadRequest(new { message = "Vui lòng nhập Ngày quyết định hợp lệ để kiểm tra trùng thành tích trong tháng!" });
            }
            string? qdRangeErr = ValidateDateInSchoolYear(namHoc, parsedQD, "Ngày quyết định");
            if (qdRangeErr != null)
            {
                return Results.BadRequest(new { message = qdRangeErr });
            }

            string hinhThuc = string.IsNullOrWhiteSpace(req.HinhThucKhen) ? "Khen thưởng" : req.HinhThucKhen.Trim();
            object? soQDVal = string.IsNullOrWhiteSpace(req.SoQuyetDinh) ? DBNull.Value : req.SoQuyetDinh.Trim();

            try
            {
                // Chặn trùng cùng 1 danh hiệu trong cùng (Năm học, Kỳ xét)
                object? dupTerm = DatabaseHelper.ExecuteScalar(
                    """
                    SELECT COUNT(*)
                    FROM KhenThuong
                    WHERE MaGV = @MaGV
                      AND NamHoc = @NamHoc
                      AND HocKy = @HocKy
                      AND MaDanhHieu = @MaDanhHieu
                    """,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", hocKy),
                    DatabaseHelper.Param("@MaDanhHieu", maDH));
                if (dupTerm != null && Convert.ToInt32(dupTerm) > 0)
                {
                    return Results.Conflict(new
                    {
                        message = $"Trùng danh hiệu: Giáo viên [{maGV}] đã đạt danh hiệu [{maDH}] trong [{hocKy}] năm học {namHoc}. Không được ghi nhận trùng danh hiệu trong cùng kỳ xét!"
                    });
                }

                // Yêu cầu 8: Một giáo viên chỉ đạt cùng 1 danh hiệu/thành tích 1 lần trong tháng
                object? dup = DatabaseHelper.ExecuteScalar(
                    """
                    SELECT COUNT(*)
                    FROM KhenThuong
                    WHERE MaGV = @MaGV
                      AND MaDanhHieu = @MaDanhHieu
                      AND NgayQuyetDinh IS NOT NULL
                      AND YEAR(NgayQuyetDinh) = @Nam
                      AND MONTH(NgayQuyetDinh) = @Thang
                    """,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@MaDanhHieu", maDH),
                    DatabaseHelper.Param("@Nam", parsedQD.Year),
                    DatabaseHelper.Param("@Thang", parsedQD.Month));
                if (dup != null && Convert.ToInt32(dup) > 0)
                {
                    return Results.Conflict(new
                    {
                        message = $"Ràng buộc tháng: Giáo viên [{maGV}] đã đạt danh hiệu [{maDH}] trong tháng {parsedQD.Month:00}/{parsedQD.Year}. Mỗi giáo viên chỉ được ghi nhận thành tích đó 1 lần trong tháng!"
                    });
                }

                // Ràng buộc bậc danh hiệu (từ thấp lên cao: LDT -> CSTDCB -> Bằng khen tỉnh 3 năm liên tiếp)
                var ladder = ValidateAwardProgression(maGV, maDH, namHoc, hocKy, null);
                if (!ladder.Eligible)
                {
                    return Results.BadRequest(new { message = ladder.Message });
                }

                const string sql = """
                    INSERT INTO KhenThuong (MaGV, NamHoc, HocKy, MaDanhHieu, HinhThucKhen, SoQuyetDinh, NgayQuyetDinh, TienThuong, ThanhTich)
                    VALUES (@MaGV, @NamHoc, @HocKy, @MaDanhHieu, @HinhThucKhen, @SoQuyetDinh, @NgayQuyetDinh, @TienThuong, @ThanhTich)
                    """;

                int res = DatabaseHelper.ExecuteNonQuery(
                    sql,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", hocKy),
                    DatabaseHelper.Param("@MaDanhHieu", maDH),
                    DatabaseHelper.Param("@HinhThucKhen", hinhThuc),
                    DatabaseHelper.Param("@SoQuyetDinh", soQDVal),
                    DatabaseHelper.Param("@NgayQuyetDinh", parsedQD.Date),
                    DatabaseHelper.Param("@TienThuong", req.TienThuong),
                    DatabaseHelper.Param("@ThanhTich", (req.ThanhTich ?? string.Empty).Trim()));

                return res > 0
                    ? Results.Ok(new { message = "Thêm hồ sơ khen thưởng vào CSDL thành công!" })
                    : Results.BadRequest(new { message = "Không thể thêm hồ sơ khen thưởng." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi thêm khen thưởng");
            }
        });

        // PUT /api/khenthuong/{maKT}: Cập nhật thông tin hồ sơ khen thưởng theo MaKT (chỉ Admin)
        app.MapPut("/api/khenthuong/{maKT:int}", (HttpContext ctx, int maKT, KhenThuongRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string maGV = (req.MaGV ?? string.Empty).Trim();
            string maDH = (req.MaDanhHieu ?? string.Empty).Trim();
            string namHoc = (req.NamHoc ?? string.Empty).Trim();
            string hocKy = (req.HocKy ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(maDH) || string.IsNullOrEmpty(namHoc) || string.IsNullOrEmpty(hocKy))
            {
                return Results.BadRequest(new { message = "Vui lòng chọn đầy đủ Giáo viên, Danh hiệu, Năm học và Kỳ xét!" });
            }
            if (req.TienThuong < 0)
            {
                return Results.BadRequest(new { message = "Tiền thưởng không được âm!" });
            }
            if (string.IsNullOrWhiteSpace(req.NgayQuyetDinh) || !TryParseDate(req.NgayQuyetDinh, out DateTime parsedQD))
            {
                return Results.BadRequest(new { message = "Vui lòng nhập Ngày quyết định hợp lệ để kiểm tra trùng thành tích trong tháng!" });
            }
            string? qdRangeErr = ValidateDateInSchoolYear(namHoc, parsedQD, "Ngày quyết định");
            if (qdRangeErr != null)
            {
                return Results.BadRequest(new { message = qdRangeErr });
            }

            string hinhThuc = string.IsNullOrWhiteSpace(req.HinhThucKhen) ? "Khen thưởng" : req.HinhThucKhen.Trim();
            object? soQDVal = string.IsNullOrWhiteSpace(req.SoQuyetDinh) ? DBNull.Value : req.SoQuyetDinh.Trim();

            try
            {
                // Chặn trùng cùng 1 danh hiệu trong cùng (Năm học, Kỳ xét) — trừ chính bản ghi đang sửa
                object? dupTerm = DatabaseHelper.ExecuteScalar(
                    """
                    SELECT COUNT(*)
                    FROM KhenThuong
                    WHERE MaGV = @MaGV
                      AND NamHoc = @NamHoc
                      AND HocKy = @HocKy
                      AND MaDanhHieu = @MaDanhHieu
                      AND MaKT <> @MaKT
                    """,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", hocKy),
                    DatabaseHelper.Param("@MaDanhHieu", maDH),
                    DatabaseHelper.Param("@MaKT", maKT));
                if (dupTerm != null && Convert.ToInt32(dupTerm) > 0)
                {
                    return Results.Conflict(new
                    {
                        message = $"Trùng danh hiệu: Giáo viên [{maGV}] đã đạt danh hiệu [{maDH}] trong [{hocKy}] năm học {namHoc}. Không được ghi nhận trùng danh hiệu trong cùng kỳ xét!"
                    });
                }

                // Yêu cầu 8: Một giáo viên chỉ đạt cùng 1 danh hiệu/thành tích 1 lần trong tháng
                object? dup = DatabaseHelper.ExecuteScalar(
                    """
                    SELECT COUNT(*)
                    FROM KhenThuong
                    WHERE MaGV = @MaGV
                      AND MaDanhHieu = @MaDanhHieu
                      AND MaKT <> @MaKT
                      AND NgayQuyetDinh IS NOT NULL
                      AND YEAR(NgayQuyetDinh) = @Nam
                      AND MONTH(NgayQuyetDinh) = @Thang
                    """,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@MaDanhHieu", maDH),
                    DatabaseHelper.Param("@MaKT", maKT),
                    DatabaseHelper.Param("@Nam", parsedQD.Year),
                    DatabaseHelper.Param("@Thang", parsedQD.Month));
                if (dup != null && Convert.ToInt32(dup) > 0)
                {
                    return Results.Conflict(new
                    {
                        message = $"Ràng buộc tháng: Giáo viên [{maGV}] đã đạt danh hiệu [{maDH}] trong tháng {parsedQD.Month:00}/{parsedQD.Year}. Mỗi giáo viên chỉ được ghi nhận thành tích đó 1 lần trong tháng!"
                    });
                }

                // Ràng buộc bậc danh hiệu khi cập nhật (kiểm tra nếu đổi GV / danh hiệu / năm học / kỳ xét)
                DataTable dtOldKt = DatabaseHelper.ExecuteQuery(
                    "SELECT MaGV, MaDanhHieu, NamHoc, HocKy FROM KhenThuong WHERE MaKT = @MaKT",
                    DatabaseHelper.Param("@MaKT", maKT));
                bool keyChanged = dtOldKt.Rows.Count == 0
                    || !string.Equals(dtOldKt.Rows[0]["MaGV"].ToString()?.Trim(), maGV, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(dtOldKt.Rows[0]["MaDanhHieu"].ToString()?.Trim(), maDH, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(dtOldKt.Rows[0]["NamHoc"].ToString()?.Trim(), namHoc, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(dtOldKt.Rows[0]["HocKy"].ToString()?.Trim(), hocKy, StringComparison.OrdinalIgnoreCase);
                if (keyChanged)
                {
                    var ladder = ValidateAwardProgression(maGV, maDH, namHoc, hocKy, maKT);
                    if (!ladder.Eligible)
                    {
                        return Results.BadRequest(new { message = ladder.Message });
                    }
                }

                const string sql = """
                    UPDATE KhenThuong
                    SET MaGV = @MaGV,
                        NamHoc = @NamHoc,
                        HocKy = @HocKy,
                        MaDanhHieu = @MaDanhHieu,
                        HinhThucKhen = @HinhThucKhen,
                        SoQuyetDinh = @SoQuyetDinh,
                        NgayQuyetDinh = @NgayQuyetDinh,
                        TienThuong = @TienThuong,
                        ThanhTich = @ThanhTich
                    WHERE MaKT = @MaKT
                    """;

                int res = DatabaseHelper.ExecuteNonQuery(
                    sql,
                    DatabaseHelper.Param("@MaKT", maKT),
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@NamHoc", namHoc),
                    DatabaseHelper.Param("@HocKy", hocKy),
                    DatabaseHelper.Param("@MaDanhHieu", maDH),
                    DatabaseHelper.Param("@HinhThucKhen", hinhThuc),
                    DatabaseHelper.Param("@SoQuyetDinh", soQDVal),
                    DatabaseHelper.Param("@NgayQuyetDinh", parsedQD.Date),
                    DatabaseHelper.Param("@TienThuong", req.TienThuong),
                    DatabaseHelper.Param("@ThanhTich", (req.ThanhTich ?? string.Empty).Trim()));

                return res > 0
                    ? Results.Ok(new { message = "Cập nhật thông tin khen thưởng thành công!" })
                    : Results.NotFound(new { message = $"Không tìm thấy hồ sơ khen thưởng mã #{maKT}." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi cập nhật khen thưởng");
            }
        });

        // DELETE /api/khenthuong/{maKT}: Xóa 1 hồ sơ khen thưởng theo MaKT (chỉ Admin)
        // Kèm ràng buộc dây chuyền: xóa Cấp Trường -> mất Cấp Cơ sở & Cấp Tỉnh nếu không còn đủ điều kiện; xóa Cấp Cơ sở -> mất Cấp Tỉnh nếu không còn đủ điều kiện.
        app.MapDelete("/api/khenthuong/{maKT:int}", (HttpContext ctx, int maKT) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            try
            {
                DataTable dtInfo = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT kt.MaGV, kt.NamHoc, kt.MaDanhHieu, dh.CapKhenThuong
                    FROM KhenThuong kt
                    JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                    WHERE kt.MaKT = @MaKT
                    """,
                    DatabaseHelper.Param("@MaKT", maKT));
                if (dtInfo.Rows.Count == 0)
                {
                    return Results.NotFound(new { message = $"Không tìm thấy hồ sơ khen thưởng mã #{maKT}." });
                }

                string maGV = dtInfo.Rows[0]["MaGV"].ToString() ?? "";

                int res = DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM KhenThuong WHERE MaKT = @MaKT",
                    DatabaseHelper.Param("@MaKT", maKT));
                if (res <= 0)
                {
                    return Results.NotFound(new { message = $"Không tìm thấy hồ sơ khen thưởng mã #{maKT}." });
                }

                var (deletedCoSo, deletedTinh) = CleanupDependentAwards(maGV);

                string msg = "Xóa hồ sơ khen thưởng thành công!";
                if (deletedCoSo > 0 || deletedTinh > 0)
                {
                    var parts = new List<string>();
                    if (deletedCoSo > 0) parts.Add($"{deletedCoSo} bằng Cấp Cơ sở");
                    if (deletedTinh > 0) parts.Add($"{deletedTinh} bằng Cấp Tỉnh");
                    msg = $"Đã xóa hồ sơ khen thưởng và tự động gỡ {string.Join(", ", parts)} do không còn đủ điều kiện cấp dưới!";
                }

                return Results.Ok(new { message = msg, deletedCoSo, deletedTinh });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi xóa khen thưởng");
            }
        });

        // ================== HỒ SƠ GIÁO VIÊN ==================
        // GET /api/giaovien: Lấy danh sách giáo viên có lọc theo từ khóa và mã tổ chuyên môn
        app.MapGet("/api/giaovien", (HttpContext ctx, string? keyword, string? maTo) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();

            try
            {
                string kw = (keyword ?? string.Empty).Trim();
                string toFilter = (maTo ?? string.Empty).Trim();

                const string sql = """
                    SELECT gv.MaGV,
                           gv.HoTen,
                           gv.GioiTinh,
                           gv.NgaySinh,
                           ISNULL(gv.SoDienThoai, '') AS SoDienThoai,
                           ISNULL(gv.Email, '') AS Email,
                           ISNULL(gv.MaTo, '') AS MaTo,
                           ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo,
                           gv.ChucVu,
                           gv.NamCongTac
                    FROM GiaoVien gv
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE (@Keyword = '' OR gv.MaGV LIKE @Keyword OR gv.HoTen LIKE @Keyword)
                      AND (@MaTo = '' OR gv.MaTo = @MaTo)
                    ORDER BY gv.MaGV
                    """;

                DataTable dt = DatabaseHelper.ExecuteQuery(
                    sql,
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(kw) ? "" : $"%{kw}%"),
                    DatabaseHelper.Param("@MaTo", toFilter));

                var items = new List<object>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    DateTime ns = r["NgaySinh"] is DateTime d ? d : DateTime.MinValue;
                    string gt = r["GioiTinh"].ToString() ?? "Nữ";
                    int tuoi = ns != DateTime.MinValue ? CalculateAge(ns, DateTime.Today) : 0;
                    var (years, months) = ns != DateTime.MinValue ? CalculateAgeYearsMonths(ns, DateTime.Today) : (0, 0);
                    bool daNghiHuu = ns != DateTime.MinValue && IsRetirementAgeReached(ns, gt, DateTime.Today);
                    int? namCongTac = r["NamCongTac"] != DBNull.Value ? Convert.ToInt32(r["NamCongTac"]) : null;
                    int? soNamCongTac = namCongTac.HasValue && namCongTac.Value <= DateTime.Today.Year
                        ? DateTime.Today.Year - namCongTac.Value
                        : null;
                    items.Add(new
                    {
                        maGV = r["MaGV"].ToString() ?? "",
                        hoTen = r["HoTen"].ToString() ?? "",
                        gioiTinh = gt,
                        ngaySinh = ns != DateTime.MinValue ? ns.ToString("yyyy-MM-dd") : "",
                        ngaySinhDisplay = ns != DateTime.MinValue ? ns.ToString("dd/MM/yyyy") : "",
                        tuoi,
                        tuoiChiTiet = $"{years} tuổi {months} tháng",
                        du22Tuoi = tuoi >= 22,
                        daNghiHuu,
                        soDienThoai = r["SoDienThoai"].ToString() ?? "",
                        email = r["Email"].ToString() ?? "",
                        maTo = r["MaTo"].ToString() ?? "",
                        tenTo = r["TenTo"].ToString() ?? "",
                        chucVu = r["ChucVu"].ToString() ?? "Giáo viên bộ môn",
                        namCongTac,
                        soNamCongTac
                    });
                }

                return Results.Ok(new { items, totalCount = items.Count });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi tải danh sách giáo viên");
            }
        });

        // GET /api/giaovien/export: Xuất danh sách giáo viên toàn trường ra file Excel (.xlsx) (Yêu cầu 2)
        app.MapGet("/api/giaovien/export", (HttpContext ctx, string? keyword, string? maTo) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                string kw = (keyword ?? string.Empty).Trim();
                string toFilter = (maTo ?? string.Empty).Trim();
                const string sql = """
                    SELECT ROW_NUMBER() OVER (ORDER BY ISNULL(tcm.TenTo, N'ZZZ'), gv.MaGV) AS [STT],
                           gv.MaGV AS [Mã GV],
                           gv.HoTen AS [Họ và Tên],
                           gv.GioiTinh AS [Giới Tính],
                           gv.NgaySinh AS [Ngày Sinh],
                           DATEDIFF(YEAR, gv.NgaySinh, GETDATE()) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, gv.NgaySinh, GETDATE()), gv.NgaySinh) > GETDATE() THEN 1 ELSE 0 END AS [Tuổi],
                           ISNULL(gv.SoDienThoai, '') AS [Số Điện Thoại],
                           ISNULL(gv.Email, '') AS [Email],
                           ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS [Tổ Chuyên Môn],
                           gv.ChucVu AS [Chức Vụ],
                           gv.NamCongTac AS [Năm Công Tác],
                           CASE WHEN gv.NamCongTac IS NOT NULL AND gv.NamCongTac <= YEAR(GETDATE()) THEN YEAR(GETDATE()) - gv.NamCongTac ELSE NULL END AS [Số Năm Công Tác]
                    FROM GiaoVien gv
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE (@Keyword = '' OR gv.MaGV LIKE @Keyword OR gv.HoTen LIKE @Keyword)
                      AND (@MaTo = '' OR gv.MaTo = @MaTo)
                    ORDER BY ISNULL(tcm.TenTo, N'ZZZ'), gv.MaGV
                    """;
                DataTable dt = DatabaseHelper.ExecuteQuery(sql,
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(kw) ? "" : $"%{kw}%"),
                    DatabaseHelper.Param("@MaTo", toFilter));
                byte[] xlsx = ExcelExporter.BuildWorkbook(
                    new ExcelSheetData("DanhSachGiaoVien", "DANH SÁCH GIÁO VIÊN TOÀN TRƯỜNG", dt));
                return Results.File(xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"DanhSach_GiaoVien_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi xuất Excel danh sách giáo viên");
            }
        });

        // POST /api/giaovien: Thêm mới giáo viên (chỉ Admin)
        app.MapPost("/api/giaovien", (HttpContext ctx, GiaoVienRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string maGV = (req.MaGV ?? string.Empty).Trim();
            string hoTen = (req.HoTen ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(hoTen))
            {
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ Mã giáo viên và Họ tên!" });
            }
            if (maGV.Length > 10)
            {
                return Results.BadRequest(new { message = "Mã giáo viên tối đa 10 ký tự!" });
            }
            if (!TryParseDate(req.NgaySinh, out DateTime ngaySinh))
            {
                return Results.BadRequest(new { message = "Ngày sinh không đúng định dạng (dd/MM/yyyy hoặc yyyy-MM-dd)!" });
            }
            string gioiTinh = string.IsNullOrWhiteSpace(req.GioiTinh) ? "Nữ" : req.GioiTinh.Trim();
            // Ràng buộc độ tuổi: tối thiểu đủ 22 tuổi; tối đa dưới tuổi nghỉ hưu (Nam: 60 tuổi 6 tháng, Nữ: 57 tuổi)
            string? ageErr = ValidateTeacherAge(ngaySinh, gioiTinh, "thêm mới");
            if (ageErr != null)
            {
                return Results.BadRequest(new { message = ageErr });
            }

            try
            {
                object? count = DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM GiaoVien WHERE MaGV = @MaGV",
                    DatabaseHelper.Param("@MaGV", maGV));
                if (count != null && Convert.ToInt32(count) > 0)
                {
                    return Results.Conflict(new { message = "Mã giáo viên này đã tồn tại!" });
                }

                const string sql = """
                    INSERT INTO GiaoVien (MaGV, HoTen, GioiTinh, NgaySinh, SoDienThoai, Email, MaTo, ChucVu, NamCongTac)
                    VALUES (@MaGV, @HoTen, @GioiTinh, @NgaySinh, @SoDienThoai, @Email, @MaTo, @ChucVu, @NamCongTac)
                    """;

                string chucVu = string.IsNullOrWhiteSpace(req.ChucVu) ? "Giáo viên bộ môn" : req.ChucVu.Trim();
                object? maToVal = string.IsNullOrWhiteSpace(req.MaTo) ? DBNull.Value : req.MaTo.Trim();
                string? nctErr = ValidateNamCongTac(req.NamCongTac, ngaySinh);
                if (nctErr != null)
                {
                    return Results.BadRequest(new { message = nctErr });
                }
                object? namCtVal = req.NamCongTac.HasValue ? req.NamCongTac.Value : DBNull.Value;

                int res = DatabaseHelper.ExecuteNonQuery(
                    sql,
                    DatabaseHelper.Param("@MaGV", maGV),
                    DatabaseHelper.Param("@HoTen", hoTen),
                    DatabaseHelper.Param("@GioiTinh", gioiTinh),
                    DatabaseHelper.Param("@NgaySinh", ngaySinh.Date),
                    DatabaseHelper.Param("@SoDienThoai", (req.SoDienThoai ?? string.Empty).Trim()),
                    DatabaseHelper.Param("@Email", (req.Email ?? string.Empty).Trim()),
                    DatabaseHelper.Param("@MaTo", maToVal),
                    DatabaseHelper.Param("@ChucVu", chucVu),
                    DatabaseHelper.Param("@NamCongTac", namCtVal));

                return res > 0
                    ? Results.Ok(new { message = $"Đã thêm giáo viên [{hoTen}] vào CSDL thành công!" })
                    : Results.BadRequest(new { message = "Không thể thêm giáo viên." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi thêm giáo viên");
            }
        });

        // PUT /api/giaovien/{maGV}: Cập nhật hồ sơ giáo viên theo MaGV (chỉ Admin)
        app.MapPut("/api/giaovien/{maGV}", (HttpContext ctx, string maGV, GiaoVienRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string targetMaGV = Uri.UnescapeDataString(maGV).Trim();
            string hoTen = (req.HoTen ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(targetMaGV) || string.IsNullOrEmpty(hoTen))
            {
                return Results.BadRequest(new { message = "Mã giáo viên và Họ tên không được để trống!" });
            }
            if (!TryParseDate(req.NgaySinh, out DateTime ngaySinh))
            {
                return Results.BadRequest(new { message = "Ngày sinh không đúng định dạng (dd/MM/yyyy hoặc yyyy-MM-dd)!" });
            }

            try
            {
                string gioiTinh = string.IsNullOrWhiteSpace(req.GioiTinh) ? "Nữ" : req.GioiTinh.Trim();
                DataTable dtOld = DatabaseHelper.ExecuteQuery(
                    "SELECT NgaySinh, GioiTinh FROM GiaoVien WHERE MaGV = @MaGV",
                    DatabaseHelper.Param("@MaGV", targetMaGV));
                bool birthOrGenderChanged = dtOld.Rows.Count == 0
                    || !(dtOld.Rows[0]["NgaySinh"] is DateTime oldDate && oldDate.Date == ngaySinh.Date)
                    || !string.Equals(dtOld.Rows[0]["GioiTinh"].ToString()?.Trim(), gioiTinh, StringComparison.OrdinalIgnoreCase);
                if (birthOrGenderChanged)
                {
                    string? ageErr = ValidateTeacherAge(ngaySinh, gioiTinh, "cập nhật");
                    if (ageErr != null)
                    {
                        return Results.BadRequest(new { message = ageErr });
                    }
                }

                const string sql = """
                    UPDATE GiaoVien
                    SET HoTen = @HoTen,
                        GioiTinh = @GioiTinh,
                        NgaySinh = @NgaySinh,
                        SoDienThoai = @SoDienThoai,
                        Email = @Email,
                        MaTo = @MaTo,
                        ChucVu = @ChucVu,
                        NamCongTac = @NamCongTac
                    WHERE MaGV = @MaGV
                    """;

                string chucVu = string.IsNullOrWhiteSpace(req.ChucVu) ? "Giáo viên bộ môn" : req.ChucVu.Trim();
                object? maToVal = string.IsNullOrWhiteSpace(req.MaTo) ? DBNull.Value : req.MaTo.Trim();
                string? nctErr = ValidateNamCongTac(req.NamCongTac, ngaySinh);
                if (nctErr != null)
                {
                    return Results.BadRequest(new { message = nctErr });
                }
                object? namCtVal = req.NamCongTac.HasValue ? req.NamCongTac.Value : DBNull.Value;

                int res = DatabaseHelper.ExecuteNonQuery(
                    sql,
                    DatabaseHelper.Param("@MaGV", targetMaGV),
                    DatabaseHelper.Param("@HoTen", hoTen),
                    DatabaseHelper.Param("@GioiTinh", gioiTinh),
                    DatabaseHelper.Param("@NgaySinh", ngaySinh.Date),
                    DatabaseHelper.Param("@SoDienThoai", (req.SoDienThoai ?? string.Empty).Trim()),
                    DatabaseHelper.Param("@Email", (req.Email ?? string.Empty).Trim()),
                    DatabaseHelper.Param("@MaTo", maToVal),
                    DatabaseHelper.Param("@ChucVu", chucVu),
                    DatabaseHelper.Param("@NamCongTac", namCtVal));

                return res > 0
                    ? Results.Ok(new { message = "Cập nhật thông tin giáo viên thành công!" })
                    : Results.NotFound(new { message = $"Không tìm thấy giáo viên mã [{targetMaGV}]." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi cập nhật giáo viên");
            }
        });

        // DELETE /api/giaovien/{maGV}: Xóa giáo viên theo MaGV (chỉ Admin)
        app.MapDelete("/api/giaovien/{maGV}", (HttpContext ctx, string maGV) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string targetMaGV = Uri.UnescapeDataString(maGV).Trim();
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM GiaoVien WHERE MaGV = @MaGV",
                    DatabaseHelper.Param("@MaGV", targetMaGV));

                return res > 0
                    ? Results.Ok(new { message = "Đã xóa giáo viên khỏi CSDL thành công!" })
                    : Results.NotFound(new { message = $"Không tìm thấy giáo viên mã [{targetMaGV}]." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi xóa giáo viên");
            }
        });

        // ================== TỔ CHUYÊN MÔN ==================
        // GET /api/tochuyenmon: Lấy danh sách tổ chuyên môn kèm số lượng giáo viên mỗi tổ
        app.MapGet("/api/tochuyenmon", (HttpContext ctx, string? keyword) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();

            try
            {
                string kw = (keyword ?? string.Empty).Trim();
                const string sql = """
                    SELECT t.MaTo,
                           t.TenTo,
                           ISNULL(t.GhiChu, N'') AS GhiChu,
                           COUNT(g.MaGV) AS SoLuongGiaoVien
                    FROM ToChuyenMon t
                    LEFT JOIN GiaoVien g ON t.MaTo = g.MaTo
                    WHERE (@Keyword = '' OR t.MaTo LIKE @Keyword OR t.TenTo LIKE @Keyword)
                    GROUP BY t.MaTo, t.TenTo, t.GhiChu
                    ORDER BY t.MaTo
                    """;

                DataTable dt = DatabaseHelper.ExecuteQuery(
                    sql,
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(kw) ? "" : $"%{kw}%"));

                var items = new List<object>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    items.Add(new
                    {
                        maTo = r["MaTo"].ToString() ?? "",
                        tenTo = r["TenTo"].ToString() ?? "",
                        ghiChu = r["GhiChu"].ToString() ?? "",
                        soLuongGiaoVien = Convert.ToInt32(r["SoLuongGiaoVien"])
                    });
                }

                return Results.Ok(new { items, totalCount = items.Count });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi tải tổ chuyên môn");
            }
        });

        // POST /api/tochuyenmon: Thêm mới tổ chuyên môn (chỉ Admin)
        app.MapPost("/api/tochuyenmon", (HttpContext ctx, ToChuyenMonRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string maTo = (req.MaTo ?? string.Empty).Trim();
            string tenTo = (req.TenTo ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(maTo) || string.IsNullOrEmpty(tenTo))
            {
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ Mã tổ và Tên tổ chuyên môn!" });
            }
            if (maTo.Length > 10)
            {
                return Results.BadRequest(new { message = "Mã tổ tối đa 10 ký tự!" });
            }

            try
            {
                object? count = DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM ToChuyenMon WHERE MaTo = @MaTo",
                    DatabaseHelper.Param("@MaTo", maTo));
                if (count != null && Convert.ToInt32(count) > 0)
                {
                    return Results.Conflict(new { message = "Mã tổ này đã tồn tại!" });
                }

                int res = DatabaseHelper.ExecuteNonQuery(
                    "INSERT INTO ToChuyenMon (MaTo, TenTo, GhiChu) VALUES (@MaTo, @TenTo, @GhiChu)",
                    DatabaseHelper.Param("@MaTo", maTo),
                    DatabaseHelper.Param("@TenTo", tenTo),
                    DatabaseHelper.Param("@GhiChu", (req.GhiChu ?? string.Empty).Trim()));

                return res > 0
                    ? Results.Ok(new { message = "Thêm tổ chuyên môn thành công!" })
                    : Results.BadRequest(new { message = "Không thể thêm tổ chuyên môn." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi thêm tổ chuyên môn");
            }
        });

        // PUT /api/tochuyenmon/{maTo}: Sửa thông tin tổ chuyên môn (chỉ Admin)
        app.MapPut("/api/tochuyenmon/{maTo}", (HttpContext ctx, string maTo, ToChuyenMonRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string targetMaTo = Uri.UnescapeDataString(maTo).Trim();
            string tenTo = (req.TenTo ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(targetMaTo) || string.IsNullOrEmpty(tenTo))
            {
                return Results.BadRequest(new { message = "Mã tổ và Tên tổ chuyên môn không được để trống!" });
            }

            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    "UPDATE ToChuyenMon SET TenTo = @TenTo, GhiChu = @GhiChu WHERE MaTo = @MaTo",
                    DatabaseHelper.Param("@MaTo", targetMaTo),
                    DatabaseHelper.Param("@TenTo", tenTo),
                    DatabaseHelper.Param("@GhiChu", (req.GhiChu ?? string.Empty).Trim()));

                return res > 0
                    ? Results.Ok(new { message = "Cập nhật tổ chuyên môn thành công!" })
                    : Results.NotFound(new { message = $"Không tìm thấy tổ mã [{targetMaTo}]." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi cập nhật tổ chuyên môn");
            }
        });

        // DELETE /api/tochuyenmon/{maTo}: Xóa tổ chuyên môn theo MaTo (chỉ Admin)
        app.MapDelete("/api/tochuyenmon/{maTo}", (HttpContext ctx, string maTo) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string targetMaTo = Uri.UnescapeDataString(maTo).Trim();
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM ToChuyenMon WHERE MaTo = @MaTo",
                    DatabaseHelper.Param("@MaTo", targetMaTo));

                return res > 0
                    ? Results.Ok(new { message = "Xóa tổ chuyên môn thành công!" })
                    : Results.NotFound(new { message = $"Không tìm thấy tổ mã [{targetMaTo}]." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi xóa tổ chuyên môn");
            }
        });

        // ================== DANH HIỆU THI ĐUA ==================
        // GET /api/danhhieu: Lấy danh sách danh hiệu thi đua kèm số lượt đạt được
        app.MapGet("/api/danhhieu", (HttpContext ctx, string? keyword) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();

            try
            {
                string kw = (keyword ?? string.Empty).Trim();
                const string sql = """
                    SELECT dh.MaDanhHieu,
                           dh.TenDanhHieu,
                           dh.CapKhenThuong,
                           ISNULL(dh.TieuChuan, N'') AS TieuChuan,
                           COUNT(kt.MaKT) AS LuotKhenThuong
                    FROM DanhHieuThiDua dh
                    LEFT JOIN KhenThuong kt ON dh.MaDanhHieu = kt.MaDanhHieu
                        AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                    WHERE (@Keyword = '' OR dh.MaDanhHieu LIKE @Keyword OR dh.TenDanhHieu LIKE @Keyword OR dh.CapKhenThuong LIKE @Keyword)
                    GROUP BY dh.MaDanhHieu, dh.TenDanhHieu, dh.CapKhenThuong, dh.TieuChuan
                    ORDER BY dh.MaDanhHieu
                    """;

                DataTable dt = DatabaseHelper.ExecuteQuery(
                    sql,
                    DatabaseHelper.Param("@Keyword", string.IsNullOrEmpty(kw) ? "" : $"%{kw}%"));

                var items = new List<object>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    items.Add(new
                    {
                        maDanhHieu = r["MaDanhHieu"].ToString() ?? "",
                        tenDanhHieu = r["TenDanhHieu"].ToString() ?? "",
                        capKhenThuong = r["CapKhenThuong"].ToString() ?? "",
                        tieuChuan = r["TieuChuan"].ToString() ?? "",
                        luotKhenThuong = Convert.ToInt32(r["LuotKhenThuong"])
                    });
                }

                return Results.Ok(new { items, totalCount = items.Count });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi tải danh hiệu thi đua");
            }
        });

        // GET /api/danhhieu/{maDanhHieu}/giaovien: Lấy danh sách và thông tin giáo viên đạt danh hiệu thi đua này
        app.MapGet("/api/danhhieu/{maDanhHieu}/giaovien", (HttpContext ctx, string maDanhHieu, string? namHoc) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();

            string targetMa = Uri.UnescapeDataString(maDanhHieu).Trim();
            string nh = (namHoc ?? string.Empty).Trim();

            try
            {
                DataTable dtDh = DatabaseHelper.ExecuteQuery(
                    "SELECT MaDanhHieu, TenDanhHieu, CapKhenThuong, ISNULL(TieuChuan, N'') AS TieuChuan FROM DanhHieuThiDua WHERE MaDanhHieu = @Ma",
                    DatabaseHelper.Param("@Ma", targetMa));
                if (dtDh.Rows.Count == 0)
                {
                    return Results.NotFound(new { message = $"Không tìm thấy danh hiệu [{targetMa}]." });
                }

                DataRow dhRow = dtDh.Rows[0];
                const string sql = """
                    SELECT kt.MaKT,
                           gv.MaGV,
                           gv.HoTen,
                           gv.GioiTinh,
                           gv.NgaySinh,
                           ISNULL(gv.SoDienThoai, '') AS SoDienThoai,
                           ISNULL(gv.Email, '') AS Email,
                           ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo,
                           gv.ChucVu,
                           kt.NamHoc,
                           kt.HocKy,
                           kt.HinhThucKhen,
                           ISNULL(kt.SoQuyetDinh, N'') AS SoQuyetDinh,
                           kt.NgayQuyetDinh,
                           ISNULL(kt.TienThuong, 0) AS TienThuong,
                           ISNULL(kt.ThanhTich, N'') AS ThanhTich
                    FROM KhenThuong kt
                    JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE kt.MaDanhHieu = @Ma
                      AND (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                      AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                    ORDER BY kt.NamHoc DESC, ISNULL(kt.NgayQuyetDinh, '1900-01-01') DESC, gv.HoTen
                    """;

                DataTable dt = DatabaseHelper.ExecuteQuery(
                    sql,
                    DatabaseHelper.Param("@Ma", targetMa),
                    DatabaseHelper.Param("@NamHoc", nh));

                // Tải thêm minh chứng scan + tiêu chí & thang điểm của các giáo viên đạt danh hiệu này
                DataTable dtMc = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT mc.MaMC, mc.MaGV, mc.NamHoc, mc.TenMinhChung,
                           ISNULL(tc.MaTieuChi, '') AS MaTieuChi,
                           ISNULL(tc.TenTieuChi, N'Khác') AS TenTieuChi,
                           ISNULL(tc.DiemChuan, 0) AS DiemChuan,
                           ISNULL(tc.DiemToiDa, 0) AS DiemToiDa,
                           ISNULL(tc.MoTaThangDiem, N'') AS MoTaThangDiem,
                           mc.DiemQuyDoi, mc.TrangThaiDuyet,
                           ISNULL(mc.TenFile, '') AS TenFile,
                           ISNULL(mc.DuongDanFile, '') AS DuongDanFile
                    FROM MinhChung mc
                    LEFT JOIN TieuChiMinhChung tc ON mc.MaTieuChi = tc.MaTieuChi
                    WHERE (@NamHoc = '' OR mc.NamHoc = @NamHoc)
                      AND mc.MaGV IN (
                          SELECT DISTINCT kt.MaGV FROM KhenThuong kt
                          WHERE kt.MaDanhHieu = @Ma
                            AND (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                      )
                    ORDER BY mc.NgayCap DESC, mc.MaMC DESC
                    """,
                    DatabaseHelper.Param("@Ma", targetMa),
                    DatabaseHelper.Param("@NamHoc", nh));

                // Tải tổng hợp điểm KT + điểm HD HS theo (MaGV, NamHoc)
                DataTable dtKtCount = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT kt.MaGV, kt.NamHoc, COUNT(*) AS SoKT
                    FROM KhenThuong kt
                    WHERE (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                      AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                    GROUP BY kt.MaGV, kt.NamHoc
                    """,
                    DatabaseHelper.Param("@NamHoc", nh));
                var ktCountByKey = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow kr in dtKtCount.Rows)
                {
                    ktCountByKey[$"{kr["MaGV"]}|{kr["NamHoc"]}"] = Convert.ToInt32(kr["SoKT"]);
                }

                DataTable dtHdScore = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT MaGV, NamHoc, ISNULL(SUM(DiemQuyDoi), 0) AS DiemHD
                    FROM HuongDanHocSinh
                    WHERE (@NamHoc = '' OR NamHoc = @NamHoc)
                    GROUP BY MaGV, NamHoc
                    """,
                    DatabaseHelper.Param("@NamHoc", nh));
                var hdScoreByKey = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow hr in dtHdScore.Rows)
                {
                    hdScoreByKey[$"{hr["MaGV"]}|{hr["NamHoc"]}"] = Convert.ToDecimal(hr["DiemHD"]);
                }

                var mcByKey = new Dictionary<string, List<object>>(StringComparer.OrdinalIgnoreCase);
                var mcApprovedSumByKey = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow mr in dtMc.Rows)
                {
                    string mGv = mr["MaGV"].ToString() ?? "";
                    string mNh = mr["NamHoc"].ToString() ?? "";
                    string key = $"{mGv}|{mNh}";
                    if (!mcByKey.TryGetValue(key, out var list))
                    {
                        list = [];
                        mcByKey[key] = list;
                    }
                    decimal diemQd = mr["DiemQuyDoi"] != DBNull.Value ? Convert.ToDecimal(mr["DiemQuyDoi"]) : 0m;
                    string trangThai = mr["TrangThaiDuyet"].ToString() ?? "";
                    if (trangThai == "Đã duyệt")
                    {
                        mcApprovedSumByKey[key] = mcApprovedSumByKey.GetValueOrDefault(key) + diemQd;
                    }
                    string stored = mr["DuongDanFile"].ToString() ?? "";
                    list.Add(new
                    {
                        maMC = Convert.ToInt32(mr["MaMC"]),
                        tenMinhChung = mr["TenMinhChung"].ToString() ?? "",
                        maTieuChi = mr["MaTieuChi"].ToString() ?? "",
                        tenTieuChi = mr["TenTieuChi"].ToString() ?? "",
                        diemChuan = mr["DiemChuan"] != DBNull.Value ? Convert.ToDecimal(mr["DiemChuan"]) : 0m,
                        diemToiDa = mr["DiemToiDa"] != DBNull.Value ? Convert.ToDecimal(mr["DiemToiDa"]) : 0m,
                        moTaThangDiem = mr["MoTaThangDiem"].ToString() ?? "",
                        diemQuyDoi = diemQd,
                        trangThaiDuyet = trangThai,
                        tenFile = mr["TenFile"].ToString() ?? "",
                        fileUrl = string.IsNullOrEmpty(stored) ? "" : $"/api/files/{Uri.EscapeDataString(stored)}"
                    });
                }

                decimal tongTien = 0;
                var uniqueTeachers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var items = new List<object>(dt.Rows.Count);

                foreach (DataRow r in dt.Rows)
                {
                    DateTime ns = r["NgaySinh"] is DateTime d ? d : DateTime.MinValue;
                    int tuoi = ns != DateTime.MinValue ? CalculateAge(ns, DateTime.Today) : 0;
                    decimal tien = r["TienThuong"] != DBNull.Value ? Convert.ToDecimal(r["TienThuong"]) : 0;
                    tongTien += tien;
                    string maGV = r["MaGV"].ToString() ?? "";
                    string rowNh = r["NamHoc"].ToString() ?? "";
                    string scoreKey = $"{maGV}|{rowNh}";
                    uniqueTeachers.Add(maGV);
                    mcByKey.TryGetValue(scoreKey, out var minhChungList);
                    decimal diemKt = ktCountByKey.GetValueOrDefault(scoreKey) * 10m;
                    decimal diemMc = mcApprovedSumByKey.GetValueOrDefault(scoreKey);
                    decimal diemHd = hdScoreByKey.GetValueOrDefault(scoreKey);
                    decimal tongDiem = diemKt + diemMc + diemHd;
                    string deXuat = tongDiem >= 40 ? "Hoàn thành xuất sắc nhiệm vụ"
                        : tongDiem >= 20 ? "Hoàn thành tốt nhiệm vụ"
                        : tongDiem >= 10 ? "Hoàn thành nhiệm vụ"
                        : "Chưa hoàn thành nhiệm vụ";

                    items.Add(new
                    {
                        maKT = Convert.ToInt32(r["MaKT"]),
                        maGV,
                        hoTen = r["HoTen"].ToString() ?? "",
                        gioiTinh = r["GioiTinh"].ToString() ?? "",
                        ngaySinh = ns != DateTime.MinValue ? ns.ToString("dd/MM/yyyy") : "",
                        tuoi,
                        soDienThoai = r["SoDienThoai"].ToString() ?? "",
                        email = r["Email"].ToString() ?? "",
                        tenTo = r["TenTo"].ToString() ?? "",
                        chucVu = r["ChucVu"].ToString() ?? "",
                        namHoc = rowNh,
                        hocKy = r["HocKy"].ToString() ?? "",
                        hinhThucKhen = r["HinhThucKhen"].ToString() ?? "",
                        soQuyetDinh = r["SoQuyetDinh"].ToString() ?? "",
                        ngayQuyetDinh = r["NgayQuyetDinh"] is DateTime nqd ? nqd.ToString("dd/MM/yyyy") : "",
                        tienThuong = tien,
                        thanhTich = r["ThanhTich"].ToString() ?? "",
                        diemKhenThuong = diemKt,
                        diemMinhChung = diemMc,
                        diemHuongDanHS = diemHd,
                        tongDiem,
                        deXuatXepLoai = deXuat,
                        minhChung = minhChungList ?? []
                    });
                }

                return Results.Ok(new
                {
                    danhHieu = new
                    {
                        maDanhHieu = dhRow["MaDanhHieu"].ToString() ?? "",
                        tenDanhHieu = dhRow["TenDanhHieu"].ToString() ?? "",
                        capKhenThuong = dhRow["CapKhenThuong"].ToString() ?? "",
                        tieuChuan = dhRow["TieuChuan"].ToString() ?? ""
                    },
                    items,
                    totalCount = items.Count,
                    uniqueTeachers = uniqueTeachers.Count,
                    totalTienThuong = tongTien
                });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi tải danh sách giáo viên đạt danh hiệu");
            }
        });

        // POST /api/danhhieu: Thêm danh hiệu thi đua mới (chỉ Admin)
        app.MapPost("/api/danhhieu", (HttpContext ctx, DanhHieuRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string ma = (req.MaDanhHieu ?? string.Empty).Trim();
            string ten = (req.TenDanhHieu ?? string.Empty).Trim();
            string cap = string.IsNullOrWhiteSpace(req.CapKhenThuong) ? "Cấp Trường" : req.CapKhenThuong.Trim();

            if (string.IsNullOrEmpty(ma) || string.IsNullOrEmpty(ten))
            {
                return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ Mã và Tên danh hiệu thi đua!" });
            }
            if (ma.Length > 10)
            {
                return Results.BadRequest(new { message = "Mã danh hiệu tối đa 10 ký tự!" });
            }

            try
            {
                object? count = DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM DanhHieuThiDua WHERE MaDanhHieu = @Ma",
                    DatabaseHelper.Param("@Ma", ma));
                if (count != null && Convert.ToInt32(count) > 0)
                {
                    return Results.Conflict(new { message = "Mã danh hiệu này đã tồn tại!" });
                }

                int res = DatabaseHelper.ExecuteNonQuery(
                    "INSERT INTO DanhHieuThiDua (MaDanhHieu, TenDanhHieu, CapKhenThuong, TieuChuan) VALUES (@Ma, @Ten, @Cap, @TieuChuan)",
                    DatabaseHelper.Param("@Ma", ma),
                    DatabaseHelper.Param("@Ten", ten),
                    DatabaseHelper.Param("@Cap", cap),
                    DatabaseHelper.Param("@TieuChuan", (req.TieuChuan ?? string.Empty).Trim()));

                return res > 0
                    ? Results.Ok(new { message = "Thêm danh hiệu thi đua thành công!" })
                    : Results.BadRequest(new { message = "Không thể thêm danh hiệu." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi thêm danh hiệu");
            }
        });

        // PUT /api/danhhieu/{maDanhHieu}: Cập nhật thông tin danh hiệu thi đua (chỉ Admin)
        app.MapPut("/api/danhhieu/{maDanhHieu}", (HttpContext ctx, string maDanhHieu, DanhHieuRequest req) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string targetMa = Uri.UnescapeDataString(maDanhHieu).Trim();
            string ten = (req.TenDanhHieu ?? string.Empty).Trim();
            string cap = string.IsNullOrWhiteSpace(req.CapKhenThuong) ? "Cấp Trường" : req.CapKhenThuong.Trim();

            if (string.IsNullOrEmpty(targetMa) || string.IsNullOrEmpty(ten))
            {
                return Results.BadRequest(new { message = "Mã và Tên danh hiệu không được để trống!" });
            }

            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    "UPDATE DanhHieuThiDua SET TenDanhHieu = @Ten, CapKhenThuong = @Cap, TieuChuan = @TieuChuan WHERE MaDanhHieu = @Ma",
                    DatabaseHelper.Param("@Ma", targetMa),
                    DatabaseHelper.Param("@Ten", ten),
                    DatabaseHelper.Param("@Cap", cap),
                    DatabaseHelper.Param("@TieuChuan", (req.TieuChuan ?? string.Empty).Trim()));

                return res > 0
                    ? Results.Ok(new { message = "Cập nhật danh hiệu thành công!" })
                    : Results.NotFound(new { message = $"Không tìm thấy danh hiệu mã [{targetMa}]." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi cập nhật danh hiệu");
            }
        });

        // DELETE /api/danhhieu/{maDanhHieu}: Xóa danh hiệu thi đua theo MaDanhHieu (chỉ Admin)
        app.MapDelete("/api/danhhieu/{maDanhHieu}", (HttpContext ctx, string maDanhHieu) =>
        {
            if (RequireAdmin(ctx, out _) is { } authErr) return authErr;

            string targetMa = Uri.UnescapeDataString(maDanhHieu).Trim();
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM DanhHieuThiDua WHERE MaDanhHieu = @Ma",
                    DatabaseHelper.Param("@Ma", targetMa));

                return res > 0
                    ? Results.Ok(new { message = "Xóa danh hiệu thành công!" })
                    : Results.NotFound(new { message = $"Không tìm thấy danh hiệu mã [{targetMa}]." });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi xóa danh hiệu");
            }
        });

        // ================== THỐNG KÊ & XUẤT BÁO CÁO CSV / EXCEL ==================
        // GET /api/thongke: Trả về số liệu 4 thẻ KPI và các bảng thống kê (chi tiết, theo danh hiệu, theo tổ, top GV, theo tháng)
        app.MapGet("/api/thongke", (HttpContext ctx, string? namHoc, string? maTo, int? thang) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();

            try
            {
                string nh = (namHoc ?? string.Empty).Trim();
                string mt = (maTo ?? string.Empty).Trim();
                int th = thang is >= 1 and <= 12 ? thang.Value : 0;

                int tongGV = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM GiaoVien WHERE (@MaTo = '' OR MaTo = @MaTo)",
                    DatabaseHelper.Param("@MaTo", mt)) ?? 0);
                int tongTo = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM ToChuyenMon WHERE (@MaTo = '' OR MaTo = @MaTo)",
                    DatabaseHelper.Param("@MaTo", mt)) ?? 0);
                int tongKhenThuong = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                    """
                    SELECT COUNT(*) FROM KhenThuong kt
                    JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                    WHERE (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                      AND (@MaTo = '' OR gv.MaTo = @MaTo)
                      AND (@Thang = 0 OR MONTH(kt.NgayQuyetDinh) = @Thang)
                      AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                    """,
                    DatabaseHelper.Param("@NamHoc", nh),
                    DatabaseHelper.Param("@MaTo", mt),
                    DatabaseHelper.Param("@Thang", th)) ?? 0);
                object? ttObj = DatabaseHelper.ExecuteScalar(
                    """
                    SELECT ISNULL(SUM(kt.TienThuong), 0) FROM KhenThuong kt
                    JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                    WHERE (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                      AND (@MaTo = '' OR gv.MaTo = @MaTo)
                      AND (@Thang = 0 OR MONTH(kt.NgayQuyetDinh) = @Thang)
                      AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                    """,
                    DatabaseHelper.Param("@NamHoc", nh),
                    DatabaseHelper.Param("@MaTo", mt),
                    DatabaseHelper.Param("@Thang", th));
                decimal tongTienThuong = ttObj != null && ttObj != DBNull.Value ? Convert.ToDecimal(ttObj) : 0;

                DataTable dtDH = QueryThongKeDanhHieu(nh, mt, th);
                var theoDanhHieu = new List<object>(dtDH.Rows.Count);
                foreach (DataRow r in dtDH.Rows)
                {
                    theoDanhHieu.Add(new
                    {
                        maDanhHieu = r["Mã Danh Hiệu"].ToString() ?? "",
                        tenDanhHieu = r["Tên Danh Hiệu Thi Đua"].ToString() ?? "",
                        capKhenThuong = r["Cấp Khen Thưởng"].ToString() ?? "",
                        soLuong = Convert.ToInt32(r["Số Lượng Đạt Được"]),
                        tongTien = Convert.ToDecimal(r["Tổng Tiền Thưởng (VNĐ)"])
                    });
                }

                DataTable dtTo = QueryThongKeTo(nh, mt, th);
                var theoToChuyenMon = new List<object>(dtTo.Rows.Count);
                foreach (DataRow r in dtTo.Rows)
                {
                    theoToChuyenMon.Add(new
                    {
                        maTo = r["Mã Tổ"].ToString() ?? "",
                        tenTo = r["Tổ Chuyên Môn"].ToString() ?? "",
                        tongGV = Convert.ToInt32(r["Tổng Số GV"]),
                        soLuotKhenThuong = Convert.ToInt32(r["Số Lượt Khen Thưởng"]),
                        tongTien = Convert.ToDecimal(r["Tổng Tiền Thưởng (VNĐ)"]),
                        diemKhenThuong = Convert.ToDecimal(r["Điểm Khen Thưởng"]),
                        diemMinhChung = Convert.ToDecimal(r["Điểm Minh Chứng"]),
                        diemHuongDanHS = Convert.ToDecimal(r["Điểm Hướng Dẫn HS"]),
                        tongDiemTo = Convert.ToDecimal(r["Tổng Điểm Tổ"])
                    });
                }

                DataTable dtTop = QueryTopGiaoVien(nh, mt, th);
                var topGiaoVien = new List<object>(dtTop.Rows.Count);
                foreach (DataRow r in dtTop.Rows)
                {
                    topGiaoVien.Add(new
                    {
                        maGV = r["Mã GV"].ToString() ?? "",
                        hoTen = r["Họ và Tên"].ToString() ?? "",
                        tenTo = r["Tổ Chuyên Môn"].ToString() ?? "",
                        chucVu = r["Chức Vụ"].ToString() ?? "",
                        soDanhHieu = Convert.ToInt32(r["Số Danh Hiệu Đạt Được"]),
                        tongTien = Convert.ToDecimal(r["Tổng Tiền Nhận Được (VNĐ)"])
                    });
                }

                DataTable dtChiTiet = QueryChiTietKhenThuongGV(nh, mt, th);
                var chiTietKhenThuong = new List<object>(dtChiTiet.Rows.Count);
                foreach (DataRow r in dtChiTiet.Rows)
                {
                    chiTietKhenThuong.Add(new
                    {
                        stt = Convert.ToInt32(r["STT"]),
                        maKT = Convert.ToInt32(r["Mã KT"]),
                        maGV = r["Mã GV"].ToString() ?? "",
                        hoTen = r["Họ và Tên Giáo Viên"].ToString() ?? "",
                        gioiTinh = r["Giới Tính"].ToString() ?? "",
                        ngaySinh = r["Ngày Sinh"] is DateTime ns ? ns.ToString("dd/MM/yyyy") : "",
                        tuoi = Convert.ToInt32(r["Tuổi"]),
                        soDienThoai = r["Số Điện Thoại"].ToString() ?? "",
                        email = r["Email"].ToString() ?? "",
                        tenTo = r["Tổ Chuyên Môn"].ToString() ?? "",
                        chucVu = r["Chức Vụ"].ToString() ?? "",
                        tenDanhHieu = r["Danh Hiệu Thi Đua"].ToString() ?? "",
                        capKhenThuong = r["Cấp Khen Thưởng"].ToString() ?? "",
                        namHoc = r["Năm Học"].ToString() ?? "",
                        hocKy = r["Kỳ Xét"].ToString() ?? "",
                        hinhThucKhen = r["Hình Thức Khen"].ToString() ?? "",
                        soQuyetDinh = r["Số Quyết Định"].ToString() ?? "",
                        ngayQuyetDinh = r["Ngày Quyết Định"] is DateTime nqd ? nqd.ToString("dd/MM/yyyy") : "",
                        tienThuong = Convert.ToDecimal(r["Tiền Thưởng (VNĐ)"]),
                        thanhTich = r["Thành Tích / Ghi Chú"].ToString() ?? ""
                    });
                }

                DataTable dtThang = QueryThongKeThang(nh, mt, th);
                var theoThang = new List<object>(dtThang.Rows.Count);
                foreach (DataRow r in dtThang.Rows)
                {
                    theoThang.Add(new
                    {
                        thang = Convert.ToInt32(r["Tháng"]),
                        tenThang = r["Kỳ Tháng"].ToString() ?? "",
                        soLuotKhenThuong = Convert.ToInt32(r["Số Lượt Khen Thưởng"]),
                        tongTienThuong = Convert.ToDecimal(r["Tổng Tiền Thưởng (VNĐ)"]),
                        soMinhChung = Convert.ToInt32(r["Số Minh Chứng"]),
                        diemMinhChung = Convert.ToDecimal(r["Điểm Minh Chứng"]),
                        soHuongDanHS = Convert.ToInt32(r["Số Lượt HD HS"]),
                        diemHuongDanHS = Convert.ToDecimal(r["Điểm HD HS"]),
                        tongDiemThang = Convert.ToDecimal(r["Tổng Điểm Tháng"])
                    });
                }

                return Results.Ok(new
                {
                    kpi = new
                    {
                        tongGV,
                        tongTo,
                        tongKhenThuong,
                        tongTienThuong
                    },
                    chiTietKhenThuong,
                    theoDanhHieu,
                    theoToChuyenMon,
                    topGiaoVien,
                    theoThang
                });
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi tải báo cáo thống kê");
            }
        });

        // GET /api/thongke/export: Xuất Excel (.xlsx) đầy đủ thông tin giáo viên được thống kê khen thưởng
        app.MapGet("/api/thongke/export", (HttpContext ctx, string? tab, string? namHoc, string? maTo, int? thang, string? format) =>
        {
            if (!TryGetUser(ctx, out _)) return Results.Unauthorized();

            try
            {
                string nh = (namHoc ?? string.Empty).Trim();
                string mt = (maTo ?? string.Empty).Trim();
                int th = thang is >= 1 and <= 12 ? thang.Value : 0;
                string selectedTab = (tab ?? "chitiet").Trim().ToLowerInvariant();
                string fmt = (format ?? "xlsx").Trim().ToLowerInvariant();

                if (fmt == "csv")
                {
                    DataTable dtCsv = selectedTab switch
                    {
                        "danhhieu" => QueryThongKeDanhHieu(nh, mt, th),
                        "to" => QueryThongKeTo(nh, mt, th),
                        "giaovien" => QueryTopGiaoVien(nh, mt, th),
                        "thang" => QueryThongKeThang(nh, mt, th),
                        _ => QueryChiTietKhenThuongGV(nh, mt, th)
                    };
                    var sb = new StringBuilder();
                    for (int i = 0; i < dtCsv.Columns.Count; i++)
                    {
                        sb.Append('"').Append(dtCsv.Columns[i].ColumnName.Replace("\"", "\"\"")).Append('"');
                        if (i < dtCsv.Columns.Count - 1) sb.Append(',');
                    }
                    sb.AppendLine();
                    foreach (DataRow row in dtCsv.Rows)
                    {
                        for (int i = 0; i < dtCsv.Columns.Count; i++)
                        {
                            string val = row[i] == DBNull.Value ? "" : row[i] is DateTime d ? d.ToString("dd/MM/yyyy") : row[i].ToString() ?? "";
                            sb.Append('"').Append(val.Replace("\"", "\"\"")).Append('"');
                            if (i < dtCsv.Columns.Count - 1) sb.Append(',');
                        }
                        sb.AppendLine();
                    }
                    byte[] csvBytes = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];
                    return Results.File(csvBytes, "text/csv; charset=utf-8", $"BaoCao_ThiDua_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
                }

                var parts = new List<string> { string.IsNullOrEmpty(nh) ? "TẤT CẢ NĂM HỌC" : $"NĂM HỌC {nh}" };
                if (!string.IsNullOrEmpty(mt)) parts.Add($"TỔ {mt}");
                if (th > 0) parts.Add($"THÁNG {th:00}");
                string titleSuffix = string.Join(" - ", parts);

                byte[] xlsxBytes = ExcelExporter.BuildWorkbook(
                    new ExcelSheetData("ChiTietGV_KhenThuong", $"DANH SÁCH CHI TIẾT GIÁO VIÊN ĐƯỢC KHEN THƯỞNG - {titleSuffix}", QueryChiTietKhenThuongGV(nh, mt, th)),
                    new ExcelSheetData("BaoCaoTheoThang", $"BÁO CÁO THI ĐUA THEO THÁNG - {titleSuffix}", QueryThongKeThang(nh, mt, th)),
                    new ExcelSheetData("ToChuyenMon", $"BẢNG TÍNH TỔNG HỢP THEO TỔ CHUYÊN MÔN - {titleSuffix}", QueryThongKeTo(nh, mt, th)),
                    new ExcelSheetData("VuonHoaDanhHieu", $"THỐNG KÊ THEO DANH HIỆU THI ĐUA - {titleSuffix}", QueryThongKeDanhHieu(nh, mt, th)),
                    new ExcelSheetData("BangVangGV", $"BẢNG VÀNG THÀNH TÍCH GIÁO VIÊN - {titleSuffix}", QueryTopGiaoVien(nh, mt, th))
                );

                string fileName = $"BaoCao_VuonThiDua_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                return Results.File(xlsxBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return SqlErrorResult(ex, "Lỗi xuất file báo cáo Excel");
            }
        });
    }

    private static DataTable QueryChiTietKhenThuongGV(string namHoc, string maTo = "", int thang = 0)
    {
        const string sql = """
            SELECT ROW_NUMBER() OVER (ORDER BY kt.NamHoc DESC, ISNULL(kt.NgayQuyetDinh, '1900-01-01') DESC, gv.HoTen) AS [STT],
                   kt.MaKT AS [Mã KT],
                   gv.MaGV AS [Mã GV],
                   gv.HoTen AS [Họ và Tên Giáo Viên],
                   gv.GioiTinh AS [Giới Tính],
                   gv.NgaySinh AS [Ngày Sinh],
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
                   kt.NgayQuyetDinh AS [Ngày Quyết Định],
                   ISNULL(kt.TienThuong, 0) AS [Tiền Thưởng (VNĐ)],
                   ISNULL(kt.ThanhTich, N'') AS [Thành Tích / Ghi Chú]
            FROM KhenThuong kt
            JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
            LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
            JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
            WHERE (@NamHoc = '' OR kt.NamHoc = @NamHoc)
              AND (@MaTo = '' OR gv.MaTo = @MaTo)
              AND (@Thang = 0 OR MONTH(kt.NgayQuyetDinh) = @Thang)
              AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
            ORDER BY kt.NamHoc DESC, ISNULL(kt.NgayQuyetDinh, '1900-01-01') DESC, gv.HoTen
            """;
        return DatabaseHelper.ExecuteQuery(sql,
            DatabaseHelper.Param("@NamHoc", namHoc),
            DatabaseHelper.Param("@MaTo", maTo),
            DatabaseHelper.Param("@Thang", thang));
    }

    /// <summary>
    /// Truy vấn bảng thống kê số lượng và tổng tiền thưởng theo từng Danh hiệu thi đua.
    /// </summary>
    private static DataTable QueryThongKeDanhHieu(string namHoc, string maTo = "", int thang = 0)
    {
        const string sql = """
            SELECT dh.MaDanhHieu AS [Mã Danh Hiệu],
                   dh.TenDanhHieu AS [Tên Danh Hiệu Thi Đua],
                   dh.CapKhenThuong AS [Cấp Khen Thưởng],
                   COUNT(kt.MaKT) AS [Số Lượng Đạt Được],
                   ISNULL(SUM(kt.TienThuong), 0) AS [Tổng Tiền Thưởng (VNĐ)]
            FROM DanhHieuThiDua dh
            LEFT JOIN (
                SELECT kt1.MaKT, kt1.MaDanhHieu, kt1.TienThuong
                FROM KhenThuong kt1
                JOIN GiaoVien gv1 ON kt1.MaGV = gv1.MaGV
                WHERE (@NamHoc = '' OR kt1.NamHoc = @NamHoc)
                  AND (@MaTo = '' OR gv1.MaTo = @MaTo)
                  AND (@Thang = 0 OR MONTH(kt1.NgayQuyetDinh) = @Thang)
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt1.MaGV AND dk.NamHoc = kt1.NamHoc AND dk.HocKy = kt1.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt1.MaDanhHieu))
            ) kt ON dh.MaDanhHieu = kt.MaDanhHieu
            GROUP BY dh.MaDanhHieu, dh.TenDanhHieu, dh.CapKhenThuong
            ORDER BY [Số Lượng Đạt Được] DESC
            """;
        return DatabaseHelper.ExecuteQuery(sql,
            DatabaseHelper.Param("@NamHoc", namHoc),
            DatabaseHelper.Param("@MaTo", maTo),
            DatabaseHelper.Param("@Thang", thang));
    }

    /// <summary>
    /// Truy vấn bảng tính tổng hợp theo Tổ chuyên môn (GV, lượt KT, tiền thưởng, điểm KT + MC + HD HS).
    /// </summary>
    private static DataTable QueryThongKeTo(string namHoc, string maTo = "", int thang = 0)
    {
        const string sql = """
            SELECT tcm.MaTo AS [Mã Tổ],
                   tcm.TenTo AS [Tổ Chuyên Môn],
                   (SELECT COUNT(*) FROM GiaoVien g WHERE g.MaTo = tcm.MaTo) AS [Tổng Số GV],
                   ISNULL(ktAgg.SoLuotKT, 0) AS [Số Lượt Khen Thưởng],
                   ISNULL(ktAgg.TongTien, 0) AS [Tổng Tiền Thưởng (VNĐ)],
                   ISNULL(ktAgg.SoLuotKT, 0) * 10.0 AS [Điểm Khen Thưởng],
                   ISNULL(mcAgg.DiemMC, 0) AS [Điểm Minh Chứng],
                   ISNULL(hdAgg.DiemHD, 0) AS [Điểm Hướng Dẫn HS],
                   ISNULL(ktAgg.SoLuotKT, 0) * 10.0 + ISNULL(mcAgg.DiemMC, 0) + ISNULL(hdAgg.DiemHD, 0) AS [Tổng Điểm Tổ]
            FROM ToChuyenMon tcm
            LEFT JOIN (
                SELECT gv.MaTo, COUNT(kt.MaKT) AS SoLuotKT, ISNULL(SUM(kt.TienThuong), 0) AS TongTien
                FROM KhenThuong kt
                JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                WHERE (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                  AND (@Thang = 0 OR MONTH(kt.NgayQuyetDinh) = @Thang)
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                GROUP BY gv.MaTo
            ) ktAgg ON tcm.MaTo = ktAgg.MaTo
            LEFT JOIN (
                SELECT gv.MaTo, ISNULL(SUM(mc.DiemQuyDoi), 0) AS DiemMC
                FROM MinhChung mc
                JOIN GiaoVien gv ON mc.MaGV = gv.MaGV
                WHERE mc.TrangThaiDuyet = N'Đã duyệt'
                  AND (@NamHoc = '' OR mc.NamHoc = @NamHoc)
                  AND (@Thang = 0 OR MONTH(mc.NgayCap) = @Thang)
                GROUP BY gv.MaTo
            ) mcAgg ON tcm.MaTo = mcAgg.MaTo
            LEFT JOIN (
                SELECT gv.MaTo, ISNULL(SUM(hd.DiemQuyDoi), 0) AS DiemHD
                FROM HuongDanHocSinh hd
                JOIN GiaoVien gv ON hd.MaGV = gv.MaGV
                WHERE (@NamHoc = '' OR hd.NamHoc = @NamHoc)
                  AND (@Thang = 0 OR (hd.NgayDatGiai IS NOT NULL AND MONTH(hd.NgayDatGiai) = @Thang))
                GROUP BY gv.MaTo
            ) hdAgg ON tcm.MaTo = hdAgg.MaTo
            WHERE (@MaTo = '' OR tcm.MaTo = @MaTo)
            ORDER BY [Tổng Điểm Tổ] DESC, [Số Lượt Khen Thưởng] DESC
            """;
        return DatabaseHelper.ExecuteQuery(sql,
            DatabaseHelper.Param("@NamHoc", namHoc),
            DatabaseHelper.Param("@MaTo", maTo),
            DatabaseHelper.Param("@Thang", thang));
    }

    /// <summary>
    /// Truy vấn báo cáo tổng hợp thi đua theo từng tháng (1 - 12).
    /// </summary>
    private static DataTable QueryThongKeThang(string namHoc, string maTo = "", int thang = 0)
    {
        const string sql = """
            WITH Months AS (
                SELECT 1 AS Thang UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4
                UNION ALL SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7 UNION ALL SELECT 8
                UNION ALL SELECT 9 UNION ALL SELECT 10 UNION ALL SELECT 11 UNION ALL SELECT 12
            )
            SELECT m.Thang AS [Tháng],
                   N'Tháng ' + RIGHT('0' + CAST(m.Thang AS NVARCHAR(2)), 2) AS [Kỳ Tháng],
                   ISNULL(ktAgg.SoLuotKT, 0) AS [Số Lượt Khen Thưởng],
                   ISNULL(ktAgg.TongTien, 0) AS [Tổng Tiền Thưởng (VNĐ)],
                   ISNULL(mcAgg.SoMC, 0) AS [Số Minh Chứng],
                   ISNULL(mcAgg.DiemMC, 0) AS [Điểm Minh Chứng],
                   ISNULL(hdAgg.SoHD, 0) AS [Số Lượt HD HS],
                   ISNULL(hdAgg.DiemHD, 0) AS [Điểm HD HS],
                   ISNULL(ktAgg.SoLuotKT, 0) * 10.0 + ISNULL(mcAgg.DiemMC, 0) + ISNULL(hdAgg.DiemHD, 0) AS [Tổng Điểm Tháng]
            FROM Months m
            LEFT JOIN (
                SELECT MONTH(kt.NgayQuyetDinh) AS Thang, COUNT(*) AS SoLuotKT, ISNULL(SUM(kt.TienThuong), 0) AS TongTien
                FROM KhenThuong kt
                JOIN GiaoVien gv ON kt.MaGV = gv.MaGV
                WHERE kt.NgayQuyetDinh IS NOT NULL
                  AND (@NamHoc = '' OR kt.NamHoc = @NamHoc)
                  AND (@MaTo = '' OR gv.MaTo = @MaTo)
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                GROUP BY MONTH(kt.NgayQuyetDinh)
            ) ktAgg ON m.Thang = ktAgg.Thang
            LEFT JOIN (
                SELECT MONTH(mc.NgayCap) AS Thang, COUNT(*) AS SoMC, ISNULL(SUM(CASE WHEN mc.TrangThaiDuyet = N'Đã duyệt' THEN mc.DiemQuyDoi ELSE 0 END), 0) AS DiemMC
                FROM MinhChung mc
                JOIN GiaoVien gv ON mc.MaGV = gv.MaGV
                WHERE mc.NgayCap IS NOT NULL
                  AND (@NamHoc = '' OR mc.NamHoc = @NamHoc)
                  AND (@MaTo = '' OR gv.MaTo = @MaTo)
                GROUP BY MONTH(mc.NgayCap)
            ) mcAgg ON m.Thang = mcAgg.Thang
            LEFT JOIN (
                SELECT MONTH(hd.NgayDatGiai) AS Thang, COUNT(*) AS SoHD, ISNULL(SUM(hd.DiemQuyDoi), 0) AS DiemHD
                FROM HuongDanHocSinh hd
                JOIN GiaoVien gv ON hd.MaGV = gv.MaGV
                WHERE hd.NgayDatGiai IS NOT NULL
                  AND (@NamHoc = '' OR hd.NamHoc = @NamHoc)
                  AND (@MaTo = '' OR gv.MaTo = @MaTo)
                GROUP BY MONTH(hd.NgayDatGiai)
            ) hdAgg ON m.Thang = hdAgg.Thang
            WHERE (@Thang = 0 OR m.Thang = @Thang)
            ORDER BY m.Thang
            """;
        return DatabaseHelper.ExecuteQuery(sql,
            DatabaseHelper.Param("@NamHoc", namHoc),
            DatabaseHelper.Param("@MaTo", maTo),
            DatabaseHelper.Param("@Thang", thang));
    }

    /// <summary>
    /// Truy vấn bảng xếp hạng các giáo viên có thành tích và tổng tiền thưởng cao nhất.
    /// </summary>
    private static DataTable QueryTopGiaoVien(string namHoc, string maTo = "", int thang = 0)
    {
        const string sql = """
            SELECT gv.MaGV AS [Mã GV],
                   gv.HoTen AS [Họ và Tên],
                   ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS [Tổ Chuyên Môn],
                   gv.ChucVu AS [Chức Vụ],
                   COUNT(kt.MaKT) AS [Số Danh Hiệu Đạt Được],
                   ISNULL(SUM(kt.TienThuong), 0) AS [Tổng Tiền Nhận Được (VNĐ)]
            FROM GiaoVien gv
            LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
            JOIN KhenThuong kt ON gv.MaGV = kt.MaGV
            WHERE (@NamHoc = '' OR kt.NamHoc = @NamHoc)
              AND (@MaTo = '' OR gv.MaTo = @MaTo)
              AND (@Thang = 0 OR MONTH(kt.NgayQuyetDinh) = @Thang)
              AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
            GROUP BY gv.MaGV, gv.HoTen, tcm.TenTo, gv.ChucVu
            ORDER BY [Số Danh Hiệu Đạt Được] DESC, [Tổng Tiền Nhận Được (VNĐ)] DESC
            """;
        return DatabaseHelper.ExecuteQuery(sql,
            DatabaseHelper.Param("@NamHoc", namHoc),
            DatabaseHelper.Param("@MaTo", maTo),
            DatabaseHelper.Param("@Thang", thang));
    }

    /// <summary>
    /// Đọc thông tin người dùng hiện tại từ HttpContext.Session; trả về false nếu chưa đăng nhập.
    /// </summary>
    internal static bool TryGetUser(HttpContext ctx, out UserSessionDto? user)
    {
        string? tk = ctx.Session.GetString("TaiKhoan");
        if (string.IsNullOrEmpty(tk))
        {
            user = null;
            return false;
        }
        user = new UserSessionDto(
            tk,
            ctx.Session.GetString("HoTen") ?? "",
            ctx.Session.GetString("Quyen") ?? "");
        return true;
    }

    internal static IResult? RequireAdmin(HttpContext ctx, out UserSessionDto? user)
    {
        if (!TryGetUser(ctx, out user) || user == null)
        {
            return Results.Unauthorized();
        }
        if (!string.Equals(user.Quyen.Trim(), "Admin", StringComparison.OrdinalIgnoreCase))
        {
            return Results.Json(
                new { message = "Tài khoản Giáo viên chỉ có quyền xem dữ liệu, không được phép thêm/sửa/xóa!" },
                statusCode: StatusCodes.Status403Forbidden);
        }
        return null;
    }

    internal static int CalculateAge(DateTime birthDate, DateTime today)
    {
        int age = today.Year - birthDate.Year;
        if (birthDate.Date > today.AddYears(-age)) age--;
        return age;
    }

    internal static string? ValidateNamCongTac(int? namCongTac, DateTime ngaySinh)
    {
        if (!namCongTac.HasValue) return null;
        int y = namCongTac.Value;
        int curYear = DateTime.Today.Year;
        if (y < 1950 || y > curYear)
        {
            return $"Năm bắt đầu công tác ({y}) không hợp lệ! Vui lòng nhập từ 1950 đến {curYear}.";
        }
        int minStartYear = ngaySinh.Year + 22;
        if (y < minStartYear)
        {
            return $"Năm bắt đầu công tác ({y}) không hợp lệ với năm sinh ({ngaySinh.Year})! Giáo viên phải đủ 22 tuổi (từ năm {minStartYear} trở đi).";
        }
        return null;
    }

    internal static (int DeletedCoSo, int DeletedTinh) CleanupDependentAwards(string maGV)
    {
        // 1. Gỡ các bằng Cấp Cơ sở nếu trong CÙNG năm học không còn bằng Cấp Trường hợp lệ nào
        int deletedCoSo = DatabaseHelper.ExecuteNonQuery(
            """
            DELETE kt FROM KhenThuong kt
            JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
            WHERE kt.MaGV = @MaGV
              AND dh.CapKhenThuong LIKE N'%Cơ sở%'
              AND NOT EXISTS (
                  SELECT 1 FROM KhenThuong k2
                  JOIN DanhHieuThiDua d2 ON k2.MaDanhHieu = d2.MaDanhHieu
                  WHERE k2.MaGV = kt.MaGV
                    AND k2.NamHoc = kt.NamHoc
                    AND d2.CapKhenThuong LIKE N'%Trường%'
                    AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = k2.MaGV AND dk.NamHoc = k2.NamHoc AND dk.HocKy = k2.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = k2.MaDanhHieu))
              )
            """,
            DatabaseHelper.Param("@MaGV", maGV));

        // 2. Gỡ các bằng Cấp Tỉnh nếu không còn đủ chuỗi 3 năm liên tiếp (GVDG_TR + LD/LDT + CSTDCB)
        int deletedTinh = 0;
        DataTable dtTinh = DatabaseHelper.ExecuteQuery(
            """
            SELECT kt.MaKT, kt.NamHoc
            FROM KhenThuong kt
            JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
            WHERE kt.MaGV = @MaGV
              AND (UPPER(LTRIM(RTRIM(kt.MaDanhHieu))) = 'BK_TINH' OR dh.CapKhenThuong LIKE N'%Tỉnh%')
            """,
            DatabaseHelper.Param("@MaGV", maGV));
        if (dtTinh.Rows.Count > 0)
        {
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
                if (!TryParseSchoolYearStart(r["NamHoc"].ToString(), out int sy)) continue;
                string code = r["MaDH"].ToString() ?? "";
                string ten = r["TenDanhHieu"].ToString() ?? "";
                if (code == "GVDG_TR" || ten.Contains("dạy giỏi cấp trường", StringComparison.OrdinalIgnoreCase)) gvdgYears.Add(sy);
                if (code is "LDT" or "LD" || ten.Contains("Lao động tiên tiến", StringComparison.OrdinalIgnoreCase)) ldtYears.Add(sy);
                if (code == "CSTDCB" || ten.Contains("Chiến sĩ thi đua cơ sở", StringComparison.OrdinalIgnoreCase)) cstdYears.Add(sy);
            }
            var allThreeYears = new HashSet<int>(gvdgYears);
            allThreeYears.IntersectWith(ldtYears);
            allThreeYears.IntersectWith(cstdYears);

            foreach (DataRow tr in dtTinh.Rows)
            {
                int tinhMaKT = Convert.ToInt32(tr["MaKT"]);
                string tinhNh = tr["NamHoc"].ToString() ?? "";
                bool ok = TryParseSchoolYearStart(tinhNh, out int ty)
                    && Math.Max(CountConsecutiveEndingAt(allThreeYears, ty), CountConsecutiveEndingAt(allThreeYears, ty - 1)) >= 3;
                if (!ok)
                {
                    deletedTinh += DatabaseHelper.ExecuteNonQuery(
                        "DELETE FROM KhenThuong WHERE MaKT = @MaKT",
                        DatabaseHelper.Param("@MaKT", tinhMaKT));
                }
            }
        }

        return (deletedCoSo, deletedTinh);
    }

    internal static (int Years, int Months) CalculateAgeYearsMonths(DateTime birthDate, DateTime today)
    {
        int totalMonths = (today.Year - birthDate.Year) * 12 + (today.Month - birthDate.Month);
        if (today.Day < birthDate.Day) totalMonths--;
        if (totalMonths < 0) return (0, 0);
        return (totalMonths / 12, totalMonths % 12);
    }

    internal static bool IsRetirementAgeReached(DateTime birthDate, string gioiTinh, DateTime today)
    {
        bool isMale = string.Equals(gioiTinh.Trim(), "Nam", StringComparison.OrdinalIgnoreCase);
        DateTime retirementThreshold = isMale
            ? today.AddYears(-60).AddMonths(-6)
            : today.AddYears(-57);
        return birthDate.Date <= retirementThreshold.Date;
    }

    internal static string? ValidateTeacherAge(DateTime ngaySinh, string gioiTinh, string actionVerb)
    {
        DateTime today = DateTime.Today;
        int tuoi = CalculateAge(ngaySinh, today);
        if (tuoi < 22)
        {
            return $"Không thể {actionVerb}: Giáo viên phải đủ 22 tuổi trở lên (ngày sinh {ngaySinh:dd/MM/yyyy} hiện mới {tuoi} tuổi)!";
        }

        if (IsRetirementAgeReached(ngaySinh, gioiTinh, today))
        {
            bool isMale = string.Equals(gioiTinh.Trim(), "Nam", StringComparison.OrdinalIgnoreCase);
            var (y, m) = CalculateAgeYearsMonths(ngaySinh, today);
            string limitText = isMale ? "60 tuổi 6 tháng" : "57 tuổi";
            string genderText = isMale ? "nam" : "nữ";
            return $"Không thể {actionVerb}: Giáo viên {genderText} đã đến/vượt tuổi nghỉ hưu ({limitText}; ngày sinh {ngaySinh:dd/MM/yyyy} hiện {y} tuổi {m} tháng)!";
        }

        return null;
    }

    internal static bool TryParseSchoolYearStart(string? namHoc, out int startYear)
    {
        startYear = 0;
        if (string.IsNullOrWhiteSpace(namHoc)) return false;
        string[] parts = namHoc.Trim().Split('-', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2
            && int.TryParse(parts[0].Trim(), out startYear)
            && int.TryParse(parts[1].Trim(), out int endYear)
            && endYear == startYear + 1;
    }

    internal static string? ValidateDateInSchoolYear(string namHoc, DateTime date, string fieldLabel)
    {
        if (!TryParseSchoolYearStart(namHoc, out int startYear))
        {
            return $"Năm học [{namHoc}] không đúng định dạng YYYY-ZZZZ (VD: 2023-2024)!";
        }
        DateTime minDate = new(startYear, 8, 1);
        DateTime maxDate = new(startYear + 1, 7, 31);
        if (date.Date < minDate || date.Date > maxDate)
        {
            return $"{fieldLabel} ({date:dd/MM/yyyy}) không khớp với năm học {namHoc}! Vui lòng chọn ngày trong khoảng {minDate:dd/MM/yyyy} đến {maxDate:dd/MM/yyyy}.";
        }
        return null;
    }

    private static int CountConsecutiveEndingAt(HashSet<int> years, int endYear)
    {
        int streak = 0;
        int cur = endYear;
        while (years.Contains(cur))
        {
            streak++;
            cur--;
        }
        return streak;
    }

    /// <summary>
    /// Kiểm tra điều kiện xét bậc danh hiệu từ thấp lên cao:
    /// Bậc 1: LDT / GVDG_TR (Cấp Trường)
    /// Bậc 2: CSTDCB (bắt buộc đã đạt LDT trong năm học) / Cấp Xã-Phường / Sở GD&ĐT (đã đạt ít nhất 1 danh hiệu Cấp Trường)
    /// Bậc 3: BK_TINH / Cấp Tỉnh (bắt buộc đạt đồng thời LDT và CSTDCB từ 3 năm học liên tiếp trở lên)
    /// Bậc 4: Cấp Bộ GD&ĐT (bắt buộc đã đạt Bằng khen tỉnh / Cấp Tỉnh trước đó)
    /// </summary>
    internal static (bool Eligible, string TierLabel, string Message) ValidateAwardProgression(
        string maGV, string maDanhHieu, string namHoc, string hocKy, int? excludeMaKT)
    {
        string maUpper = maDanhHieu.Trim().ToUpperInvariant();

        DataTable dtDh = DatabaseHelper.ExecuteQuery(
            "SELECT TenDanhHieu, CapKhenThuong FROM DanhHieuThiDua WHERE MaDanhHieu = @Ma",
            DatabaseHelper.Param("@Ma", maDanhHieu));
        if (dtDh.Rows.Count == 0)
        {
            return (false, "", $"Danh hiệu [{maDanhHieu}] không tồn tại trong hệ thống!");
        }

        string tenDH = dtDh.Rows[0]["TenDanhHieu"].ToString() ?? maDanhHieu;
        string cap = dtDh.Rows[0]["CapKhenThuong"].ToString() ?? "";

        // 0. Phải đăng ký thi đua đúng năm học + đúng học kỳ + đúng danh hiệu mới được thêm khen thưởng
        DataTable dtReg = DatabaseHelper.ExecuteQuery(
            "SELECT HocKy, ISNULL(MaDanhHieu, '') AS MaDanhHieu FROM DangKyThiDua WHERE MaGV = @MaGV AND NamHoc = @NamHoc",
            DatabaseHelper.Param("@MaGV", maGV),
            DatabaseHelper.Param("@NamHoc", namHoc));
        if (dtReg.Rows.Count == 0)
        {
            return (false, "Chưa đăng ký thi đua",
                $"Giáo viên [{maGV}] chưa đăng ký thi đua trong năm học {namHoc}. Vui lòng vào mục [Đăng Ký Thi Đua] để đăng ký trước khi thêm khen thưởng!");
        }
        bool hasMatchingTermAndTitle = dtReg.Rows.Cast<DataRow>().Any(r =>
        {
            string regHk = r["HocKy"].ToString()?.Trim() ?? "";
            string regDh = r["MaDanhHieu"].ToString()?.Trim() ?? "";
            bool termMatch = string.Equals(regHk, hocKy.Trim(), StringComparison.OrdinalIgnoreCase);
            bool titleMatch = string.IsNullOrEmpty(regDh) || string.Equals(regDh, maDanhHieu.Trim(), StringComparison.OrdinalIgnoreCase);
            return termMatch && titleMatch;
        });
        if (!hasMatchingTermAndTitle)
        {
            var otherTerms = dtReg.Rows.Cast<DataRow>()
                .Where(r => string.IsNullOrWhiteSpace(r["MaDanhHieu"].ToString()) || string.Equals(r["MaDanhHieu"].ToString()?.Trim(), maDanhHieu.Trim(), StringComparison.OrdinalIgnoreCase))
                .Select(r => r["HocKy"].ToString()?.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct()
                .ToList();
            if (otherTerms.Count > 0)
            {
                return (false, "Lệch kỳ xét",
                    $"Giáo viên [{maGV}] đăng ký danh hiệu [{tenDH}] ở kỳ [{string.Join(", ", otherTerms)}] (năm học {namHoc}), không khớp với kỳ xét [{hocKy}]! Vui lòng chọn đúng kỳ xét đã đăng ký.");
            }
            return (false, "Chưa đúng danh hiệu đăng ký",
                $"Giáo viên [{maGV}] chưa đăng ký danh hiệu [{tenDH}] cho [{hocKy}] năm học {namHoc}. Chỉ được xét/khen thưởng đúng danh hiệu và học kỳ đã đăng ký bên mục [Đăng Ký Thi Đua]!");
        }

        // Helper đọc số năm công tác của giáo viên
        int? namCongTac = null;
        object? nctObj = DatabaseHelper.ExecuteScalar(
            "SELECT NamCongTac FROM GiaoVien WHERE MaGV = @MaGV",
            DatabaseHelper.Param("@MaGV", maGV));
        if (nctObj != null && nctObj != DBNull.Value) namCongTac = Convert.ToInt32(nctObj);
        int soNamCongTac = namCongTac.HasValue ? Math.Max(0, DateTime.Today.Year - namCongTac.Value) : -1;

        // 1. Cấp Trường: năm công tác >= 1 năm, tối đa 2 bằng khen Cấp Trường trong 1 năm học
        if (cap.Contains("Trường", StringComparison.OrdinalIgnoreCase))
        {
            if (soNamCongTac < 1)
            {
                return (false, "Cấp Trường",
                    soNamCongTac < 0
                        ? $"Chưa đủ điều kiện xét [{tenDH}]: Giáo viên [{maGV}] chưa có thông tin [Năm bắt đầu công tác] trong Hồ Sơ Giáo Viên (yêu cầu >= 1 năm công tác)!"
                        : $"Chưa đủ điều kiện xét [{tenDH}]: Giáo viên [{maGV}] mới có {soNamCongTac} năm công tác (yêu cầu >= 1 năm công tác)!");
            }

            object? schoolCountObj = DatabaseHelper.ExecuteScalar(
                """
                SELECT COUNT(*)
                FROM KhenThuong kt
                JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                WHERE kt.MaGV = @MaGV
                  AND kt.NamHoc = @NamHoc
                  AND dh.CapKhenThuong LIKE N'%Trường%'
                  AND (@Ex IS NULL OR kt.MaKT <> @Ex)
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                """,
                DatabaseHelper.Param("@MaGV", maGV),
                DatabaseHelper.Param("@NamHoc", namHoc),
                DatabaseHelper.Param("@Ex", excludeMaKT));
            int schoolCount = schoolCountObj != null ? Convert.ToInt32(schoolCountObj) : 0;
            if (schoolCount >= 2)
            {
                return (false, "Giới hạn Cấp Trường",
                    $"Vượt giới hạn xét [{tenDH}]: Giáo viên [{maGV}] đã nhận đủ {schoolCount}/2 bằng khen [Cấp Trường] trong năm học {namHoc}. Tối đa chỉ được nhận 2 bằng khen Cấp Trường trong 1 năm!");
            }

            return (true, "Cấp Trường", $"Đủ điều kiện xét [{tenDH}] ({soNamCongTac} năm công tác; hiện có {schoolCount}/2 bằng khen Cấp Trường năm {namHoc}).");
        }

        // 1b. Cấp Cơ sở: phải đạt tối thiểu 1 bằng khen Cấp Trường hợp lệ trong CÙNG năm học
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
                  AND (@Ex IS NULL OR kt.MaKT <> @Ex)
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                """,
                DatabaseHelper.Param("@MaGV", maGV),
                DatabaseHelper.Param("@NamHoc", namHoc),
                DatabaseHelper.Param("@Ex", excludeMaKT));
            int schoolCount = schoolCountObj != null ? Convert.ToInt32(schoolCountObj) : 0;
            if (schoolCount < 1)
            {
                return (false, "Cấp Cơ sở",
                    $"Chưa đủ điều kiện xét [{tenDH}] năm học {namHoc}: Giáo viên [{maGV}] phải đạt tối thiểu 1 bằng khen [Cấp Trường] trong CÙNG năm học {namHoc} trước khi xét [Cấp Cơ sở]!");
            }
            return (true, "Cấp Cơ sở", $"Đủ điều kiện xét [{tenDH}] năm học {namHoc}: Đã đạt {schoolCount} bằng khen Cấp Trường.");
        }

        // 2. Cấp Tỉnh (BK_TINH hoặc CapKhenThuong chứa 'Tỉnh'): năm công tác >= 3 năm,
        //    đạt đủ CẢ 3 danh hiệu (GVDG_TR + LDT + CSTDCB) liên tiếp 3 năm học
        bool isProvincial = maUpper == "BK_TINH" || cap.Contains("Tỉnh", StringComparison.OrdinalIgnoreCase);
        if (isProvincial)
        {
            if (soNamCongTac < 3)
            {
                return (false, "Cấp Tỉnh",
                    soNamCongTac < 0
                        ? $"Chưa đủ điều kiện xét [{tenDH}]: Giáo viên [{maGV}] chưa có [Năm bắt đầu công tác] trong Hồ Sơ Giáo Viên (yêu cầu >= 3 năm công tác)!"
                        : $"Chưa đủ điều kiện xét [{tenDH}]: Giáo viên [{maGV}] mới có {soNamCongTac}/3 năm công tác (yêu cầu >= 3 năm công tác)!");
            }

            if (!TryParseSchoolYearStart(namHoc, out int targetYear))
            {
                return (false, "Cấp Tỉnh", $"Năm học [{namHoc}] không đúng định dạng YYYY-ZZZZ (VD: 2024-2025) để xét 3 năm liên tiếp!");
            }

            DataTable dtHist = DatabaseHelper.ExecuteQuery(
                """
                SELECT DISTINCT kt.NamHoc, UPPER(LTRIM(RTRIM(kt.MaDanhHieu))) AS MaDH, dh.TenDanhHieu
                FROM KhenThuong kt
                JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                WHERE kt.MaGV = @MaGV
                  AND (@Ex IS NULL OR kt.MaKT <> @Ex)
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                """,
                DatabaseHelper.Param("@MaGV", maGV),
                DatabaseHelper.Param("@Ex", excludeMaKT));

            var gvdgYears = new HashSet<int>();
            var ldtYears = new HashSet<int>();
            var cstdYears = new HashSet<int>();
            foreach (DataRow r in dtHist.Rows)
            {
                if (!TryParseSchoolYearStart(r["NamHoc"].ToString(), out int sy)) continue;
                string code = r["MaDH"].ToString() ?? "";
                string ten = r["TenDanhHieu"].ToString() ?? "";
                if (code == "GVDG_TR" || ten.Contains("dạy giỏi cấp trường", StringComparison.OrdinalIgnoreCase)) gvdgYears.Add(sy);
                if (code is "LDT" or "LD" || ten.Contains("Lao động tiên tiến", StringComparison.OrdinalIgnoreCase)) ldtYears.Add(sy);
                if (code == "CSTDCB" || ten.Contains("Chiến sĩ thi đua cơ sở", StringComparison.OrdinalIgnoreCase)) cstdYears.Add(sy);
            }

            var allThreeYears = new HashSet<int>(gvdgYears);
            allThreeYears.IntersectWith(ldtYears);
            allThreeYears.IntersectWith(cstdYears);

            int bestStreak = Math.Max(CountConsecutiveEndingAt(allThreeYears, targetYear), CountConsecutiveEndingAt(allThreeYears, targetYear - 1));
            int gvdgStreak = Math.Max(CountConsecutiveEndingAt(gvdgYears, targetYear), CountConsecutiveEndingAt(gvdgYears, targetYear - 1));
            int ldtStreak = Math.Max(CountConsecutiveEndingAt(ldtYears, targetYear), CountConsecutiveEndingAt(ldtYears, targetYear - 1));
            int cstdStreak = Math.Max(CountConsecutiveEndingAt(cstdYears, targetYear), CountConsecutiveEndingAt(cstdYears, targetYear - 1));

            if (bestStreak < 3)
            {
                return (false, "Cấp Tỉnh",
                    $"Chưa đủ điều kiện xét [{tenDH}]: Phải đạt đủ cả 3 danh hiệu [GVDG_TR + LDT + CSTDCB] liên tiếp 3 năm học! (Hiện đạt {bestStreak}/3 năm liên tiếp tính đến {namHoc}; GVDG_TR: {gvdgStreak} năm, LDT: {ldtStreak} năm, CSTDCB: {cstdStreak} năm)");
            }

            return (true, "Cấp Tỉnh",
                $"Đủ điều kiện xét [{tenDH}]: {soNamCongTac} năm công tác; đã đạt đủ GVDG_TR + LDT + CSTDCB {bestStreak} năm học liên tiếp!");
        }

        // 4. Bậc 4: Cấp Bộ GD&ĐT -> bắt buộc đã đạt Bằng khen tỉnh / Cấp Tỉnh trước đó
        if (cap.Contains("Bộ", StringComparison.OrdinalIgnoreCase))
        {
            object? hasTinh = DatabaseHelper.ExecuteScalar(
                """
                SELECT COUNT(*)
                FROM KhenThuong kt
                JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                WHERE kt.MaGV = @MaGV
                  AND (UPPER(LTRIM(RTRIM(kt.MaDanhHieu))) = 'BK_TINH' OR dh.CapKhenThuong LIKE N'%Tỉnh%')
                  AND (@Ex IS NULL OR kt.MaKT <> @Ex)
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                """,
                DatabaseHelper.Param("@MaGV", maGV),
                DatabaseHelper.Param("@Ex", excludeMaKT));
            if (hasTinh == null || Convert.ToInt32(hasTinh) == 0)
            {
                return (false, "Bậc 4 - Cấp Bộ",
                    $"Chưa đủ điều kiện xét [{tenDH}]: Giáo viên [{maGV}] phải đạt [Bằng khen tỉnh] (Cấp Tỉnh) trước khi xét lên Cấp Bộ GD&ĐT!");
            }
            return (true, "Bậc 4 - Cấp Bộ", $"Đủ điều kiện xét [{tenDH}]: Đã đạt danh hiệu Cấp Tỉnh.");
        }

        // 5. Các cấp trung gian (Cấp Xã/Phường, Cấp Sở GD&ĐT) -> phải đạt ít nhất 1 danh hiệu Cấp Trường trước đó
        if (!cap.Contains("Trường", StringComparison.OrdinalIgnoreCase))
        {
            object? hasSchool = DatabaseHelper.ExecuteScalar(
                """
                SELECT COUNT(*)
                FROM KhenThuong kt
                JOIN DanhHieuThiDua dh ON kt.MaDanhHieu = dh.MaDanhHieu
                WHERE kt.MaGV = @MaGV
                  AND dh.CapKhenThuong LIKE N'%Trường%'
                  AND (@Ex IS NULL OR kt.MaKT <> @Ex)
                  AND EXISTS (SELECT 1 FROM DangKyThiDua dk WHERE dk.MaGV = kt.MaGV AND dk.NamHoc = kt.NamHoc AND dk.HocKy = kt.HocKy AND (dk.MaDanhHieu IS NULL OR dk.MaDanhHieu = '' OR dk.MaDanhHieu = kt.MaDanhHieu))
                """,
                DatabaseHelper.Param("@MaGV", maGV),
                DatabaseHelper.Param("@Ex", excludeMaKT));
            if (hasSchool == null || Convert.ToInt32(hasSchool) == 0)
            {
                return (false, "Bậc 2",
                    $"Chưa đủ điều kiện xét [{tenDH}]: Giáo viên [{maGV}] phải đạt ít nhất 1 danh hiệu Cấp Trường trước khi xét lên {cap}!");
            }
        }

        return (true, "Hợp lệ", $"Đủ điều kiện xét [{tenDH}].");
    }

    private static string NormalizeRole(string? rawRole)
    {
        string r = (rawRole ?? string.Empty).Trim();
        if (string.Equals(r, "Admin", StringComparison.OrdinalIgnoreCase)) return "Admin";
        return "Giáo viên";
    }

    internal static bool TryParseDate(string? raw, out DateTime parsed)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            parsed = default;
            return false;
        }
        return DateTime.TryParseExact(
            raw.Trim(),
            SupportedDateFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out parsed);
    }

    internal static IResult SqlErrorResult(Exception ex, string prefix)
    {
        if (ex is SqlException sqlEx)
        {
            if (sqlEx.Number is 2627 or 2601)
            {
                return Results.Conflict(new { message = $"{prefix}: Mã hoặc dữ liệu đã tồn tại." });
            }
            if (sqlEx.Number == 547)
            {
                return Results.BadRequest(new { message = $"{prefix}: Dữ liệu liên kết (Mã GV / Danh hiệu / Tổ) không hợp lệ." });
            }
        }
        return Results.Json(
            new { message = $"{prefix}: {ex.Message}" },
            statusCode: StatusCodes.Status500InternalServerError);
    }
}
