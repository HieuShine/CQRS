d:/HiNET/CQRS/
├── CQRS_Demo.csproj                   # Project file (.NET 8, SQLite, MediatR, FluentValidation)
├── Program.cs                         # Khởi tạo DI, Pipeline Behaviors, SQLite Seeder, Static Files
├── cqrs_practice.db                   # CSDL SQLite lưu trữ dữ liệu thực tế
│
├── Domain/
│   └── Entities/
│       └── Product.cs                 # Entity Product (Id, Name, Sku [Unique], Price, StockQuantity, CreatedAt)
│
├── Infrastructure/
│   └── Persistence/
│       ├── AppDbContext.cs            # EF Core DbContext cấu hình SQLite & Index SKU
│       └── DbInitializer.cs           # Tự động EnsureCreated và nạp 5 sản phẩm mẫu khi khởi động
│
├── Common/
│   ├── Behaviors/
│   │   ├── ValidationBehavior.cs      # Pipeline Behavior: Tự động validate bằng FluentValidation
│   │   └── PerformanceLoggingBehavior.cs # Pipeline Behavior: Đo thời gian thực thi (ms)
│   ├── Exceptions/
│   │   └── CustomValidationException.cs # Đóng gói lỗi xác thực trả về HTTP 400 chuẩn RFC
│   └── Services/
│       └── ActivityLogService.cs      # Ghi nhận Live Pipeline Trace cho Web Client
│
├── Features/
│   └── Products/
│       ├── Commands/
│       │   ├── CreateProduct/         # CreateProductCommand, Validator, Handler (Tạo & Bắn Event)
│       │   ├── UpdateProduct/         # UpdateProductCommand, Validator, Handler (Sửa thông tin)
│       │   └── DeleteProduct/         # DeleteProductCommand, Handler (Xóa sản phẩm)
│       ├── Queries/
│       │   ├── GetProducts/           # GetProductsQuery, Handler (Phân trang, AsNoTracking()), ProductDto
│       │   └── GetProductById/        # GetProductByIdQuery, Handler (Xem chi tiết theo Id)
│       └── Events/
│           ├── ProductCreatedNotification.cs # Domain Event (Pub/Sub Notification)
│           └── Handlers/
│               ├── AuditLogHandler.cs        # Handler 1: Ghi log kiểm toán
│               └── InventoryAlertHandler.cs  # Handler 2: Cảnh báo khi tồn kho thấp (<= 5 đơn vị)
│
├── Controllers/
│   ├── ProductsController.cs          # Thin Controller: Chỉ inject ISender để dispatch
│   └── ActivitiesController.cs        # Cung cấp dữ liệu Live CQRS Trace cho Dashboard
│
└── wwwroot/
    ├── index.html                     # Giao diện Web Client Dashboard (Dark/Light mode)
    ├── style.css                      # Giao diện hiện đại, Glassmorphism, hiệu ứng Pipeline Stepper
    └── app.js                         # JavaScript xử lý CRUD, Search, Live Pipeline Tracer
