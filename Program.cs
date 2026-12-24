using JayMatajiGroups.Data;
using JayMatajiGroups.Repositories;
using JayMatajiGroups.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// Allow larger file uploads (up to 500 MB total for multi-file property submissions)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 524288000; // 500 MB
    options.ValueCountLimit = 2048;
});
builder.WebHost.ConfigureKestrel(k =>
{
    k.Limits.MaxRequestBodySize = 524288000; // 500 MB
});

// Database
builder.Services.AddScoped<DbContext>();

// Repositories
builder.Services.AddScoped<CustomerRepository>();
builder.Services.AddScoped<PropertyRepository>();
builder.Services.AddScoped<BrokerRepository>();
builder.Services.AddScoped<DealRepository>();
builder.Services.AddScoped<FollowUpRepository>();
builder.Services.AddScoped<EnquiryRepository>();

// Services
builder.Services.AddScoped<MatchingService>();
builder.Services.AddScoped<BrokerageCalculatorService>();

// ImageKit — bind settings from config + user secrets
builder.Services.Configure<ImageKitSettings>(
    builder.Configuration.GetSection("ImageKit"));
builder.Services.AddScoped<ImageKitService>();

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// Session (optional, for messages)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Routes
app.MapControllerRoute(name: "default", pattern: "{controller=Dashboard}/{action=Index}/{id?}");

// Public enquiry routes (no auth)
app.MapControllerRoute(name: "customerEnquiry", pattern: "CustomerEnquiry/{action=Index}/{id?}", defaults: new { controller = "CustomerEnquiry" });
app.MapControllerRoute(name: "propertyEnquiry", pattern: "PropertyEnquiry/{action=Index}/{id?}", defaults: new { controller = "PropertyEnquiry" });

app.Run();
