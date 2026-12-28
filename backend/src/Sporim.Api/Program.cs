using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Sporim.Api.Auth;
using Sporim.Api.BackgroundJobs;
using Sporim.Api.Contracts;
using Sporim.Api.Endpoints;
using Sporim.Application;
using Sporim.Application.Abstractions.Security;
using Sporim.Infrastructure;
using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration,
    requireExplicitJwtSigningKey: !builder.Environment.IsDevelopment());

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();

builder.Services.AddHostedService<OutboxProcessorWorker>();
builder.Services.AddHostedService<EventAcceptanceClosingWorker>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<JwtOptions>((options, jwtOptions) =>
    {
        options.MapInboundClaims = false;
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "unique_name",
            RoleClaimType = "role"
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ApiError(
                    ErrorCode.Unauthorized,
                    "Требуется авторизация."));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new ApiError(
                    ErrorCode.Forbidden,
                    "Недостаточно прав для выполнения операции."));
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("ModeratorOrAdmin", policy => policy.RequireRole("moderator", "admin"));

var rateLimitingEnabled = builder.Configuration.GetValue("RateLimiting:Enabled", true);
var authPermitLimit = Math.Max(1, builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 30));
var predictionsPermitLimit = Math.Max(1, builder.Configuration.GetValue("RateLimiting:PredictionsPermitLimit", 60));
var rateLimitWindowSeconds = Math.Max(1, builder.Configuration.GetValue("RateLimiting:WindowSeconds", 60));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(
            new
            {
                code = "RATE_LIMIT_EXCEEDED",
                message = "Слишком много запросов. Повторите попытку позже."
            },
            cancellationToken);
    };

    options.AddPolicy("auth", httpContext =>
    {
        if (!rateLimitingEnabled)
        {
            return RateLimitPartition.GetNoLimiter("disabled");
        }

        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            $"auth:{clientIp}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromSeconds(rateLimitWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("predictions", httpContext =>
    {
        if (!rateLimitingEnabled)
        {
            return RateLimitPartition.GetNoLimiter("disabled");
        }

        var userId = httpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            $"predictions:{userId}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = predictionsPermitLimit,
                Window = TimeSpan.FromSeconds(rateLimitWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

builder.Services.AddOpenApi();

var allowedOrigins = ReadAllowedOrigins(builder.Configuration);
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader();
        }
        else if (builder.Environment.IsDevelopment())
        {
            policy
                .AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        }
    });
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseCors();

// Convert malformed JSON body exceptions into unified ApiError(VALIDATION_ERROR)
app.Use(async (context, next) =>
{
    try
    {
        if (app.Environment.IsDevelopment() &&
            context.Request.Headers.TryGetValue("X-Mock-Delay", out var delayValues) &&
            int.TryParse(delayValues.FirstOrDefault(), out var delayMs) &&
            delayMs > 0)
        {
            await Task.Delay(Math.Min(delayMs, 5000), context.RequestAborted);
        }

        await next(context);
    }
    catch (BadHttpRequestException ex)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new ApiError(
            ErrorCode.ValidationError,
            $"Некорректный формат запроса: {ex.Message}"));
    }
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapOpenApi("/openapi/v1.json");
app.MapScalarApiReference("/docs", options =>
{
    options.WithTitle("СПОРИМ API");
    options.WithOpenApiRoutePattern("/openapi/{documentName}.json");
});
app.MapAuthEndpoints();
app.MapEventsEndpoints();
app.MapPredictionsEndpoints();
app.MapProofsEndpoints();
app.MapProfileWalletEndpoints();
app.MapAdminEndpoints();
app.MapHealthEndpoints();

var applyMigrationsOnStartup = app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", false);
var devSeedingEnabled = app.Environment.IsDevelopment() && app.Configuration.GetValue("Seeding:Enabled", false);

if (applyMigrationsOnStartup || devSeedingEnabled)
{
    await DatabaseStartupInitializer.ApplyMigrationsAsync(app.Services);
}

if (devSeedingEnabled)
{
    await DevDatabaseSeeder.SeedAsync(app.Services);
}

var bootstrapAdminOptions = app.Configuration
    .GetSection(BootstrapAdminOptions.SectionName)
    .Get<BootstrapAdminOptions>();

if (bootstrapAdminOptions is { Enabled: true })
{
    await DatabaseStartupInitializer.EnsureBootstrapAdminAsync(app.Services, bootstrapAdminOptions);
}

app.Run();

static string[] ReadAllowedOrigins(IConfiguration configuration)
{
    var section = configuration.GetSection("Cors:AllowedOrigins");
    var fromArray = section.Get<string[]>();
    if (fromArray is { Length: > 0 })
    {
        return fromArray
            .Select(o => o.Trim().TrimEnd('/'))
            .Where(o => !string.IsNullOrWhiteSpace(o))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    var rawString = section.Value;
    if (string.IsNullOrWhiteSpace(rawString))
    {
        return [];
    }

    return rawString
        .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(o => o.TrimEnd('/'))
        .Where(o => !string.IsNullOrWhiteSpace(o))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}

public partial class Program;
