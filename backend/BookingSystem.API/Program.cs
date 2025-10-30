using BookingSystem.API.Data;
using BookingSystem.API.Models;
using BookingSystem.API.Services;
using BookingSystem.API.Profiles;
using BookingSystem.API.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.OpenApi.Models;
using System.Text.Json.Serialization;
using AspNetCoreRateLimit;

var builder = WebApplication.CreateBuilder(args);

var envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envPath))
{
    foreach (var line in File.ReadAllLines(envPath))
    {
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            continue;

        var parts = line.Split('=', 2);
        if (parts.Length == 2)
        {
            Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
        }
    }
}

var dbHost = Environment.GetEnvironmentVariable("DB_HOST") ?? "localhost";
var dbPort = Environment.GetEnvironmentVariable("DB_PORT") ?? "5432";
var dbName = Environment.GetEnvironmentVariable("DB_NAME") ?? "booking_system";
var dbUser = Environment.GetEnvironmentVariable("DB_USER") ?? "postgres";
var dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? "password123";

var jwtSecretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY") ??
    "your-super-secret-jwt-key-here-change-in-production-must-be-at-least-256-bits";
var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? "BookingSystemAPI";
var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? "BookingSystemClients";

var appUrl = Environment.GetEnvironmentVariable("APP_URL") ?? "http://localhost:3000";

var smtpHost = Environment.GetEnvironmentVariable("SMTP_HOST") ?? "smtp.gmail.com";
var smtpPort = Environment.GetEnvironmentVariable("SMTP_PORT") ?? "587";
var smtpUsername = Environment.GetEnvironmentVariable("SMTP_USERNAME") ?? "";
var smtpPassword = Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? "";
var smtpFromEmail = Environment.GetEnvironmentVariable("SMTP_FROM_EMAIL") ?? "";
var smtpFromName = Environment.GetEnvironmentVariable("SMTP_FROM_NAME") ?? "Booking System";
var smtpEnableSsl = Environment.GetEnvironmentVariable("SMTP_ENABLE_SSL") ?? "true";

var adminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL") ?? "admin@bookingsystem.com";
var adminPassword = Environment.GetEnvironmentVariable("ADMIN_PASSWORD") ?? "ChangeThisSecurePassword123!";
var adminFirstName = Environment.GetEnvironmentVariable("ADMIN_FIRSTNAME") ?? "Admin";
var adminLastName = Environment.GetEnvironmentVariable("ADMIN_LASTNAME") ?? "User";

builder.Configuration["ConnectionStrings:DefaultConnection"] =
    $"Host={dbHost};Database={dbName};Username={dbUser};Password={dbPassword};Port={dbPort}";
builder.Configuration["JWT:SecretKey"] = jwtSecretKey;
builder.Configuration["JWT:Issuer"] = jwtIssuer;
builder.Configuration["JWT:Audience"] = jwtAudience;
builder.Configuration["AppUrl"] = appUrl;
builder.Configuration["EmailSettings:SmtpHost"] = smtpHost;
builder.Configuration["EmailSettings:SmtpPort"] = smtpPort;
builder.Configuration["EmailSettings:SmtpUsername"] = smtpUsername;
builder.Configuration["EmailSettings:SmtpPassword"] = smtpPassword;
builder.Configuration["EmailSettings:FromEmail"] = smtpFromEmail;
builder.Configuration["EmailSettings:FromName"] = smtpFromName;
builder.Configuration["EmailSettings:EnableSsl"] = smtpEnableSsl;

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddFluentValidationClientsideAdapters();

builder.Services.AddScoped<BookingSystem.API.Filters.ValidateAntiForgeryTokenFilter>();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "XSRF-TOKEN";
    options.Cookie.HttpOnly = false;
    options.Cookie.SecurePolicy = (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Test"))
        ? CookieSecurePolicy.None
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Test"))
        ? SameSiteMode.Lax
        : SameSiteMode.Strict;
});

if (!builder.Environment.IsEnvironment("Test"))
{
    builder.Services.AddDbContext<BookingSystemContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
}

builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequiredUniqueChars = 4;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = true; 

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<BookingSystemContext>()
.AddDefaultTokenProviders();

var jwtSettings = builder.Configuration.GetSection("JWT");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is required");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAutoMapper(typeof(MappingProfile));

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ICalendarService, CalendarService>();
builder.Services.AddScoped<IBookingValidationService, BookingValidationService>();
builder.Services.AddScoped<IGdprService, GdprService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IDataRetentionService, DataRetentionService>();

builder.Services.AddHostedService<DataRetentionHostedService>();

builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
builder.Services.Configure<IpRateLimitPolicies>(builder.Configuration.GetSection("IpRateLimitPolicies"));
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

var allowedOrigins = Environment.GetEnvironmentVariable("CORS_ALLOWED_ORIGINS")?.Split(',')
    ?? new[] { "http://localhost:3000", "https://localhost:3000" };

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(corsBuilder =>
    {
        corsBuilder.WithOrigins(allowedOrigins)
               .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
               .WithHeaders("Content-Type", "Authorization", "X-XSRF-TOKEN")
               .AllowCredentials()
               .SetIsOriginAllowedToAllowWildcardSubdomains();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Booking System API",
        Version = "v1",
        Description = "Online booking system for small businesses"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Booking System API V1");
        c.RoutePrefix = "swagger";
    });
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors();

app.UseMiddleware<XssProtectionMiddleware>();

app.UseIpRateLimiting();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<GdprLoggingMiddleware>();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<BookingSystemContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        if (app.Environment.IsEnvironment("Test"))
        {
            await context.Database.EnsureCreatedAsync();
        }
        else
        {
            await context.Database.MigrateAsync();
        }

        var roles = new[] { "Admin", "ServiceProvider", "TeamMember" };
        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
                var logger = app.Services.GetRequiredService<ILogger<Program>>();
                logger.LogInformation("Role created: {RoleName}", roleName);
            }
        }

        var seedAdminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL") ;
        var seedAdminPassword = Environment.GetEnvironmentVariable("ADMIN_PASSWORD") ;
        var seedAdminFirstName = Environment.GetEnvironmentVariable("ADMIN_FIRSTNAME") ;
        var seedAdminLastName = Environment.GetEnvironmentVariable("ADMIN_LASTNAME") ;

        var existingAdmin = await userManager.FindByEmailAsync(seedAdminEmail);

        if (existingAdmin == null)
        {
            var adminUser = new User
            {
                UserName = seedAdminEmail,
                Email = seedAdminEmail,
                FirstName = seedAdminFirstName,
                LastName = seedAdminLastName,
                Role = UserRole.Admin,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(adminUser, seedAdminPassword);

            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
                var logger = app.Services.GetRequiredService<ILogger<Program>>();
                logger.LogInformation("Admin user created successfully: {Email}", seedAdminEmail);
            }
            else
            {
                var logger = app.Services.GetRequiredService<ILogger<Program>>();
                logger.LogError("Failed to create admin user: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

    }
    catch (Exception ex)
    {
        var logger = app.Services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database");
    }
}

app.Run();

public partial class Program { }