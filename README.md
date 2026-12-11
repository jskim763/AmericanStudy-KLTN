# American Study – Hệ thống thông tin quản lý đào tạo

Mã nguồn khóa luận tốt nghiệp, phiên bản G5 FINAL (29/11/2026).

## Nội dung

- `AmericanStudy/AmericanStudy.sln`: solution.
- `AmericanStudy/AmericanStudy.Web/`: toàn bộ 256 file thuộc thư mục 01_SourceCode của gói bàn giao (tính cả solution bên ngoài project), gồm mã C#, Razor, EF Core migrations, tài nguyên web và giấy phép thư viện đi kèm.
- `SQL/AmericanStudy_G5_Schema_Reference.sql`: mã SQL tham chiếu cấu trúc CSDL, trích từ script SSMS ngày 29/11/2026, bỏ cấu hình database riêng của máy tác giả. Không dùng để chạy trực tiếp trên CSDL hiện có; chưa kiểm thử việc thực thi độc lập.
- `Diagram/`: bổ sung sơ đồ thiết kế bản cuối (Use Case, Activity, Sequence, Class Diagram, ERD) khi có tệp gốc.

## Công nghệ và yêu cầu môi trường

ASP.NET Core MVC target net10.0, EF Core/Identity 10.0.0, SQL Server 2022, Razor, HTML, CSS, JavaScript và Bootstrap. SDK đã dùng để build bản bàn giao: 11.0.100. Cần SDK hỗ trợ net10.0 và runtime 10.x phù hợp.

## Cài đặt để xem ứng dụng

Repository này chứa mã nguồn, không chứa dữ liệu demo hay thông tin đăng nhập. Để chạy ứng dụng với dữ liệu demo, sử dụng backup `AmericanStudy_Demo.bak` được cấp riêng qua kênh bàn giao khóa luận; restore vào CSDL độc lập, không ghi đè database có sẵn. Không chạy SQL tham chiếu hoặc migration trên CSDL đã restore.

Cấu hình `ConnectionStrings:DefaultConnection` trong appsettings.json hoặc cung cấp bằng biến môi trường `ConnectionStrings__DefaultConnection`, trỏ tới CSDL demo riêng của máy nhận. Không lưu bí mật hoặc thông tin đăng nhập vào Git.

Mở PowerShell tại `AmericanStudy/AmericanStudy.Web`, kiểm tra chuỗi kết nối rồi chạy chế độ giờ thật:

```powershell
$ErrorActionPreference = 'Stop'
Remove-Item Env:AS_TRAINING_TEST_UTC -ErrorAction SilentlyContinue
Remove-Item Env:AS_TRAINING_TEST_CONFIRM -ErrorAction SilentlyContinue
Remove-Item Env:AS_TRAINING_TEST_SCOPE -ErrorAction SilentlyContinue
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet build
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
dotnet run --no-build --no-launch-profile --urls 'http://localhost:5088'
```

Kiểm tra cấu hình kết nối thực tế (biến môi trường có thể ưu tiên hơn JSON) trước khi chạy. Chỉ chạy localhost. Dừng bằng Ctrl+C. Cơ chế mô phỏng thời gian được giữ nguyên và chỉ dành cho môi trường kiểm thử gốc đáp ứng guard; không sửa guard.

## Phạm vi G5

Giáo viên/trợ giảng xem hồ sơ và lịch rảnh của bản thân ở chế độ chỉ đọc; nhân viên đào tạo tiếp tục quản lý và cập nhật. Các file mã nguồn trong repository được sao chép nguyên byte từ bản nộp G5 FINAL. Bản bàn giao đã build trên máy tác giả; repository này chưa được build lại độc lập.

## Quyền truy cập

Tài liệu phục vụ đánh giá khóa luận. Giữ repository Private, chỉ cấp quyền cho người được phép. Không công khai nếu chưa được phép sử dụng và chia sẻ mã nguồn, tài liệu nghiệp vụ và tài nguyên thương hiệu. Không đưa file backup, danh sách tài khoản demo, báo cáo chứa dữ liệu cá nhân hoặc bí mật lên repository.

## G6 FINAL - 11/12/2026
Bo sung trang chi tiet lop hoc chi doc cho NVDT.
