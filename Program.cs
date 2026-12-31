global using C300.Models;
global using C300.Utils;

global using RP.SOI.DotNet.Utils;

global using System.Data;

using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL connection + data-access initialization.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
Db.Init(connectionString);

// Add services to the container.
builder.Services.AddControllersWithViews();

// New PostgreSQL-backed repositories/services (legacy SQL Server helpers remain for old views).
builder.Services.AddScoped<C300.Repos.UserRepository>();
builder.Services.AddScoped<C300.Repos.TicketRepository>();
builder.Services.AddScoped<C300.Repos.KnowledgeArticleRepository>();
builder.Services.AddScoped<C300.Repos.EmailTemplateRepository>();
builder.Services.AddScoped<C300.Repos.CsatSurveyRepository>();
builder.Services.AddScoped<C300.Repos.AuditLogRepository>();
builder.Services.AddScoped<C300.Repos.OperationsReportRepository>();
builder.Services.AddScoped<C300.Repos.DashboardRepository>();
builder.Services.AddScoped<C300.Repos.TicketCommentRepository>();
builder.Services.AddScoped<C300.Repos.TicketAttachmentRepository>();
builder.Services.AddScoped<C300.Repos.TicketHistoryRepository>();
builder.Services.AddScoped<C300.Repos.LeaveRepository>();
builder.Services.AddScoped<C300.Repos.NotificationRepository>();
builder.Services.AddScoped<C300.Repos.PasswordResetTokenRepository>();
builder.Services.AddScoped<C300.Services.TicketAssignmentService>();
builder.Services.AddScoped<C300.Utils.EmailService>();
builder.Services.AddHostedService<C300.Services.SlaBackgroundService>();

// authentication

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>

{

    options.LoginPath = "/Account/Login";

    options.AccessDeniedPath = "/Account/Forbidden";

    options.ExpireTimeSpan = TimeSpan.FromMinutes(20);

});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseDefaultFiles();

app.UseStaticFiles();

app.UseAuthentication();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
