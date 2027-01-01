global using C300.Models;
global using C300.Utils;

global using RP.SOI.DotNet.Utils;

global using System.Data;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL connection + data-access initialization.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
Db.Init(connectionString);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 10 * 1024 * 1024;
    options.ValueLengthLimit = 1024 * 1024;
});

// New PostgreSQL-backed repositories/services (legacy SQL Server helpers remain for old views).
builder.Services.AddScoped<C300.Repos.UserRepository>();
builder.Services.AddScoped<C300.Repos.TicketRepository>();
builder.Services.AddScoped<C300.Repos.KnowledgeArticleRepository>();
builder.Services.AddScoped<C300.Repos.EmailTemplateRepository>();
builder.Services.AddScoped<C300.Repos.CsatSurveyRepository>();
builder.Services.AddScoped<C300.Repos.AuditLogRepository>();
builder.Services.AddScoped<C300.Repos.OperationsReportRepository>();
builder.Services.AddScoped<C300.Repos.EnterpriseRepository>();
builder.Services.AddScoped<C300.Repos.DashboardRepository>();
builder.Services.AddScoped<C300.Repos.TicketCommentRepository>();
builder.Services.AddScoped<C300.Repos.TicketAttachmentRepository>();
builder.Services.AddScoped<C300.Repos.TicketHistoryRepository>();
builder.Services.AddScoped<C300.Repos.LeaveRepository>();
builder.Services.AddScoped<C300.Repos.NotificationRepository>();
builder.Services.AddScoped<C300.Repos.PasswordResetTokenRepository>();
builder.Services.AddScoped<C300.Services.TicketAssignmentService>();
builder.Services.AddScoped<C300.Utils.EmailService>();
builder.Services.AddScoped<C300.Utils.FileUploadGuard>();
builder.Services.AddHostedService<C300.Services.SlaBackgroundService>();

// authentication

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>

{

    options.LoginPath = "/Account/Login";

    options.AccessDeniedPath = "/Account/Forbidden";

    options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("global", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseDefaultFiles();

app.UseStaticFiles();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.UseHsts();
}

app.UseAuthentication();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
