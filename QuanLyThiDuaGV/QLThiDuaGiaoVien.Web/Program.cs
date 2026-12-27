using QLThiDuaGiaoVien.Web.Data;
using QLThiDuaGiaoVien.Web.Endpoints;

// Khởi tạo WebApplicationBuilder (đọc cấu hình appsettings.json, launchSettings.json, dịch vụ hệ thống)
var builder = WebApplication.CreateBuilder(args);

// Đăng ký bộ nhớ đệm trong RAM và dịch vụ Session để lưu trạng thái người dùng sau khi đăng nhập
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8); // Phiên đăng nhập hết hạn sau 8 giờ không hoạt động
    options.Cookie.HttpOnly = true;              // Bảo mật cookie Session, không cho JavaScript đọc trực tiếp
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Nạp chuỗi kết nối SQL Server từ appsettings.json và tự động kiểm tra/khởi tạo CSDL nếu chưa có
DatabaseHelper.Configure(app.Configuration, app.Environment.ContentRootPath);
var dbStatus = DatabaseHelper.EnsureDatabaseInitialized();
if (dbStatus.Ok)
{
    app.Logger.LogInformation("CSDL: {Message} ({Server})", dbStatus.Message, dbStatus.ServerInfo);
}
else
{
    app.Logger.LogWarning("CSDL: {Message}", dbStatus.Message);
}

// Phục vụ trang mặc định (wwwroot/index.html) và các file tĩnh (styles.css, app.js)
app.UseDefaultFiles();
app.UseStaticFiles();
// Kích hoạt middleware Session trước khi định tuyến tới các API
app.UseSession();

// Đăng ký toàn bộ REST API endpoints
app.MapApiEndpoints();
app.MapExtendedApiEndpoints();
app.MapPhieuDanhGiaEndpoints();
// Nếu người dùng truy cập đường dẫn khác không phải API, trả về index.html
app.MapFallbackToFile("index.html");

// Chạy máy chủ web tại địa chỉ cấu hình (mặc định http://localhost:5050)
app.Run();
