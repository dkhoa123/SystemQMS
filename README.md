# SystemQMS

Backend API cho hệ thống quản lý hàng chờ (Queue Management System), xây dựng bằng ASP.NET Core 8 và PostgreSQL. Hệ thống hỗ trợ cấp số, điều phối phiếu sang quầy, gọi/nhắc lại phiếu, chuyển quầy, kiosk lấy số, đánh giá dịch vụ, cấu hình màn hình và phát âm thanh.

## Tính năng

- **Xác thực và phân quyền:** đăng ký, đăng nhập, JWT Bearer, quên mật khẩu/OTP, quản lý người dùng và vai trò.
- **Quản lý đơn vị, dịch vụ và quầy:** lọc, tạo, cập nhật, xem chi tiết, lịch sử và ngừng hoạt động.
- **Cấp và điều phối số thứ tự:** công thức cấp số, đặt số, gọi số tiếp theo, gọi nhiều số, nhắc lại và hoàn tất.
- **Chuyển quầy:** tạo yêu cầu chuyển, chấp nhận/từ chối và tự động xử lý yêu cầu quá thời gian.
- **Phiên làm việc quầy:** mở, đóng, xem trạng thái và quản lý các phiếu đang xử lý.
- **Kiosk:** yêu cầu mã đăng nhập, xác thực thiết bị, cấu hình hiển thị, lấy số và gửi đánh giá.
- **Thiết bị:** đăng ký thiết bị, quản lý trạng thái/kết nối/âm lượng và mã đăng nhập OTP.
- **Thống kê:** theo số phiếu phát ra, trạng thái, dịch vụ, quầy, xu hướng và hiệu suất.
- **Hiển thị và âm thanh:** cấu hình giao diện, màu sắc, nền, mẫu phát số và bản xem trước.
- **Realtime:** SignalR thông báo theo đơn vị và theo quầy.
- **Tích hợp:** MQTT để phát thông báo thiết bị và gửi email SMTP cho luồng quên mật khẩu.
- **Xuất dữ liệu:** ClosedXML hỗ trợ xuất phiếu/dữ liệu ra Excel.

## Công nghệ

| Thành phần | Công nghệ |
|---|---|
| Runtime | .NET 8 / ASP.NET Core Web API |
| Cơ sở dữ liệu | PostgreSQL + Entity Framework Core 8 |
| Xác thực | JWT Bearer |
| API docs | Swagger / OpenAPI + Swashbuckle |
| Realtime | ASP.NET Core SignalR |
| Messaging | MQTTnet |
| Email | MailKit |
| Export | ClosedXML |

## Yêu cầu

- [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- PostgreSQL 14 trở lên
- EF Core CLI để chạy migration:

  ```bash
  dotnet tool install --global dotnet-ef
  ```

- (Tuỳ chọn) MQTT broker tại `localhost:1883` nếu sử dụng các chức năng MQTT
- (Tuỳ chọn) SMTP Gmail hoặc máy chủ SMTP tương thích nếu sử dụng quên mật khẩu qua email

## Cài đặt

### 1. Clone repository

```bash
git clone https://github.com/dkhoa123/SystemQMS.git
cd SystemQMS
```

### 2. Tạo database PostgreSQL

Tạo database trống, ví dụ:

```sql
CREATE DATABASE "SystemQMS";
```

### 3. Cấu hình ứng dụng

Sao chép hoặc cập nhật `SystemQMS/appsettings.json`. Không commit thông tin nhạy cảm thật vào repository.

```json
{
  "ConnectionStrings": {
    "ConnectionDb": "Host=localhost;Port=5432;Database=SystemQMS;Username=postgres;Password=<database-password>"
  },
  "Jwt": {
    "Key": "<chuoi-bi-mat-it-nhat-32-byte>",
    "Issuer": "JWTAuthenticationServer",
    "Audience": "JWTServicePostmanClient",
    "Subject": "JWTServiceAccessToken"
  },
  "SendMailsGoogle": {
    "smtpServer": "smtp.gmail.com",
    "portNum": "587",
    "senderMail": "<email>",
    "passwordSender": "<app-password>"
  },
  "DeviceAuth": {
    "Secret": "<chuoi-bi-mat-random>"
  },
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:3000",
      "http://localhost:5173"
    ]
  },
  "Opr": {
    "TransferTimeoutSeconds": 120,
    "ScanIntervalSeconds": 15
  }
}
```

Các biến môi trường tương ứng có thể được thiết lập thay cho file cấu hình:

```bash
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__ConnectionDb='Host=localhost;Port=5432;Database=SystemQMS;Username=postgres;Password=<database-password>'
export Jwt__Key='<chuoi-bi-mat-it-nhat-32-byte>'
export DeviceAuth__Secret='<chuoi-bi-mat-random>'
export SendMailsGoogle__senderMail='<email>'
export SendMailsGoogle__passwordSender='<app-password>'
export Cors__AllowedOrigins__0='http://localhost:3000'
export Cors__AllowedOrigins__1='http://localhost:5173'
```

Trên Windows PowerShell:

```powershell
$env:ASPNETCORE_ENVIRONMENT="Development"
$env:ConnectionStrings__ConnectionDb="Host=localhost;Port=5432;Database=SystemQMS;Username=postgres;Password=<database-password>"
$env:Jwt__Key="<chuoi-bi-mat-it-nhat-32-byte>"
$env:DeviceAuth__Secret="<chuoi-bi-mat-random>"
```

**Lưu ý bảo mật:** repository hiện có thể chứa secret mẫu/trong quá khứ. Trước khi triển khai, hãy thay toàn bộ database password, JWT key, SMTP app password và device secret; sau đó thu hồi các secret cũ. Không commit file `.pfx` hoặc mật khẩu certificate.

### 4. Khôi phục package và migration

```bash
dotnet restore
dotnet ef database update --project SystemQMS/SystemQMS.csproj
```

Sau migration, ứng dụng có thể yêu cầu dữ liệu khởi tạo đơn vị, vai trò hoặc người dùng tuỳ theo luồng nghiệp vụ.

### 5. Chạy ứng dụng

```bash
dotnet run --project SystemQMS/SystemQMS.csproj
```

Trong môi trường Development, ứng dụng cấu hình HTTPS trên `https://localhost:5094` bằng certificate `SystemQMS/certs/alta-api.pfx`. Swagger UI có thể truy cập tại:

```text
https://localhost:5094/swagger
```

Cổng launch khác được định nghĩa trong `Properties/launchSettings.json` có thể chỉ dùng trong profile tương ứng và không thay thế endpoint HTTPS được cấu hình trong `Program.cs`.

Để chạy HTTP trên môi trường nội bộ, có thể điều chỉnh `Program.cs`:

```csharp
options.ListenAnyIP(5094);
```

## Cấu hình runtime

| Key | Mục đích | Giá trị mặc định |
|---|---|---|
| `ConnectionStrings:ConnectionDb` | Chuỗi kết nối PostgreSQL | bắt buộc |
| `Jwt:Key` | Ký và xác thực JWT | bắt buộc |
| `DeviceAuth:Secret` | Bảo vệ luồng xác thực thiết bị | bắt buộc trong môi trường cấu hình |
| `Cors:AllowedOrigins` | Danh sách origin được phép | danh sách localhost mặc định |
| `SendMailsGoogle:*` | Kết nối SMTP | cần thiết cho quên mật khẩu |
| `Opr:TransferTimeoutSeconds` | Thời gian yêu cầu chuyển quầy hết hạn | `120` giây |
| `Opr:ScanIntervalSeconds` | Chu kỳ quét job nền | `15` giây |

## SignalR

Hub được map tại:

```text
/hubs/qms
```

Client có thể kết nối bằng JWT query parameter `access_token` hoặc bằng Authorization header/cơ chế hỗ trợ của client SignalR. Khi kết nối, backend thêm client vào:

- Nhóm đơn vị: `Unit_{unitId}`
- Nhóm quầy: `Counter_{counterId}`

Các method client có thể join/leave nhóm:

- `JoinUnitGroup(unitId, counterId)`
- `LeaveUnitGroup(unitId)`
- `JoinCounterGroup(counterId)`
- `LeaveCounterGroup(counterId)`

## API chính

Swagger là tài liệu chi tiết nhất cho schema request/response.

| Nhóm | Route | Chức năng |
|---|---|---|
| Xác thực | `/api/Auth` | đăng ký, đăng nhập, đăng xuất, OTP và đặt lại mật khẩu |
| Người dùng | `/api/v1/users` | CRUD người dùng |
| Vai trò | `/api/v1/roles` | CRUD vai trò và danh sách quyền |
| Dịch vụ | `/api/Services` | CRUD, lọc, chi tiết và lịch sử dịch vụ |
| Quầy | `/api/Counters` | danh sách, chi tiết và quản lý quầy |
| Phiên quầy | `/api/counters/{id}` | mở/đóng phiên, xem trạng thái phiên |
| Hàng đợi | `/api/Counters/{counterId}/queue` | xem, lọc, gọi và lịch sử phiếu |
| Phiếu quầy | `/api/counters/{id}/tickets` | gọi số, gọi nhiều, nhắc lại, hoàn tất, bỏ qua |
| Chuyển quầy | `/api/counters/{counterId}/transfer` | tạo và xử lý chuyển phiếu |
| Kiosk | `/api/Kiosk` | mã thiết bị, lấy số, hiển thị, đánh giá và báo trạng thái |
| Thiết bị | `/api/Device` | đăng ký, cấu hình, OTP và trạng thái thiết bị |
| Phiếu số | `/api/Stickers` | thống kê, danh sách, quy tắc và tạo phiếu |
| Công thức số | `/api/NumberFomular` | xem và cập nhật quy tắc cấp số |
| Gọi màn hình | `/api/dsp` | danh sách quầy đang gọi và phát âm thanh |
| Cấu hình hiển thị | `/api/configs/display` | xem, cập nhật và reset giao diện |
| Cấu hình âm thanh | `/api/configs/audio` | xem, cập nhật, xem trước và template |
| Dashboard | `/api/Dashboard` | thống kê và xu hướng |
| Lịch | `/api/schedules` | kiểm tra lịch làm việc hiện hành |
| Ô đặt số | `/api/slots` | đặt giữ chỗ |
| Đánh giá | `/api/Review` | gửi và quản lý đánh giá |

## Xác thực API

Đa số API nghiệp vụ yêu cầu JWT:

```http
Authorization: Bearer <jwt-token>
```

Luồng đăng nhập:

```http
POST /api/Auth/login
Content-Type: application/json

{
  "username": "<username>",
  "password": "<password>"
}
```

API xác thực thiết bị/kiosk có thêm luồng mã đăng nhập riêng, gồm tạo mã, kiểm tra trạng thái và đăng nhập bằng mã thiết bị.

## Migration

Tạo migration mới sau khi thay đổi entity:

```bash
dotnet ef migrations add <TenMigration> --project SystemQMS/SystemQMS.csproj
```

Áp dụng migration:

```bash
dotnet ef database update --project SystemQMS/SystemQMS.csproj
```

Rollback về một migration cụ thể:

```bash
dotnet ef database update <TenMigration> --project SystemQMS/SystemQMS.csproj
```

## Build và kiểm tra

```bash
dotnet restore
dotnet build SystemQMS.slnx
dotnet run --project SystemQMS/SystemQMS.csproj
```

Sau khi chạy, kiểm tra Swagger và endpoint:

```text
https://localhost:5094/swagger
```

## Cấu trúc thư mục

```text
SystemQMS/
├── Constants/          # Trạng thái nghiệp vụ
├── Controllers/        # REST API controllers
├── Extensions/         # Extension cho ClaimsPrincipal và JWT claims
├── Hubs/               # SignalR QmsHub
├── Migrations/         # EF Core migrations
├── Models/             # Entity và DbContext
├── Services/           # Business service
│   └── Interface/      # Service contracts
├── ViewModels/         # DTO request/response
├── wwwroot/
│   ├── AudioConfigs/   # File âm thanh mẫu
│   ├── backgrounds/    # Tài nguyên nền
│   └── uploads/        # Tệp người dùng tải lên
├── certs/              # Certificate HTTPS
├── Program.cs          # DI, authentication, CORS, Kestrel, middleware
└── appsettings*.json   # Cấu hình môi trường
```

## Job nền

`OprBackgroundSvc` chạy định kỳ để:

- Tự chấp nhận yêu cầu chuyển quầy còn ở trạng thái Pending quá `Opr:TransferTimeoutSeconds`.
- Mở lại quầy đang tạm ngừng nhận phiếu khi sang ngày mới.

Job bắt đầu cùng ứng dụng và quét theo `Opr:ScanIntervalSeconds`.

## Triển khai production

- Thay certificate PFX trong `certs/` hoặc dùng reverse proxy/load balancer với TLS.
- Cung cấp toàn bộ secret bằng environment variables hoặc secret manager.
- Không bật Swagger ngoài môi trường tin cậy; Swagger chỉ mặc định bật với `ASPNETCORE_ENVIRONMENT=Development`.
- Cấu hình CORS chặt theo origin frontend thực tế.
- Cấu hình PostgreSQL, SMTP và MQTT broker bằng service/config riêng.
- Tạo backup database trước khi áp dụng migration.
- Kiểm tra quyền truy cập thư mục `wwwroot/uploads` và `wwwroot/backgrounds`.
- Cấu hình health check, logging tập trung và giám sát khi triển khai quy mô.

## Đóng góp

1. Tạo branch từ `main`.
2. Viết thay đổi theo cấu trúc hiện tại của controller/service/viewmodel.
3. Bổ sung EF Core migration khi entity hoặc quan hệ database thay đổi.
4. Chạy `dotnet restore`, `dotnet build SystemQMS.slnx` và kiểm tra endpoint Swagger.
5. Tạo pull request với mô tả nghiệp vụ, API thay đổi và migration cần chạy.

## License

Repository chưa khai báo license. Chưa được cấp quyền sử dụng hoặc phân phối lại cho mục đích thương mại hoặc ngoài phạm vi được chủ repository cho phép.
