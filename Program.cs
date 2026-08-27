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

// ==========================================
// 1. CẤU HÌNH DATABASE (EF Core SQLite)
// ==========================================
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "cqrs_practice.db");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlite($"Data Source={dbPath}");
});

// ==========================================
// 2. CẤU HÌNH MEDIATR & PIPELINE BEHAVIORS
// ==========================================
builder.Services.AddMediatR(cfg =>
{
    // Đăng ký toàn bộ Handlers (Command, Query, Notification) trong assembly hiện tại
    cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());

    // Đăng ký Pipeline Behaviors (Thứ tự chạy: Performance -> Validation -> Handler)
    cfg.AddOpenBehavior(typeof(PerformanceLoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

// ==========================================
// 3. CẤU HÌNH FLUENTVALIDATION
// ==========================================
// Tự động tìm và đăng ký tất cả AbstractValidator trong assembly
builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

// ==========================================
// 4. CẤU HÌNH DỊCH VỤ PHỤ TRỢ
// ==========================================
builder.Services.AddSingleton<IActivityLogService, ActivityLogService>();

// ==========================================
// 5. CẤU HÌNH CONTROLLER & SWAGGER
// ==========================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "CQRS & MediatR Practice API",
        Version = "v1",
        Description = "API thực hành kiến trúc CQRS, MediatR, Pipeline Behaviors và Domain Events trên .NET 8."
    });
});

// Cấu hình CORS để tiện test
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// ==========================================
// 6. KHỞI TẠO CSDL SQLITE & NẠP SEED DATA
// ==========================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var dbContext = services.GetRequiredService<AppDbContext>();

    try
    {
        await DbInitializer.InitializeAsync(dbContext, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "[Database Error] Lỗi trong quá trình khởi tạo CSDL SQLite.");
    }
}

// ==========================================
// 7. GLOBAL EXCEPTION HANDLER MIDDLEWARE
// ==========================================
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

// ==========================================
// 8. CẤU HÌNH MIDDLEWARE & STATIC FILES
// ==========================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

// Phục vụ giao diện Web Client trong wwwroot tại http://localhost:5000/
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();
app.MapControllers();

// Fallback route điều hướng về index.html nếu không khớp API
app.MapFallbackToFile("index.html");

app.Run();
