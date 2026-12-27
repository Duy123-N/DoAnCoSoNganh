namespace QLThiDuaGiaoVien.Web.Models;

// Dữ liệu gửi lên khi đăng nhập (/api/auth/login)
public record LoginRequest(string TaiKhoan, string MatKhau);

// Thông tin phiên người dùng trả về cho giao diện web sau khi đăng nhập
public record UserSessionDto(string TaiKhoan, string HoTen, string Quyen);

// Dữ liệu tự đổi tên hiển thị của tài khoản đang đăng nhập
public record UpdateProfileRequest(string HoTen);

// Dữ liệu tự đổi mật khẩu của tài khoản đang đăng nhập
public record ChangePasswordRequest(string MatKhauCu, string MatKhauMoi);

// Dữ liệu Admin tạo mới tài khoản đăng nhập (Admin / Giáo viên)
public record CreateUserRequest(string TaiKhoan, string MatKhau, string HoTen, string Quyen);

// Dữ liệu Admin cập nhật thông tin hoặc đặt lại mật khẩu cho tài khoản khác
public record AdminUpdateUserRequest(string HoTen, string Quyen, string? MatKhauMoi);

// Dữ liệu thêm/sửa Tổ chuyên môn
public record ToChuyenMonRequest(string MaTo, string TenTo, string? GhiChu);

// Dữ liệu thêm/sửa Hồ sơ Giáo viên
public record GiaoVienRequest(
    string MaGV,
    string HoTen,
    string GioiTinh,
    string NgaySinh,
    string? SoDienThoai,
    string? Email,
    string? MaTo,
    string ChucVu,
    int? NamCongTac = null);

// Dữ liệu thêm/sửa Danh hiệu thi đua
public record DanhHieuRequest(
    string MaDanhHieu,
    string TenDanhHieu,
    string CapKhenThuong,
    string? TieuChuan);

// Dữ liệu thêm/sửa Hồ sơ Khen thưởng
public record KhenThuongRequest(
    string MaGV,
    string NamHoc,
    string HocKy,
    string MaDanhHieu,
    string? HinhThucKhen,
    string? SoQuyetDinh,
    string? NgayQuyetDinh,
    decimal TienThuong,
    string? ThanhTich);

// Dữ liệu thêm/sửa Bộ tiêu chí & thang điểm minh chứng (Yêu cầu 5)
public record TieuChiRequest(
    string MaTieuChi,
    string TenTieuChi,
    string NhomTieuChi,
    decimal DiemChuan,
    decimal DiemToiDa,
    string? MoTaThangDiem,
    string? YeuCauMinhChung);

// Dữ liệu thêm/sửa Đăng ký thi đua (Yêu cầu 3)
public record DangKyThiDuaRequest(
    string MaGV,
    string NamHoc,
    string HocKy,
    string? MaDanhHieu,
    string MucXepLoai,
    string? NgayDangKy,
    string? TrangThai,
    string? GhiChu);

// Dữ liệu lưu/cập nhật Đánh giá xếp loại viên chức cuối năm (Yêu cầu 4)
public record DanhGiaVienChucRequest(
    string MaGV,
    string NamHoc,
    decimal TongDiem,
    string XepLoaiChinhThuc,
    string? NhanXet,
    string? NgayDanhGia);
