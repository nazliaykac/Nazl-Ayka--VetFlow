using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VetFlow.Data;
using VetFlow.Mcp;
using VetFlow.Models.Entities;
using VetFlow.Services;
using VetFlow.Services.Implementations;
using VetFlow.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı (SQLite + EF Core)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=vetflow.db";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// ASP.NET Core Identity ve Rol Yapılandırması
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 3;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// JWT İmzalama Anahtarı (appsettings.json'a gömülmeden yönetilir)
var jwtKeyProvider = new JwtKeyProvider(builder.Configuration);
builder.Services.AddSingleton(jwtKeyProvider);

builder.Services.AddAuthentication()
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtKeyProvider.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtKeyProvider.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtKeyProvider.SigningKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // /api ve /mcp isteklerinde HTML yönlendirmesi yerine gerçek 401/403 HTTP durum kodu döndür
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Ortak Servis Katmanı (MVC, REST API ve MCP ortak kullanır)
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianManagementService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

builder.Services.AddHttpContextAccessor();

// MCP (Model Context Protocol) Sunucusu — MVC ve REST API ile aynı servis katmanını kullanır
builder.Services
    .AddMcpServer(options =>
    {
        options.ServerInfo = new()
        {
            Name = "VetFlow-MCP",
            Version = "1.0.0"
        };
    })
    .WithHttpTransport()
    .WithTools<VetFlowMcpTools>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("McpInspectorPolicy", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Mcp-Session-Id");
    });
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Başlangıç verilerini ve migration'ları uygula
await SeedData.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("McpInspectorPolicy");

app.UseAuthentication();
app.UseAuthorization();

// Yetkilendirme korumalı MCP ucu (JWT Bearer veya oturum çerezi gerektirir)
app.MapMcp("/mcp")
    .RequireAuthorization(new AuthorizeAttribute
    {
        AuthenticationSchemes = Roles.CookieAndJwtSchemes
    })
    .RequireCors("McpInspectorPolicy");

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
