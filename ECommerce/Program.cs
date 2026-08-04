using ECommerce.Data;
using ECommerce.Helpers;
using ECommerce.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<HshopContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("Hshop"));
});

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(1);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.MaxAge = TimeSpan.FromHours(1);
});

builder.Services.AddSignalR();
builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddAutoMapper(typeof(AutoMapperProfile));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/KhachHang/DangNhap";
        options.AccessDeniedPath = "/AccessDenied";
    })
    .AddCookie(MySetting.ADMIN_SCHEME, options =>
    {
        options.LoginPath = "/AdminAccount/DangNhap";
        options.AccessDeniedPath = "/AdminAccount/AccessDenied";
        options.Cookie.Name = "AdminAuth";
    });

//đăng ký PaypalClient singleton()
builder.Services.AddSingleton(x => new PaypalClient(
    builder.Configuration["PaypalOptions:AppId"],
    builder.Configuration["PaypalOptions:AppSecret"],
    builder.Configuration["PaypalOptions:Mode"]
));

//vnpay
builder.Services.AddSingleton<IVnPayService, VnPayService>();

//GHN
builder.Services
    .AddOptions<GhnOptions>()
    .Bind(builder.Configuration.GetSection("GhnOptions"))
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.BaseUrl),
        "Chưa cấu hình GhnOptions:BaseUrl")
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.Token),
        "Chưa cấu hình GhnOptions:Token")
    .Validate(options =>
        options.ShopId > 0,
        "GhnOptions:ShopId không hợp lệ")
    .Validate(options =>
        options.FromDistrictId > 0,
        "GhnOptions:FromDistrictId không hợp lệ")
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.FromWardCode),
        "GhnOptions:FromWardCode không hợp lệ")
    .ValidateOnStart();

builder.Services.AddHttpClient<IGhnService, GhnService>(
    (serviceProvider, client) =>
    {
        var options = serviceProvider
            .GetRequiredService<IOptions<GhnOptions>>()
            .Value;

        client.BaseAddress = new Uri(
            options.BaseUrl.TrimEnd('/') + "/");

        client.Timeout = TimeSpan.FromSeconds(30);
    });

//Service kiểm tra phân quyền
builder.Services.AddScoped<IPhanQuyenService, PhanQuyenService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<ECommerce.Hubs.AdminNotificationHub>("/hubs/admin-notify");
app.MapHub<ECommerce.Hubs.CustomerNotificationHub>("/hubs/customer-notify");

app.Run();
