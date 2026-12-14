using He_Thong_Cham_Cong.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<HeThongChamCongContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<He_Thong_Cham_Cong.Service.FaceService>();
builder.Services.AddControllersWithViews();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/TaiKhoan/DangNhap";
        options.AccessDeniedPath = "/TaiKhoan/DangNhap";
        options.Events.OnValidatePrincipal = async context =>
        {
            string? maNv = context.Principal?.Identity?.Name;
            string? vaiTroTrongCookie = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;

            var db = context.HttpContext.RequestServices
                .GetRequiredService<HeThongChamCongContext>();
            var taiKhoan = string.IsNullOrWhiteSpace(maNv)
                ? null
                : await db.TaiKhoans.AsNoTracking()
                    .FirstOrDefaultAsync(tk => tk.MaNv == maNv);

            if (taiKhoan == null || taiKhoan.TrangThai != 1 ||
                !string.Equals(taiKhoan.MaCv, vaiTroTrongCookie, StringComparison.Ordinal))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    // Minh chứng khiếu nại chỉ được trả qua action đã kiểm tra quyền.
    if (context.Request.Path.StartsWithSegments("/uploads/khieu-nai", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await next();
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=TaiKhoan}/{action=DangNhap}/{id?}")
    .WithStaticAssets();


app.Run();
