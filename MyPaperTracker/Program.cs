using Microsoft.EntityFrameworkCore;
using MyPaperTracker.Components;
using MyPaperTracker.Data;
using MyPaperTracker.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình các Services (Đúng vị trí cũ)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=papers.db"));

builder.Services.AddHttpClient();
builder.Services.AddScoped<ArXivService>();
builder.Services.AddScoped<GeminiService>();
builder.Services.AddScoped<PaperManagerService>();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// 2. KHỞI TẠO BIẾN APP Ở ĐÂY (Phải nằm trên đoạn tạo DB)
var app = builder.Build();

// 3. ĐOẠN CODE THỦ CÔNG TỰ TẠO DATABASE (Đã dời xuống dưới app)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        context.Database.EnsureCreated();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Lỗi tự tạo DB: {ex.Message}");
    }
}

// ... Các cấu hình Middleware mặc định phía dưới giữ nguyên (nếu có) ...
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.Run();