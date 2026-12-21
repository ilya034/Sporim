using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Sporim.Api.Auth;
using Sporim.Api.Contracts;
using Sporim.Api.Endpoints;
using Sporim.Api.State;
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

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();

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

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

// Temporary mock store for endpoints not yet migrated to Application/Infrastructure
builder.Services.AddSingleton<MockStore>();
builder.Services.AddSingleton<MockTokenService>();

var app = builder.Build();

app.UseCors();

// Convert malformed JSON body exceptions into unified ApiError(VALIDATION_ERROR)
app.Use(async (context, next) =>
{
    try
    {
        if (context.Request.Headers.TryGetValue("X-Mock-Delay", out var delayValues) &&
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

app.MapOpenApi("/openapi/v1.json");
app.MapScalarApiReference("/docs", options =>
{
    options.WithTitle("СПОРИМ API");
    options.WithOpenApiRoutePattern("/openapi/{documentName}.json");
});
app.MapAuthEndpoints();
app.MapEventsEndpoints();
app.MapPredictionsEndpoints();
app.MapProfileWalletEndpoints();
app.MapAdminEndpoints();
app.MapMockApiEndpoints();

if (app.Environment.IsDevelopment() && app.Configuration.GetValue("Seeding:Enabled", false))
{
    await DevDatabaseSeeder.MigrateAndSeedAsync(app.Services);
}

app.Run();

public partial class Program;
