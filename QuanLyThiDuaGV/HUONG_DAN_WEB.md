# Hướng dẫn chạy phiên bản Web — Quản Lý Thi Đua Khen Thưởng Giáo Viên

## 1. Link truy cập trang web
Sau khi khởi chạy server web, mở trình duyệt tại địa chỉ:
- **http://localhost:5050**

## 2. Cách chạy nhanh
- **Cách 1 (khuyến nghị):** Nhấp đúp file `ChayWeb.bat` trong thư mục `d:\csn\QuanLyThiDuaGV`.
- **Cách 2 (dòng lệnh):** Mở PowerShell / CMD tại `d:\csn\QuanLyThiDuaGV` và chạy:
  ```powershell
  dotnet run --project QLThiDuaGiaoVien.Web --launch-profile http
  ```

## 3. Tài khoản đăng nhập mặc định
Lấy trực tiếp từ bảng `NguoiDung` trong cơ sở dữ liệu `QLThiDuaGiaoVien`:
- **Admin:** `admin` / `admin123`
- **Giáo viên:** `giaovien` / `123456`

## 4. Kết nối cơ sở dữ liệu SQL Server
File cấu hình nằm tại `QLThiDuaGiaoVien.Web/appsettings.json` với chuỗi mặc định (giống `App.config` của bản WinForms):
```json
"QLThiDuaConnection": "Server=(localdb)\\MSSQLLocalDB;Database=QLThiDuaGiaoVien;Integrated Security=True;TrustServerCertificate=True;"
```
Nếu máy bạn dùng **SQL Server Express** hoặc **SQL Server mặc định**, sửa chuỗi kết nối thành:
- SQL Server Express: `Server=.\\SQLEXPRESS;Database=QLThiDuaGiaoVien;Integrated Security=True;TrustServerCertificate=True;`
- SQL Server mặc định: `Server=localhost;Database=QLThiDuaGiaoVien;Integrated Security=True;TrustServerCertificate=True;`

Khi khởi động, nếu database `QLThiDuaGiaoVien` chưa tồn tại trên SQL Server đã cấu hình, ứng dụng web sẽ tự động chạy `database/QLThiDuaGiaoVien.sql` để khởi tạo bảng và dữ liệu mẫu (không ghi đè nếu database đã có sẵn).
