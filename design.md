# CQRS MỨC 2: TÁCH BIỆT ĐỌC 1 DB & GHI 1 DB (SEPARATE READ DB & WRITE DB)

Hệ thống đã được nâng cấp lên **Level 2 (Dual Database Architecture)** hoàn chỉnh tại d:/HiNET/CQRS.

---

## 1. TÁC DỤNG CỦA CQRS LÀ GÌ? TẠI SAO PHẢI TÁCH 2 DB?

| Vấn Đề (Kiến Trúc Truyền Thống 1 DB) | Giải Pháp Của CQRS (Tách Biệt Đọc 1 DB & Ghi 1 DB) |
| :--- | :--- |
| **Nghẽn Tải (Traffic Contention):** 95% lưu lượng là Đọc, 5% là Ghi. Các transaction ghi dài (locks) sẽ chặn và làm chậm truy vấn đọc của hàng triệu người dùng. | **Tách Tải Hoàn Toàn:** Query đọc từ **Read DB (ead_cqrs.db)** mà không đụng chạm đến **Write DB (write_cqrs.db)**. Không bao giờ bị block bởi write locks. |
| **Xung Đột Mô Hình Dữ Liệu (Model Impedance Mismatch):** Write cần chuẩn hóa (3NF) để tránh dư thừa, Read cần join nhiều bảng phức tạp làm chậm hệ thống. | **Mô Hình Chuyên Biệt:**<br>• **Write Model:** Chuẩn hóa, bảo vệ tính toàn vẹn (ACID, Invariants, SKU Unique Index).<br>• **Read Model (Projection):** Phi chuẩn hóa (Flat DTO, Pre-computed badge, formatted price, SearchVector) không cần JOIN. |
| **Khó Mở Rộng Độc Lập (Scalability):** Muốn mở rộng khả năng đọc phải nâng cấp cả cụm DB lớn rất tốn kém. | **Scale Độc Lập:** Chỉ cần 1 Write Master để xử lý ghi, nhưng có thể mở rộng 10-20 Read Replicas (hoặc Redis / Elasticsearch) trên toàn cầu. |
| **Bảo Mật & Phân Quyền:** Dễ lộ quyền cập nhật dữ liệu. | **Phân Quyền Tuyệt Đối:** Tầng Query chỉ được cấp quyền Read-Only trên Read DB. Tầng Command kiểm soát nghiêm ngặt qua MediatR Pipeline. |

---

## 2. KIẾN TRÚC VÀ SƠ ĐỒ ĐỒNG BỘ DỮ LIỆU (READ PROJECTION PIPELINE)

`mermaid
sequenceDiagram
    autonumber
    actor Client as Web Client UI / User
    participant Ctrl as ProductsController
    participant Med as MediatR Pipeline (Validation & Perf)
    participant CmdH as CreateProductCommandHandler
    participant WDB as Write DB (write_cqrs.db)
    participant ProjH as ReadDbProjectionHandler
    participant RDB as Read DB (read_cqrs.db)

    Note over Client, WDB: LUỒNG GHI (COMMAND SIDE)
    Client->>Ctrl: POST /api/products (CreateProductCommand)
    Ctrl->>Med: _sender.Send(command)
    Med->>CmdH: Validation Passed -> Vào Command Handler
    CmdH->>WDB: Ghi bản ghi chuẩn hóa (ACID Transaction)
    WDB-->>CmdH: Lưu thành công
    CmdH->>Med: _publisher.Publish(ProductCreatedNotification)
    
    Note over ProjH, RDB: LUỒNG ĐỒNG BỘ (READ PROJECTION)
    par Xử lý bất đồng bộ qua MediatR Notification
        Med->>ProjH: Bắt Notification
        opt Chế độ Eventual Consistency
            ProjH->>ProjH: Giả lập độ trễ mạng / Queue (1,500ms)
        end
        ProjH->>ProjH: Tính toán trước: FormattedPrice, StockStatus, SearchVector
        ProjH->>RDB: Ghi bản ghi Flat Read Model vào read_cqrs.db
    and Ghi Audit Log & Cảnh báo tồn kho
        Med->>Med: AuditLogHandler + InventoryAlertHandler
    end
    CmdH-->>Client: 201 Created (Id)

    Note over Client, RDB: LUỒNG ĐỌC (QUERY SIDE)
    Client->>Ctrl: GET /api/products (GetProductsQuery)
    Ctrl->>Med: _sender.Send(query)
    Med->>RDB: Truy vấn AsNoTracking() từ read_cqrs.db bằng SearchVector
    RDB-->>Client: Trả về dữ liệu ngay lập tức (Siêu tốc < 2ms)
`

---

## 3. CÁC TÍNH NĂNG ĐÃ NÂNG CẤP TRÊN SOURCE CODE

1. **2 Database Tách Rời:**
   - [WriteDbContext.cs](file:///d:/HiNET/CQRS/Infrastructure/Persistence/WriteDbContext.cs) kết nối write_cqrs.db
   - [ReadDbContext.cs](file:///d:/HiNET/CQRS/Infrastructure/Persistence/ReadDbContext.cs) kết nối ead_cqrs.db
2. **Cơ Chế Replicate Tự Động:**
   - [ReadDbProjectionHandler.cs](file:///d:/HiNET/CQRS/Features/Products/Events/Handlers/ReadDbProjectionHandler.cs) tự động biến đổi Write Entity sang Flat Model cho Read DB.
   - Hỗ trợ đổi **Sync Mode**: *Immediate (Tức thời)* hoặc *Eventual Consistency (Trễ 1.5s)* để quan sát độ trễ cập nhật.
3. **Nạp Dữ Liệu Tải Cao (Fake Data):**
   - Nút bấm tạo nhanh **+500, +2,000, +5,000 sản phẩm** ngẫu nhiên vào cả 2 CSDL theo batch siêu tốc.
4. **Bộ Benchmark So Sánh Tốc Độ:**
   - Nút **⚡ Chạy Benchmark** thực thi 50 queries phức tạp cùng lúc trên Write DB vs Read DB để đo thời gian (ms) và chứng minh hiệu năng vượt trội của CQRS.
5. **Giao Diện Studio Trực Quan:**
   - Đếm số record real-time trên cả 2 DB, đếm số lượt Command/Query, hiển thị Live Pipeline Stepper.

---

## 4. HƯỚNG DẪN CHẠY VÀ TRẢI NGHIỆM

`powershell
cd d:\HiNET\CQRS
dotnet run
`

Mở trình duyệt: **http://localhost:5000**