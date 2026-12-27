-- =========================================================================
-- ĐỒ ÁN CƠ SỞ NGÀNH CNTT: QUẢN LÝ THI ĐUA KHEN THƯỞNG GIÁO VIÊN CẤP 1
-- HỆ QUẢN TRỊ CSDL:SQL
-- NGƯỜI THỰC HIỆN: NGUYỄN NHẬT DUY
-- =========================================================================

-- 1. TẠO CƠ SỞ DỮ LIỆU
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'QLThiDuaGiaoVien')
BEGIN
    CREATE DATABASE QLThiDuaGiaoVien;
END
GO

USE QLThiDuaGiaoVien;
GO

-- 2. XÓA BẢNG NẾU ĐÃ TỒN TẠI (THEO THỨ TỰ RÀNG BUỘC KHÓA NGOẠI)
IF OBJECT_ID('PhieuDanhGiaChiTiet', 'U') IS NOT NULL DROP TABLE PhieuDanhGiaChiTiet;
IF OBJECT_ID('PhieuDanhGiaNhiemVu', 'U') IS NOT NULL DROP TABLE PhieuDanhGiaNhiemVu;
IF OBJECT_ID('DanhGiaVienChuc', 'U') IS NOT NULL DROP TABLE DanhGiaVienChuc;
IF OBJECT_ID('HuongDanHocSinh', 'U') IS NOT NULL DROP TABLE HuongDanHocSinh;
IF OBJECT_ID('MinhChung', 'U') IS NOT NULL DROP TABLE MinhChung;
IF OBJECT_ID('DangKyThiDua', 'U') IS NOT NULL DROP TABLE DangKyThiDua;
IF OBJECT_ID('TieuChiMinhChung', 'U') IS NOT NULL DROP TABLE TieuChiMinhChung;
IF OBJECT_ID('KhenThuong', 'U') IS NOT NULL DROP TABLE KhenThuong;
IF OBJECT_ID('GiaoVien', 'U') IS NOT NULL DROP TABLE GiaoVien;
IF OBJECT_ID('ToChuyenMon', 'U') IS NOT NULL DROP TABLE ToChuyenMon;
IF OBJECT_ID('DanhHieuThiDua', 'U') IS NOT NULL DROP TABLE DanhHieuThiDua;
IF OBJECT_ID('NguoiDung', 'U') IS NOT NULL DROP TABLE NguoiDung;
GO

-- =========================================================================
-- 3. TẠO CÁC BẢNG DỮ LIỆU
-- =========================================================================

-- Bảng 1: NGƯỜI DÙNG (Dùng để đăng nhập hệ thống)
CREATE TABLE NguoiDung (
    TaiKhoan VARCHAR(50) PRIMARY KEY,
    MatKhau NVARCHAR(50) NOT NULL,
    HoTen NVARCHAR(100) NOT NULL,
    Quyen NVARCHAR(30) NOT NULL DEFAULT N'Giáo viên' -- 'Admin', 'Giáo viên'
);
GO

-- Bảng 2: TỔ CHUYÊN MÔN (Các tổ khối 1, 2, 3, 4, 5, Văn - Thể - Mỹ trong trường tiểu học)
CREATE TABLE ToChuyenMon (
    MaTo VARCHAR(10) PRIMARY KEY,
    TenTo NVARCHAR(100) NOT NULL,
    GhiChu NVARCHAR(255) NULL
);
GO

-- Bảng 3: GIÁO VIÊN (Danh sách giáo viên cấp 1)
CREATE TABLE GiaoVien (
    MaGV VARCHAR(10) PRIMARY KEY,
    HoTen NVARCHAR(100) NOT NULL,
    GioiTinh NVARCHAR(10) NOT NULL DEFAULT N'Nữ',
    NgaySinh DATE NOT NULL,
    SoDienThoai VARCHAR(15) NULL,
    Email VARCHAR(100) NULL,
    MaTo VARCHAR(10) NULL,
    -- Giá trị mặc định cho Chức vụ là 'Giáo viên bộ môn'
    ChucVu NVARCHAR(50) NOT NULL DEFAULT N'Giáo viên bộ môn',
    CONSTRAINT FK_GiaoVien_ToChuyenMon FOREIGN KEY (MaTo) 
    -- Khi xóa một tổ chuyên môn, các giáo viên thuộc tổ đó sẽ được đặt MaTo thành NULL (không xóa giáo viên)
        REFERENCES ToChuyenMon(MaTo) ON DELETE SET NULL ON UPDATE CASCADE
);
GO

-- Bảng 4: DANH HIỆU THI ĐUA (Danh mục danh hiệu áp dụng cho ngành giáo dục)
CREATE TABLE DanhHieuThiDua (
    MaDanhHieu VARCHAR(10) PRIMARY KEY,
    TenDanhHieu NVARCHAR(150) NOT NULL,
    CapKhenThuong NVARCHAR(100) NOT NULL, -- Cấp Trường, Cấp Phòng GD&ĐT, Cấp Huyện, Cấp Tỉnh...
    TieuChuan NVARCHAR(255) NULL
);
GO

-- Bảng 5: KHEN THƯỞNG / THI ĐUA (Ghi nhận thi đua, khen thưởng từng năm học)
CREATE TABLE KhenThuong (
    MaKT INT IDENTITY(1,1) PRIMARY KEY,
    MaGV VARCHAR(10) NOT NULL,
    NamHoc VARCHAR(20) NOT NULL,         -- Ví dụ: 2024-2025, 2025-2026
    HocKy NVARCHAR(20) NOT NULL,         -- Học kỳ 1, Học kỳ 2, Cả năm
    MaDanhHieu VARCHAR(10) NOT NULL,
    HinhThucKhen NVARCHAR(100) NOT NULL DEFAULT N'Khen thưởng', -- Giấy khen, Bằng khen, Tiền thưởng, Cờ thi đua
    SoQuyetDinh NVARCHAR(50) NULL,
    NgayQuyetDinh DATE NULL,
    TienThuong DECIMAL(18, 0) DEFAULT 0,
    ThanhTich NVARCHAR(255) NULL,        -- Lý do khen thưởng, thành tích cụ thể
    CONSTRAINT FK_KhenThuong_GiaoVien FOREIGN KEY (MaGV) 
        REFERENCES GiaoVien(MaGV) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT FK_KhenThuong_DanhHieu FOREIGN KEY (MaDanhHieu) 
        REFERENCES DanhHieuThiDua(MaDanhHieu) ON DELETE CASCADE ON UPDATE CASCADE
);
GO

-- Bảng 6: BỘ TIÊU CHÍ & THANG ĐIỂM MINH CHỨNG (Yêu cầu 5)
CREATE TABLE TieuChiMinhChung (
    MaTieuChi VARCHAR(20) PRIMARY KEY,
    TenTieuChi NVARCHAR(200) NOT NULL,
    NhomTieuChi NVARCHAR(100) NOT NULL,
    DiemChuan DECIMAL(6,2) NOT NULL DEFAULT 5,
    DiemToiDa DECIMAL(6,2) NOT NULL DEFAULT 10,
    MoTaThangDiem NVARCHAR(500) NULL,
    YeuCauMinhChung NVARCHAR(255) NULL
);
GO

-- Bảng 7: ĐĂNG KÝ THI ĐUA GIÁO VIÊN (Yêu cầu 3)
CREATE TABLE DangKyThiDua (
    MaDK INT IDENTITY(1,1) PRIMARY KEY,
    MaGV VARCHAR(10) NOT NULL,
    NamHoc VARCHAR(20) NOT NULL,
    HocKy NVARCHAR(20) NOT NULL DEFAULT N'Cả năm',
    MaDanhHieu VARCHAR(10) NULL,
    MucXepLoai NVARCHAR(50) NOT NULL DEFAULT N'Khá',
    NgayDangKy DATE NOT NULL DEFAULT GETDATE(),
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'Đã đăng ký',
    GhiChu NVARCHAR(255) NULL,
    CONSTRAINT FK_DangKy_GiaoVien FOREIGN KEY (MaGV)
        REFERENCES GiaoVien(MaGV) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT FK_DangKy_DanhHieu FOREIGN KEY (MaDanhHieu)
        REFERENCES DanhHieuThiDua(MaDanhHieu) ON DELETE SET NULL ON UPDATE CASCADE
);
GO

-- Bảng 8: MINH CHỨNG & SCAN CHỨNG NHẬN (Yêu cầu 4)
CREATE TABLE MinhChung (
    MaMC INT IDENTITY(1,1) PRIMARY KEY,
    MaGV VARCHAR(10) NOT NULL,
    MaTieuChi VARCHAR(20) NULL,
    MaKT INT NULL,
    NamHoc VARCHAR(20) NOT NULL,
    TenMinhChung NVARCHAR(200) NOT NULL,
    SoChungNhan NVARCHAR(100) NULL,
    NgayCap DATE NOT NULL,
    CoQuanCap NVARCHAR(150) NULL,
    DiemQuyDoi DECIMAL(6,2) NOT NULL DEFAULT 0,
    TenFile NVARCHAR(255) NULL,
    DuongDanFile NVARCHAR(500) NULL,
    LoaiFile NVARCHAR(50) NULL,
    TrangThaiDuyet NVARCHAR(30) NOT NULL DEFAULT N'Chờ duyệt',
    GhiChu NVARCHAR(255) NULL,
    NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_MinhChung_GiaoVien FOREIGN KEY (MaGV)
        REFERENCES GiaoVien(MaGV) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT FK_MinhChung_TieuChi FOREIGN KEY (MaTieuChi)
        REFERENCES TieuChiMinhChung(MaTieuChi) ON DELETE SET NULL ON UPDATE CASCADE,
    CONSTRAINT FK_MinhChung_KhenThuong FOREIGN KEY (MaKT)
        REFERENCES KhenThuong(MaKT) ON DELETE NO ACTION
);
GO

-- Bảng 9: GIÁO VIÊN HƯỚNG DẪN HỌC SINH GIẢI PHONG TRÀO (Yêu cầu 6)
CREATE TABLE HuongDanHocSinh (
    MaHD INT IDENTITY(1,1) PRIMARY KEY,
    MaGV VARCHAR(10) NOT NULL,
    MaTieuChi VARCHAR(20) NULL,
    NamHoc VARCHAR(20) NOT NULL,
    TenGiaiPhongTrao NVARCHAR(200) NOT NULL,
    CapToChuc NVARCHAR(100) NOT NULL DEFAULT N'Cấp Trường',
    TenHocSinh NVARCHAR(200) NOT NULL,
    Lop NVARCHAR(30) NULL,
    ThanhTichDatDuoc NVARCHAR(100) NOT NULL,
    NgayDatGiai DATE NULL,
    DiemQuyDoi DECIMAL(6,2) NOT NULL DEFAULT 0,
    TenFileScan NVARCHAR(255) NULL,
    MinhChungScan NVARCHAR(500) NULL,
    GhiChu NVARCHAR(255) NULL,
    CONSTRAINT FK_HuongDan_GiaoVien FOREIGN KEY (MaGV)
        REFERENCES GiaoVien(MaGV) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT FK_HuongDan_TieuChi FOREIGN KEY (MaTieuChi)
        REFERENCES TieuChiMinhChung(MaTieuChi) ON DELETE SET NULL ON UPDATE CASCADE
);
GO

-- Bảng 10: ĐÁNH GIÁ XẾP LOẠI VIÊN CHỨC CUỐI NĂM (Yêu cầu 4)
CREATE TABLE DanhGiaVienChuc (
    MaDG INT IDENTITY(1,1) PRIMARY KEY,
    MaGV VARCHAR(10) NOT NULL,
    NamHoc VARCHAR(20) NOT NULL,
    TongDiem DECIMAL(8,2) NOT NULL DEFAULT 0,
    XepLoaiChinhThuc NVARCHAR(80) NOT NULL,
    NhanXet NVARCHAR(500) NULL,
    NgayDanhGia DATE NOT NULL DEFAULT GETDATE(),
    NguoiDanhGia NVARCHAR(100) NULL,
    CONSTRAINT UQ_DanhGia_GV_Nam UNIQUE (MaGV, NamHoc),
    CONSTRAINT FK_DanhGia_GiaoVien FOREIGN KEY (MaGV)
        REFERENCES GiaoVien(MaGV) ON DELETE CASCADE ON UPDATE CASCADE
);
GO

-- Bảng 11: PHIẾU ĐÁNH GIÁ KẾT QUẢ THỰC HIỆN NHIỆM VỤ GIÁO VIÊN (THANG 70 ĐIỂM)
CREATE TABLE PhieuDanhGiaNhiemVu (
    MaPhieu INT IDENTITY(1,1) PRIMARY KEY,
    MaGV VARCHAR(10) NOT NULL,
    NamHoc VARCHAR(20) NOT NULL,
    ChucDanhNgheNghiep NVARCHAR(100) NULL,
    NhiemVuDuocGiao NVARCHAR(150) NULL,
    CoSKKN_HoacGVDG BIT NOT NULL DEFAULT 0,
    TyLeHSHoanThanh DECIMAL(5,2) NOT NULL DEFAULT 100,
    ViPhamQuyCheLapBienBan BIT NOT NULL DEFAULT 0,
    BiKyLuatKhienTrach BIT NOT NULL DEFAULT 0,
    TongDiemTuCham DECIMAL(6,2) NOT NULL DEFAULT 0,
    TongDiemToTruong DECIMAL(6,2) NOT NULL DEFAULT 0,
    XepLoaiTuCham NVARCHAR(80) NOT NULL DEFAULT N'Chưa nhập điểm',
    XepLoaiToTruong NVARCHAR(80) NOT NULL DEFAULT N'Chưa nhập điểm',
    LyDoHaBac NVARCHAR(500) NULL,
    NhanXet NVARCHAR(500) NULL,
    NgayLap DATE NOT NULL DEFAULT GETDATE(),
    CONSTRAINT UQ_PhieuDanhGia_GV_Nam UNIQUE (MaGV, NamHoc),
    CONSTRAINT FK_PhieuDanhGia_GiaoVien FOREIGN KEY (MaGV)
        REFERENCES GiaoVien(MaGV) ON DELETE CASCADE ON UPDATE CASCADE
);
GO

-- Bảng 12: CHI TIẾT 9 TIÊU CHÍ CHẤM ĐIỂM CỦA PHIẾU 70 ĐIỂM
CREATE TABLE PhieuDanhGiaChiTiet (
    MaCT INT IDENTITY(1,1) PRIMARY KEY,
    MaPhieu INT NOT NULL,
    MaTieuChi VARCHAR(10) NOT NULL,
    DiemToiDa DECIMAL(5,2) NOT NULL,
    DiemTuCham DECIMAL(5,2) NOT NULL DEFAULT 0,
    DiemToTruong DECIMAL(5,2) NOT NULL DEFAULT 0,
    GhiChuMinhChung NVARCHAR(300) NULL,
    CONSTRAINT UQ_PhieuCT UNIQUE (MaPhieu, MaTieuChi),
    CONSTRAINT FK_PhieuCT_Phieu FOREIGN KEY (MaPhieu)
        REFERENCES PhieuDanhGiaNhiemVu(MaPhieu) ON DELETE CASCADE
);
GO

-- =========================================================================
-- 4. CHÈN DỮ LIỆU MẪU ĐẦY ĐỦ VÀ THỰC TẾ
-- =========================================================================

-- Dữ liệu tài khoản
INSERT INTO NguoiDung (TaiKhoan, MatKhau, HoTen, Quyen) VALUES
('admin', N'admin123', N'Quản Trị Viên Hệ Thống', N'Admin'),
('giaovien', N'123456', N'Nguyễn Văn Thắng', N'Giáo viên');
GO

-- Dữ liệu Tổ chuyên môn
INSERT INTO ToChuyenMon (MaTo, TenTo, GhiChu) VALUES
('TO_VTM', N'Tổ Nghệ Thuật - Thể Chất', N'Âm nhạc, Mỹ thuật, Thể dục, Tin học'),
('TO1', N'Tổ Chuyên Môn Khối 1', N'Giảng dạy chương trình lớp 1'),
('TO2', N'Tổ Chuyên Môn Khối 2', N'Giảng dạy chương trình lớp 2'),
('TO3', N'Tổ Chuyên Môn Khối 3', N'Giảng dạy chương trình lớp 3'),
('TO4', N'Tổ Chuyên Môn Khối 4', N'Giảng dạy chương trình lớp 4'),
('TO5', N'Tổ Chuyên Môn Khối 5', N'Giảng dạy chương trình lớp 5');
GO

-- Dữ liệu Giáo viên
INSERT INTO GiaoVien (MaGV, HoTen, GioiTinh, NgaySinh, SoDienThoai, Email, MaTo, ChucVu) VALUES
('03', N'nhatduy', N'Nam', '2006-03-11', '', '', 'TO_VTM', N'Giáo viên bộ môn'),
('04', N'duynguyen', N'Nam', '2006-09-18', '', '', 'TO_VTM', N'Giáo viên chủ nhiệm'),
('06', N'nguyennhatduy', N'Nam', '2006-02-11', '', '', 'TO_VTM', N'Giáo viên chủ nhiệm'),
('07', N'Đặng Quốc Định', N'Nam', '2006-12-23', '', '', 'TO_VTM', N'Phó Hiệu trưởng'),
('d02', N'duy', N'Nam', '2006-03-11', '', '', 'TO_VTM', N'Giáo viên chủ nhiệm'),
('GV02', N'Trần Văn Hùng', N'Nam', '1988-08-20', '0987654321', 'hungtran@gmail.com', 'TO1', N'Giáo viên chủ nhiệm'),
('GV03', N'Lê Thị Lan Anh', N'Nữ', '1992-11-05', '0903112233', 'lananhle@gmail.com', 'TO2', N'Giáo viên chủ nhiệm'),
('GV05', N'Đỗ Thị Bích Ngọ', N'Nữ', '1990-06-30', '0977889900', 'bichngoc@gmail.com', 'TO3', N'Giáo viên chủ nhiệm'),
('GV06', N'Hoàng Minh Tuấn', N'Nam', '1987-09-14', '0933445566', 'tuanhoang@gmail.com', 'TO4', N'Phó Hiệu trưởng'),
('GV07', N'Vũ Thị Hồng Nhung', N'Nữ', '1995-01-25', '0944556677', 'hongnhung@gmail.com', 'TO4', N'Giáo viên chủ nhiệm'),
('GV08', N'Bùi Thanh Tâm', N'Nữ', '1982-12-08', '0966778899', 'tamthanh@gmail.com', 'TO5', N'Tổ trưởng chuyên môn'),
('GV09', N'Đặng Quang Khải', N'Nam', '1993-07-19', '0922334455', 'khaidang@gmail.com', 'TO_VTM', N'Giáo viên Âm nhạc'),
('GV10', N'Ngô Phương Thảo', N'Nữ', '1996-03-22', '0988112244', 'thaongo@gmail.com', 'TO_VTM', N'Giáo viên Mỹ thuật'),
('GV11', N'Đặng Quốc Định', N'Nam', '2000-12-01', '0877465454', 'cc36', 'TO1', N'Hiệu trưởng'),
('GV12', N'Nguyễn', N'Nữ', '1999-03-11', '', '', 'TO4', N'Giáo viên bộ môn'),
('GV123', N'Lê Nhật Thành', N'Nam', '2004-02-05', '032365489', 'nhatduynguyen110306@gmail.com', 'TO2', N'Tổ trưởng chuyên môn'),
('GV14', N'nguyenvan', N'Nữ', '1900-05-24', '', '', NULL, N'Giáo viên chủ nhiệm'),
('GV33', N'Lê Nhật Thành', N'Nam', '2000-05-07', '03212669875', 'nhatduynguyen110306@gmail.com', 'TO3', N'Giáo viên chủ nhiệm');
GO

-- Dữ liệu Danh hiệu thi đua
INSERT INTO DanhHieuThiDua (MaDanhHieu, TenDanhHieu, CapKhenThuong, TieuChuan) VALUES
('BK_TINH', N'Bằng khen tỉnh', N'Cấp Tỉnh', N'Đạt Lao động tiên tiến và Chiến sĩ thi đua cơ sở 3 năm học liên tiếp trở lên (Bậc 3 - Cấp Tỉnh)'),
('CSTDCB', N'Chiến sĩ thi đua cơ sở', N'Cấp Cơ sở', N'Bắt buộc đạt Lao động tiên tiến (LDT) trong năm học và có sáng kiến kinh nghiệm được công nhận (Bậc 2)'),
('GVDG_TR', N'Giáo viên dạy giỏi cấp trường', N'Cấp Trường', N'Đạt 2 tiết dạy Giỏi trong hội thi giáo viên giỏi cấp trường (Cấp Trường)'),
('LD', N'Lao động tiên tiến', N'Cấp Trường', N'Đạt 2 tiết dạy Giỏi trong hội thi giáo viên giỏi cấp trường (Cấp Trường)');
GO

-- Dữ liệu Khen thưởng
INSERT INTO KhenThuong (MaGV, NamHoc, HocKy, MaDanhHieu, HinhThucKhen, SoQuyetDinh, NgayQuyetDinh, TienThuong, ThanhTich) VALUES
('GV03', '2024-2025', N'Học kỳ 1', 'GVDG_TR', N'Giấy chứng nhận', N'QĐ-12/THND', '2025-01-15', 300000, N'Giải Nhất tiết dạy môn Tiếng Việt cấp trường'),
('GV09', '2024-2025', N'Học kỳ 1', 'GVDG_TR', N'Giấy chứng nhận', N'QĐ-12/THND', '2025-01-15', 300000, N'Dàn dựng đội văn nghệ trường đạt giải Nhất Hội diễn hoa phượng đỏ'),
('GV08', '2024-2025', N'Cả năm', 'GVDG_TR', N'Giấy khen', N'QĐ-78/THND', '2025-04-18', 1000000, N'Đạt giải Nhì Hội thi Giáo viên tiểu học dạy giỏi cấp trường'),
('GV07', '2025-2026', N'Học kỳ 1', 'GVDG_TR', N'Giấy khen', N'QĐ-22/THND', '2026-01-20', 1200000, N'Giải Nhất giáo viên dạy giỏi môn Khoa học cấp trường'),
('GV06', '2024-2025', N'Cả năm', 'CSTDCB', N'Giấy khen', N'QĐ-124/THND', '2025-05-25', 1500000, N'Chỉ đạo chuyên môn xuất sắc, đổi mới phương pháp giảng dạy GDPT 2018'),
('GV08', '2022-2023', N'Cả năm', 'CSTDCB', N'Giấy khen', N'QĐ-48/THND', '2023-05-25', 1200000, N'Có sáng kiến kinh nghiệm được công nhận năm học 2022-2023'),
('GV08', '2023-2024', N'Cả năm', 'CSTDCB', N'Giấy khen', N'QĐ-52/THND', '2024-05-25', 1300000, N'Áp dụng hiệu quả phương pháp dạy học tích cực năm học 2023-2024'),
('GV08', '2024-2025', N'Cả năm', 'CSTDCB', N'Giấy khen', N'QĐ-124/THND', '2025-05-25', 1500000, N'Đổi mới phương pháp và bồi dưỡng học sinh đạt giải năm học 2024-2025'),
('GV08', '2024-2025', N'Cả năm', 'BK_TINH', N'Bằng khen', N'QĐ-210/TINH', '2025-06-10', 3000000, N'3 năm học liên tiếp đạt Lao động tiên tiến và Chiến sĩ thi đua cơ sở (2022-2023 đến 2024-2025)'),
('GV03', '2022-2023', N'Cả năm', 'GVDG_TR', N'Khen thưởng', N'QĐ-45', '2023-02-02', 100, N''),
('03', '2024-2025', N'Cả năm', 'GVDG_TR', N'Khen thưởng', N'qdwgw', '2025-03-01', 10000, N''),
('07', '2023-2024', N'Cả năm', 'GVDG_TR', N'Khen thưởng', N'qd34', '2023-08-11', 0, N''),
('07', '2024-2025', N'Cả năm', 'CSTDCB', N'Khen thưởng', N'qd36', '2024-08-01', 0, N''),
('GV33', '2023-2024', N'Cả năm', 'GVDG_TR', N'Khen thưởng', N'qd34', '2023-12-23', 0, N''),
('GV33', '2023-2024', N'Cả năm', 'LD', N'Khen thưởng', N'qd36', '2024-01-01', 0, N''),
('GV33', '2023-2024', N'Cả năm', 'CSTDCB', N'Khen thưởng', N'qd34', '2024-07-01', 0, N''),
('GV33', '2024-2025', N'Cả năm', 'GVDG_TR', N'Khen thưởng', N'qd34', '2024-08-01', 0, N''),
('GV33', '2024-2025', N'Cả năm', 'CSTDCB', N'Khen thưởng', N'qd34', '2025-04-03', 0, N''),
('GV33', '2025-2026', N'Cả năm', 'LD', N'Khen thưởng', N'qd34', '2025-10-01', 0, N''),
('GV33', '2025-2026', N'Cả năm', 'GVDG_TR', N'Khen thưởng', N'qd34', '2025-10-01', 0, N''),
('GV33', '2024-2025', N'Cả năm', 'LD', N'Khen thưởng', N'qd34', '2024-10-03', 0, N''),
('GV33', '2025-2026', N'Cả năm', 'CSTDCB', N'Khen thưởng', N'qd34', '2026-04-03', 0, N''),
('GV33', '2025-2026', N'Cả năm', 'BK_TINH', N'Khen thưởng', N'qd35', '2026-05-03', 0, N'');
GO

-- Dữ liệu Bộ tiêu chí minh chứng
INSERT INTO TieuChiMinhChung (MaTieuChi, TenTieuChi, NhomTieuChi, DiemChuan, DiemToiDa, MoTaThangDiem, YeuCauMinhChung) VALUES
(N'TC_CNTT', N'Ứng dụng CNTT & bài giảng điện tử E-Learning', N'Giảng dạy & Chuyên môn', 5.00, 10.00, N'Đạt yêu cầu: 5đ | Có giải cấp trường: 8đ | Cấp tỉnh+: 10đ', N'Chứng nhận tham gia hoặc đường dẫn sản phẩm'),
(N'TC_DOANTHE', N'Hoạt động phong trào, công tác Đội & thiện nguyện', N'Phong trào & Đoàn thể', 5.00, 10.00, N'Tham gia tích cực: 5đ | Được biểu dương/giấy khen: 8-10đ', N'Giấy xác nhận của Ban giám hiệu / Công đoàn'),
(N'TC_GVDG_T', N'Giáo viên dạy giỏi cấp tỉnh', N'Giảng dạy & Chuyên môn', 15.00, 25.00, N'Đạt cấp tỉnh: 15-20đ | Giải Nhất/Nhì cấp tỉnh: 22-25đ', N'Bản scan Giấy khen Sở GD&ĐT / Cấp Tỉnh'),
(N'TC_GVDG_TR', N'Giáo viên dạy giỏi cấp trường', N'Giảng dạy & Chuyên môn', 10.00, 15.00, N'Đạt: 10đ | Giải Ba: 12đ | Giải Nhì: 13.5đ | Giải Nhất: 15đ', N'Bản scan Giấy chứng nhận / Quyết định công nhận'),
(N'TC_HDHS_PT', N'Hướng dẫn học sinh thi giải phong trào', N'Hướng dẫn học sinh', 8.00, 20.00, N'Tham gia: 4đ | KK: 6đ | Ba: 8đ | Nhì: 12đ | Nhất cấp tỉnh: 15-20đ', N'Bản scan Giấy khen của học sinh kèm danh sách GV hướng dẫn'),
(N'TC_KYLUAT', N'Chấp hành quy chế chuyên môn, đạo đức nhà giáo', N'Phẩm chất & Kỷ luật', 10.00, 15.00, N'Không vi phạm quy chế: 10đ | Gương mẫu tiêu biểu: 15đ', N'Phiếu nhận xét Tổ chuyên môn / Biên bản họp'),
(N'TC_SKKN', N'Sáng kiến kinh nghiệm / Đổi mới phương pháp', N'Nghiên cứu & Sáng kiến', 10.00, 20.00, N'Cấp trường: 10đ | Cấp xã/phường: 15đ | Cấp tỉnh: 20đ', N'Bản scan Quyết định công nhận sáng kiến');
GO

-- Dữ liệu Đăng ký thi đua
INSERT INTO DangKyThiDua (MaGV, NamHoc, HocKy, MaDanhHieu, MucXepLoai, NgayDangKy, TrangThai, GhiChu) VALUES
(N'GV33', N'2023-2024', N'Cả năm', N'LD', N'Giỏi', '2023-09-01', N'Đã đăng ký', N''),
(N'GV33', N'2023-2024', N'Cả năm', N'GVDG_TR', N'Giỏi', '2023-09-01', N'Đã đăng ký', N''),
(N'GV33', N'2023-2024', N'Cả năm', N'CSTDCB', N'Giỏi', '2023-09-01', N'Đã duyệt', N''),
(N'GV33', N'2024-2025', N'Cả năm', N'LD', N'Giỏi', '2024-09-01', N'Đã đăng ký', N''),
(N'GV33', N'2024-2025', N'Cả năm', N'GVDG_TR', N'Giỏi', '2024-09-01', N'Đã đăng ký', N''),
(N'GV33', N'2024-2025', N'Cả năm', N'CSTDCB', N'Giỏi', '2024-09-01', N'Đã đăng ký', N''),
(N'GV33', N'2025-2026', N'Cả năm', N'LD', N'Giỏi', '2025-09-01', N'Đã đăng ký', N''),
(N'GV33', N'2025-2026', N'Cả năm', N'GVDG_TR', N'Giỏi', '2025-09-01', N'Đã đăng ký', N''),
(N'GV33', N'2025-2026', N'Cả năm', N'BK_TINH', N'Giỏi', '2025-09-01', N'Đã đăng ký', N''),
(N'GV33', N'2025-2026', N'Cả năm', N'CSTDCB', N'Giỏi', '2025-09-01', N'Đã đăng ký', N'');
GO

-- Dữ liệu Minh chứng
INSERT INTO MinhChung (MaGV, MaTieuChi, NamHoc, TenMinhChung, SoChungNhan, NgayCap, CoQuanCap, DiemQuyDoi, TenFile, DuongDanFile, LoaiFile, TrangThaiDuyet, GhiChu) VALUES
(N'GV33', N'TC_GVDG_TR', N'2024-2025', N'Giấy chứng nhận hoàn thành', N'DQ25/123', '2024-08-01', N'HIệu TRưởng', 10.00, N'Screenshot 2026-10-17 143648.png', N'5ab3b141ee6d46a298f443e56af81cc3.png', N'image/png', N'Đã duyệt', N'');
GO

-- Dữ liệu Hướng dẫn học sinh giải phong trào
INSERT INTO HuongDanHocSinh (MaGV, MaTieuChi, NamHoc, TenGiaiPhongTrao, CapToChuc, TenHocSinh, Lop, ThanhTichDatDuoc, NgayDatGiai, DiemQuyDoi, TenFileScan, MinhChungScan, GhiChu) VALUES
(N'GV03', N'TC_HDHS_PT', N'2024-2025', N'Hội thi Kể chuyện theo sách thiếu nhi', N'Cấp Xã/Phường', N'Nguyễn Minh An', N'2A', N'Giải Nhất', '2025-03-18', 15.00, NULL, NULL, N'Hướng dẫn tập luyện và đạo cụ kể chuyện'),
(N'GV09', N'TC_HDHS_PT', N'2024-2025', N'Hội diễn Hoa phượng đỏ tiểu học', N'Cấp Trường', N'Đội văn nghệ Khối 3-4', N'3B, 4A', N'Giải Nhất', '2025-01-12', 12.00, NULL, NULL, N'Dàn dựng tiết mục múa hát sân trường'),
(N'GV10', N'TC_HDHS_PT', N'2024-2025', N'Cuộc thi Vẽ tranh Em yêu Tổ quốc', N'Cấp Tỉnh', N'Trần Bảo Châu', N'5C', N'Giải Nhì', '2025-04-22', 16.50, NULL, NULL, N'Hướng dẫn phối màu và bố cục tranh');
GO

-- KIỂM TRA LẠI DỮ LIỆU VỪA TẠO
SELECT 'NguoiDung' AS Bang, COUNT(*) AS SoLuong FROM NguoiDung
UNION ALL SELECT 'ToChuyenMon', COUNT(*) FROM ToChuyenMon
UNION ALL SELECT 'GiaoVien', COUNT(*) FROM GiaoVien
UNION ALL SELECT 'DanhHieuThiDua', COUNT(*) FROM DanhHieuThiDua
UNION ALL SELECT 'KhenThuong', COUNT(*) FROM KhenThuong
UNION ALL SELECT 'TieuChiMinhChung', COUNT(*) FROM TieuChiMinhChung
UNION ALL SELECT 'DangKyThiDua', COUNT(*) FROM DangKyThiDua
UNION ALL SELECT 'MinhChung', COUNT(*) FROM MinhChung
UNION ALL SELECT 'HuongDanHocSinh', COUNT(*) FROM HuongDanHocSinh
UNION ALL SELECT 'DanhGiaVienChuc', COUNT(*) FROM DanhGiaVienChuc;
GO
