# Tổng kết Dự án: ASP.NET Core Web API (.NET 8) CQRS + MediatR & Web Client Studio

Dự án đã được triển khai hoàn chỉnh tại thư mục `d:/HiNET/CQRS` đáp ứng 100% các yêu cầu kỹ thuật:
- **Cơ sở dữ liệu:** EF Core với **SQLite** (`cqrs_practice.db`), tự động khởi tạo (`EnsureCreatedAsync`) và nạp sẵn dữ liệu mẫu.
- **Kiến trúc CQRS & MediatR (Feature Folders):**
  - **Commands:** [CreateProductCommand](file:///d:/HiNET/CQRS/Features/Products/Commands/CreateProduct/CreateProductCommand.cs), [UpdateProductCommand](file:///d:/HiNET/CQRS/Features/Products/Commands/UpdateProduct/UpdateProductCommand.cs), [DeleteProductCommand](file:///d:/HiNET/CQRS/Features/Products/Commands/DeleteProduct/DeleteProductCommand.cs)
  - **Queries:** [GetProductsQuery](file:///d:/HiNET/CQRS/Features/Products/Queries/GetProducts/GetProductsQuery.cs) (hỗ trợ tìm kiếm, phân trang, `AsNoTracking()`), [GetProductByIdQuery](file:///d:/HiNET/CQRS/Features/Products/Queries/GetProductById/GetProductByIdQuery.cs)
  - **Pipeline Behaviors:** [ValidationBehavior](file:///d:/HiNET/CQRS/Common/Behaviors/ValidationBehavior.cs) (FluentValidation), [PerformanceLoggingBehavior](file:///d:/HiNET/CQRS/Common/Behaviors/PerformanceLoggingBehavior.cs) (Stopwatch đo ms)
  - **Domain Events (Pub/Sub):** [ProductCreatedNotification](file:///d:/HiNET/CQRS/Features/Products/Events/ProductCreatedNotification.cs) phát tán tới 2 Handlers độc lập: [AuditLogHandler](file:///d:/HiNET/CQRS/Features/Products/Events/Handlers/AuditLogHandler.cs) và [InventoryAlertHandler](file:///d:/HiNET/CQRS/Features/Products/Events/Handlers/InventoryAlertHandler.cs).
  - **Thin Controller:** [ProductsController](file:///d:/HiNET/CQRS/Controllers/ProductsController.cs) chỉ inject `ISender`.
- **Giao diện Web Client:** Phục vụ trực tiếp tại root URL `http://localhost:5000/` từ thư mục `wwwroot` ([index.html](file:///d:/HiNET/CQRS/wwwroot/index.html), [style.css](file:///d:/HiNET/CQRS/wwwroot/style.css), [app.js](file:///d:/HiNET/CQRS/wwwroot/app.js)) với Dark/Light mode, bảng danh sách sản phẩm, form nhập liệu và Live CQRS Pipeline Inspector.

---

## 1. Cấu trúc Thư mục Dự án

```
d:/HiNET/CQRS/
├── CQRS_Demo.csproj                   # Project file (.NET 8, SQLite, MediatR, FluentValidation)
├── Program.cs                         # Khởi tạo DI, Middleware, MediatR Pipeline, SQLite Seeder
├── cqrs_practice.db                   # CSDL SQLite lưu dữ liệu thực tế
├── Domain/
│   └── Entities/
│       └── Product.cs                 # Entity Product (Id, Name, Sku [Unique], Price, StockQuantity)
├── Infrastructure/
│   └── Persistence/
│       ├── AppDbContext.cs            # EF Core DbContext kết nối SQLite
│       └── DbInitializer.cs           # Tự động EnsureCreated và nạp 5 sản phẩm mẫu
├── Common/
│   ├── Behaviors/
│   │   ├── ValidationBehavior.cs      # Pipeline Behavior: Tự động bắt lỗi FluentValidation
│   │   └── PerformanceLoggingBehavior.cs # Pipeline Behavior: Đo thời gian thực thi (ms)
│   ├── Exceptions/
│   │   └── CustomValidationException.cs # Đóng gói lỗi xác thực trả về 400 Bad Request
│   └── Services/
│       └── ActivityLogService.cs      # Ghi nhận Live Pipeline Trace cho Web UI
├── Features/
│   └── Products/
│       ├── Commands/
│       │   ├── CreateProduct/         # Command, Validator, Handler (Tạo & Bắn Event)
│       │   ├── UpdateProduct/         # Command, Validator, Handler (Sửa thông tin)
│       │   └── DeleteProduct/         # Command, Handler (Xóa sản phẩm)
│       ├── Queries/
│       │   ├── GetProducts/           # Query, Handler (Phân trang, AsNoTracking), ProductDto
│       │   └── GetProductById/        # Query, Handler (Xem chi tiết)
│       └── Events/
│           ├── ProductCreatedNotification.cs # Domain Event (Pub/Sub)
│           └── Handlers/
│               ├── AuditLogHandler.cs        # Ghi log kiểm toán
│               └── InventoryAlertHandler.cs  # Cảnh báo tồn kho thấp (<= 5)
├── Controllers/
│   ├── ProductsController.cs          # Thin Controller (Chỉ inject ISender)
│   └── ActivitiesController.cs        # Endpoint phục vụ Live Activity Stream
└── wwwroot/
    ├── index.html                     # Giao diện Web Client Dashboard
    ├── style.css                      # CSS hiện đại, Glassmorphism, Stepper animations
    └── app.js                         # Xử lý tương tác CRUD, Search, Live Pipeline Stepper
```

---

## 2. Luồng Dữ Liệu (Data Flow) trong Hệ thống

```mermaid
sequenceDiagram
    autonumber
    actor User as Web Client (wwwroot/app.js)
    participant Ctrl as ProductsController (Thin Controller)
    participant Med as MediatR (ISender / IPublisher)
    participant Perf as PerformanceLoggingBehavior
    participant Val as ValidationBehavior (FluentValidation)
    participant CmdH as CreateProductCommandHandler
    participant DB as SQLite DB (AppDbContext)
    participant EvtAudit as AuditLogHandler
    participant EvtInv as InventoryAlertHandler

    User->>Ctrl: POST /api/products (CreateProductCommand)
    Ctrl->>Med: _sender.Send(command)
    Med->>Perf: Bước 1: Bắt đầu bấm giờ (Stopwatch)
    Perf->>Val: Bước 2: Chuyển tiếp Request
    Val->>Val: Kiểm tra FluentValidation Rules (Giá > 0, SKU, Tên)
    alt Validation Thất bại
        Val-->>User: 400 Bad Request (Lỗi chi tiết từng trường)
    else Validation Thành công
        Val->>CmdH: Bước 3: Gọi Command Handler
        CmdH->>DB: Kiểm tra trùng SKU & Ghi bản ghi mới vào SQLite
        DB-->>CmdH: Lưu thành công
        CmdH->>Med: _publisher.Publish(ProductCreatedNotification)
        par Pub/Sub Handlers chạy song song
            Med->>EvtAudit: Ghi Audit Log vào hệ thống
            Med->>EvtInv: Kiểm tra tồn kho & Cảnh báo nếu <= 5
        end
        CmdH-->>Perf: Trả về Id sản phẩm
        Perf->>Perf: Ghi log thời gian thực thi (ms)
        Perf-->>Ctrl: Hoàn tất Pipeline
        Ctrl-->>User: 201 Created (id, message)
    end
```

---

## 3. Hướng dẫn chạy và sử dụng

### Bước 1: Mở Terminal tại thư mục dự án
```powershell
cd d:\HiNET\CQRS
```

### Bước 2: Chạy ứng dụng
```powershell
dotnet run
```

### Bước 3: Mở trình duyệt Web
- **Giao diện Web Client Studio:** [http://localhost:5000](http://localhost:5000)
- **Tài liệu Swagger API:** [http://localhost:5000/swagger](http://localhost:5000/swagger)

### Các tính năng có thể trải nghiệm ngay trên UI:
1. **Tạo Sản Phẩm (CreateProductCommand):**
   - Bấm nút **"⚡ Dữ liệu mẫu test"** để điền nhanh dữ liệu.
   - Nhập số lượng tồn kho `≤ 5` để quan sát `InventoryAlertHandler` kích hoạt cảnh báo màu cam.
   - Nhập giá trị lỗi (ví dụ: Giá = 0, Tên trống, SKU trùng) để quan sát `ValidationBehavior` chặn lỗi ngay lập tức.
2. **Quan Sát Live CQRS Inspector:**
   - Quan sát sơ đồ Stepper nhấp nháy luồng xử lý: `HTTP Req` &rarr; `Perf Log` &rarr; `FluentVal` &rarr; `Handler` &rarr; `SQLite` &rarr; `Pub/Sub`.
   - Xem chi tiết từng sự kiện trong danh sách Live Log bên tay phải kèm đo thời gian (ms).
3. **Tìm kiếm & Phân trang (GetProductsQuery):**
   - Nhập từ khóa vào ô tìm kiếm để lọc tức thì bằng query `AsNoTracking()`.
4. **Sửa & Xóa (UpdateProductCommand / DeleteProductCommand):**
   - Bấm nút **Sửa** hoặc **Xóa** trên từng dòng sản phẩm để gửi Command tương ứng.
