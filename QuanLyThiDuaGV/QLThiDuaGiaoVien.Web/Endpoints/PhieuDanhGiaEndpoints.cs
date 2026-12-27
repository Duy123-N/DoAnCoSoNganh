using System.Data;
using ClosedXML.Excel;
using QLThiDuaGiaoVien.Web.Data;

namespace QLThiDuaGiaoVien.Web.Endpoints;

public record PhieuCriterionDef(string Ma, string GroupCode, string Ten, string ChiSo, decimal DiemToiDa, string MinhChung);
public record PhieuGroupDef(string Code, string Title, decimal MaxScore);
public record PhieuCriterionScoreInput(string MaTieuChi, decimal DiemTuCham, decimal DiemToTruong, string? GhiChuMinhChung);
public record PhieuSaveRequest(
    string MaGV,
    string NamHoc,
    string? ChucDanhNgheNghiep,
    string? NhiemVuDuocGiao,
    bool CoSKKN_HoacGVDG,
    decimal TyLeHSHoanThanh,
    bool ViPhamQuyCheLapBienBan,
    bool BiKyLuatKhienTrach,
    string? NhanXet,
    List<PhieuCriterionScoreInput> ChiTiet);

public static class PhieuDanhGiaEndpoints
{
    public static readonly PhieuGroupDef[] Groups =
    [
        new("I", "CÔNG TÁC GIẢNG DẠY CHUYÊN MÔN", 35m),
        new("II", "CÔNG TÁC CHỦ NHIỆM & GIÁO DỤC HỌC SINH\n(GV chuyên biệt thay bằng công tác kiêm nhiệm)", 20m),
        new("III", "TỰ BỒI DƯỠNG, NGHIÊN CỨU KHOA HỌC & CHUYỂN ĐỔI SỐ", 10m),
        new("IV", "THỰC HIỆN CÁC NHIỆM VỤ ĐỘT XUẤT KHÁC", 5m)
    ];

    public static readonly PhieuCriterionDef[] Criteria =
    [
        new("1.1", "I", "Khối lượng giảng dạy & Hồ sơ sổ sách",
            "• Dạy đủ 100% định mức tiết dạy theo phân công (23 tiết/tuần đối với GV tiểu học); dạy bù, dạy thay đầy đủ khi có phát sinh.\n• Có đủ 100% hồ sơ chuyên môn bắt buộc (Kế hoạch bài dạy, Lịch báo giảng, Sổ theo dõi và đánh giá học sinh, Sổ dự giờ, Sổ chủ nhiệm).\n• Trừ điểm: Thiếu 01 loại hồ sơ trừ 2 điểm; hồ sơ trình bày cẩu thả, thiếu cập nhật trừ 1 điểm/lần nhắc nhở.",
            10m, "Lịch báo giảng, Kế hoạch bài dạy, Biên bản kiểm tra hồ sơ."),
        new("1.2", "I", "Tiến độ thực hiện chương trình & Kỷ luật giờ giấc",
            "• Đảm bảo tiến độ giảng dạy khớp 100% với phân phối chương trình từng tuần/tháng; không dạy dồn, dạy ép hoặc tự ý cắt xén nội dung.\n• Lên lớp đúng giờ (không đi muộn, về sớm); nộp kế hoạch bài dạy và nhập điểm/nhận xét định kỳ lên hệ thống đúng hạn.\n• Trừ điểm: Trễ tiết 01 lần trừ 0,5 điểm; nộp báo cáo chuyên môn/nhập điểm trễ hạn trừ 1 điểm/lần.",
            10m, "Sổ đầu bài, Dữ liệu trên phần mềm quản lý giáo dục (SMAS/VnEdu)."),
        new("1.3", "I", "Chất lượng bài dạy & Kết quả học tập của học sinh",
            "• Chất lượng giờ dạy (5đ): Dự giờ đạt loại Giỏi từ 70% số tiết trở lên, không có tiết xếp loại Trung bình/Yếu; vận dụng linh hoạt phương pháp dạy học tích cực.\n• Đánh giá học sinh (4đ): Nhận xét thường xuyên và định kỳ sát thực tế, đúng quy định tại Thông tư 27/2020/TT-BGDĐT.\n• Kết quả đầu ra (6đ): Tỉ lệ học sinh hoàn thành chương trình môn học/lớp học đạt từ 98% trở lên (hoặc đạt/vượt chỉ tiêu đăng ký đầu năm); tỉ lệ học sinh Hoàn thành tốt tăng so với đầu năm.",
            15m, "Biên bản dự giờ, Bảng tổng hợp kết quả đánh giá giáo dục cuối năm."),
        new("2.1", "II", "Khối lượng quản lý lớp & Phối hợp phụ huynh",
            "• Quản lý chặt chẽ sĩ số lớp hằng ngày; tổ chức đủ 100% tiết Sinh hoạt lớp và Hoạt động trải nghiệm theo quy định.\n• Tổ chức họp phụ huynh đầy đủ (3 lần/năm) và duy trì kênh liên lạc thường xuyên với cha mẹ học sinh.\n• Trừ điểm: Không tổ chức họp phụ huynh hoặc thiếu biên bản họp trừ 2 điểm/lần.",
            5m, "Sổ chủ nhiệm, Biên bản họp cha mẹ học sinh."),
        new("2.2", "II", "Tiến độ triển khai hoạt động & Cập nhật dữ liệu",
            "• Triển khai kịp thời 100% kế hoạch giáo dục đạo đức, kỹ năng sống, hoạt động Đội – Sao Nhi đồng đến học sinh.\n• Cập nhật hồ sơ điện tử, học bạ số, thông tin bảo hiểm y tế, miễn giảm học phí của học sinh đúng hạn quy định.\n• Trừ điểm: Cập nhật chậm làm ảnh hưởng tiến độ chung của trường trừ 1 điểm/lần.",
            5m, "Học bạ điện tử, Hồ sơ theo dõi lớp chủ nhiệm."),
        new("2.3", "II", "Chất lượng nề nếp, sĩ số & Phong trào thi đua",
            "• Duy trì sĩ số đạt 100% (không có học sinh bỏ học giữa chừng); tỉ lệ chuyên cần đạt từ 98% trở lên.\n• Tập thể lớp đạt danh hiệu thi đua từ mức Tốt/Xuất sắc (đạt 10đ), mức Khá (đạt 7đ), mức Trung bình (đạt 4đ).\n• Không để xảy ra tình trạng bạo lực học đường, tai nạn thương tích hoặc học sinh vi phạm nội quy nghiêm trọng trong giờ học.",
            10m, "Bảng tổng hợp thi đua của Liên đội, Sổ theo dõi nề nếp."),
        new("3.1", "III", "Khối lượng & Tiến độ bồi dưỡng chuyên môn",
            "• Tham gia đầy đủ (tối thiểu 95% số buổi) sinh hoạt tổ/nhóm chuyên môn và các lớp tập huấn do ngành tổ chức.\n• Hoàn thành 100% các mô-đun bồi dưỡng thường xuyên đúng thời hạn và đạt loại Khá trở lên.\n• Trừ điểm: Vắng sinh hoạt chuyên môn không lý do trừ 1 điểm/buổi.",
            4m, "Sổ sinh hoạt chuyên môn, Giấy chứng nhận hoàn thành BDTX."),
        new("3.2", "III", "Chất lượng chuyển đổi số & Thành tích chuyên môn",
            "• Chuyển đổi số (3đ): Xây dựng và sử dụng hiệu quả bài giảng điện tử, học liệu số, thiết bị dạy học thông minh trong giảng dạy.\n• Thành tích/Sáng kiến (3đ): Có sáng kiến kinh nghiệm/biện pháp nâng cao chất lượng được công nhận từ cấp trường trở lên HOẶC đạt danh hiệu Giáo viên dạy giỏi/Chủ nhiệm giỏi cấp trường trở lên (nếu không có đạt tối đa 1,5đ).",
            6m, "Quyết định công nhận sáng kiến, Giấy chứng nhận hội thi, Kho học liệu số."),
        new("4.1", "IV", "Khối lượng, Tiến độ & Chất lượng nhiệm vụ được giao",
            "• Chấp hành sự điều động, phân công của Ban Giám hiệu và Tổ chuyên môn (công tác phổ cập giáo dục, bồi dưỡng học sinh năng khiếu, phụ đạo học sinh chưa hoàn thành, trực trường, tham gia hội diễn/phong trào...).\n• Hoàn thành đúng tiến độ, đạt hiệu quả cao, có tinh thần hỗ trợ đồng nghiệp.\n• Trừ điểm: Từ chối nhiệm vụ không có lý do chính đáng hoặc làm qua loa, sai sót trừ 2–5 điểm.",
            5m, "Bảng phân công nhiệm vụ, Báo cáo kết quả công việc.")
    ];

    public static void MapPhieuDanhGiaEndpoints(this WebApplication app)
    {
        app.MapGet("/api/phieudanhgia/template", (HttpContext ctx) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            return Results.Ok(new { groups = Groups, criteria = Criteria, totalMax = 70m });
        });

        app.MapGet("/api/phieudanhgia", (HttpContext ctx, string? namHoc) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                const string sql = """
                    SELECT p.MaPhieu, p.MaGV, gv.HoTen, ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo,
                           ISNULL(p.ChucDanhNgheNghiep, N'') AS ChucDanhNgheNghiep,
                           ISNULL(p.NhiemVuDuocGiao, N'') AS NhiemVuDuocGiao,
                           p.NamHoc, p.TongDiemTuCham, p.TongDiemToTruong,
                           p.XepLoaiTuCham, p.XepLoaiToTruong,
                           ISNULL(p.LyDoHaBac, N'') AS LyDoHaBac,
                           p.NgayLap
                    FROM PhieuDanhGiaNhiemVu p
                    JOIN GiaoVien gv ON p.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE (@NamHoc = '' OR p.NamHoc = @NamHoc)
                    ORDER BY p.NamHoc DESC, gv.HoTen
                    """;
                DataTable dt = DatabaseHelper.ExecuteQuery(sql, DatabaseHelper.Param("@NamHoc", (namHoc ?? "").Trim()));
                var items = dt.Rows.Cast<DataRow>().Select(r => new
                {
                    maPhieu = Convert.ToInt32(r["MaPhieu"]),
                    maGV = r["MaGV"].ToString() ?? "",
                    hoTen = r["HoTen"].ToString() ?? "",
                    tenTo = r["TenTo"].ToString() ?? "",
                    chucDanhNgheNghiep = r["ChucDanhNgheNghiep"].ToString() ?? "",
                    nhiemVuDuocGiao = r["NhiemVuDuocGiao"].ToString() ?? "",
                    namHoc = r["NamHoc"].ToString() ?? "",
                    tongDiemTuCham = Convert.ToDecimal(r["TongDiemTuCham"]),
                    tongDiemToTruong = Convert.ToDecimal(r["TongDiemToTruong"]),
                    xepLoaiTuCham = r["XepLoaiTuCham"].ToString() ?? "",
                    xepLoaiToTruong = r["XepLoaiToTruong"].ToString() ?? "",
                    lyDoHaBac = r["LyDoHaBac"].ToString() ?? "",
                    ngayLap = r["NgayLap"] is DateTime d ? d.ToString("dd/MM/yyyy") : ""
                }).ToList();
                return Results.Ok(new { items, totalCount = items.Count });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi tải danh sách phiếu đánh giá"); }
        });

        app.MapGet("/api/phieudanhgia/detail", (HttpContext ctx, string? maGV, string? namHoc) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            string gv = (maGV ?? "").Trim();
            string nh = string.IsNullOrWhiteSpace(namHoc) ? "2024-2025" : namHoc.Trim();
            if (string.IsNullOrEmpty(gv)) return Results.BadRequest(new { message = "Vui lòng chọn giáo viên." });

            try
            {
                DataTable dtGv = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT gv.MaGV, gv.HoTen, ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo, gv.ChucVu
                    FROM GiaoVien gv LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE gv.MaGV = @MaGV
                    """, DatabaseHelper.Param("@MaGV", gv));
                if (dtGv.Rows.Count == 0) return Results.NotFound(new { message = "Không tìm thấy giáo viên." });
                DataRow gr = dtGv.Rows[0];

                // Tự động gợi ý điều kiện SKKN / GVDG cấp trường+ từ bảng KhenThuong / MinhChung
                object? autoSkknObj = DatabaseHelper.ExecuteScalar(
                    """
                    SELECT (
                        SELECT COUNT(*) FROM KhenThuong
                        WHERE MaGV = @MaGV AND NamHoc = @NamHoc
                          AND MaDanhHieu IN ('GVDG_TR', 'CSTDCB', 'BK_TINH')
                    ) + (
                        SELECT COUNT(*) FROM MinhChung
                        WHERE MaGV = @MaGV AND NamHoc = @NamHoc
                          AND MaTieuChi IN ('TC_SKKN', 'TC_GVDG_TR', 'TC_GVDG_T')
                    )
                    """, DatabaseHelper.Param("@MaGV", gv), DatabaseHelper.Param("@NamHoc", nh));
                bool autoHasSkkn = autoSkknObj != null && Convert.ToInt32(autoSkknObj) > 0;

                DataTable dtPhieu = DatabaseHelper.ExecuteQuery(
                    "SELECT * FROM PhieuDanhGiaNhiemVu WHERE MaGV = @MaGV AND NamHoc = @NamHoc",
                    DatabaseHelper.Param("@MaGV", gv), DatabaseHelper.Param("@NamHoc", nh));

                if (dtPhieu.Rows.Count == 0)
                {
                    return Results.Ok(new
                    {
                        exists = false,
                        maPhieu = 0,
                        maGV = gv,
                        hoTen = gr["HoTen"].ToString() ?? "",
                        tenTo = gr["TenTo"].ToString() ?? "",
                        namHoc = nh,
                        chucDanhNgheNghiep = "Giáo viên tiểu học",
                        nhiemVuDuocGiao = gr["ChucVu"].ToString() ?? "Giáo viên chủ nhiệm",
                        coSKKN_HoacGVDG = autoHasSkkn,
                        autoHasSkkn,
                        tyLeHSHoanThanh = 100m,
                        viPhamQuyCheLapBienBan = false,
                        biKyLuatKhienTrach = false,
                        nhanXet = "",
                        chiTiet = Criteria.Select(c => new
                        {
                            maTieuChi = c.Ma,
                            diemToiDa = c.DiemToiDa,
                            diemTuCham = 0m,
                            diemToTruong = 0m,
                            ghiChuMinhChung = ""
                        })
                    });
                }

                DataRow pr = dtPhieu.Rows[0];
                int maPhieu = Convert.ToInt32(pr["MaPhieu"]);
                DataTable dtCt = DatabaseHelper.ExecuteQuery(
                    "SELECT MaTieuChi, DiemTuCham, DiemToTruong, ISNULL(GhiChuMinhChung, N'') AS GhiChuMinhChung FROM PhieuDanhGiaChiTiet WHERE MaPhieu = @Id",
                    DatabaseHelper.Param("@Id", maPhieu));
                var ctMap = dtCt.Rows.Cast<DataRow>().ToDictionary(r => r["MaTieuChi"].ToString() ?? "");

                return Results.Ok(new
                {
                    exists = true,
                    maPhieu,
                    maGV = gv,
                    hoTen = gr["HoTen"].ToString() ?? "",
                    tenTo = gr["TenTo"].ToString() ?? "",
                    namHoc = nh,
                    chucDanhNgheNghiep = pr["ChucDanhNgheNghiep"]?.ToString() ?? "",
                    nhiemVuDuocGiao = pr["NhiemVuDuocGiao"]?.ToString() ?? "",
                    coSKKN_HoacGVDG = Convert.ToBoolean(pr["CoSKKN_HoacGVDG"]),
                    autoHasSkkn,
                    tyLeHSHoanThanh = Convert.ToDecimal(pr["TyLeHSHoanThanh"]),
                    viPhamQuyCheLapBienBan = Convert.ToBoolean(pr["ViPhamQuyCheLapBienBan"]),
                    biKyLuatKhienTrach = Convert.ToBoolean(pr["BiKyLuatKhienTrach"]),
                    tongDiemTuCham = Convert.ToDecimal(pr["TongDiemTuCham"]),
                    tongDiemToTruong = Convert.ToDecimal(pr["TongDiemToTruong"]),
                    xepLoaiTuCham = pr["XepLoaiTuCham"]?.ToString() ?? "",
                    xepLoaiToTruong = pr["XepLoaiToTruong"]?.ToString() ?? "",
                    lyDoHaBac = pr["LyDoHaBac"]?.ToString() ?? "",
                    nhanXet = pr["NhanXet"]?.ToString() ?? "",
                    chiTiet = Criteria.Select(c =>
                    {
                        bool has = ctMap.TryGetValue(c.Ma, out DataRow? cr);
                        return new
                        {
                            maTieuChi = c.Ma,
                            diemToiDa = c.DiemToiDa,
                            diemTuCham = has && cr != null ? Convert.ToDecimal(cr["DiemTuCham"]) : 0m,
                            diemToTruong = has && cr != null ? Convert.ToDecimal(cr["DiemToTruong"]) : 0m,
                            ghiChuMinhChung = has && cr != null ? cr["GhiChuMinhChung"].ToString() ?? "" : ""
                        };
                    })
                });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi tải chi tiết phiếu đánh giá"); }
        });

        app.MapPost("/api/phieudanhgia", (HttpContext ctx, PhieuSaveRequest req) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            string maGV = (req.MaGV ?? "").Trim();
            string nh = (req.NamHoc ?? "").Trim();
            if (string.IsNullOrEmpty(maGV) || string.IsNullOrEmpty(nh))
                return Results.BadRequest(new { message = "Vui lòng chọn Giáo viên và Năm học!" });
            if (req.TyLeHSHoanThanh < 0 || req.TyLeHSHoanThanh > 100)
                return Results.BadRequest(new { message = "Tỉ lệ học sinh hoàn thành phải nằm trong khoảng 0–100%!" });

            var inputMap = (req.ChiTiet ?? []).ToDictionary(x => x.MaTieuChi.Trim(), StringComparer.OrdinalIgnoreCase);
            var validatedRows = new List<(PhieuCriterionDef Def, decimal Self, decimal School, string Note)>();

            foreach (var c in Criteria)
            {
                inputMap.TryGetValue(c.Ma, out var inp);
                decimal s = inp?.DiemTuCham ?? 0m;
                decimal t = inp?.DiemToTruong ?? 0m;
                if (s < 0 || s > c.DiemToiDa || t < 0 || t > c.DiemToiDa)
                    return Results.BadRequest(new { message = $"Điểm tiêu chí {c.Ma} phải nằm trong khoảng 0 đến {c.DiemToiDa}!" });
                validatedRows.Add((c, s, t, (inp?.GhiChuMinhChung ?? "").Trim()));
            }

            var selfEval = EvaluateRating(
                validatedRows.Select(v => (v.Def.Ma, v.Def.DiemToiDa, v.Self)).ToList(),
                req.CoSKKN_HoacGVDG, req.TyLeHSHoanThanh, req.ViPhamQuyCheLapBienBan, req.BiKyLuatKhienTrach);
            var schoolEval = EvaluateRating(
                validatedRows.Select(v => (v.Def.Ma, v.Def.DiemToiDa, v.School)).ToList(),
                req.CoSKKN_HoacGVDG, req.TyLeHSHoanThanh, req.ViPhamQuyCheLapBienBan, req.BiKyLuatKhienTrach);

            string combinedNote = string.Join(" | ", new[]
            {
                string.IsNullOrEmpty(selfEval.Reason) ? "" : $"Tự chấm: {selfEval.Reason}",
                string.IsNullOrEmpty(schoolEval.Reason) ? "" : $"Tổ/Trường: {schoolEval.Reason}"
            }.Where(x => !string.IsNullOrEmpty(x)));

            try
            {
                object? existingIdObj = DatabaseHelper.ExecuteScalar(
                    "SELECT MaPhieu FROM PhieuDanhGiaNhiemVu WHERE MaGV = @MaGV AND NamHoc = @NamHoc",
                    DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@NamHoc", nh));

                int maPhieu;
                if (existingIdObj != null && existingIdObj != DBNull.Value)
                {
                    maPhieu = Convert.ToInt32(existingIdObj);
                    DatabaseHelper.ExecuteNonQuery(
                        """
                        UPDATE PhieuDanhGiaNhiemVu
                        SET ChucDanhNgheNghiep=@CD, NhiemVuDuocGiao=@NV,
                            CoSKKN_HoacGVDG=@SKKN, TyLeHSHoanThanh=@TL,
                            ViPhamQuyCheLapBienBan=@VP, BiKyLuatKhienTrach=@KL,
                            TongDiemTuCham=@DTu, TongDiemToTruong=@DTo,
                            XepLoaiTuCham=@XLTu, XepLoaiToTruong=@XLTo,
                            LyDoHaBac=@LyDo, NhanXet=@NX, NgayLap=GETDATE()
                        WHERE MaPhieu=@Id
                        """,
                        DatabaseHelper.Param("@Id", maPhieu),
                        DatabaseHelper.Param("@CD", (req.ChucDanhNgheNghiep ?? "").Trim()),
                        DatabaseHelper.Param("@NV", (req.NhiemVuDuocGiao ?? "").Trim()),
                        DatabaseHelper.Param("@SKKN", req.CoSKKN_HoacGVDG),
                        DatabaseHelper.Param("@TL", req.TyLeHSHoanThanh),
                        DatabaseHelper.Param("@VP", req.ViPhamQuyCheLapBienBan),
                        DatabaseHelper.Param("@KL", req.BiKyLuatKhienTrach),
                        DatabaseHelper.Param("@DTu", selfEval.Total),
                        DatabaseHelper.Param("@DTo", schoolEval.Total),
                        DatabaseHelper.Param("@XLTu", selfEval.Rating),
                        DatabaseHelper.Param("@XLTo", schoolEval.Rating),
                        DatabaseHelper.Param("@LyDo", combinedNote),
                        DatabaseHelper.Param("@NX", (req.NhanXet ?? "").Trim()));
                }
                else
                {
                    DatabaseHelper.ExecuteNonQuery(
                        """
                        INSERT INTO PhieuDanhGiaNhiemVu
                            (MaGV, NamHoc, ChucDanhNgheNghiep, NhiemVuDuocGiao,
                             CoSKKN_HoacGVDG, TyLeHSHoanThanh, ViPhamQuyCheLapBienBan, BiKyLuatKhienTrach,
                             TongDiemTuCham, TongDiemToTruong, XepLoaiTuCham, XepLoaiToTruong,
                             LyDoHaBac, NhanXet, NgayLap)
                        VALUES
                            (@MaGV, @NamHoc, @CD, @NV,
                             @SKKN, @TL, @VP, @KL,
                             @DTu, @DTo, @XLTu, @XLTo,
                             @LyDo, @NX, GETDATE())
                        """,
                        DatabaseHelper.Param("@MaGV", maGV),
                        DatabaseHelper.Param("@NamHoc", nh),
                        DatabaseHelper.Param("@CD", (req.ChucDanhNgheNghiep ?? "").Trim()),
                        DatabaseHelper.Param("@NV", (req.NhiemVuDuocGiao ?? "").Trim()),
                        DatabaseHelper.Param("@SKKN", req.CoSKKN_HoacGVDG),
                        DatabaseHelper.Param("@TL", req.TyLeHSHoanThanh),
                        DatabaseHelper.Param("@VP", req.ViPhamQuyCheLapBienBan),
                        DatabaseHelper.Param("@KL", req.BiKyLuatKhienTrach),
                        DatabaseHelper.Param("@DTu", selfEval.Total),
                        DatabaseHelper.Param("@DTo", schoolEval.Total),
                        DatabaseHelper.Param("@XLTu", selfEval.Rating),
                        DatabaseHelper.Param("@XLTo", schoolEval.Rating),
                        DatabaseHelper.Param("@LyDo", combinedNote),
                        DatabaseHelper.Param("@NX", (req.NhanXet ?? "").Trim()));
                    maPhieu = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                        "SELECT MaPhieu FROM PhieuDanhGiaNhiemVu WHERE MaGV = @MaGV AND NamHoc = @NamHoc",
                        DatabaseHelper.Param("@MaGV", maGV), DatabaseHelper.Param("@NamHoc", nh)));
                }

                DatabaseHelper.ExecuteNonQuery("DELETE FROM PhieuDanhGiaChiTiet WHERE MaPhieu = @Id",
                    DatabaseHelper.Param("@Id", maPhieu));
                foreach (var v in validatedRows)
                {
                    DatabaseHelper.ExecuteNonQuery(
                        """
                        INSERT INTO PhieuDanhGiaChiTiet (MaPhieu, MaTieuChi, DiemToiDa, DiemTuCham, DiemToTruong, GhiChuMinhChung)
                        VALUES (@Id, @MaTC, @Max, @Self, @School, @Note)
                        """,
                        DatabaseHelper.Param("@Id", maPhieu),
                        DatabaseHelper.Param("@MaTC", v.Def.Ma),
                        DatabaseHelper.Param("@Max", v.Def.DiemToiDa),
                        DatabaseHelper.Param("@Self", v.Self),
                        DatabaseHelper.Param("@School", v.School),
                        DatabaseHelper.Param("@Note", v.Note));
                }

                return Results.Ok(new
                {
                    message = $"Đã lưu phiếu chấm điểm 70đ cho giáo viên [{maGV}] năm học {nh}!",
                    maPhieu,
                    tongDiemTuCham = selfEval.Total,
                    xepLoaiTuCham = selfEval.Rating,
                    tongDiemToTruong = schoolEval.Total,
                    xepLoaiToTruong = schoolEval.Rating,
                    lyDoHaBac = combinedNote
                });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi lưu phiếu đánh giá"); }
        });

        app.MapDelete("/api/phieudanhgia/{maPhieu:int}", (HttpContext ctx, int maPhieu) =>
        {
            if (ApiEndpoints.RequireAdmin(ctx, out _) is { } err) return err;
            try
            {
                int res = DatabaseHelper.ExecuteNonQuery("DELETE FROM PhieuDanhGiaNhiemVu WHERE MaPhieu = @Id",
                    DatabaseHelper.Param("@Id", maPhieu));
                return res > 0 ? Results.Ok(new { message = "Đã xóa phiếu đánh giá!" }) : Results.NotFound(new { message = "Không tìm thấy phiếu." });
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xóa phiếu đánh giá"); }
        });

        app.MapGet("/api/phieudanhgia/{maPhieu:int}/export", (HttpContext ctx, int maPhieu) =>
        {
            if (!ApiEndpoints.TryGetUser(ctx, out _)) return Results.Unauthorized();
            try
            {
                DataTable dt = DatabaseHelper.ExecuteQuery(
                    """
                    SELECT p.*, gv.HoTen, ISNULL(tcm.TenTo, N'Chưa xếp tổ') AS TenTo
                    FROM PhieuDanhGiaNhiemVu p
                    JOIN GiaoVien gv ON p.MaGV = gv.MaGV
                    LEFT JOIN ToChuyenMon tcm ON gv.MaTo = tcm.MaTo
                    WHERE p.MaPhieu = @Id
                    """, DatabaseHelper.Param("@Id", maPhieu));
                if (dt.Rows.Count == 0) return Results.NotFound(new { message = "Không tìm thấy phiếu đánh giá." });

                DataRow pr = dt.Rows[0];
                DataTable dtCt = DatabaseHelper.ExecuteQuery(
                    "SELECT MaTieuChi, DiemTuCham, DiemToTruong, ISNULL(GhiChuMinhChung, N'') AS GhiChuMinhChung FROM PhieuDanhGiaChiTiet WHERE MaPhieu = @Id",
                    DatabaseHelper.Param("@Id", maPhieu));
                var ctMap = dtCt.Rows.Cast<DataRow>().ToDictionary(r => r["MaTieuChi"].ToString() ?? "");

                byte[] xlsx = BuildPhieuExcel(pr, ctMap);
                string fileName = $"PhieuDanhGia70d_{pr["MaGV"]}_{pr["NamHoc"]}.xlsx";
                return Results.File(xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex) { return ApiEndpoints.SqlErrorResult(ex, "Lỗi xuất Excel phiếu đánh giá"); }
        });
    }

    public static (decimal Total, string Rating, string Reason) EvaluateRating(
        List<(string Code, decimal Max, decimal Score)> items,
        bool hasSkknOrGvdg, decimal studentCompletionPct, bool hasViolationReport, bool hasDiscipline)
    {
        decimal total = items.Sum(x => x.Score);
        if (hasDiscipline)
            return (total, "Không hoàn thành nhiệm vụ", "Bị xử lý kỷ luật từ mức Khiển trách trở lên.");
        if (total <= 0)
            return (0m, "Chưa nhập điểm", "");
        if (total < 35m)
            return (total, "Không hoàn thành nhiệm vụ", "Tổng điểm dưới 35 điểm.");

        var reasons = new List<string>();
        if (total >= 63m)
        {
            var below60 = items.Where(x => x.Score < x.Max * 0.6m).Select(x => x.Code).ToList();
            if (below60.Count > 0) reasons.Add($"tiêu chí [{string.Join(", ", below60)}] < 60% tối đa");
            if (!hasSkknOrGvdg) reasons.Add("chưa có SKKN/GVDG cấp trường trở lên");
            if (studentCompletionPct < 99m) reasons.Add($"tỉ lệ HS hoàn thành {studentCompletionPct}% < 99%");
            if (reasons.Count == 0) return (total, "Hoàn thành xuất sắc nhiệm vụ", "");
        }

        if (total >= 50m)
        {
            var goodFail = new List<string>();
            var below50 = items.Where(x => x.Score < x.Max * 0.5m).Select(x => x.Code).ToList();
            if (below50.Count > 0) goodFail.Add($"tiêu chí [{string.Join(", ", below50)}] < 50% tối đa");
            if (hasViolationReport) goodFail.Add("có vi phạm quy chế lập biên bản");
            if (goodFail.Count == 0)
                return (total, "Hoàn thành tốt nhiệm vụ", reasons.Count > 0 ? $"Hạ từ Xuất sắc ({string.Join("; ", reasons)})" : "");
            reasons.AddRange(goodFail);
        }

        return (total, "Hoàn thành nhiệm vụ", reasons.Count > 0 ? $"Hạ mức ({string.Join("; ", reasons)})" : "");
    }

    private static byte[] BuildPhieuExcel(DataRow pr, Dictionary<string, DataRow> ctMap)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("PhieuDanhGia70d");

        // Column widths matching template
        ws.Column(1).Width = 8;
        ws.Column(2).Width = 30;
        ws.Column(3).Width = 54;
        ws.Column(4).Width = 13;
        ws.Column(5).Width = 14;
        ws.Column(6).Width = 17;
        ws.Column(7).Width = 30;

        // Title
        ws.Range("A1:G1").Merge().Value = "BẢNG TIÊU CHÍ CHẤM ĐIỂM ĐÁNH GIÁ KẾT QUẢ THỰC HIỆN NHIỆM VỤ CỦA GIÁO VIÊN TIỂU HỌC";
        ws.Range("A1:G1").Style.Font.Bold = true;
        ws.Range("A1:G1").Style.Font.FontSize = 13;
        ws.Range("A1:G1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("A1:G1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Row(1).Height = 28;

        ws.Range("A2:G2").Merge().Value = $"(Đo lường theo Khối lượng – Tiến độ – Chất lượng công việc giảng dạy, giáo dục học sinh được giao trong năm học {pr["NamHoc"]})";
        ws.Range("A2:G2").Style.Font.Italic = true;
        ws.Range("A2:G2").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Row(2).Height = 20;

        ws.Range("A4:C4").Merge().Value = $"Họ và tên giáo viên: {pr["HoTen"]} ({pr["MaGV"]})";
        ws.Range("D4:G4").Merge().Value = $"Tổ chuyên môn: {pr["TenTo"]}";
        ws.Range("A5:C5").Merge().Value = $"Chức danh nghề nghiệp: {pr["ChucDanhNgheNghiep"]}";
        ws.Range("D5:G5").Merge().Value = $"Nhiệm vụ được giao: {pr["NhiemVuDuocGiao"]}";
        ws.Range("A4:G5").Style.Font.Bold = true;

        // Table headers
        int row = 7;
        string[] headers = ["STT", "Nhóm nhiệm vụ & Tiêu chí thành phần", "Chỉ số đo lường cụ thể (Khối lượng – Tiến độ – Chất lượng) & Quy định trừ điểm", "Điểm tối đa", "Điểm tự chấm", "Điểm tổ/trường chấm", "Minh chứng kiểm chứng"];
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(row, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0E7490");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }
        ws.Row(row).Height = 32;
        row++;

        var groupRowIndices = new List<int>();
        foreach (var g in Groups)
        {
            int gRow = row;
            groupRowIndices.Add(gRow);
            var groupChildren = Criteria.Where(c => c.GroupCode == g.Code).ToList();
            int firstChild = gRow + 1;
            int lastChild = gRow + groupChildren.Count;

            ws.Cell(gRow, 1).Value = g.Code;
            ws.Cell(gRow, 2).Value = g.Title;
            ws.Cell(gRow, 4).FormulaA1 = $"SUM(D{firstChild}:D{lastChild})";
            ws.Cell(gRow, 5).FormulaA1 = $"SUM(E{firstChild}:E{lastChild})";
            ws.Cell(gRow, 6).FormulaA1 = $"SUM(F{firstChild}:F{lastChild})";
            ws.Range(gRow, 1, gRow, 7).Style.Font.Bold = true;
            ws.Range(gRow, 1, gRow, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#E0F2FE");
            ws.Range(gRow, 1, gRow, 7).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            ws.Range(gRow, 1, gRow, 7).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            ws.Cell(gRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Cell(gRow, 2).Style.Alignment.WrapText = true;
            ws.Range(gRow, 4, gRow, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Range(gRow, 4, gRow, 6).Style.NumberFormat.Format = "0.##";
            ws.Row(gRow).Height = g.Code == "II" ? 32 : 22;
            row++;

            foreach (var c in groupChildren)
            {
                ctMap.TryGetValue(c.Ma, out var cr);
                decimal s = cr != null ? Convert.ToDecimal(cr["DiemTuCham"]) : 0m;
                decimal t = cr != null ? Convert.ToDecimal(cr["DiemToTruong"]) : 0m;
                string note = cr != null ? cr["GhiChuMinhChung"].ToString() ?? "" : "";

                ws.Cell(row, 1).Value = c.Ma;
                ws.Cell(row, 2).Value = c.Ten;
                ws.Cell(row, 3).Value = c.ChiSo;
                ws.Cell(row, 4).Value = c.DiemToiDa;
                ws.Cell(row, 5).Value = s;
                ws.Cell(row, 6).Value = t;
                ws.Cell(row, 7).Value = string.IsNullOrWhiteSpace(note) ? c.MinhChung : $"{c.MinhChung}\n({note})";

                ws.Range(row, 1, row, 7).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                ws.Range(row, 1, row, 7).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                ws.Range(row, 1, row, 7).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(row, 2).Style.Alignment.WrapText = true;
                ws.Cell(row, 3).Style.Alignment.WrapText = true;
                ws.Cell(row, 7).Style.Alignment.WrapText = true;
                ws.Range(row, 4, row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Range(row, 4, row, 6).Style.NumberFormat.Format = "0.##";
                ws.Row(row).Height = c.Ma == "1.3" ? 90 : 66;
                row++;
            }
        }

        // Total row
        ws.Range(row, 1, row, 3).Merge().Value = "TỔNG ĐIỂM THỰC HIỆN NHIỆM VỤ (TỐI ĐA 70 ĐIỂM)";
        ws.Cell(row, 4).FormulaA1 = string.Join("+", groupRowIndices.Select(i => $"D{i}"));
        ws.Cell(row, 5).FormulaA1 = string.Join("+", groupRowIndices.Select(i => $"E{i}"));
        ws.Cell(row, 6).FormulaA1 = string.Join("+", groupRowIndices.Select(i => $"F{i}"));
        ws.Range(row, 1, row, 7).Style.Font.Bold = true;
        ws.Range(row, 1, row, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#FEF3C7");
        ws.Range(row, 1, row, 7).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        ws.Range(row, 1, row, 7).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        ws.Range(row, 4, row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range(row, 4, row, 6).Style.NumberFormat.Format = "0.##";
        ws.Row(row).Height = 24;
        row++;

        // Auto rating row
        ws.Range(row, 1, row, 3).Merge().Value = "GỢI Ý XẾP LOẠI THEO TỔNG ĐIỂM (TỰ ĐỘNG)";
        ws.Cell(row, 4).Value = "-";
        ws.Cell(row, 5).Value = pr["XepLoaiTuCham"].ToString() ?? "";
        ws.Cell(row, 6).Value = pr["XepLoaiToTruong"].ToString() ?? "";
        ws.Cell(row, 7).Value = string.IsNullOrWhiteSpace(pr["LyDoHaBac"]?.ToString()) ? "Đối chiếu điều kiện cứng bên dưới" : pr["LyDoHaBac"].ToString();
        ws.Range(row, 1, row, 7).Style.Font.Bold = true;
        ws.Range(row, 1, row, 7).Style.Alignment.WrapText = true;
        ws.Range(row, 1, row, 7).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        ws.Range(row, 1, row, 7).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        ws.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Row(row).Height = 32;
        row += 2;

        // Hard condition table
        ws.Range(row, 1, row, 7).Merge().Value = "QUY ĐỊNH NGUYÊN TẮC CHỐT MỨC XẾP LOẠI (KẾT HỢP ĐIỂM VÀ ĐIỀU KIỆN CỨNG)";
        ws.Range(row, 1, row, 7).Style.Font.Bold = true;
        ws.Range(row, 1, row, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#DBEAFE");
        row++;

        (string Level, string Range, string Cond)[] rules =
        [
            ("Hoàn thành xuất sắc nhiệm vụ", "Từ 63 – 70 điểm", "Không có tiêu chí thành phần nào đạt dưới 60% điểm tối đa; có ít nhất 01 sáng kiến kinh nghiệm được công nhận hoặc đạt danh hiệu GV giỏi cấp trường trở lên; tỉ lệ HS hoàn thành chương trình đạt 99–100%."),
            ("Hoàn thành tốt nhiệm vụ", "Từ 50 – 62,5 điểm", "Không có tiêu chí thành phần nào đạt dưới 50% điểm tối đa; không vi phạm quy chế chuyên môn ở mức phải lập biên bản."),
            ("Hoàn thành nhiệm vụ", "Từ 35 – 49,5 điểm", "Hoàn thành các nhiệm vụ cơ bản được giao nhưng còn hạn chế về chất lượng giờ dạy hoặc tiến độ báo cáo."),
            ("Không hoàn thành nhiệm vụ", "Dưới 35 điểm", "Hoặc bị xử lý kỷ luật từ mức Khiển trách trở lên trong năm học đánh giá.")
        ];
        foreach (var r in rules)
        {
            ws.Range(row, 1, row, 2).Merge().Value = r.Level;
            ws.Cell(row, 3).Value = r.Range;
            ws.Range(row, 4, row, 7).Merge().Value = r.Cond;
            ws.Range(row, 1, row, 7).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            ws.Range(row, 1, row, 7).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            ws.Range(row, 1, row, 7).Style.Alignment.WrapText = true;
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Row(row).Height = 32;
            row++;
        }

        row += 1;
        ws.Range(row, 1, row, 2).Merge().Value = "GIÁO VIÊN TỰ ĐÁNH GIÁ";
        ws.Range(row, 3, row, 4).Merge().Value = "TỔ TRƯỞNG CHUYÊN MÔN";
        ws.Range(row, 5, row, 7).Merge().Value = "HIỆU TRƯỞNG PHÊ DUYỆT";
        ws.Range(row, 1, row, 7).Style.Font.Bold = true;
        ws.Range(row, 1, row, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        row++;
        ws.Range(row, 1, row, 2).Merge().Value = "(Ký và ghi rõ họ tên)";
        ws.Range(row, 3, row, 4).Merge().Value = "(Ký và ghi rõ họ tên)";
        ws.Range(row, 5, row, 7).Merge().Value = "(Ký tên và đóng dấu)";
        ws.Range(row, 1, row, 7).Style.Font.Italic = true;
        ws.Range(row, 1, row, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
