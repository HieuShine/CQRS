using CQRS_Demo.Common.Behaviors;
using CQRS_Demo.Common.Exceptions;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Infrastructure.Persistence;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// =========================================================================
// 1. CẤU HÌNH 2 CƠ SỞ DỮ LIỆU ĐỘC LẬP (CQRS Dual Database: Write & Read)
// =========================================================================
var writeDbPath = Path.Combine(builder.Environment.ContentRootPath, "write_cqrs.db");
var readDbPath = Path.Combine(builder.Environment.ContentRootPath, "read_cqrs.db");

// Write Database (Ghi 1 DB) - Phục vụ Commands
builder.Services.AddDbContext<WriteDbContext>(options =>
{
    options.UseSqlite($"Data Source={writeDbPath}");
});

// Read Database (Đọc 1 DB) - Phục vụ Queries
builder.Services.AddDbContext<ReadDbContext>(options =>
{
    options.UseSqlite($"Data Source={readDbPath}");
});

// =========================================================================
// 2. CẤU HÌNH MEDIATR, PIPELINE BEHAVIORS & EVENT HANDLERS
// =========================================================================
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
    cfg.AddOpenBehavior(typeof(PerformanceLoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

// =========================================================================
// 3. CẤU HÌNH FLUENTVALIDATION
// =========================================================================
builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

// =========================================================================
// 4. CẤU HÌNH SERVICES
// =========================================================================
builder.Services.AddSingleton<IActivityLogService, ActivityLogService>();
builder.Services.AddSingleton<ISyncSettingsService, SyncSettingsService>();

// =========================================================================
// 5. CẤU HÌNH CONTROLLER, SWAGGER & CORS
// =========================================================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "CQRS Dual Database (Write DB & Read DB) Studio",
        Version = "v2.0",
        Description = "Hệ thống minh họa chuyên sâu kiến trúc CQRS mức 2: Tách biệt Đọc 1 DB / Ghi 1 DB, Read Projection, Fake Data tải cao & Benchmark."
    });
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// =========================================================================
// 6. KHỞI TẠO CẢ 2 FILE CSDL VÀ NẠP DỮ LIỆU BAN ĐẦU
// =========================================================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var writeDbContext = services.GetRequiredService<WriteDbContext>();
    var readDbContext = services.GetRequiredService<ReadDbContext>();

    try
    {
        await DbInitializer.InitializeAsync(writeDbContext, readDbContext, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "[Database Error] Lỗi trong quá trình khởi tạo CSDL SQLite.");
    }
}

// =========================================================================
// 7. GLOBAL EXCEPTION HANDLER MIDDLEWARE
// =========================================================================
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        context.Response.ContentType = "application/json";
        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        var exception = exceptionHandlerPathFeature?.Error;

        if (exception is CustomValidationException valEx)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Lỗi xác thực dữ liệu (Validation Error)",
                status = 400,
                errors = valEx.Errors
            });
        }
        else if (exception is KeyNotFoundException notFoundEx)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Không tìm thấy dữ liệu",
                status = 404,
                message = notFoundEx.Message
            });
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Lỗi máy chủ nội bộ",
                status = 500,
                detail = exception?.Message
            });
        }
    });
});

// =========================================================================
// 8. CẤU HÌNH MIDDLEWARE & STATIC FILES
// =========================================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
