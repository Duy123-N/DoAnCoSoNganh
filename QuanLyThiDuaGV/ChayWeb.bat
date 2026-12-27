@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo ============================================================
echo   HE THONG QUAN LY THI DUA KHEN THUONG GIAO VIEN - BAN WEB
echo ============================================================
echo.
where sqllocaldb >nul 2>&1
if %errorlevel%==0 (
    echo [1/2] Dang khoi dong SQL Server LocalDB...
    sqllocaldb start MSSQLLocalDB >nul 2>&1
) else (
    echo [1/2] Bo qua sqllocaldb ^(khong tim thay lenh sqllocaldb^).
)
echo [2/2] Dang khoi chay trang web tai http://localhost:5050 ...
echo       Nhan Ctrl+C de dung may chu khi xong.
echo.
dotnet run --project QLThiDuaGiaoVien.Web\QLThiDuaGiaoVien.Web.csproj --launch-profile http
pause
